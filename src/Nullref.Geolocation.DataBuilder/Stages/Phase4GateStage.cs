using Nullref.Geolocation.DataBuilder.Infrastructure;

namespace Nullref.Geolocation.DataBuilder.Stages;

/// <summary>Phase 4 validation gates: profile coverage and plausibility.</summary>
public sealed class Phase4GateStage : IStage
{
    public string Name => "phase 4 gates";
    public int Phase => 4;

    public Task RunAsync(BuildContext ctx)
    {
        var profiled = ctx.Table("zcta_profile").Rows.Where(r => r.D("median_age") != null).Select(r => r.S("zcta")).ToHashSet();
        var residential = ctx.Table("zip").Rows.Where(z => z.B("is_residential") == true && z.S("zcta") != null).ToList();
        var covered = residential.Count(z => profiled.Contains(z.S("zcta")));
        var pct = residential.Count == 0 ? 0 : 100.0 * covered / residential.Count;
        // ACS suppresses estimates for a few hundred tiny ZCTAs (no median age), so the bar is 98%.
        ctx.Gate(pct >= 98, $">= 98% of residential ZCTA ZIPs have an ACS profile ({pct:F1}%)");

        var counties = ctx.Table("county_profile").Rows;
        var countyPct = ctx.Table("county").Rows.Count == 0 ? 0 : 100.0 * counties.Count(r => r.D("median_age") != null) / ctx.Table("county").Rows.Count;
        ctx.Gate(countyPct >= 97, $">= 97% of counties have an ACS profile ({countyPct:F1}%)");

        var badPct = ctx.Table("zcta_profile").Rows.Count(r => new[] { "owner_occupied_pct", "bachelors_or_higher_pct", "poverty_pct", "unemployment_pct" }
            .Any(c => r.D(c) is { } v && (v < 0 || v > 100)));
        ctx.Gate(badPct == 0, $"all profile percentages are within 0-100 ({badPct} outside)");

        var states = ctx.Table("state_profile").Rows.Select(r => r.S("state_abbr")).ToHashSet();
        var missing = ctx.Table("state").Rows
            .Where(st => st.S("fips") != null && !states.Contains(st.S("abbr")))
            .Select(st => st.S("abbr")!).OrderBy(a => a, StringComparer.Ordinal).ToList();
        // ACS 5-year publishes the 50 states, DC and Puerto Rico; the other territories have no ACS profile.
        var expectedMissing = new HashSet<string> { "GU", "VI", "AS", "MP", "UM", "FM", "MH", "PW" };
        var unexpected = missing.Where(m => !expectedMissing.Contains(m)).ToList();
        ctx.Gate(states.Contains("US") && unexpected.Count == 0,
            $"the national row and every state have a comparison profile (US row: {states.Contains("US")}; missing: {string.Join(",", unexpected)})");

        // Spot check: a famously wealthy ZCTA has a higher median income than a poor one.
        double? Income(string zcta) => ctx.Table("zcta_profile").Rows.FirstOrDefault(r => r.S("zcta") == zcta)?.D("median_household_income");
        if (Income("90210") is { } rich && Income("30314") is { } other)
            ctx.Gate(rich > other, "spot check: 90210 median household income exceeds 30314");
        return Task.CompletedTask;
    }
}
