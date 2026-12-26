namespace Nullref.Geolocation.DataStorage.Entity;

/// <summary>The 'ZctaProfile' table: ACS demographic profile of a ZIP Code Tabulation Area.</summary>
public class ZctaProfile : ProfileBase
{
    public new readonly struct MaxLengthValues
    {
        public const int Zcta = 5;
    }

    [Key, DatabaseGenerated(DatabaseGeneratedOption.Identity)]
    public int ZctaProfileId { get; internal set; }

    /// <summary>The 5-digit ZCTA. Natural key.</summary>
    [MaxLength(MaxLengthValues.Zcta)]
    [Required]
    public string Zcta { get; set; } = string.Empty;
}
