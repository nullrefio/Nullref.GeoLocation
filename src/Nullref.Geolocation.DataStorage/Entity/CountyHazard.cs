namespace Nullref.Geolocation.DataStorage.Entity;

/// <summary>The 'CountyHazard' table: a county's highest-scoring natural hazards from the FEMA National Risk Index.</summary>
public class CountyHazard : AuditableEntityBase
{
    public readonly struct MaxLengthValues
    {
        public const int CountyFips = 5;
        public const int Hazard = 50;
        public const int RiskRating = 40;
    }

    [Key, DatabaseGenerated(DatabaseGeneratedOption.Identity)]
    public int CountyHazardId { get; internal set; }

    [MaxLength(MaxLengthValues.CountyFips)]
    [Required]
    public string CountyFips { get; set; } = string.Empty;

    /// <summary>Hazard name, e.g. "Hurricane", "Tornado".</summary>
    [MaxLength(MaxLengthValues.Hazard)]
    [Required]
    public string Hazard { get; set; } = string.Empty;

    [MaxLength(MaxLengthValues.RiskRating)]
    public string? RiskRating { get; set; }

    public double? RiskScore { get; set; }
}
