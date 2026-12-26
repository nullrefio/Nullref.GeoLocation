namespace Nullref.Geolocation.DataStorage.Entity;

/// <summary>The 'PlaceProfile' table: ACS demographic profile of a Census place (matches City.PlaceGeoid).</summary>
public class PlaceProfile : ProfileBase
{
    public new readonly struct MaxLengthValues
    {
        public const int PlaceGeoid = 10;
    }

    [Key, DatabaseGenerated(DatabaseGeneratedOption.Identity)]
    public int PlaceProfileId { get; internal set; }

    /// <summary>The Census place GEOID (state + place FIPS). Natural key.</summary>
    [MaxLength(MaxLengthValues.PlaceGeoid)]
    [Required]
    public string PlaceGeoid { get; set; } = string.Empty;
}
