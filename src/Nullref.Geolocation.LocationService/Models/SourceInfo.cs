namespace Nullref.Geolocation.LocationService.Models;

/// <summary>An upstream data source, the vintage currently loaded, and where it is used.</summary>
public class SourceInfo : IModel
{
    public string? Id { get; set; }

    public string? Name { get; set; }

    public string? Url { get; set; }

    public string? License { get; set; }

    /// <summary>Attribution text the licence requires (empty when none).</summary>
    public string? Attribution { get; set; }

    /// <summary>The vintage of the data currently loaded, e.g. "2020-2024".</summary>
    public string? Vintage { get; set; }

    /// <summary>The database datasets built from this source (e.g. "zip", "county").</summary>
    public List<string> Datasets { get; set; } = [];

    /// <summary>When the newest dataset built from this source was loaded (UTC, as a local date-time).</summary>
    public LocalDateTime? LoadedAt { get; set; }
}
