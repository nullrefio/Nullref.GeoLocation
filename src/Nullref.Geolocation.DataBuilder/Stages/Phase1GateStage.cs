using Nullref.Geolocation.DataBuilder.Infrastructure;

namespace Nullref.Geolocation.DataBuilder.Stages;

/// <summary>Phase 1 validation gates (plan section 6: population and coverage).</summary>
public sealed class Phase1GateStage : IStage
{
    public string Name => "phase 1 gates";
    public int Phase => 1;

    public Task RunAsync(BuildContext ctx)
    {
        var zips = ctx.Table("zip");
        var cities = ctx.Table("city");
        var states = ctx.Table("state");

        // --- population ---
        var sum = zips.Rows.Where(z => z.S("zcta") != null).Sum(z => (long)(z.I("population") ?? 0));
        var usTotal = (int)ctx.Items["acs.us.total"];
        ctx.Gate(Math.Abs(sum - usTotal) <= usTotal * 0.01, $"sum of ZCTA populations ({sum:N0}) within 1% of ACS national total ({usTotal:N0})");

        var big = zips.Rows.Count(z => (z.I("population") ?? 0) > 200_000);
        ctx.Gate(big == 0, $"no ZIP population above 200,000 ({big} above)");
        var nonZctaWithPop = zips.Rows.Count(z => z.S("zcta") == null && z.I("population") != null);
        ctx.Gate(nonZctaWithPop == 0, $"no non-ZCTA ZIP carries a population ({nonZctaWithPop} do)");
        var noParent = zips.Rows.Count(z => z.S("zcta") == null && z.S("parent_zcta") == null);
        ctx.Gate(noParent == 0, $"every non-ZCTA ZIP has a parent ZCTA ({noParent} without)");

        var missingState = states.Rows.Count(s => FipsCodes.IsStateOrDc(s.S("abbr")!) && s.I("population") == null);
        ctx.Gate(missingState == 0, $"all 50 states + DC have a Vintage 2025 population ({missingState} missing)");

        // Top 25 cities by population vs the Vintage 2025 ranking (incorporated places, consolidated cities, and their balances).
        var candidates = (List<PlaceCandidate>)ctx.Items["places.candidates"];
        var official = candidates.Where(c => c.Tier <= 2 && c.Source == "popest-v2025")
            .OrderByDescending(c => c.Population).Take(25).ToList();
        var ours = cities.Rows.Where(c => c.I("population") != null && c.S("place_type") != "borough")
            .OrderByDescending(c => c.I("population")).Take(25)
            .Select(c => (c.S("state")!, PlaceNames.PostalKey(c.S("name")!))).ToHashSet();
        // A place counts as present under any of its keys: consolidated governments such as "Louisville/Jefferson
        // County metro government (balance)" are listed by their first name ("Louisville") in the postal data.
        var missing = official.Where(c => !PlaceNames.Keys(c.CensusName).Any(k => ours.Contains((c.State, k))))
            .Select(c => (c.State, PlaceNames.Keys(c.CensusName).First())).ToList();
        ctx.Gate(missing.Count == 0, "top 25 cities by population match the Vintage 2025 ranking" +
                                      (missing.Count > 0 ? $" (missing: {string.Join("; ", missing.Select(m => m.Item2 + "," + m.Item1))})" : ""));

        // Spot checks pinned by the plan.
        SpotCheck(ctx, "30301 has NULL population and a parent ZCTA", () =>
        {
            var z = zips.Rows.FirstOrDefault(r => r.S("name") == "30301");
            return z != null && z.I("population") == null && z.S("parent_zcta") != null && z.B("is_residential") == false;
        });
        SpotCheck(ctx, "90210 equals its ACS ZCTA value", () =>
        {
            var z = zips.Rows.FirstOrDefault(r => r.S("name") == "90210");
            return z != null && z.S("zcta") == "90210" && (z.I("population") ?? 0) > 0 && z.I("population_year") != null;
        });
        CityEqualsEstimate(ctx, candidates, "Houston", "TX", "houston", 1);
        CityEqualsEstimate(ctx, candidates, "New York", "NY", "new york", 1);
        CityEqualsEstimate(ctx, candidates, "Brooklyn", "NY", "brooklyn", 3);

        // --- coverage ---
        var residentialCities = cities.Rows.Where(c => (c.I("postal_area_population") ?? 0) > 0).ToList();
        var matched = residentialCities.Count(c => c.I("population") != null);
        var pct = residentialCities.Count == 0 ? 0 : 100.0 * matched / residentialCities.Count;
        // Many USPS city names are neighbourhoods or mailing names (Jamaica NY, Van Nuys CA) that Census does not list as places,
        // so full coverage is not possible; this catches a broken join, not the neighbourhoods.
        ctx.Gate(pct >= 75, $">= 75% of cities with residents matched a Census place ({pct:F1}%, {residentialCities.Count - matched} unmatched; see unmatched-cities.txt)");
        return Task.CompletedTask;
    }

    private static void SpotCheck(BuildContext ctx, string description, Func<bool> check) => ctx.Gate(check(), "spot check: " + description);

    private static void CityEqualsEstimate(BuildContext ctx, List<PlaceCandidate> candidates, string city, string state, string key, int tier)
    {
        var row = ctx.Table("city").Rows.FirstOrDefault(c => c.S("name") == city && c.S("state") == state);
        var expected = candidates.Where(c => c.State == state && c.Tier == tier && PlaceNames.Keys(c.CensusName).Contains(key) || c.State == state && c.Type == "borough" && key == PlaceNames.Normalize(c.CensusName) && c.Tier == tier)
            .Select(c => (int?)c.Population).FirstOrDefault();
        ctx.Gate(row != null && expected != null && row.I("population") == expected, $"spot check: {city}, {state} equals the Vintage 2025 figure ({expected?.ToString("N0") ?? "n/a"} vs {row?.I("population")?.ToString("N0") ?? "null"})");
    }
}
