using Nullref.Geolocation.DataBuilder.Infrastructure;

namespace Nullref.Geolocation.DataBuilder.Stages;

/// <summary>
/// Phase 1.1: ZIP (ZCTA) population from ACS 5-year 2020-2024 (B01003_001E + margin of error) and the exact 2020
/// Decennial count (P1_001N). A ZIP with no ZCTA gets NULL population (no GeoNames city/metro fallback).
/// </summary>
public sealed class ZctaPopulationStage : IStage
{
    public string Name => "ZCTA population (ACS 5-year + 2020 Decennial)";
    public int Phase => 1;

    public async Task RunAsync(BuildContext ctx)
    {
        var api = new CensusApi(ctx);
        var year = CensusApi.EndYear(ctx.Sources["acs5"].Vintage);

        var acs = await api.QueryAsync("acs5", "B01003_001E,B01003_001M", "zip code tabulation area:*", null, "acs5-zcta-population.json");
        var dec = await api.QueryAsync("dec2020", "P1_001N", "zip code tabulation area:*", null, "dec2020-zcta-population.json");
        var total = await api.QueryAsync("acs5", "B01003_001E", "us:*", null, "acs5-us-population.json");
        ctx.Items["acs.us.total"] = CensusApi.Estimate(total[0]["B01003_001E"]) ?? 0;

        var acsByZcta = acs.ToDictionary(r => r["zip code tabulation area"]!, r => (Pop: CensusApi.Estimate(r["B01003_001E"]), Moe: CensusApi.Estimate(r["B01003_001M"])));
        var decByZcta = dec.ToDictionary(r => r["zip code tabulation area"]!, r => CensusApi.Estimate(r["P1_001N"]));
        ctx.Log($"  ACS ZCTAs: {acsByZcta.Count}, 2020 ZCTAs: {decByZcta.Count}");

        var zips = ctx.Table("zip");
        zips.UsesSource(ctx.Sources, "acs5", "dec2020");
        var matched = 0;
        foreach (var z in zips.Rows)
        {
            var code = z.S("name")!;
            // Reset everything the legacy join may have set: only ACS ZCTAs carry a population.
            z["population"] = null;
            z["zcta"] = null;
            if (acsByZcta.TryGetValue(code, out var a))
            {
                matched++;
                z["zcta"] = code;
                z["population"] = a.Pop;
                z["population_year"] = year;
                z["population_moe"] = a.Moe;
                if (decByZcta.TryGetValue(code, out var d)) z["population2020"] = d;
                z["is_residential"] = (a.Pop ?? 0) > 0;
            }
            else
            {
                z["is_residential"] = false;
            }
        }
        ctx.Note($"{matched} of {zips.Rows.Count} ZIPs are ZCTAs; {zips.Rows.Count - matched} PO-box/unique/military ZIPs have NULL population");
    }
}
