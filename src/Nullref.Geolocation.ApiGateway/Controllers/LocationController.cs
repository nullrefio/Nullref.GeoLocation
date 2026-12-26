using Swashbuckle.AspNetCore.Annotations;

namespace Nullref.Geolocation.ApiGateway.Controllers;

[ApiController]
[Route("api/v1/[controller]")]
[Produces("application/json")]
public class LocationController : ControllerBase
{
    private readonly IGeoLocationService _locationService;

    public LocationController(IGeoLocationService locationService)
    {
        _locationService = locationService;
    }

    /// <summary>Resolve a location from a free-form term (ZIP, "city, state", or partial text).</summary>
    [HttpGet("zip")]
    [SwaggerOperation(Summary = "Resolve a location from a free-form term (ZIP, \"city, state\", or partial text).")]
    public ActionResult<ZipInfo> GetZip([FromQuery, Required] string term)
    {
        var result = _locationService.GetZip(term);
        return result is null ? NotFound() : Ok(result);
    }

    /// <summary>Resolve the ZIP nearest to a coordinate.</summary>
    [HttpGet("zip/coordinates")]
    [SwaggerOperation(Summary = "Resolve the ZIP nearest to a coordinate.")]
    public ActionResult<ZipInfo> GetZipFromCoordinates(
        [FromQuery, Required] double latitude,
        [FromQuery, Required] double longitude,
        [FromQuery] bool isExact = true)
    {
        var result = _locationService.GetZipFromCoordinates(latitude, longitude, isExact);
        return result is null ? NotFound() : Ok(result);
    }

    /// <summary>Resolve a ZIP from an explicit city and state.</summary>
    [HttpGet("zip/city-state")]
    [SwaggerOperation(Summary = "Resolve a ZIP from an explicit city and state.")]
    public ActionResult<ZipInfo> GetZipFromCityState(
        [FromQuery, Required] string city,
        [FromQuery, Required] string state)
    {
        var result = _locationService.GetZipFromCityState(city, state);
        return result is null ? NotFound() : Ok(result);
    }

    /// <summary>Returns true when the supplied value resolves to a known ZIP code.</summary>
    [HttpGet("zip/validate")]
    [SwaggerOperation(Summary = "Returns true when the supplied value resolves to a known ZIP code.")]
    [ProducesResponseType(typeof(bool), 200)]
    public ActionResult<bool> IsZipValid([FromQuery, Required] string zipCode)
    {
        return Ok(_locationService.IsZipValid(zipCode));
    }

    /// <summary>Look up a single state by name or abbreviation.</summary>
    [HttpGet("state")]
    [SwaggerOperation(Summary = "Look up a single state by name or abbreviation.")]
    public ActionResult<StateInfo> GetStateInfo([FromQuery, Required] string name)
    {
        var result = _locationService.GetStateInfo(name);
        return result is null ? NotFound() : Ok(result);
    }

    /// <summary>Return all states.</summary>
    [HttpGet("states")]
    [SwaggerOperation(Summary = "Return all states.")]
    public ActionResult<List<StateInfo>> GetStateList()
    {
        return Ok(_locationService.GetStateList());
    }

    /// <summary>Return formatted "City, State Zip" strings matching the term, ordered by population.</summary>
    [HttpGet("lookup")]
    [SwaggerOperation(Summary = "Return formatted \"City, State Zip\" strings matching the term, ordered by population.")]
    public ActionResult<List<string>> GetLookup([FromQuery, Required] string term)
    {
        return Ok(_locationService.GetLookup(term));
    }

    /// <summary>Return the ZIP codes within a radius (in miles) of a coordinate, ordered by distance.</summary>
    [HttpGet("zip/radius")]
    [SwaggerOperation(Summary = "Return the ZIP codes within a radius (in miles) of a coordinate, ordered by distance.")]
    public ActionResult<List<ZipInfo>> GetZipsInRadius(
        [FromQuery, Required] double latitude,
        [FromQuery, Required] double longitude,
        [FromQuery, Required] double radiusMiles)
    {
        return Ok(_locationService.GetZipsInRadius(latitude, longitude, radiusMiles));
    }

    /// <summary>Look up a county by its 5-digit state + county FIPS code (e.g. 13121 = Fulton County, GA).</summary>
    [HttpGet("county/{fips}")]
    [SwaggerOperation(Summary = "Look up a county by its 5-digit state + county FIPS code (e.g. 13121 = Fulton County, GA).")]
    public ActionResult<CountyInfo> GetCounty([FromRoute, Required] string fips)
    {
        var result = _locationService.GetCounty(fips);
        return result is null ? NotFound() : Ok(result);
    }

    /// <summary>Return the counties of a state (name or abbreviation), ordered by name.</summary>
    [HttpGet("counties")]
    [SwaggerOperation(Summary = "Return the counties of a state (name or abbreviation), ordered by name.")]
    public ActionResult<List<CountyInfo>> GetCounties([FromQuery, Required] string state)
    {
        return Ok(_locationService.GetCounties(state));
    }

    /// <summary>Look up a metropolitan / micropolitan area (CBSA) by its 5-digit code, with its counties.</summary>
    [HttpGet("metro/{cbsa}")]
    [SwaggerOperation(Summary = "Look up a metropolitan / micropolitan area (CBSA) by its 5-digit code, with its counties.")]
    public ActionResult<MetroInfo> GetMetro([FromRoute, Required] string cbsa)
    {
        var result = _locationService.GetMetro(cbsa);
        return result is null ? NotFound() : Ok(result);
    }

    /// <summary>Return every county a ZIP touches with the share of its addresses in each, largest first.</summary>
    [HttpGet("zip/{zip}/county-split")]
    [SwaggerOperation(Summary = "Return every county a ZIP touches with the share of its addresses in each, largest first.")]
    public ActionResult<List<ZipCountyInfo>> GetZipCounties([FromRoute, Required] string zip)
    {
        return Ok(_locationService.GetZipCounties(zip));
    }

    /// <summary>
    /// ACS demographic profile of a ZIP's ZCTA (a PO-box ZIP uses its parent ZCTA), with the state and national
    /// figures to compare it to. 404 when the ZIP has no profile.
    /// </summary>
    [HttpGet("zip/{zip}/profile")]
    [SwaggerOperation(Summary = "ACS demographic profile of a ZIP's ZCTA (a PO-box ZIP uses its parent ZCTA), with the state and national figures to compare it to. 404 when the ZIP has no profile.")]
    public ActionResult<AreaProfile> GetZipProfile([FromRoute, Required] string zip)
    {
        var result = _locationService.GetZipProfile(zip);
        return result is null ? NotFound() : Ok(result);
    }

    /// <summary>The upstream data sources behind this API: name, licence, required attribution, vintage loaded and load date.</summary>
    [HttpGet("sources")]
    [SwaggerOperation(Summary = "The upstream data sources behind this API: name, licence, required attribution, vintage loaded and load date.")]
    public ActionResult<List<SourceInfo>> GetSources()
    {
        return Ok(_locationService.GetSources());
    }

    /// <summary>A city (Census place) with official population, county, metro and Wikidata links. 404 when unknown.</summary>
    [HttpGet("city/details")]
    [SwaggerOperation(Summary = "A city (Census place) with official population, county, metro and Wikidata links. 404 when unknown.")]
    public ActionResult<CityDetails> GetCityDetails([FromQuery, Required] string city, [FromQuery, Required] string state)
    {
        var result = _locationService.GetCityDetails(city, state);
        return result is null ? NotFound() : Ok(result);
    }

    /// <summary>ACS demographic profile of a city (its Census place) with state and national figures. 404 when none.</summary>
    [HttpGet("city/profile")]
    [SwaggerOperation(Summary = "ACS demographic profile of a city (its Census place) with state and national figures. 404 when none.")]
    public ActionResult<AreaProfile> GetCityProfile([FromQuery, Required] string city, [FromQuery, Required] string state)
    {
        var result = _locationService.GetCityProfile(city, state);
        return result is null ? NotFound() : Ok(result);
    }

    /// <summary>ACS demographic profile of a county with state and national figures. 404 when none.</summary>
    [HttpGet("county/{fips}/demographic-profile")]
    [SwaggerOperation(Summary = "ACS demographic profile of a county with state and national figures. 404 when none.")]
    public ActionResult<AreaProfile> GetCountyProfile([FromRoute, Required] string fips)
    {
        var result = _locationService.GetCountyProfile(fips);
        return result is null ? NotFound() : Ok(result);
    }

    /// <summary>
    /// The simplified outline of a ZIP's ZCTA as a GeoJSON Feature (geometry is a MultiPolygon, WGS84). 404 for ZIPs
    /// without a ZCTA (PO-box, unique, military) or when boundaries are not loaded.
    /// </summary>
    [HttpGet("zip/{zip}/boundary")]
    [SwaggerOperation(Summary = "The simplified outline of a ZIP's ZCTA as a GeoJSON Feature (geometry is a MultiPolygon, WGS84). 404 for ZIPs without a ZCTA (PO-box, unique, military) or when boundaries are not loaded.")]
    [ProducesResponseType(typeof(object), 200)]
    [ProducesResponseType(404)]
    public ActionResult GetZipBoundary([FromRoute, Required] string zip)
    {
        var geoJson = _locationService.GetZipBoundaryGeoJson(zip);
        return geoJson is null ? NotFound() : Content(geoJson, "application/json");
    }
}
