namespace Nullref.Geolocation.LocationService.Models;

/// <summary>
/// Lightweight, transport-friendly view of a resolved ZIP / postal location.
/// </summary>
public class ZipInfo : IModel
{
    public int Id { get; set; }
    public string? Name { get; set; }
    public string? City { get; set; }
    public string? State { get; set; }
    public double Latitude { get; set; }
    public double Longitude { get; set; }
    public string? Country { get; set; }

    /// <summary>
    /// Population of this ZIP's ZCTA (Census ACS 5-year estimate). NULL for ZIPs that are not a ZCTA
    /// (PO-box, unique, military): those have no residents of their own; see <see cref="ParentZcta"/>.
    /// Before the data refresh this held a city or metro figure for such ZIPs.
    /// </summary>
    public int? Population { get; set; }

    /// <summary>Last year of the ACS 5-year period behind <see cref="Population"/> (2024 = 2020-2024).</summary>
    public int? PopulationYear { get; set; }

    /// <summary>True when the ZIP is a ZCTA with residents; false for PO-box / non-residential ZIPs.</summary>
    public bool? IsResidential { get; set; }

    /// <summary>For ZIPs that are not a ZCTA: the ZCTA containing the ZIP's point.</summary>
    public string? ParentZcta { get; set; }

    /// <summary>Primary county name (the county holding most of the ZIP's residential addresses).</summary>
    public string? County { get; set; }

    /// <summary>5-digit state + county FIPS of the primary county. See GetZipCounties for every county the ZIP touches.</summary>
    public string? CountyFips { get; set; }

    /// <summary>Title of the primary metropolitan / micropolitan area, e.g. "Atlanta-Sandy Springs-Alpharetta, GA".</summary>
    public string? Metro { get; set; }

    public string? CbsaCode { get; set; }

    /// <summary>Land area of the ZIP's ZCTA in square miles (NULL for non-ZCTA ZIPs).</summary>
    public double? LandAreaSqMi { get; set; }

    /// <summary>Residents per square mile of land.</summary>
    public double? Density { get; set; }

    /// <summary>Primary congressional district, e.g. "TX-07" ("AK-AL" for at-large seats).</summary>
    public string? CongressionalDistrict { get; set; }

    /// <summary>IANA time zone, e.g. "America/Chicago".</summary>
    public string? TimeZone { get; set; }

    /// <summary>Standard-time UTC offset in minutes (America/Chicago = -360). Add 60 while daylight saving time is in effect.</summary>
    public int? UtcOffset { get; set; }

    /// <summary>False for places that stay on standard time all year (most of Arizona, Hawaii, Puerto Rico, ...).</summary>
    public bool? ObservesDst { get; set; }

    /// <summary>Elevation in feet (USGS).</summary>
    public double? ElevationFt { get; set; }

    /// <summary>
    /// How a coordinate lookup found this ZIP: "exact" (a ZIP centroid at exactly that point), "polygon" (the point lies
    /// inside the ZIP's boundary) or "nearest" (nearest ZIP centroid). NULL for lookups that are not by coordinate.
    /// </summary>
    public string? MatchMethod { get; set; }

    public override string ToString()
    {
        if (!string.IsNullOrEmpty(City) && !string.IsNullOrEmpty(State) && !string.IsNullOrEmpty(Name))
            return $"{City}, {State} {Name}";
        if (!string.IsNullOrEmpty(City) && !string.IsNullOrEmpty(State))
            return $"{City}, {State}";
        if (!string.IsNullOrEmpty(City) && !string.IsNullOrEmpty(Name))
            return $"{City}, {Name}";
        if (!string.IsNullOrEmpty(City))
            return $"{Name}";
        return string.Empty;
    }
}
