namespace Nullref.Geolocation.DataStorage.Entity;

/// <summary>The 'CountyProfile' table: ACS demographic profile of a county.</summary>
public class CountyProfile : ProfileBase
{
    public new readonly struct MaxLengthValues
    {
        public const int CountyFips = 5;
    }

    [Key, DatabaseGenerated(DatabaseGeneratedOption.Identity)]
    public int CountyProfileId { get; internal set; }

    /// <summary>The 5-digit county FIPS code. Natural key.</summary>
    [MaxLength(MaxLengthValues.CountyFips)]
    [Required]
    public string CountyFips { get; set; } = string.Empty;
}
