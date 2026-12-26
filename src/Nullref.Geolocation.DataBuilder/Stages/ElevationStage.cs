using System.Globalization;
using System.Text.Json;
using Nullref.Geolocation.DataBuilder.Infrastructure;

namespace Nullref.Geolocation.DataBuilder.Stages;

/// <summary>
/// Phase 3.4: elevation (ft) at each ZIP and city point from the USGS Elevation Point Query Service. About 70k calls,
/// so it only calls the service with <c>--elevation</c>; throttled, retried, and cached line by line in
/// cache\elevation\epqs.jsonl so an interrupted run resumes and later runs only fetch new points. Cached values are
/// always applied.
/// </summary>
public sealed class ElevationStage : IStage
{
    public string Name => "elevation (USGS EPQS)";
    public int Phase => 3;

    private const int RequestsPerSecond = 5;

    public async Task RunAsync(BuildContext ctx)
    {
        var zips = ctx.Table("zip");
        var cities = ctx.Table("city");
        var cachePath = ctx.Downloader.CachePath("elevation/epqs.jsonl");
        Directory.CreateDirectory(Path.GetDirectoryName(cachePath)!);

        var known = new Dictionary<string, double?>();
        if (File.Exists(cachePath))
            foreach (var line in File.ReadLines(cachePath))
            {
                if (line.Length == 0) continue;
                using var doc = JsonDocument.Parse(line);
                var key = doc.RootElement.GetProperty("k").GetString()!;
                known[key] = doc.RootElement.TryGetProperty("v", out var v) && v.ValueKind == JsonValueKind.Number ? v.GetDouble() : null;
            }

        static string Key(double lat, double lon) => $"{lat.ToString("0.0000", CultureInfo.InvariantCulture)},{lon.ToString("0.0000", CultureInfo.InvariantCulture)}";
        var points = zips.Rows.Concat(cities.Rows)
            .Where(r => r.D("latitude") != null && r.D("longitude") != null)
            .Select(r => Key(r.D("latitude")!.Value, r.D("longitude")!.Value)).Distinct().ToList();
        var missing = points.Where(p => !known.ContainsKey(p)).ToList();

        if (ctx.Options.Elevation && missing.Count > 0 && !ctx.Options.Offline)
        {
            ctx.Log($"  querying EPQS for {missing.Count} points at {RequestsPerSecond}/s (about {missing.Count / RequestsPerSecond / 60} min); safe to stop and resume");
            using var http = new HttpClient { Timeout = TimeSpan.FromSeconds(30) };
            http.DefaultRequestHeaders.UserAgent.ParseAdd("Nullref.Geolocation.DataBuilder/1.0 (+https://geolookup.cc)");
            await using var writer = new StreamWriter(cachePath, append: true);
            var gate = new SemaphoreSlim(RequestsPerSecond);
            var done = 0;
            var tasks = missing.Select(async p =>
            {
                await gate.WaitAsync();
                try
                {
                    var (lat, lon) = (p.Split(',')[0], p.Split(',')[1]);
                    double? value = null;
                    for (var attempt = 1; attempt <= 3; attempt++)
                    {
                        try
                        {
                            var json = await http.GetStringAsync($"{ctx.Sources["usgs-epqs"].Url}?x={lon}&y={lat}&wkid=4326&units=Feet&includeDate=false");
                            using var doc = JsonDocument.Parse(json);
                            if (doc.RootElement.TryGetProperty("value", out var v) && v.ValueKind == JsonValueKind.Number && v.GetDouble() > -100000)
                                value = Math.Round(v.GetDouble(), 1);
                            break;
                        }
                        catch (Exception ex) when (attempt < 3 && ex is HttpRequestException or TaskCanceledException or JsonException)
                        {
                            await Task.Delay(TimeSpan.FromSeconds(attempt * 2));
                        }
                    }
                    lock (writer)
                    {
                        writer.WriteLine(JsonSerializer.Serialize(new { k = p, v = value }));
                        writer.Flush();
                        known[p] = value;
                        if (++done % 1000 == 0) Console.WriteLine($"  elevation {done}/{missing.Count}");
                    }
                }
                finally
                {
                    await Task.Delay(1000); // each slot is used once per second: 5 slots = 5 requests per second
                    gate.Release();
                }
            });
            await Task.WhenAll(tasks);
        }
        else if (missing.Count > 0)
        {
            ctx.Note($"{missing.Count} points have no cached elevation; run with --elevation to fetch them (about {missing.Count / RequestsPerSecond / 3600.0:F1} hours)");
        }

        zips.UsesSource(ctx.Sources, "usgs-epqs");
        cities.UsesSource(ctx.Sources, "usgs-epqs");
        foreach (var r in zips.Rows.Concat(cities.Rows))
            if (r.D("latitude") is { } la && r.D("longitude") is { } lo && known.TryGetValue(Key(la, lo), out var ft) && ft != null)
                r["elevation_ft"] = ft;
    }
}
