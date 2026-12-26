using System.IO.Compression;
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;
using Npgsql;

namespace Nullref.Geolocation.DataStorage.Migrations.Seeding;

/// <summary>
/// Versioned loader for the reference data. For every dataset in the seed folder's manifest.json whose SHA-256
/// differs from <c>dataset_version</c>, in ONE transaction per dataset it:
/// <list type="number">
/// <item>COPYs the CSV into a temporary staging table (the CSV header names the columns);</item>
/// <item>upserts into the real table by the dataset's natural key, so surrogate ids (ZipId, CityId) stay stable;</item>
/// <item>deletes rows no longer present in the file;</item>
/// <item>records the new hash in <c>dataset_version</c>.</item>
/// </list>
/// Unchanged datasets are skipped, so it is idempotent and safe to run on every deploy.
/// </summary>
public static class GeoDataSeeder
{
    private static readonly Regex Identifier = new("^[a-z_][a-z0-9_]*$", RegexOptions.Compiled);

    public static async Task SeedAsync(string connectionString, string bundledSeedDirectory)
    {
        var (directory, manifest) = SeedManifest.Resolve(bundledSeedDirectory);
        Console.WriteLine($"Seed folder: {directory} ({manifest.Datasets.Count} datasets)");

        await using var dataSource = new NpgsqlDataSourceBuilder(connectionString).Build();
        await using var connection = await dataSource.OpenConnectionAsync();

        foreach (var dataset in manifest.Datasets.OrderBy(d => d.Order))
        {
            var path = Path.Combine(directory, dataset.File);
            if (!File.Exists(path))
            {
                Console.WriteLine($"  {dataset.Name}: file {dataset.File} missing - skipping.");
                continue;
            }

            var current = await GetLoadedHashAsync(connection, dataset.Name);
            if (string.Equals(current, dataset.Sha256, StringComparison.OrdinalIgnoreCase))
            {
                Console.WriteLine($"  {dataset.Name}: up to date.");
                continue;
            }

            await LoadDatasetAsync(connection, dataset, path);
        }

        Console.WriteLine("Seeding complete.");
    }

    private static async Task<string?> GetLoadedHashAsync(NpgsqlConnection connection, string dataset)
    {
        await using var cmd = new NpgsqlCommand("SELECT version_hash FROM dataset_version WHERE dataset = @d", connection);
        cmd.Parameters.AddWithValue("d", dataset);
        return (string?)await cmd.ExecuteScalarAsync();
    }

    private static string Q(string identifier)
    {
        if (!Identifier.IsMatch(identifier)) throw new InvalidOperationException($"Unsafe identifier '{identifier}' in manifest.");
        return "\"" + identifier + "\"";
    }

    private static async Task LoadDatasetAsync(NpgsqlConnection connection, SeedDataset dataset, string path)
    {
        Console.WriteLine($"  {dataset.Name}: loading {dataset.File} ...");
        var table = Q(dataset.Table);
        var staging = Q("staging_" + dataset.Table);

        // Header = column names of the CSV.
        string[] columns;
        using (var headerReader = OpenText(path))
        {
            var header = headerReader.ReadLine() ?? throw new InvalidDataException($"{dataset.File} is empty");
            columns = header.TrimStart('\uFEFF').Split(',').Select(h => h.Trim().Trim('"')).Select(h => dataset.HeaderAliases.TryGetValue(h, out var a) ? a : h).ToArray();
        }
        foreach (var k in dataset.Key)
            if (!columns.Contains(k)) throw new InvalidDataException($"{dataset.File} has no key column '{k}'.");

        await using var tx = await connection.BeginTransactionAsync();

        // Column types + collations of the target (so staging compares equal to the target under the same collation).
        var meta = new Dictionary<string, (string Type, string? Collation)>();
        var audit = new HashSet<string>();
        await using (var cmd = new NpgsqlCommand(@"
            SELECT a.attname, format_type(a.atttypid, a.atttypmod),
                   CASE WHEN a.attcollation <> 0 THEN (SELECT collname FROM pg_collation WHERE oid = a.attcollation) END
            FROM pg_attribute a
            JOIN pg_class c ON c.oid = a.attrelid
            JOIN pg_namespace n ON n.oid = c.relnamespace
            WHERE n.nspname = 'public' AND c.relname = @t AND a.attnum > 0 AND NOT a.attisdropped", connection, tx))
        {
            cmd.Parameters.AddWithValue("t", dataset.Table);
            await using var r = await cmd.ExecuteReaderAsync();
            while (await r.ReadAsync())
            {
                var name = r.GetString(0);
                meta[name] = (r.GetString(1), r.IsDBNull(2) ? null : r.GetString(2));
                if (name is "created_date" or "modified_date") audit.Add(name);
            }
        }
        if (meta.Count == 0) throw new InvalidOperationException($"Table '{dataset.Table}' does not exist - apply the EF migrations first.");
        var missing = columns.Where(c => !meta.ContainsKey(c)).ToList();
        if (missing.Count > 0)
            throw new InvalidOperationException($"{dataset.File} has columns not in table '{dataset.Table}': {string.Join(", ", missing)}. Add an EF migration for the current model.");

        var defs = columns.Select(c =>
        {
            var (type, coll) = meta[c];
            var collate = coll is { Length: > 0 } && coll != "default" ? " COLLATE " + Q(coll) : "";
            return $"{Q(c)} {type}{collate}";
        });
        await Exec(connection, tx, $"CREATE TEMP TABLE {staging} ({string.Join(", ", defs)}) ON COMMIT DROP");

        // COPY the file into staging.
        var colList = string.Join(", ", columns.Select(Q));
        long copied;
        using (var reader = OpenText(path))
        await using (var writer = await connection.BeginTextImportAsync($"COPY {staging} ({colList}) FROM STDIN (FORMAT CSV, HEADER true)"))
        {
            var buffer = new char[81920];
            int n;
            while ((n = await reader.ReadAsync(buffer, 0, buffer.Length)) > 0)
                await writer.WriteAsync(buffer, 0, n);
        }
        await using (var cmd = new NpgsqlCommand($"SELECT COUNT(*) FROM {staging}", connection, tx))
            copied = (long)(await cmd.ExecuteScalarAsync())!;
        if (copied == 0) throw new InvalidDataException($"{dataset.File} contains no rows; refusing to wipe '{dataset.Table}'.");

        // Upsert by natural key.
        var keyList = string.Join(", ", dataset.Key.Select(Q));
        var nonKey = columns.Where(c => !dataset.Key.Contains(c)).ToList();
        var insertCols = columns.Select(Q).ToList();
        var selectCols = columns.Select(Q).ToList();
        if (audit.Contains("created_date")) { insertCols.Add(Q("created_date")); selectCols.Add("now()"); }
        var updates = nonKey.Select(c => $"{Q(c)} = EXCLUDED.{Q(c)}").ToList();
        if (audit.Contains("modified_date")) updates.Add($"{Q("modified_date")} = now()");
        var conflict = updates.Count > 0 ? $"DO UPDATE SET {string.Join(", ", updates)}" : "DO NOTHING";
        await Exec(connection, tx,
            $"INSERT INTO {table} ({string.Join(", ", insertCols)}) SELECT {string.Join(", ", selectCols)} FROM {staging} ON CONFLICT ({keyList}) {conflict}");

        // Remove rows that are no longer in the dataset.
        var match = string.Join(" AND ", dataset.Key.Select(k => $"s.{Q(k)} = t.{Q(k)}"));
        var deleted = await Exec(connection, tx, $"DELETE FROM {table} t WHERE NOT EXISTS (SELECT 1 FROM {staging} s WHERE {match})");

        // Record the loaded version.
        await using (var cmd = new NpgsqlCommand(@"
            INSERT INTO dataset_version (dataset, version_hash, source_vintages, row_count, loaded_at, created_date)
            VALUES (@d, @h, @v, @n, now(), now())
            ON CONFLICT (dataset) DO UPDATE SET version_hash = EXCLUDED.version_hash, source_vintages = EXCLUDED.source_vintages,
                row_count = EXCLUDED.row_count, loaded_at = now(), modified_date = now()", connection, tx))
        {
            cmd.Parameters.AddWithValue("d", dataset.Name);
            cmd.Parameters.AddWithValue("h", dataset.Sha256);
            cmd.Parameters.AddWithValue("v", JsonSerializer.Serialize(dataset.Sources));
            cmd.Parameters.AddWithValue("n", (int)copied);
            await cmd.ExecuteNonQueryAsync();
        }

        await tx.CommitAsync();
        Console.WriteLine($"  {dataset.Name}: {copied} rows loaded, {deleted} removed.");
    }

    private static async Task<int> Exec(NpgsqlConnection c, NpgsqlTransaction tx, string sql)
    {
        await using var cmd = new NpgsqlCommand(sql, c, tx) { CommandTimeout = 600 };
        return await cmd.ExecuteNonQueryAsync();
    }

    private static StreamReader OpenText(string path)
    {
        Stream s = File.OpenRead(path);
        if (path.EndsWith(".gz", StringComparison.OrdinalIgnoreCase)) s = new GZipStream(s, CompressionMode.Decompress);
        return new StreamReader(s, new UTF8Encoding(false), true);
    }
}
