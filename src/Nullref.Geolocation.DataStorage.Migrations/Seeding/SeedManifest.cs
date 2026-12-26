using System.Security.Cryptography;
using System.Text.Json;

namespace Nullref.Geolocation.DataStorage.Migrations.Seeding;

/// <summary>One dataset in the seed folder's manifest.json (written by Nullref.Geolocation.DataBuilder).</summary>
public sealed class SeedDataset
{
    public string Name { get; set; } = "";
    public string Table { get; set; } = "";
    public string[] Key { get; set; } = [];
    public string File { get; set; } = "";
    public int Rows { get; set; }
    public string Sha256 { get; set; } = "";
    public Dictionary<string, string> Sources { get; set; } = new();
    public int Order { get; set; }
    /// <summary>CSV header name -> column name, for the legacy files whose header says "zip" for the ZIP code column.</summary>
    [System.Text.Json.Serialization.JsonIgnore]
    public Dictionary<string, string> HeaderAliases { get; set; } = new();
}

public sealed class SeedManifest
{
    public DateTime GeneratedUtc { get; set; }
    public int Phase { get; set; }
    public List<SeedDataset> Datasets { get; set; } = [];

    private static readonly JsonSerializerOptions Options = new() { PropertyNameCaseInsensitive = true };

    /// <summary>
    /// Picks the seed folder and its manifest. Order: GEO_SEED_DIR, GEO_DATA_DIR\seed (default D:\geo\seed on
    /// Windows), the SeedData folder next to the executable (what deploy.bat publishes), and finally the legacy
    /// CSVs bundled with the project (no manifest; one is synthesized).
    /// </summary>
    public static (string Directory, SeedManifest Manifest) Resolve(string bundledSeedDirectory)
    {
        var candidates = new List<string>();
        var explicitDir = Environment.GetEnvironmentVariable("GEO_SEED_DIR");
        if (!string.IsNullOrWhiteSpace(explicitDir)) candidates.Add(explicitDir);

        var dataDir = Environment.GetEnvironmentVariable("GEO_DATA_DIR");
        if (!string.IsNullOrWhiteSpace(dataDir)) candidates.Add(Path.Combine(dataDir, "seed"));
        else if (OperatingSystem.IsWindows()) candidates.Add(@"D:\geo\seed");

        candidates.Add(bundledSeedDirectory);

        foreach (var dir in candidates)
        {
            var path = Path.Combine(dir, "manifest.json");
            if (File.Exists(path))
            {
                var m = JsonSerializer.Deserialize<SeedManifest>(File.ReadAllText(path), Options)
                        ?? throw new InvalidOperationException($"{path} is empty");
                return (dir, m);
            }
        }

        return (bundledSeedDirectory, Legacy(bundledSeedDirectory));
    }

    /// <summary>The three CSVs the project shipped with before the DataBuilder existed.</summary>
    private static SeedManifest Legacy(string dir)
    {
        SeedDataset D(string name, string table, string[] key, string file, int order, Dictionary<string, string>? alias = null)
        {
            var path = Path.Combine(dir, file);
            return new SeedDataset
            {
                Name = name,
                Table = table,
                Key = key,
                File = file,
                Order = order,
                Sha256 = File.Exists(path) ? Convert.ToHexString(SHA256.HashData(File.ReadAllBytes(path))).ToLowerInvariant() : "",
                HeaderAliases = alias ?? new(),
            };
        }

        return new SeedManifest
        {
            Datasets =
            [
                D("state", "state", ["abbr"], "states.csv", 10),
                D("city", "city", ["name", "state"], "cities.csv", 20),
                D("zip", "zip", ["name"], "zips.csv", 30, new() { ["zip"] = "name" }),
            ],
        };
    }
}
