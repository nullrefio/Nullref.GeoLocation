using System.Text.Json;
using System.Text.Json.Serialization;

namespace Nullref.Geolocation.DataBuilder.Infrastructure;

public sealed class ManifestDataset
{
    public string Name { get; set; } = "";
    /// <summary>Target table (snake_case).</summary>
    public string Table { get; set; } = "";
    /// <summary>Natural-key columns used to upsert (and to delete rows no longer present).</summary>
    public string[] Key { get; set; } = [];
    public string File { get; set; } = "";
    public int Rows { get; set; }
    public string Sha256 { get; set; } = "";
    /// <summary>source id -> vintage, for every source that fed the dataset.</summary>
    public Dictionary<string, string> Sources { get; set; } = new();
    /// <summary>Datasets are loaded in ascending order.</summary>
    public int Order { get; set; }
}

public sealed class Manifest
{
    public DateTime GeneratedUtc { get; set; }
    public int Phase { get; set; }
    public List<ManifestDataset> Datasets { get; set; } = [];

    private static readonly JsonSerializerOptions Options = new()
    {
        WriteIndented = true,
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        DefaultIgnoreCondition = JsonIgnoreCondition.Never,
    };

    public void Save(string seedDir)
        => File.WriteAllText(Path.Combine(seedDir, "manifest.json"), JsonSerializer.Serialize(this, Options));

    public static Manifest? Load(string seedDir)
    {
        var p = Path.Combine(seedDir, "manifest.json");
        return File.Exists(p) ? JsonSerializer.Deserialize<Manifest>(File.ReadAllText(p), Options) : null;
    }
}
