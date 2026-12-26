using System.Net;
using System.Net.Http.Json;
using Nullref.Geolocation.ApiGateway.Infrastructure;
using Nullref.Geolocation.LocationService;
using Nullref.Geolocation.LocationService.Models;

namespace Nullref.Geolocation.ApiGateway.Tests;

/// <summary>
/// Endpoint tests for the routes, 404 paths, required-parameter validation and error handling
/// not covered by <see cref="LocationEndpointTests"/>.
/// </summary>
public class LocationControllerGapIT : IClassFixture<CustomWebApplicationFactory>
{
    private readonly CustomWebApplicationFactory _factory;
    private readonly HttpClient _client;

    public LocationControllerGapIT(CustomWebApplicationFactory factory)
    {
        _factory = factory;
        _client = factory.CreateClient();
    }

    [Fact]
    public async Task Zip_ReturnsZip()
    {
        _factory.LocationService.Setup(x => x.GetZip("30301")).Returns(new ZipInfo { Name = "30301", TimeZone = "America/New_York" });

        var zip = await _client.GetFromJsonAsync<ZipInfo>("/api/v1/Location/zip?term=30301");

        Assert.Equal("30301", zip!.Name);
    }

    [Fact]
    public async Task Zip_Unknown_Is404()
    {
        _factory.LocationService.Setup(x => x.GetZip("nowhere")).Returns((ZipInfo?)null);
        var response = await _client.GetAsync("/api/v1/Location/zip?term=nowhere");
        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact]
    public async Task ZipFromCityState_ReturnsZip()
    {
        _factory.LocationService.Setup(x => x.GetZipFromCityState("Atlanta", "GA")).Returns(new ZipInfo { Name = "30303" });

        var zip = await _client.GetFromJsonAsync<ZipInfo>("/api/v1/Location/zip/city-state?city=Atlanta&state=GA");

        Assert.Equal("30303", zip!.Name);
    }

    [Fact]
    public async Task ZipFromCityState_Unknown_Is404()
    {
        _factory.LocationService.Setup(x => x.GetZipFromCityState("Nowhere", "GA")).Returns((ZipInfo?)null);
        var response = await _client.GetAsync("/api/v1/Location/zip/city-state?city=Nowhere&state=GA");
        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task ZipValidate_ReturnsServiceResult(bool valid)
    {
        _factory.LocationService.Setup(x => x.IsZipValid("12345")).Returns(valid);

        var result = await _client.GetFromJsonAsync<bool>("/api/v1/Location/zip/validate?zipCode=12345");

        Assert.Equal(valid, result);
    }

    [Fact]
    public async Task State_ReturnsStateOr404()
    {
        _factory.LocationService.Setup(x => x.GetStateInfo("GA")).Returns(new StateInfo { Name = "Georgia", Abbr = "GA", CountyCount = 159 });
        _factory.LocationService.Setup(x => x.GetStateInfo("ZZ")).Returns((StateInfo?)null);

        var ok = await _client.GetFromJsonAsync<StateInfo>("/api/v1/Location/state?name=GA");
        var missing = await _client.GetAsync("/api/v1/Location/state?name=ZZ");

        Assert.Equal("Georgia", ok!.Name);
        Assert.Equal(159, ok.CountyCount);
        Assert.Equal(HttpStatusCode.NotFound, missing.StatusCode);
    }

    [Fact]
    public async Task States_ReturnsList()
    {
        _factory.LocationService.Setup(x => x.GetStateList())
            .Returns([new StateInfo { Abbr = "GA" }, new StateInfo { Abbr = "TX" }]);

        var list = await _client.GetFromJsonAsync<List<StateInfo>>("/api/v1/Location/states");

        Assert.Equal(["GA", "TX"], list!.Select(x => x.Abbr));
    }

    [Fact]
    public async Task Lookup_ReturnsFormattedStrings()
    {
        _factory.LocationService.Setup(x => x.GetLookup("atl")).Returns(["Atlanta, GA 30301"]);

        var list = await _client.GetFromJsonAsync<List<string>>("/api/v1/Location/lookup?term=atl");

        Assert.Equal(["Atlanta, GA 30301"], list);
    }

    [Fact]
    public async Task ZipRadius_ReturnsZips()
    {
        _factory.LocationService.Setup(x => x.GetZipsInRadius(33.749, -84.388, 5))
            .Returns([new ZipInfo { Name = "30303" }, new ZipInfo { Name = "30308" }]);

        var list = await _client.GetFromJsonAsync<List<ZipInfo>>("/api/v1/Location/zip/radius?latitude=33.749&longitude=-84.388&radiusMiles=5");

        Assert.Equal(2, list!.Count);
        Assert.Equal("30303", list[0].Name);
    }

    [Fact]
    public async Task ZipRadius_NoMatches_ReturnsEmptyList()
    {
        _factory.LocationService.Setup(x => x.GetZipsInRadius(0, 0, 1)).Returns([]);

        var list = await _client.GetFromJsonAsync<List<ZipInfo>>("/api/v1/Location/zip/radius?latitude=0&longitude=0&radiusMiles=1");

        Assert.Empty(list!);
    }

    [Fact]
    public async Task ZipCoordinates_Unknown_Is404()
    {
        _factory.LocationService.Setup(x => x.GetZipFromCoordinates(1, 2, true)).Returns((ZipInfo?)null);

        var response = await _client.GetAsync("/api/v1/Location/zip/coordinates?latitude=1&longitude=2");

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact]
    public async Task ZipCoordinates_IsExactDefaultsToTrue()
    {
        _factory.LocationService.Setup(x => x.GetZipFromCoordinates(33.749, -84.388, true)).Returns(new ZipInfo { Name = "30303" });

        var zip = await _client.GetFromJsonAsync<ZipInfo>("/api/v1/Location/zip/coordinates?latitude=33.749&longitude=-84.388");

        Assert.Equal("30303", zip!.Name);
    }

    [Fact]
    public async Task ZipCounties_NoSplit_ReturnsEmptyList()
    {
        _factory.LocationService.Setup(x => x.GetZipCounties("00000")).Returns([]);

        var list = await _client.GetFromJsonAsync<List<ZipCountyInfo>>("/api/v1/Location/zip/00000/county-split");

        Assert.Empty(list!);
    }

    [Fact]
    public async Task Counties_UnknownState_ReturnsEmptyList()
    {
        _factory.LocationService.Setup(x => x.GetCounties("ZZ")).Returns([]);

        var list = await _client.GetFromJsonAsync<List<CountyInfo>>("/api/v1/Location/counties?state=ZZ");

        Assert.Empty(list!);
    }

    [Fact]
    public async Task CityProfile_Missing_Is404()
    {
        _factory.LocationService.Setup(x => x.GetCityProfile("Nowhere", "GA")).Returns((AreaProfile?)null);
        var response = await _client.GetAsync("/api/v1/Location/city/profile?city=Nowhere&state=GA");
        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Theory]
    [InlineData("/api/v1/Location/zip")]
    [InlineData("/api/v1/Location/zip/coordinates?longitude=1")]
    [InlineData("/api/v1/Location/zip/coordinates?latitude=1")]
    [InlineData("/api/v1/Location/zip/city-state?city=Atlanta")]
    [InlineData("/api/v1/Location/zip/city-state?state=GA")]
    [InlineData("/api/v1/Location/zip/validate")]
    [InlineData("/api/v1/Location/state")]
    [InlineData("/api/v1/Location/lookup")]
    [InlineData("/api/v1/Location/zip/radius?latitude=1&longitude=2")]
    [InlineData("/api/v1/Location/zip/radius?radiusMiles=1")]
    [InlineData("/api/v1/Location/city/details?city=Atlanta")]
    [InlineData("/api/v1/Location/city/profile?state=GA")]
    public async Task MissingRequiredParameter_Is400(string url)
    {
        var response = await _client.GetAsync(url);
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task UnexpectedException_Is500JsonWithTraceId()
    {
        _factory.LocationService.Setup(x => x.GetCounty("boom")).Throws(new InvalidOperationException("secret detail"));

        var response = await _client.GetAsync("/api/v1/Location/county/boom");
        var body = await response.Content.ReadFromJsonAsync<ErrorResponse>();

        Assert.Equal(HttpStatusCode.InternalServerError, response.StatusCode);
        // The middleware sets application/problem+json, but WriteAsJsonAsync overrides it with application/json.
        Assert.Equal("application/json", response.Content.Headers.ContentType?.MediaType);
        Assert.Equal(500, body!.Status);
        Assert.DoesNotContain("secret detail", body.Title);
        Assert.False(string.IsNullOrEmpty(body.TraceId));
    }

    [Fact]
    public async Task UnknownRoute_Is404()
    {
        var response = await _client.GetAsync("/api/v1/Location/does-not-exist");
        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }
}
