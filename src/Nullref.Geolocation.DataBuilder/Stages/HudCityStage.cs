using Nullref.Geolocation.DataBuilder.Infrastructure;

namespace Nullref.Geolocation.DataBuilder.Stages;

/// <summary>
/// Phase 1.5: take the USPS preferred city (and state) per ZIP from the HUD-USPS crosswalk, so GeoNames' raw
/// names ("Atl", "Atlanta Bmc") become the real city. The GeoNames spelling is kept in alternate_city when it
/// differs. City rows are then rebuilt from the corrected ZIP list.
/// </summary>
public sealed class HudCityStage : IStage
{
    public string Name => "USPS preferred city names (HUD)";
    public int Phase => 1;

    public async Task RunAsync(BuildContext ctx)
    {
        var rows = await new HudApi(ctx).GetAsync(2); // zip-county; every row carries the ZIP's USPS city + state
        var hud = new Dictionary<string, (string City, string State)>();
        foreach (var r in rows)
            if (!string.IsNullOrWhiteSpace(r.City) && !string.IsNullOrWhiteSpace(r.State))
                hud.TryAdd(r.Zip, (r.City!.Trim(), r.State!.Trim().ToUpperInvariant()));
        ctx.Log($"  HUD ZIPs with a USPS city: {hud.Count}");

        var zips = ctx.Table("zip");
        zips.UsesSource(ctx.Sources, "hud-usps");
        var changed = 0;
        foreach (var z in zips.Rows)
        {
            if (!hud.TryGetValue(z.S("name")!, out var h)) continue;
            var geonames = z.S("city")!;
            var title = Text.Fold(geonames) == Text.Fold(h.City) ? geonames : PlaceNames.TitleCaseCity(h.City);
            z["usps_city"] = title;
            if (Text.Fold(title) != Text.Fold(geonames))
            {
                z["alternate_city"] = geonames;
                z["city"] = title.Length > Zip50 ? title[..Zip50] : title;
                changed++;
            }
        }
        ctx.Note($"{changed} ZIP city names replaced by the HUD preferred city");

        // Same sort as the base stage so output order stays deterministic.
        var sorted = zips.Rows.OrderBy(r => r.S("state"), StringComparer.Ordinal)
            .ThenBy(r => r.S("city"), StringComparer.Ordinal)
            .ThenBy(r => r.S("name"), StringComparer.Ordinal).ToList();
        zips.Rows.Clear();
        zips.Rows.AddRange(sorted);

        BaseStage.RebuildCities(ctx, zips, ctx.Table("city"));
    }

    private const int Zip50 = 50; // zip.city column length
}
