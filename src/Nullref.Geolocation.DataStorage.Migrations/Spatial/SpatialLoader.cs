using System.IO.Compression;
using System.Security.Cryptography;
using NetTopologySuite.Geometries;
using NetTopologySuite.IO.Esri;
using Npgsql;
using NpgsqlTypes;

namespace Nullref.Geolocation.DataStorage.Migrations.Spatial;

/// <summary>
/// PostGIS work that runs after the CSV seeding:
/// <list type="number">
/// <item>builds <c>zip.geom</c> (a point per ZIP) from latitude/longitude;</item>
/// <item>downloads the Census ZCTA cartographic boundary file (not stored in git) and loads the polygons into
/// <c>zcta_boundary</c>, with a simplified copy for map display. The download is cached in the boundary folder
/// (GEO_BOUNDARY_DIR, else GEO_DATA_DIR\boundaries, else D:\geo\boundaries on Windows) and reloaded only when the
/// file changes.</item>
/// </list>
/// A boundary failure (for example no internet) is logged and does not fail the migrate job: the API falls back to
/// nearest-centroid lookups.
/// </summary>
public static class SpatialLoader
{
    public const string ZctaUrl = "https://www2.census.gov/geo/tiger/GENZ2020/shp/cb_2020_us_zcta520_500k.zip";
    private const string Dataset = "zcta_boundary";

    public static async Task RunAsync(string connectionString)
    {
        await using var dataSource = new NpgsqlDataSourceBuilder(connectionString).UseNetTopologySuite().Build();
        await using var connection = await dataSource.OpenConnectionAsync();

        if (!await TableExistsAsync(connection, "zip") || !await ColumnExistsAsync(connection, "zip", "geom"))
        {
            Console.WriteLine("Spatial: zip.geom column not found - skipping (apply the EF migrations first).");
            return;
        }

        var updated = await ExecAsync(connection, @"
            UPDATE zip SET geom = ST_SetSRID(ST_MakePoint(longitude, latitude), 4326)
            WHERE longitude IS NOT NULL AND latitude IS NOT NULL
              AND geom IS DISTINCT FROM ST_SetSRID(ST_MakePoint(longitude, latitude), 4326)");
        Console.WriteLine($"Spatial: {updated} zip points updated.");

        if (!await TableExistsAsync(connection, "zcta_boundary"))
        {
            Console.WriteLine("Spatial: zcta_boundary table not found - skipping boundaries.");
            return;
        }

        try
        {
            await LoadBoundariesAsync(connection);
        }
        catch (Exception ex)
        {
            Console.Error.WriteLine($"Spatial: ZCTA boundary load failed and was skipped: {ex.Message}");
        }
    }

    private static async Task LoadBoundariesAsync(NpgsqlConnection connection)
    {
        var folder = BoundaryFolder();
        Directory.CreateDirectory(folder);
        var zipPath = Path.Combine(folder, Path.GetFileName(new Uri(ZctaUrl).AbsolutePath));

        if (!File.Exists(zipPath))
        {
            Console.WriteLine($"Spatial: downloading {ZctaUrl} to {folder}");
            using var http = new HttpClient { Timeout = TimeSpan.FromMinutes(20) };
            http.DefaultRequestHeaders.UserAgent.ParseAdd("Nullref.Geolocation.Migrations/1.0 (+https://geolookup.cc)");
            await using var src = await http.GetStreamAsync(ZctaUrl);
            await using var dst = File.Create(zipPath + ".part");
            await src.CopyToAsync(dst);
            dst.Close();
            File.Move(zipPath + ".part", zipPath, overwrite: true);
        }

        string hash;
        await using (var s = File.OpenRead(zipPath))
            hash = Convert.ToHexString(await SHA256.HashDataAsync(s)).ToLowerInvariant();

        await using (var cmd = new NpgsqlCommand("SELECT version_hash FROM dataset_version WHERE dataset = @d", connection))
        {
            cmd.Parameters.AddWithValue("d", Dataset);
            var loaded = (string?)await cmd.ExecuteScalarAsync();
            var rows = await CountAsync(connection, "zcta_boundary");
            if (loaded == hash && rows > 0)
            {
                Console.WriteLine($"Spatial: zcta_boundary up to date ({rows} polygons).");
                return;
            }
        }

        var dir = Path.Combine(folder, Path.GetFileNameWithoutExtension(zipPath));
        var shp = Path.Combine(dir, Path.GetFileNameWithoutExtension(zipPath) + ".shp");
        if (!File.Exists(shp))
        {
            Directory.CreateDirectory(dir);
            ZipFile.ExtractToDirectory(zipPath, dir, overwriteFiles: true);
        }

        Console.WriteLine("Spatial: loading ZCTA polygons ...");
        var factory = new GeometryFactory(new PrecisionModel(), 4326);
        await using var tx = await connection.BeginTransactionAsync();
        await ExecAsync(connection, "DELETE FROM zcta_boundary", tx);

        var count = 0;
        await using (var writer = await connection.BeginBinaryImportAsync(
            "COPY zcta_boundary (zcta, geom, created_date) FROM STDIN (FORMAT BINARY)"))
        {
            foreach (var feature in Shapefile.ReadAllFeatures(shp))
            {
                var code = Convert.ToString(feature.Attributes["ZCTA5CE20"]) ?? Convert.ToString(feature.Attributes["GEOID20"]);
                if (string.IsNullOrEmpty(code) || feature.Geometry == null) continue;

                var geometry = feature.Geometry;
                MultiPolygon multi = geometry switch
                {
                    MultiPolygon m => m,
                    Polygon p => factory.CreateMultiPolygon([p]),
                    _ => throw new InvalidDataException($"ZCTA {code} has geometry {geometry.GeometryType}"),
                };
                multi.SRID = 4326;

                await writer.StartRowAsync();
                await writer.WriteAsync(code, NpgsqlDbType.Varchar);
                await writer.WriteAsync(multi, NpgsqlDbType.Geometry);
                await writer.WriteAsync(DateTime.SpecifyKind(DateTime.UtcNow, DateTimeKind.Unspecified), NpgsqlDbType.Timestamp);
                count++;
            }
            await writer.CompleteAsync();
        }

        // ~100 m tolerance: small enough to keep ZIP shapes recognisable, large enough to shrink the payload.
        await ExecAsync(connection, @"
            UPDATE zcta_boundary SET geom_simplified = (
                SELECT CASE WHEN ST_IsEmpty(q.s) THEN zcta_boundary.geom ELSE q.s END
                FROM (SELECT ST_Multi(ST_CollectionExtract(ST_SimplifyPreserveTopology(zcta_boundary.geom, 0.001), 3)) AS s) q)", tx);

        await using (var cmd = new NpgsqlCommand(@"
            INSERT INTO dataset_version (dataset, version_hash, source_vintages, row_count, loaded_at, created_date)
            VALUES (@d, @h, @v, @n, now(), now())
            ON CONFLICT (dataset) DO UPDATE SET version_hash = EXCLUDED.version_hash, source_vintages = EXCLUDED.source_vintages,
                row_count = EXCLUDED.row_count, loaded_at = now(), modified_date = now()", connection, tx))
        {
            cmd.Parameters.AddWithValue("d", Dataset);
            cmd.Parameters.AddWithValue("h", hash);
            cmd.Parameters.AddWithValue("v", "{\"tiger-zcta-cb\":\"2020\"}");
            cmd.Parameters.AddWithValue("n", count);
            await cmd.ExecuteNonQueryAsync();
        }

        await tx.CommitAsync();
        await ExecAsync(connection, "ANALYZE zcta_boundary");
        Console.WriteLine($"Spatial: {count} ZCTA polygons loaded.");
    }

    private static string BoundaryFolder()
    {
        var explicitDir = Environment.GetEnvironmentVariable("GEO_BOUNDARY_DIR");
        if (!string.IsNullOrWhiteSpace(explicitDir)) return explicitDir;
        var dataDir = Environment.GetEnvironmentVariable("GEO_DATA_DIR");
        if (!string.IsNullOrWhiteSpace(dataDir)) return Path.Combine(dataDir, "boundaries");
        if (OperatingSystem.IsWindows() && Directory.Exists(@"D:\")) return @"D:\geo\boundaries";
        return Path.Combine(Path.GetTempPath(), "geo-boundaries");
    }

    private static async Task<int> ExecAsync(NpgsqlConnection c, string sql, NpgsqlTransaction? tx = null)
    {
        await using var cmd = new NpgsqlCommand(sql, c, tx) { CommandTimeout = 1800 };
        return await cmd.ExecuteNonQueryAsync();
    }

    private static async Task<long> CountAsync(NpgsqlConnection c, string table)
    {
        await using var cmd = new NpgsqlCommand($"SELECT COUNT(*) FROM {table}", c);
        return (long)(await cmd.ExecuteScalarAsync())!;
    }

    private static async Task<bool> TableExistsAsync(NpgsqlConnection c, string table)
    {
        await using var cmd = new NpgsqlCommand("SELECT to_regclass(@t) IS NOT NULL", c);
        cmd.Parameters.AddWithValue("t", "public." + table);
        return (bool)(await cmd.ExecuteScalarAsync())!;
    }

    private static async Task<bool> ColumnExistsAsync(NpgsqlConnection c, string table, string column)
    {
        await using var cmd = new NpgsqlCommand(
            "SELECT EXISTS (SELECT 1 FROM information_schema.columns WHERE table_schema = 'public' AND table_name = @t AND column_name = @c)", c);
        cmd.Parameters.AddWithValue("t", table);
        cmd.Parameters.AddWithValue("c", column);
        return (bool)(await cmd.ExecuteScalarAsync())!;
    }
}
