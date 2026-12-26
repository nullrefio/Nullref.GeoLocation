using System.Text.Json;

namespace Nullref.Geolocation.DataBuilder.Infrastructure;

public sealed class Source
{
    public string Id { get; set; } = "";
    public string Name { get; set; } = "";
    public string Url { get; set; } = "";
    public string Vintage { get; set; } = "";
    public string License { get; set; } = "";
    public string Attribution { get; set; } = "";
    public string Notes { get; set; } = "";
    /// <summary>none | census-key | hud-token</summary>
    public string Auth { get; set; } = "none";
    /// <summary>Whether this source is needed for the always-on pipeline (false = optional phase).</summary>
    public bool Required { get; set; } = true;
}

/// <summary>Loads <c>sources.json</c>: the single list of every source, its vintage and license line.</summary>
public sealed class SourceCatalog
{
    private readonly Dictionary<string, Source> _byId;
    public IReadOnlyCollection<Source> All => _byId.Values;

    private SourceCatalog(IEnumerable<Source> sources)
        => _byId = sources.ToDictionary(s => s.Id, StringComparer.OrdinalIgnoreCase);

    public Source this[string id] => _byId.TryGetValue(id, out var s)
        ? s
        : throw new KeyNotFoundException($"Source '{id}' is not defined in sources.json");

    public static SourceCatalog Load(string? path = null)
    {
        path ??= Path.Combine(AppContext.BaseDirectory, "sources.json");
        var opts = new JsonSerializerOptions { PropertyNameCaseInsensitive = true };
        var list = JsonSerializer.Deserialize<List<Source>>(File.ReadAllText(path), opts)
                   ?? throw new InvalidOperationException("sources.json is empty");
        return new SourceCatalog(list);
    }
}
