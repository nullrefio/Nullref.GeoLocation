namespace Nullref.Geolocation.LocationService.Models;

/// <summary>
/// Lightweight, transport-friendly view of a state.
/// </summary>
public class StateInfo : IModel
{
    public int Id { get; set; }
    public string? Name { get; set; }
    public string? Abbr { get; set; }

    /// <summary>Census Population Estimates (Vintage 2025), July 1 of <see cref="PopulationYear"/>.</summary>
    public int? Population { get; set; }

    public int? PopulationYear { get; set; }

    /// <summary>Two-digit state FIPS code.</summary>
    public string? Fips { get; set; }

    public double? LandAreaSqMi { get; set; }

    public string? CapitalCity { get; set; }

    /// <summary>Number of counties (or county equivalents) in the state.</summary>
    public int? CountyCount { get; set; }
}
