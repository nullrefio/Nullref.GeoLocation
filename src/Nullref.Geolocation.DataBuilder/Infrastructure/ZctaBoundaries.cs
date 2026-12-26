using System.IO.Compression;
using NetTopologySuite.Geometries;
using NetTopologySuite.Index.Strtree;
using NetTopologySuite.IO.Esri;

namespace Nullref.Geolocation.DataBuilder.Infrastructure;

/// <summary>The simplified ZCTA polygons (cartographic boundary 1:500k) with a point-in-polygon index.</summary>
public sealed class ZctaBoundaries
{
    private readonly STRtree<(string Zcta, Geometry Geom)> _tree = new();
    private readonly GeometryFactory _factory = new(new PrecisionModel(), 4326);
    public int Count { get; private set; }

    public static async Task<ZctaBoundaries> LoadAsync(BuildContext ctx)
    {
        var src = ctx.Sources["tiger-zcta-cb"];
        var zip = await ctx.Downloader.GetFileAsync(src.Url, "tiger/" + Path.GetFileName(new Uri(src.Url).AbsolutePath));
        var dir = Path.Combine(ctx.Paths.Boundaries, Path.GetFileNameWithoutExtension(zip));
        var shp = Path.Combine(dir, Path.GetFileNameWithoutExtension(zip) + ".shp");
        if (!File.Exists(shp))
        {
            Directory.CreateDirectory(dir);
            ZipFile.ExtractToDirectory(zip, dir, overwriteFiles: true);
        }
        return Read(shp);
    }

    public static ZctaBoundaries Read(string shpPath)
    {
        var b = new ZctaBoundaries();
        foreach (var feature in Shapefile.ReadAllFeatures(shpPath))
        {
            var code = Convert.ToString(feature.Attributes["ZCTA5CE20"]) ?? Convert.ToString(feature.Attributes["GEOID20"]);
            if (string.IsNullOrEmpty(code) || feature.Geometry == null) continue;
            b._tree.Insert(feature.Geometry.EnvelopeInternal, (code, feature.Geometry));
            b.Count++;
        }
        return b;
    }

    /// <summary>The ZCTA whose polygon contains the point, or null.</summary>
    public string? Locate(double lon, double lat)
    {
        var p = _factory.CreatePoint(new Coordinate(lon, lat));
        foreach (var (zcta, geom) in _tree.Query(p.EnvelopeInternal))
            if (geom.Contains(p)) return zcta;
        return null;
    }
}
