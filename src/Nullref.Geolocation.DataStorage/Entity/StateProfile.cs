namespace Nullref.Geolocation.DataStorage.Entity;

/// <summary>
/// The 'StateProfile' table: ACS demographic profile of a state, plus one row keyed "US" for the whole nation.
/// These are the comparison figures shown next to a ZIP, place or county profile.
/// </summary>
public class StateProfile : ProfileBase
{
    public new readonly struct MaxLengthValues
    {
        public const int StateAbbr = 2;
    }

    [Key, DatabaseGenerated(DatabaseGeneratedOption.Identity)]
    public int StateProfileId { get; internal set; }

    /// <summary>Two-letter state abbreviation, or "US" for the nation. Natural key.</summary>
    [MaxLength(MaxLengthValues.StateAbbr)]
    [Required]
    public string StateAbbr { get; set; } = string.Empty;
}
