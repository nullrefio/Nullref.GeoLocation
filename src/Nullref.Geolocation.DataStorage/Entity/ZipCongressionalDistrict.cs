namespace Nullref.Geolocation.DataStorage.Entity;

/// <summary>
/// The 'ZipCongressionalDistrict' table: a ZIP can span congressional districts. Ratios come from the HUD-USPS
/// crosswalk (share of the ZIP's residential / total addresses in the district).
/// </summary>
public class ZipCongressionalDistrict : AuditableEntityBase
{
    public readonly struct MaxLengthValues
    {
        public const int Zip = 10;
        public const int District = 10;
    }

    [Key, DatabaseGenerated(DatabaseGeneratedOption.Identity)]
    public int ZipCongressionalDistrictId { get; internal set; }

    [MaxLength(MaxLengthValues.Zip)]
    [Required]
    public string Zip { get; set; } = string.Empty;

    /// <summary>"TX-07", or "AK-AL" for an at-large seat.</summary>
    [MaxLength(MaxLengthValues.District)]
    [Required]
    public string District { get; set; } = string.Empty;

    public int Congress { get; set; }

    public double ResRatio { get; set; }

    public double TotRatio { get; set; }
}
