using Nullref.Geolocation.DataBuilder.Infrastructure;

namespace Nullref.Geolocation.DataBuilder.Stages;

/// <summary>
/// Phase 2.1: HUD-USPS crosswalks. zip-county gives every county a ZIP touches with address ratios (zip_county) and the
/// primary county (highest residential ratio, else total ratio); zip-cbsa gives the primary metro/micro area.
/// County rows whose FIPS is not a known county are dropped later by <see cref="CountyMetroStage"/>.
/// </summary>
public sealed class HudCrosswalkStage : IStage
{
    public string Name => "HUD ZIP-county and ZIP-CBSA crosswalks";
    public int Phase => 2;

    public async Task RunAsync(BuildContext ctx)
    {
        var hud = new HudApi(ctx);
        var countyRows = await hud.GetAsync(2);
        var cbsaRows = await hud.GetAsync(3);

        var zips = ctx.Table("zip");
        zips.UsesSource(ctx.Sources, "hud-usps");
        var zipIndex = zips.IndexBy("name");

        // zip -> county rows (kept only for ZIPs we know)
        var byZip = countyRows.Where(r => r.CountyOrOther != null && zipIndex.ContainsKey(r.Zip))
            .GroupBy(r => r.Zip).ToDictionary(g => g.Key, g => g.ToList());
        ctx.Items["hud.zipcounty"] = byZip;

        foreach (var (zip, rows) in byZip)
        {
            var primary = rows.OrderByDescending(r => r.Res).ThenByDescending(r => r.Tot).ThenBy(r => r.CountyOrOther, StringComparer.Ordinal).First();
            zipIndex[zip]["county_fips"] = primary.CountyOrOther!.PadLeft(5, '0');
        }

        foreach (var g in cbsaRows.Where(r => r.CountyOrOther != null && zipIndex.ContainsKey(r.Zip)).GroupBy(r => r.Zip))
        {
            var primary = g.OrderByDescending(r => r.Res).ThenByDescending(r => r.Tot).First();
            var code = primary.CountyOrOther!.PadLeft(5, '0');
            if (code != "99999") zipIndex[g.Key]["cbsa_code"] = code;
        }
        ctx.Note($"{byZip.Count} ZIPs have a HUD county; {zips.Rows.Count(z => z.S("cbsa_code") != null)} have a metro/micro area");
    }
}
