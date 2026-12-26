using Nullref.Geolocation.DataBuilder.Infrastructure;

namespace Nullref.Geolocation.DataBuilder.Stages;

/// <summary>
/// Phase 1.2: for ZIPs that are not a ZCTA, the ZCTA polygon their point falls in (nearest ZCTA centroid as
/// the fallback), so callers can still show an "area population".
/// </summary>
public sealed class ParentZctaStage : IStage
{
    public string Name => "parent ZCTA for non-ZCTA ZIPs";
    public int Phase => 1;

    public async Task RunAsync(BuildContext ctx)
    {
        var zips = ctx.Table("zip");
        zips.UsesSource(ctx.Sources, "tiger-zcta-cb");
        var polygons = await ZctaBoundaries.LoadAsync(ctx);
        ctx.Log($"  ZCTA polygons: {polygons.Count}");

        var centroids = zips.Rows.Where(z => z.S("zcta") != null && z.D("latitude") != null)
            .Select(z => (Zcta: z.S("zcta")!, Lat: z.D("latitude")!.Value, Lon: z.D("longitude")!.Value)).ToList();

        int byPolygon = 0, byNearest = 0;
        foreach (var z in zips.Rows.Where(z => z.S("zcta") == null))
        {
            var lat = z.D("latitude");
            var lon = z.D("longitude");
            if (lat == null || lon == null) continue;

            var parent = polygons.Locate(lon.Value, lat.Value);
            if (parent != null) byPolygon++;
            else
            {
                // Cheap squared-degree distance (scaled for latitude) is fine for ranking neighbours.
                var cos = Math.Cos(lat.Value * Math.PI / 180);
                var best = double.MaxValue;
                foreach (var c in centroids)
                {
                    var dx = (c.Lon - lon.Value) * cos;
                    var dy = c.Lat - lat.Value;
                    var d = dx * dx + dy * dy;
                    if (d < best) { best = d; parent = c.Zcta; }
                }
                byNearest++;
            }
            z["parent_zcta"] = parent;
        }
        ctx.Note($"parent ZCTA: {byPolygon} by polygon, {byNearest} by nearest centroid");
    }
}
