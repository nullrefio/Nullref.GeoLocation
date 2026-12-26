namespace Nullref.Geolocation.DataStorage.Entity;

/// <summary>
/// The 'County' table: a county or county equivalent (parish, borough, planning region, independent city).
/// </summary>
public class County : AuditableEntityBase
{
    public readonly struct MaxLengthValues
    {
        public const int Fips = 5;
        public const int Name = 100;
        public const int State = 50;
        public const int CbsaCode = 5;
        public const int NriRiskRating = 40;
    }

    [Key, DatabaseGenerated(DatabaseGeneratedOption.Identity)]
    public int CountyId { get; internal set; }

    /// <summary>5-digit state + county FIPS code. Natural key.</summary>
    [MaxLength(MaxLengthValues.Fips)]
    [Required]
    public string Fips { get; set; } = string.Empty;

    [MaxLength(MaxLengthValues.Name)]
    [Required]
    public string Name { get; set; } = string.Empty;

    /// <summary>State abbreviation.</summary>
    [MaxLength(MaxLengthValues.State)]
    [Required]
    public string State { get; set; } = string.Empty;

    /// <summary>Census Population Estimates (Vintage 2025).</summary>
    public int? Population { get; set; }

    public int? PopulationYear { get; set; }

    public double? LandAreaSqMi { get; set; }

    public double? WaterAreaSqMi { get; set; }

    /// <summary>Gazetteer internal point.</summary>
    public double? Latitude { get; set; }

    public double? Longitude { get; set; }

    [MaxLength(MaxLengthValues.CbsaCode)]
    public string? CbsaCode { get; set; }

    /// <summary>FEMA National Risk Index composite rating, e.g. "Relatively High".</summary>
    [MaxLength(MaxLengthValues.NriRiskRating)]
    public string? NriRiskRating { get; set; }

    /// <summary>FEMA National Risk Index composite score (0-100 percentile).</summary>
    public double? NriRiskScore { get; set; }

    public override string ToString() => $"{Name}, {State}";
}
