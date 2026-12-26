using Nullref.Geolocation.DataStorage.Entity;
using Nullref.Geolocation.LocationService.Models;

namespace Nullref.Geolocation.LocationService;

internal static class Extensions
{
    public static StateInfo ToStateInfo(this State state, int? countyCount = null) => new()
    {
        Id = state.StateId,
        Name = state.Name,
        Abbr = state.Abbr,
        Population = state.Population,
        PopulationYear = state.PopulationYear,
        Fips = state.Fips,
        LandAreaSqMi = state.LandAreaSqMi,
        CapitalCity = state.CapitalCity,
        CountyCount = countyCount,
    };

    public static CountyInfo ToCountyInfo(this County county, string? metro = null) => new()
    {
        Id = county.CountyId,
        Fips = county.Fips,
        Name = county.Name,
        State = county.State,
        Population = county.Population,
        PopulationYear = county.PopulationYear,
        LandAreaSqMi = county.LandAreaSqMi,
        WaterAreaSqMi = county.WaterAreaSqMi,
        Density = Density(county.Population, county.LandAreaSqMi),
        Latitude = county.Latitude,
        Longitude = county.Longitude,
        CbsaCode = county.CbsaCode,
        Metro = metro,
        NriRiskRating = county.NriRiskRating,
        NriRiskScore = county.NriRiskScore,
    };

    public static ProfileInfo ToProfileInfo(this ProfileBase p) => new()
    {
        Survey = p.Survey,
        MedianAge = p.MedianAge,
        MedianHouseholdIncome = p.MedianHouseholdIncome,
        MedianHouseholdIncomeMoe = p.MedianHouseholdIncomeMoe,
        PerCapitaIncome = p.PerCapitaIncome,
        MedianHomeValue = p.MedianHomeValue,
        MedianGrossRent = p.MedianGrossRent,
        Households = p.Households,
        HousingUnits = p.HousingUnits,
        OwnerOccupiedPct = p.OwnerOccupiedPct,
        BachelorsOrHigherPct = p.BachelorsOrHigherPct,
        PovertyPct = p.PovertyPct,
        UnemploymentPct = p.UnemploymentPct,
        PopulationMoe = p.PopulationMoe,
    };

    public static double? Density(int? population, double? landSqMi)
        => population is > 0 && landSqMi is > 0 ? Math.Round(population.Value / landSqMi.Value, 1) : null;

    public static ZipInfo ToZipInfo(this Zip zip)
    {
        var retval = new ZipInfo
        {
            Id = zip.ZipId,
            Name = zip.Name,
            City = zip.City,
            State = zip.State,
            Country = zip.Country ?? "US",
            Population = zip.Population,
            PopulationYear = zip.PopulationYear,
            IsResidential = zip.IsResidential,
            ParentZcta = zip.ParentZcta,
            CountyFips = zip.CountyFips,
            CbsaCode = zip.CbsaCode,
            LandAreaSqMi = zip.LandAreaSqMi,
            Density = zip.DensityPerSqMi,
            CongressionalDistrict = zip.CongressionalDistrict,
            TimeZone = zip.TimeZone,
            UtcOffset = zip.UtcOffsetStd,
            ObservesDst = zip.ObservesDst,
            ElevationFt = zip.ElevationFt,
        };
        if (zip.Latitude != null && zip.Longitude != null)
        {
            retval.Latitude = zip.Latitude.Value;
            retval.Longitude = zip.Longitude.Value;
        }
        return retval;
    }

    public static int ToInt32(this string? v)
    {
        if (v == null) return 0;
        int.TryParse(v, out int r);
        return r;
    }
}
