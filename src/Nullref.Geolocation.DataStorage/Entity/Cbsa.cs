namespace Nullref.Geolocation.DataStorage.Entity;

/// <summary>The 'Cbsa' table: core-based statistical areas (metropolitan and micropolitan areas).</summary>
public class Cbsa : AuditableEntityBase
{
    public readonly struct MaxLengthValues
    {
        public const int Code = 5;
        public const int Title = 200;
        public const int Type = 10;
    }

    [Key, DatabaseGenerated(DatabaseGeneratedOption.Identity)]
    public int CbsaId { get; internal set; }

    /// <summary>5-digit CBSA code. Natural key.</summary>
    [MaxLength(MaxLengthValues.Code)]
    [Required]
    public string Code { get; set; } = string.Empty;

    [MaxLength(MaxLengthValues.Title)]
    [Required]
    public string Title { get; set; } = string.Empty;

    /// <summary>"metro" or "micro".</summary>
    [MaxLength(MaxLengthValues.Type)]
    public string? Type { get; set; }

    [MaxLength(MaxLengthValues.Code)]
    public string? CsaCode { get; set; }

    [MaxLength(MaxLengthValues.Title)]
    public string? CsaTitle { get; set; }

    public int? Population { get; set; }

    public int? PopulationYear { get; set; }

    public override string ToString() => Title;
}
