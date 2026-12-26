using System.Text.Json;
using NetTopologySuite.Features;
using NetTopologySuite.Geometries;
using NetTopologySuite.Geometries.Prepared;
using NetTopologySuite.Index.Strtree;
using NetTopologySuite.IO.Converters;
using Nullref.Geolocation.DataBuilder.Infrastructure;

namespace Nullref.Geolocation.DataBuilder.Stages;

/// <summary>
/// Phase 3.3: IANA time zone, standard offset and DST flag per ZIP (point in the BTS time-zone polygons, then the
/// state + zone table), plus the city and state roll-ups. If the BTS file cannot be downloaded the state's main zone is
/// used and a note says so; to use the polygons, save the GeoJSON as cache\bts\time-zones.geojson.
/// </summary>
public sealed class TimeZoneStage : IStage
{
    public string Name => "time zones";
    public int Phase => 3;

    public async Task RunAsync(BuildContext ctx)
    {
        var zips = ctx.Table("zip");
        STRtree<(string Family, IPreparedGeometry Geom)>? polygons = null;
        try
        {
            var path = await ctx.Downloader.GetFileAsync(ctx.Sources["bts-timezones"].Url, "bts/time-zones.geojson");
            polygons = LoadPolygons(path);
            zips.UsesSource(ctx.Sources, "bts-timezones");
        }
        catch (Exception ex) when (ex is HttpRequestException or FileNotFoundException or JsonException or IOException)
        {
            ctx.Note($"BTS time-zone polygons unavailable ({ex.Message}); using each state's main time zone. Save the GeoJSON as {ctx.Downloader.CachePath("bts/time-zones.geojson")} and rebuild for ZIP-accurate zones.");
        }

        var factory = new GeometryFactory(new PrecisionModel(), 4326);
        int byPolygon = 0, byState = 0, none = 0;
        foreach (var z in zips.Rows)
        {
            var state = z.S("state")!;
            if (TimeZoneTable.IsMilitary(state)) continue;

            string? iana = null;
            if (polygons != null && z.D("latitude") is { } lat && z.D("longitude") is { } lon)
            {
                var p = factory.CreatePoint(new Coordinate(lon, lat));
                foreach (var (family, geom) in polygons.Query(p.EnvelopeInternal))
                    if (geom.Contains(p)) { iana = TimeZoneTable.Iana(family, state, z.S("county_fips")); break; }
                if (iana != null) byPolygon++;
            }
            if (iana == null)
            {
                iana = TimeZoneTable.StateDefault(state);
                if (iana != null) byState++; else none++;
            }

            var zone = TimeZoneTable.Get(iana);
            if (zone == null) continue;
            z["time_zone"] = zone.Iana;
            z["utc_offset_std"] = zone.OffsetMinutes;
            z["observes_dst"] = zone.ObservesDst;
        }
        ctx.Note($"time zones: {byPolygon} ZIPs by polygon, {byState} by state default, {none} unresolved");

        // City: the zone of most of its ZIPs.
        var zipsByCity = zips.Rows.GroupBy(z => (Text.Fold(z.S("city")!), z.S("state")!)).ToDictionary(g => g.Key, g => g.ToList());
        var cities = ctx.Table("city");
        foreach (var c in cities.Rows)
            if (zipsByCity.TryGetValue((Text.Fold(c.S("name")!), c.S("state")!), out var list))
                c["time_zone"] = list.Where(z => z.S("time_zone") != null).GroupBy(z => z.S("time_zone")!)
                    .OrderByDescending(g => g.Count()).ThenBy(g => g.Key, StringComparer.Ordinal).Select(g => g.Key).FirstOrDefault();

        // State: every zone used, most ZIPs first.
        foreach (var s in ctx.Table("state").Rows)
        {
            var list = zips.Rows.Where(z => z.S("state") == s.S("abbr") && z.S("time_zone") != null)
                .GroupBy(z => z.S("time_zone")!).OrderByDescending(g => g.Count()).ThenBy(g => g.Key, StringComparer.Ordinal)
                .Select(g => g.Key).ToArray();
            if (list.Length > 0) s["time_zones"] = list;
        }
        ctx.Table("city").UsesSource(ctx.Sources);
    }

    private static STRtree<(string Family, IPreparedGeometry Geom)> LoadPolygons(string path)
    {
        var options = new JsonSerializerOptions();
        options.Converters.Add(new GeoJsonConverterFactory());
        var collection = JsonSerializer.Deserialize<FeatureCollection>(File.ReadAllText(path), options)
                         ?? throw new JsonException("time-zones.geojson is empty");

        var tree = new STRtree<(string, IPreparedGeometry)>();
        foreach (var f in collection)
        {
            var values = f.Attributes.GetNames().Select(n => Convert.ToString(f.Attributes[n]) ?? "").ToList();
            var family = TimeZoneTable.Family(values);
            if (family == null || f.Geometry == null) continue;
            // Prepared geometry indexes the polygon edges once, so 41k point tests take seconds, not minutes.
            tree.Insert(f.Geometry.EnvelopeInternal, (family, PreparedGeometryFactory.Prepare(f.Geometry)));
        }
        return tree;
    }
}
