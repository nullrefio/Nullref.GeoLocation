using Nullref.Geolocation.DataBuilder.Infrastructure;

namespace Nullref.Geolocation.DataBuilder.Stages;

/// <summary>
/// Phase 4: ACS 5-year demographic profile for ZCTAs, Census places and counties. One API call per geography level.
/// Negative ACS sentinels (not available / suppressed) become NULL; ratios are computed here and stored as 0-100.
/// </summary>
public sealed class ProfileStage : IStage
{
    public string Name => "ACS demographic profiles (ZCTA, place, county)";
    public int Phase => 4;

    private static readonly string[] Variables =
    [
        "B01003_001M", "B01002_001E", "B19013_001E", "B19013_001M", "B19301_001E", "B25077_001E", "B25064_001E",
        "B11001_001E", "B25001_001E", "B25003_002E", "B25003_001E",
        "B15003_022E", "B15003_023E", "B15003_024E", "B15003_025E", "B15003_001E",
        "B17001_002E", "B17001_001E", "B23025_005E", "B23025_003E",
    ];

    public async Task RunAsync(BuildContext ctx)
    {
        var api = new CensusApi(ctx);
        var survey = "acs5-" + CensusApi.EndYear(ctx.Sources["acs5"].Vintage);
        var get = string.Join(",", Variables);

        var zcta = Schema.ZctaProfile();
        var place = Schema.PlaceProfile();
        var county = Schema.CountyProfile();
        var statePro = Schema.StateProfile();
        foreach (var t in new[] { zcta, place, county, statePro }) t.UsesSource(ctx.Sources, "acs5");

        var zctaRows = await api.QueryAsync("acs5", get, "zip code tabulation area:*", null, "acs5-zcta-profile.json");
        Fill(zcta, "zcta", zctaRows, r => r["zip code tabulation area"], survey);

        var placeRows = await api.QueryAsync("acs5", get, "place:*", "state:*", "acs5-place-profile.json");
        Fill(place, "place_geoid", placeRows, r => r["state"] + r["place"], survey);

        var stateAbbr = ctx.Table("state").Rows.Where(r => r.S("fips") != null).ToDictionary(r => r.S("fips")!, r => r.S("abbr")!);
        var stateRows = await api.QueryAsync("acs5", get, "state:*", null, "acs5-state-profile.json");
        Fill(statePro, "state_abbr", stateRows, r => stateAbbr.GetValueOrDefault(r["state"] ?? ""), survey);
        var usRows = await api.QueryAsync("acs5", get, "us:*", null, "acs5-us-profile.json");
        Fill(statePro, "state_abbr", usRows, _ => "US", survey);

        var countyRows = await api.QueryAsync("acs5", get, "county:*", "state:*", "acs5-county-profile.json");
        Fill(county, "county_fips", countyRows, r => r["state"] + r["county"], survey);

        // Only keep profiles for geographies we publish (places that a city row points at, counties we know).
        var knownPlaces = ctx.Table("city").Rows.Select(c => c.S("place_geoid")).Where(g => g != null).ToHashSet();
        place.Rows.RemoveAll(r => !knownPlaces.Contains(r.S("place_geoid")));
        var knownCounties = ctx.Table("county").Rows.Select(c => c.S("fips")).ToHashSet();
        county.Rows.RemoveAll(r => !knownCounties.Contains(r.S("county_fips")));
        var knownZcta = ctx.Table("zip").Rows.Select(z => z.S("zcta")).Where(z => z != null).ToHashSet();
        zcta.Rows.RemoveAll(r => !knownZcta.Contains(r.S("zcta")));

        ctx.Tables["zcta_profile"] = zcta;
        ctx.Tables["place_profile"] = place;
        ctx.Tables["county_profile"] = county;
        ctx.Tables["state_profile"] = statePro;
        ctx.Note($"{zcta.Rows.Count} ZCTA, {place.Rows.Count} place and {county.Rows.Count} county profiles ({survey})");
    }

    private static void Fill(Table table, string keyColumn, List<Dictionary<string, string?>> rows, Func<Dictionary<string, string?>, string?> key, string survey)
    {
        foreach (var src in rows.OrderBy(r => key(r) ?? "", StringComparer.Ordinal))
        {
            double? Num(string v) => CensusApi.Decimal(src.GetValueOrDefault(v));
            int? Int(string v) => CensusApi.Estimate(src.GetValueOrDefault(v));
            static double? Pct(double? part, double? whole) =>
                part is null || whole is null or <= 0 ? null : Math.Round(100.0 * part.Value / whole.Value, 1);

            var bachelors = new[] { "B15003_022E", "B15003_023E", "B15003_024E", "B15003_025E" }.Select(Num).ToArray();
            double? bachelorsSum = bachelors.Any(b => b is null) ? null : bachelors.Sum();

            var k = key(src);
            if (k == null) continue;
            var r = table.Add();
            r[keyColumn] = k;
            r["survey"] = survey;
            r["median_age"] = Num("B01002_001E");
            r["median_household_income"] = Int("B19013_001E");
            r["median_household_income_moe"] = Int("B19013_001M");
            r["per_capita_income"] = Int("B19301_001E");
            r["median_home_value"] = Int("B25077_001E");
            r["median_gross_rent"] = Int("B25064_001E");
            r["households"] = Int("B11001_001E");
            r["housing_units"] = Int("B25001_001E");
            r["owner_occupied_pct"] = Pct(Num("B25003_002E"), Num("B25003_001E"));
            r["bachelors_or_higher_pct"] = Pct(bachelorsSum, Num("B15003_001E"));
            r["poverty_pct"] = Pct(Num("B17001_002E"), Num("B17001_001E"));
            r["unemployment_pct"] = Pct(Num("B23025_005E"), Num("B23025_003E"));
            r["population_moe"] = Int("B01003_001M");
        }
    }
}
