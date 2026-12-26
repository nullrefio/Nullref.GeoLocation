using Nullref.Geolocation.DataBuilder.Infrastructure;

namespace Nullref.Geolocation.DataBuilder;

/// <summary>Validation gates from section 6 of the plan. The build fails if any gate trips.</summary>
public static class Validation
{
    public static void Run(BuildContext ctx)
    {
        var zips = ctx.Table("zip");
        var cities = ctx.Table("city");
        var states = ctx.Table("state");

        ctx.Gate(states.Rows.Count >= 50, $"state rows >= 50 (got {states.Rows.Count})");
        ctx.Gate(zips.Rows.Count > 30000, $"zip rows > 30000 (got {zips.Rows.Count})");
        ctx.Gate(cities.Rows.Count > 20000, $"city rows > 20000 (got {cities.Rows.Count})");
        var dup = zips.Rows.GroupBy(r => r.S("name")).Count(g => g.Count() > 1);
        ctx.Gate(dup == 0, $"no duplicate ZIP codes ({dup} duplicated)");
        var noCoord = zips.Rows.Count(r => r.D("latitude") == null || r.D("longitude") == null);
        ctx.Gate(noCoord == 0, $"every ZIP has coordinates ({noCoord} missing)");

        // Row counts within +/-2% of the previous build unless a source vintage changed (catches broken downloads).
        var previous = Manifest.Load(ctx.Paths.Seed);
        if (previous != null)
        {
            foreach (var t in ctx.Tables.Values)
            {
                var prev = previous.Datasets.FirstOrDefault(d => d.Name == t.Name);
                if (prev == null || prev.Rows == 0 || t.Rows.Count == 0) continue;
                var vintageChanged = t.SourceVintages.Any(kv => !prev.Sources.TryGetValue(kv.Key, out var v) || v != kv.Value);
                if (vintageChanged) continue;
                var delta = Math.Abs(t.Rows.Count - prev.Rows) / (double)prev.Rows;
                ctx.Gate(delta <= 0.02, $"{t.Name} row count within 2% of previous build ({prev.Rows} -> {t.Rows.Count})");
            }
        }

        // Phase-specific gates (population, coverage, spot checks) are run by their stages through ctx.Gate.
    }
}
