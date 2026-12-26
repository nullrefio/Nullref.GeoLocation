using System.Net.Http.Headers;
using System.Text.Json;
using Nullref.Geolocation.DataBuilder.Infrastructure;

namespace Nullref.Geolocation.DataBuilder.Stages;

/// <summary>
/// Phase 5.1: Wikidata description, Wikipedia link, official website and county-seat flag for every city that
/// matched a Census place, joined on the GNIS feature id (the Gazetteer's ANSICODE = Wikidata property P590).
/// Responses are cached per batch, so a failed or interrupted run resumes and a rerun costs no requests.
/// Wikidata is optional: a batch that fails is skipped with a note. No images (Commons licences vary).
/// </summary>
public sealed class WikidataStage : IStage
{
    public string Name => "Wikidata city enrichment";
    public int Phase => 5;

    private const int BatchSize = 250;

    public async Task RunAsync(BuildContext ctx)
    {
        var places = (Dictionary<string, GazRecord>)ctx.Items["gaz.place"];
        var subs = (Dictionary<string, GazRecord>)ctx.Items["gaz.cousubs"];

        string? Gnis(string geoid) =>
            (places.TryGetValue(geoid, out var p) ? p : subs.GetValueOrDefault(geoid))?.AnsiCode is { Length: > 0 } a ? a.TrimStart('0') : null;

        var cities = ctx.Table("city");
        cities.UsesSource(ctx.Sources, "wikidata");
        var byGnis = new Dictionary<string, List<Row>>();
        foreach (var c in cities.Rows)
            if (c.S("place_geoid") is { } g && Gnis(g) is { Length: > 0 } id)
            {
                if (!byGnis.TryGetValue(id, out var list)) byGnis[id] = list = [];
                list.Add(c);
            }

        var ids = byGnis.Keys.OrderBy(i => i, StringComparer.Ordinal).ToList();
        var batches = ids.Chunk(BatchSize).ToList();
        using var http = new HttpClient { Timeout = TimeSpan.FromSeconds(120) };
        http.DefaultRequestHeaders.UserAgent.ParseAdd("Nullref.Geolocation.DataBuilder/1.0 (https://geolookup.cc; cdavis@nullref.io)");
        http.DefaultRequestHeaders.Accept.Add(new MediaTypeWithQualityHeaderValue("application/sparql-results+json"));

        var enriched = 0;
        var failedBatches = 0;
        for (var i = 0; i < batches.Count; i++)
        {
            var cache = ctx.Downloader.CachePath($"wikidata/batch-{i:D4}-{batches.Count:D4}.json");
            Directory.CreateDirectory(Path.GetDirectoryName(cache)!);
            string json;
            if (File.Exists(cache)) json = await File.ReadAllTextAsync(cache);
            else if (ctx.Options.Offline) { failedBatches++; continue; }
            else
            {
                var fetched = await FetchAsync(http, ctx.Sources["wikidata"].Url, batches[i], ctx, i + 1, batches.Count);
                if (fetched == null) { failedBatches++; continue; }
                json = fetched;
                await File.WriteAllTextAsync(cache, json);
                await Task.Delay(TimeSpan.FromSeconds(5)); // the public endpoint rate-limits (429) when hit faster
            }
            enriched += Apply(json, byGnis);
            if ((i + 1) % 20 == 0) ctx.Log($"  wikidata {i + 1}/{batches.Count} batches");
        }

        ctx.Note($"Wikidata enriched {enriched} of {cities.Rows.Count} cities" +
                 (failedBatches > 0 ? $"; {failedBatches} of {batches.Count} batches missing (rerun to retry)" : ""));
    }

    /// <summary>One SPARQL POST with retries; a 429/503 waits for Retry-After (else a growing delay) and tries again.</summary>
    private static async Task<string?> FetchAsync(HttpClient http, string url, string[] ids, BuildContext ctx, int n, int total)
    {
        for (var attempt = 1; attempt <= 6; attempt++)
        {
            try
            {
                using var resp = await http.PostAsync(url, new FormUrlEncodedContent([new("query", Query(ids))]));
                if (resp.StatusCode is System.Net.HttpStatusCode.TooManyRequests or System.Net.HttpStatusCode.ServiceUnavailable)
                {
                    var wait = resp.Headers.RetryAfter?.Delta ?? TimeSpan.FromSeconds(30 * attempt);
                    ctx.Log($"  wikidata batch {n}/{total} rate limited; waiting {wait.TotalSeconds:F0}s (attempt {attempt}/6)");
                    await Task.Delay(wait + TimeSpan.FromSeconds(1));
                    continue;
                }
                resp.EnsureSuccessStatusCode();
                return await resp.Content.ReadAsStringAsync();
            }
            catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException)
            {
                ctx.Log($"  wikidata batch {n}/{total} failed: {ex.Message} (attempt {attempt}/6)");
                await Task.Delay(TimeSpan.FromSeconds(10 * attempt));
            }
        }
        return null;
    }

    private static string Query(string[] gnisIds) => $$"""
        SELECT ?gnis ?item ?desc ?article ?site (COUNT(?cap) AS ?seat) WHERE {
          VALUES ?gnis { {{string.Join(" ", gnisIds.Select(g => "\"" + g + "\""))}} }
          ?item wdt:P590 ?gnis .
          OPTIONAL { ?item schema:description ?desc . FILTER(LANG(?desc) = "en") }
          OPTIONAL { ?article schema:about ?item ; schema:isPartOf <https://en.wikipedia.org/> . }
          OPTIONAL { ?item wdt:P856 ?site . }
          OPTIONAL { ?item wdt:P1376 ?cap . ?cap wdt:P31 wd:Q47168 . }
        }
        GROUP BY ?gnis ?item ?desc ?article ?site
        """;

    private static int Apply(string json, Dictionary<string, List<Row>> byGnis)
    {
        using var doc = JsonDocument.Parse(json);
        var applied = 0;
        // Several items can share a GNIS id (rare); prefer the one with an English Wikipedia article.
        var best = new Dictionary<string, JsonElement>();
        foreach (var b in doc.RootElement.GetProperty("results").GetProperty("bindings").EnumerateArray())
        {
            var gnis = b.GetProperty("gnis").GetProperty("value").GetString()!;
            if (!best.TryGetValue(gnis, out var cur) || (!cur.TryGetProperty("article", out _) && b.TryGetProperty("article", out _)))
                best[gnis] = b.Clone();
        }

        foreach (var (gnis, b) in best)
        {
            if (!byGnis.TryGetValue(gnis, out var rows)) continue;
            string? Val(string name) => b.TryGetProperty(name, out var v) ? v.GetProperty("value").GetString() : null;
            var qid = Val("item")?.Split('/').Last();
            var desc = Val("desc");
            var seat = int.TryParse(Val("seat"), out var n) && n > 0;
            foreach (var r in rows)
            {
                r["wikidata_id"] = qid;
                r["wikipedia_url"] = Val("article");
                r["website"] = Val("site") is { Length: <= 500 } s && s.StartsWith("http", StringComparison.OrdinalIgnoreCase) ? s : null;
                r["description"] = desc is { Length: > 500 } ? desc[..500] : desc;
                r["is_county_seat"] = seat;
                applied++;
            }
        }
        return applied;
    }
}
