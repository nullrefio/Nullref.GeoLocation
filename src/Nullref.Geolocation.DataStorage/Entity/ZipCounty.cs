namespace Nullref.Geolocation.DataStorage.Entity;

/// <summary>
/// The 'ZipCounty' table: a ZIP can span several counties. Ratios come from the HUD-USPS crosswalk and say what
/// share of the ZIP's residential / business / other / total addresses lie in the county.
/// </summary>
public class ZipCounty : AuditableEntityBase
{
    public readonly struct MaxLengthValues
    {
        public const int Zip = 10;
        public const int CountyFips = 5;
    }

    [Key, DatabaseGenerated(DatabaseGeneratedOption.Identity)]
    public int ZipCountyId { get; internal set; }

    [MaxLength(MaxLengthValues.Zip)]
    [Required]
    public string Zip { get; set; } = string.Empty;

    [MaxLength(MaxLengthValues.CountyFips)]
    [Required]
    public string CountyFips { get; set; } = string.Empty;

    public double ResRatio { get; set; }

    public double BusRatio { get; set; }

    public double OthRatio { get; set; }

    public double TotRatio { get; set; }
}
