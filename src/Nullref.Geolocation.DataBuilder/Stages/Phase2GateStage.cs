using Nullref.Geolocation.DataBuilder.Infrastructure;

namespace Nullref.Geolocation.DataBuilder.Stages;

/// <summary>Phase 2 validation gates (plan section 6: coverage).</summary>
public sealed class Phase2GateStage : IStage
{
    public string Name => "phase 2 gates";
    public int Phase => 2;

    // Military mail (AA/AE/AP) and Freely Associated States ZIPs have no county.
    private static readonly HashSet<string> NoCounty = ["AA", "AE", "AP", "FM", "MH", "PW"];

    public Task RunAsync(BuildContext ctx)
    {
        var zips = ctx.Table("zip");
        var withCounty = zips.Rows.Where(z => !NoCounty.Contains(z.S("state")!)).ToList();
        var missing = withCounty.Count(z => z.S("county_fips") == null);
        // Plan: every ZIP has a county. Allow a hair of slack for ZIPs HUD does not list yet (new ZIPs).
        ctx.Gate(missing <= withCounty.Count * 0.002, $"ZIPs have a county ({missing} of {withCounty.Count} missing; military/FAS excluded)");

        var zcta = zips.Rows.Where(z => z.S("zcta") != null).ToList();
        var withArea = zcta.Count(z => z.D("land_area_sq_mi") != null);
        var pct = zcta.Count == 0 ? 0 : 100.0 * withArea / zcta.Count;
        ctx.Gate(pct >= 99, $">= 99% of ZCTA ZIPs have an area ({pct:F1}%)");

        var states = ctx.Table("state").Rows.Where(s => FipsCodes.IsStateOrDc(s.S("abbr")!)).ToList();
        ctx.Gate(states.All(s => s.D("land_area_sq_mi") > 0 && s.S("capital_city") != null), "every state has land area and a capital");

        // Sum of county populations should equal the state populations.
        var counties = ctx.Table("county");
        var bad = new List<string>();
        foreach (var s in states)
        {
            var sum = counties.Rows.Where(c => c.S("state") == s.S("abbr")).Sum(c => (long)(c.I("population") ?? 0));
            if (s.I("population") is { } sp && sum != sp) bad.Add($"{s.S("abbr")} ({sum:N0} vs {sp:N0})");
        }
        ctx.Gate(bad.Count == 0, "county populations add up to the state totals" + (bad.Count > 0 ? ": " + string.Join(", ", bad.Take(5)) : ""));
        return Task.CompletedTask;
    }
}
