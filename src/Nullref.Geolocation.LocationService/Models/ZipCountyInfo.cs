namespace Nullref.Geolocation.LocationService.Models;

/// <summary>
/// One county a ZIP touches. A ZIP can span counties; the ratios (0 to 1, from the HUD-USPS crosswalk) say what share of
/// the ZIP's residential / business / other / total addresses fall in this county.
/// </summary>
public class ZipCountyInfo : IModel
{
    public string? CountyFips { get; set; }

    public string? County { get; set; }

    public string? State { get; set; }

    public double ResRatio { get; set; }

    public double BusRatio { get; set; }

    public double OthRatio { get; set; }

    public double TotRatio { get; set; }
}
