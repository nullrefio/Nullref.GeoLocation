namespace Nullref.Geolocation.LocationService.Models;

/// <summary>A city (Census place) with its official population, and Wikidata links when available.</summary>
public class CityDetails : IModel
{
    public string? Name { get; set; }

    public string? State { get; set; }

    /// <summary>Official place population (Census Population Estimates or ACS); null when the city matches no Census place.</summary>
    public int? Population { get; set; }

    public int? PopulationYear { get; set; }

    /// <summary>"popest-v2025" or "acs5-2024".</summary>
    public string? PopulationSource { get; set; }

    /// <summary>city, town, village, borough, township, CDP, ...</summary>
    public string? PlaceType { get; set; }

    public double? LandAreaSqMi { get; set; }

    public double? Density { get; set; }

    public double? Latitude { get; set; }

    public double? Longitude { get; set; }

    public string? CountyFips { get; set; }

    public string? County { get; set; }

    public string? Metro { get; set; }

    public string? TimeZone { get; set; }

    public double? ElevationFt { get; set; }

    /// <summary>Wikidata description, e.g. "capital of Georgia, United States".</summary>
    public string? Description { get; set; }

    public string? WikidataId { get; set; }

    public string? WikipediaUrl { get; set; }

    public string? Website { get; set; }

    public bool? IsCountySeat { get; set; }
}
