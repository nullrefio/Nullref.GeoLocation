namespace Nullref.Geolocation.LocationService.Models;

/// <summary>A core-based statistical area (metropolitan or micropolitan area).</summary>
public class MetroInfo : IModel
{
    public int Id { get; set; }

    public string? Code { get; set; }

    public string? Title { get; set; }

    /// <summary>"metro" or "micro".</summary>
    public string? Type { get; set; }

    public string? CsaCode { get; set; }

    public string? CsaTitle { get; set; }

    public int? Population { get; set; }

    public int? PopulationYear { get; set; }

    /// <summary>The counties that make up the area.</summary>
    public List<CountyInfo> Counties { get; set; } = [];
}
