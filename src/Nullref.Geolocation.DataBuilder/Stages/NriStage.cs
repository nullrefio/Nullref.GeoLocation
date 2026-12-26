using System.Globalization;
using Nullref.Geolocation.DataBuilder.Infrastructure;

namespace Nullref.Geolocation.DataBuilder.Stages;

/// <summary>
/// Phase 5.2: FEMA National Risk Index at county level: composite rating and score on <c>county</c>, and the three
/// highest-scoring hazards in <c>county_hazard</c>. FEMA moved NRI into RAPT (2025-12-15) and the county table may
/// not be a direct download any more, so the file is read from the cache folder
/// (<c>cache\fema\NRI_Table_Counties.csv</c>); without it the stage reports and skips.
/// </summary>
public sealed class NriStage : IStage
{
    public string Name => "FEMA National Risk Index (counties)";
    public int Phase => 5;

    private static readonly (string Code, string Name)[] Hazards =
    [
        ("AVLN", "Avalanche"), ("CFLD", "Coastal Flooding"), ("CWAV", "Cold Wave"), ("DRGT", "Drought"),
        ("ERQK", "Earthquake"), ("HAIL", "Hail"), ("HWAV", "Heat Wave"), ("HRCN", "Hurricane"),
        ("ISTM", "Ice Storm"), ("LNDS", "Landslide"), ("LTNG", "Lightning"), ("RFLD", "Riverine Flooding"),
        ("SWND", "Strong Wind"), ("TRND", "Tornado"), ("TSUN", "Tsunami"), ("VLCN", "Volcanic Activity"),
        ("WFIR", "Wildfire"), ("WNTW", "Winter Weather"),
    ];

    public async Task RunAsync(BuildContext ctx)
    {
        var path = ctx.Downloader.CachePath("fema/NRI_Table_Counties.csv");
        var counties = ctx.Table("county");
        var hazards = Schema.CountyHazard();
        hazards.UsesSource(ctx.Sources, "fema-nri");
        ctx.Tables["county_hazard"] = hazards;

        if (!File.Exists(path))
        {
            ctx.Note($"FEMA NRI skipped: save the county table CSV (NRI_Table_Counties.csv) as {path} and rebuild");
            return;
        }

        counties.UsesSource(ctx.Sources, "fema-nri");
        var byFips = counties.IndexBy("fips");
        var matched = 0;
        await Task.CompletedTask;
        foreach (var r in Csv.ReadDictsFile(path, ',', Csv.Latin1))
        {
            var fips = (r.GetValueOrDefault("STCOFIPS") ?? "").Trim().PadLeft(5, '0');
            if (!byFips.TryGetValue(fips, out var county)) continue;
            matched++;
            county["nri_risk_rating"] = Clean(r.GetValueOrDefault("RISK_RATNG"));
            county["nri_risk_score"] = Score(r.GetValueOrDefault("RISK_SCORE"));

            var top = Hazards
                .Select(h => (h.Name, Rating: Clean(r.GetValueOrDefault(h.Code + "_RISKR")), Score: Score(r.GetValueOrDefault(h.Code + "_RISKS"))))
                .Where(h => h.Score is > 0)
                .OrderByDescending(h => h.Score).ThenBy(h => h.Name, StringComparer.Ordinal)
                .Take(3);
            foreach (var h in top)
            {
                var row = hazards.Add();
                row["county_fips"] = fips;
                row["hazard"] = h.Name;
                row["risk_rating"] = h.Rating;
                row["risk_score"] = h.Score;
            }
        }
        ctx.Note($"FEMA NRI: {matched} of {counties.Rows.Count} counties rated, {hazards.Rows.Count} county hazards");
    }

    private static string? Clean(string? v) => string.IsNullOrWhiteSpace(v) || v.Trim() is "Not Applicable" or "Data Unavailable" ? null : v.Trim();

    private static double? Score(string? v) =>
        double.TryParse(v, NumberStyles.Float, CultureInfo.InvariantCulture, out var d) ? Math.Round(d, 2) : null;
}
