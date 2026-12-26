namespace Nullref.Geolocation.LocationService.Models;

/// <summary>A county or county equivalent with its Census population, area and metro area.</summary>
public class CountyInfo : IModel
{
    public int Id { get; set; }

    /// <summary>5-digit state + county FIPS code.</summary>
    public string? Fips { get; set; }

    public string? Name { get; set; }

    /// <summary>State abbreviation.</summary>
    public string? State { get; set; }

    /// <summary>Census Population Estimates (Vintage 2025).</summary>
    public int? Population { get; set; }

    public int? PopulationYear { get; set; }

    public double? LandAreaSqMi { get; set; }

    public double? WaterAreaSqMi { get; set; }

    /// <summary>Residents per square mile of land.</summary>
    public double? Density { get; set; }

    public double? Latitude { get; set; }

    public double? Longitude { get; set; }

    public string? CbsaCode { get; set; }

    /// <summary>Title of the metropolitan / micropolitan area the county belongs to.</summary>
    public string? Metro { get; set; }

    /// <summary>FEMA National Risk Index composite rating, e.g. "Relatively High". Null when not loaded.</summary>
    public string? NriRiskRating { get; set; }

    /// <summary>FEMA National Risk Index composite score (0-100).</summary>
    public double? NriRiskScore { get; set; }

    /// <summary>The county's highest-scoring natural hazards, worst first.</summary>
    public List<CountyHazardInfo>? TopHazards { get; set; }
}

/// <summary>One hazard from the FEMA National Risk Index.</summary>
public class CountyHazardInfo : IModel
{
    public string? Hazard { get; set; }

    public string? RiskRating { get; set; }

    public double? RiskScore { get; set; }
}
