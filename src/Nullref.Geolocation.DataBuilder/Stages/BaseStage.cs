using System.IO.Compression;
using System.Text;
using Nullref.Geolocation.DataBuilder.Infrastructure;

namespace Nullref.Geolocation.DataBuilder.Stages;

/// <summary>
/// Phase 0: the base state / city / ZIP lists. GeoNames is the ZIP list; the ZCTA mirror supplies precise
/// centroids. With <c>--legacy</c> this also reproduces the old (wrong) population fallbacks so the output can
/// be diffed against the CSVs the project was seeded with (see the verify-legacy command).
/// </summary>
public sealed class BaseStage : IStage
{
    public string Name => "base (GeoNames + ZCTA points)";
    public int Phase => 0;

    public async Task RunAsync(BuildContext ctx)
    {
        var usZip = await ctx.Downloader.GetFileAsync(ctx.Sources["geonames-us"].Url, "geonames/US.zip");
        var odsCsv = await ctx.Downloader.GetFileAsync(ctx.Sources["ods-zcta"].Url, "ods/zcta-points.csv");

        var states = Schema.State();
        var cities = Schema.City();
        var zips = Schema.Zip();
        states.UsesSource(ctx.Sources, "geonames-us");
        cities.UsesSource(ctx.Sources, "geonames-us");
        zips.UsesSource(ctx.Sources, "geonames-us", "ods-zcta");

        // --- ZCTA points: zip -> (lat, lon, population) ---
        var zcta = new Dictionary<string, (double lat, double lon, int? pop)>();
        foreach (var r in Csv.ReadDictsFile(odsCsv, ';'))
        {
            if (!r.TryGetValue("zip_code", out var z) || string.IsNullOrWhiteSpace(z)) continue;
            z = z.Trim().PadLeft(5, '0');
            if (!r.TryGetValue("geo_point_2d", out var pt)) continue;
            var parts = pt.Split(',');
            if (parts.Length != 2 ||
                !double.TryParse(parts[0], System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out var lat) ||
                !double.TryParse(parts[1], System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out var lon))
                continue;
            int? pop = null;
            if (r.TryGetValue("population", out var ps) &&
                double.TryParse(ps, System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out var pd))
                pop = (int)Math.Round(pd);
            zcta[z] = (lat, lon, pop);
        }
        ctx.Log($"  ZCTA points: {zcta.Count}");

        // --- GeoNames: US.txt tab-separated ---
        // country, postal, place, admin1 name, admin1 code, admin2 name, admin2 code, admin3 name, admin3 code, lat, lon, accuracy
        var stateNames = new SortedDictionary<string, string>(StringComparer.Ordinal);
        var seenZip = new HashSet<string>();
        var zipRows = new List<Row>();
        using (var archive = ZipFile.OpenRead(usZip))
        using (var reader = new StreamReader(archive.GetEntry("US.txt")!.Open(), Encoding.UTF8))
        {
            string? line;
            while ((line = reader.ReadLine()) != null)
            {
                var f = line.Split('\t');
                if (f.Length < 11) continue;
                var postal = f[1].Trim();
                var city = f[2].Trim();
                var abbr = f[4].Trim();
                if (postal.Length == 0 || city.Length == 0 || abbr.Length != 2) continue;
                if (!seenZip.Add(postal)) continue;
                stateNames.TryAdd(abbr, f[3].Trim());

                double.TryParse(f[9], System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out var glat);
                double.TryParse(f[10], System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out var glon);

                var row = new Row { ["name"] = postal, ["city"] = city, ["state"] = abbr };
                if (zcta.TryGetValue(postal, out var zc))
                {
                    row["latitude"] = Math.Round(zc.lat, 5);
                    row["longitude"] = Math.Round(zc.lon, 5);
                    row["zcta"] = postal;
                    if (ctx.Options.Legacy) row["population"] = zc.pop;
                }
                else
                {
                    row["latitude"] = glat;
                    row["longitude"] = glon;
                }
                zipRows.Add(row);
            }
        }
        ctx.Log($"  GeoNames ZIPs: {zipRows.Count}, states: {stateNames.Count}");

        foreach (var (abbr, name) in stateNames)
        {
            var r = states.Add();
            r["abbr"] = abbr;
            r["name"] = name;
        }

        if (ctx.Options.Legacy) await ApplyLegacyPopulationAsync(ctx, zipRows, zcta.Keys.ToHashSet());

        foreach (var r in zipRows.OrderBy(r => r.S("state"), StringComparer.Ordinal)
                                 .ThenBy(r => r.S("city"), StringComparer.Ordinal)
                                 .ThenBy(r => r.S("name"), StringComparer.Ordinal))
            zips.Rows.Add(r);

        RebuildCities(ctx, zips, cities);

        ctx.Tables["state"] = states;
        ctx.Tables["city"] = cities;
        ctx.Tables["zip"] = zips;
    }

    /// <summary>
    /// City rows are the distinct (city, state) pairs of the ZIP list. Legacy mode sets city population to the sum of
    /// its ZCTA populations (the old, postal-area style figure).
    /// </summary>
    public static void RebuildCities(BuildContext ctx, Table zips, Table cities)
    {
        cities.Rows.Clear();
        // Grouped on the folded name: the database key (name, state) is unique under a case- and
        // accent-insensitive collation, so "DeKalb" and "Dekalb" must be one city row.
        foreach (var g in zips.Rows.GroupBy(z => (city: Text.Fold(z.S("city")!), state: z.S("state")!))
                                   .OrderBy(g => g.First().S("city"), StringComparer.Ordinal)
                                   .ThenBy(g => g.Key.state, StringComparer.Ordinal))
        {
            var r = cities.Add();
            r["name"] = g.GroupBy(z => z.S("city")).OrderByDescending(x => x.Count()).ThenBy(x => x.Key, StringComparer.Ordinal).First().Key;
            r["state"] = g.Key.state;
            if (ctx.Options.Legacy)
            {
                var pops = g.Select(z => z.I("population")).Where(p => p.HasValue).ToList();
                if (pops.Count > 0) r["population"] = pops.Sum(p => p!.Value);
                else if (g.First().I("population") is { } fallback) r["population"] = fallback;
            }
        }
    }

    private static async Task ApplyLegacyPopulationAsync(BuildContext ctx, List<Row> zipRows, HashSet<string> zctaZips)
    {
        // The old pipeline gave non-ZCTA ZIPs the GeoNames city population (cities500) by name + state.
        var path = await ctx.Downloader.GetFileAsync(ctx.Sources["geonames-cities500"].Url, "geonames/cities500.zip");
        var byCity = new Dictionary<(string, string), int>();
        using var archive = ZipFile.OpenRead(path);
        using var reader = new StreamReader(archive.GetEntry("cities500.txt")!.Open(), Encoding.UTF8);
        string? line;
        while ((line = reader.ReadLine()) != null)
        {
            var f = line.Split('\t');
            if (f.Length < 15 || f[8] != "US") continue;
            if (!int.TryParse(f[14], out var pop) || pop <= 0) continue;
            foreach (var n in new[] { f[1], f[2] })
            {
                var key = (n.ToLowerInvariant(), f[10]);
                if (!byCity.TryGetValue(key, out var existing) || pop > existing) byCity[key] = pop;
            }
        }
        foreach (var z in zipRows.Where(z => z["population"] == null))
            if (byCity.TryGetValue((z.S("city")!.ToLowerInvariant(), z.S("state")!), out var pop))
                z["population"] = pop;
    }
}
