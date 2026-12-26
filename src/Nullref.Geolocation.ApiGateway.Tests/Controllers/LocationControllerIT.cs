using System.Net;
using System.Net.Http.Json;
using Nullref.Geolocation.LocationService;
using Nullref.Geolocation.LocationService.Models;

namespace Nullref.Geolocation.ApiGateway.Tests;

/// <summary>
/// Endpoint tests for the data-augmentation routes against the mocked <see cref="IGeoLocationService"/>
/// (routes, status codes, JSON shape). The service's own queries need a seeded PostgreSQL database.
/// </summary>
public class LocationControllerIT : IClassFixture<CustomWebApplicationFactory>
{
    private readonly CustomWebApplicationFactory _factory;
    private readonly HttpClient _client;

    public LocationControllerIT(CustomWebApplicationFactory factory)
    {
        _factory = factory;
        _client = factory.CreateClient();
    }

    [Fact]
    public async Task County_ReturnsCounty()
    {
        _factory.LocationService.Setup(x => x.GetCounty("13121"))
            .Returns(new CountyInfo { Fips = "13121", Name = "Fulton County", State = "GA", Population = 1_066_710 });

        var county = await _client.GetFromJsonAsync<CountyInfo>("/api/v1/Location/county/13121");

        Assert.Equal("Fulton County", county!.Name);
        Assert.Equal("GA", county.State);
    }

    [Fact]
    public async Task County_Unknown_Is404()
    {
        _factory.LocationService.Setup(x => x.GetCounty("00000")).Returns((CountyInfo?)null);
        var response = await _client.GetAsync("/api/v1/Location/county/00000");
        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact]
    public async Task Counties_ReturnsListForState()
    {
        _factory.LocationService.Setup(x => x.GetCounties("TX"))
            .Returns([new CountyInfo { Fips = "48201", Name = "Harris County", State = "TX" }]);

        var list = await _client.GetFromJsonAsync<List<CountyInfo>>("/api/v1/Location/counties?state=TX");

        Assert.Single(list!);
        Assert.Equal("48201", list![0].Fips);
    }

    [Fact]
    public async Task Counties_RequiresState()
    {
        var response = await _client.GetAsync("/api/v1/Location/counties");
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task Metro_ReturnsMetroWithCounties()
    {
        _factory.LocationService.Setup(x => x.GetMetro("12060")).Returns(new MetroInfo
        {
            Code = "12060",
            Title = "Atlanta-Sandy Springs-Alpharetta, GA",
            Type = "metro",
            Counties = [new CountyInfo { Fips = "13121", Name = "Fulton County" }],
        });

        var metro = await _client.GetFromJsonAsync<MetroInfo>("/api/v1/Location/metro/12060");

        Assert.Equal("metro", metro!.Type);
        Assert.Single(metro.Counties);
    }

    [Fact]
    public async Task Metro_Unknown_Is404()
    {
        _factory.LocationService.Setup(x => x.GetMetro("00000")).Returns((MetroInfo?)null);
        var response = await _client.GetAsync("/api/v1/Location/metro/00000");
        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact]
    public async Task ZipCounties_ReturnsRatios()
    {
        _factory.LocationService.Setup(x => x.GetZipCounties("30301"))
            .Returns([new ZipCountyInfo { CountyFips = "13121", County = "Fulton County", State = "GA", ResRatio = 1, TotRatio = 1 }]);

        var list = await _client.GetFromJsonAsync<List<ZipCountyInfo>>("/api/v1/Location/zip/30301/county-split");

        Assert.Equal(1, list![0].ResRatio);
    }

    private static AreaProfile Profile(string level, string key) => new()
    {
        Level = level,
        Key = key,
        Name = "Test",
        State = "GA",
        Profile = new ProfileInfo { Survey = "acs5-2024", MedianAge = 34.5, MedianHouseholdIncome = 61000, MedianHouseholdIncomeMoe = 4000 },
        StateProfile = new ProfileInfo { Survey = "acs5-2024", MedianAge = 37.1 },
        National = new ProfileInfo { Survey = "acs5-2024", MedianAge = 39.1 },
    };

    [Fact]
    public async Task ZipProfile_ReturnsProfileWithComparisons()
    {
        _factory.LocationService.Setup(x => x.GetZipProfile("30301")).Returns(Profile("zcta", "30301"));

        var result = await _client.GetFromJsonAsync<AreaProfile>("/api/v1/Location/zip/30301/profile");

        Assert.Equal(61000, result!.Profile!.MedianHouseholdIncome);
        Assert.Equal(37.1, result.StateProfile!.MedianAge);
        Assert.Equal(39.1, result.National!.MedianAge);
    }

    [Fact]
    public async Task ZipProfile_Missing_Is404()
    {
        _factory.LocationService.Setup(x => x.GetZipProfile("00000")).Returns((AreaProfile?)null);
        var response = await _client.GetAsync("/api/v1/Location/zip/00000/profile");
        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact]
    public async Task CityProfile_ReturnsProfile()
    {
        _factory.LocationService.Setup(x => x.GetCityProfile("Atlanta", "GA")).Returns(Profile("place", "1304000"));

        var result = await _client.GetFromJsonAsync<AreaProfile>("/api/v1/Location/city/profile?city=Atlanta&state=GA");

        Assert.Equal("place", result!.Level);
    }

    [Fact]
    public async Task CountyProfile_ReturnsProfileOr404()
    {
        _factory.LocationService.Setup(x => x.GetCountyProfile("13121")).Returns(Profile("county", "13121"));
        _factory.LocationService.Setup(x => x.GetCountyProfile("99999")).Returns((AreaProfile?)null);

        var ok = await _client.GetFromJsonAsync<AreaProfile>("/api/v1/Location/county/13121/demographic-profile");
        var missing = await _client.GetAsync("/api/v1/Location/county/99999/demographic-profile");

        Assert.Equal("county", ok!.Level);
        Assert.Equal(HttpStatusCode.NotFound, missing.StatusCode);
    }

    [Fact]
    public async Task CityDetails_ReturnsWikidataLinksOr404()
    {
        _factory.LocationService.Setup(x => x.GetCityDetails("Atlanta", "GA")).Returns(new CityDetails
        {
            Name = "Atlanta", State = "GA", Description = "capital of Georgia", WikipediaUrl = "https://en.wikipedia.org/wiki/Atlanta", IsCountySeat = true,
        });
        _factory.LocationService.Setup(x => x.GetCityDetails("Nowhere", "GA")).Returns((CityDetails?)null);

        var ok = await _client.GetFromJsonAsync<CityDetails>("/api/v1/Location/city/details?city=Atlanta&state=GA");
        var missing = await _client.GetAsync("/api/v1/Location/city/details?city=Nowhere&state=GA");

        Assert.Equal("capital of Georgia", ok!.Description);
        Assert.True(ok.IsCountySeat);
        Assert.Equal(HttpStatusCode.NotFound, missing.StatusCode);
    }

    [Fact]
    public async Task County_IncludesTopHazards()
    {
        _factory.LocationService.Setup(x => x.GetCounty("12086")).Returns(new CountyInfo
        {
            Fips = "12086", Name = "Miami-Dade County", NriRiskRating = "Very High",
            TopHazards = [new CountyHazardInfo { Hazard = "Hurricane", RiskRating = "Very High", RiskScore = 99.1 }],
        });

        var county = await _client.GetFromJsonAsync<CountyInfo>("/api/v1/Location/county/12086");

        Assert.Equal("Hurricane", county!.TopHazards![0].Hazard);
    }

    [Fact]
    public async Task Sources_ReturnsLicenceAndVintage()
    {
        _factory.LocationService.Setup(x => x.GetSources()).Returns(
        [
            new SourceInfo { Id = "geonames-us", Name = "GeoNames postal codes (US)", License = "CC BY 4.0", Vintage = "2026-10", Datasets = ["zip"] },
        ]);

        var list = await _client.GetFromJsonAsync<List<SourceInfo>>("/api/v1/Location/sources");

        Assert.Equal("CC BY 4.0", list![0].License);
        Assert.Equal(["zip"], list[0].Datasets);
    }

    [Fact]
    public async Task ZipBoundary_ReturnsGeoJsonFeature()
    {
        const string feature = "{\"type\":\"Feature\",\"properties\":{\"zip\":\"30301\"},\"geometry\":{\"type\":\"MultiPolygon\",\"coordinates\":[]}}";
        _factory.LocationService.Setup(x => x.GetZipBoundaryGeoJson("30301")).Returns(feature);

        var response = await _client.GetAsync("/api/v1/Location/zip/30301/boundary");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal(feature, await response.Content.ReadAsStringAsync());
    }

    [Fact]
    public async Task ZipBoundary_WithoutZcta_Is404()
    {
        _factory.LocationService.Setup(x => x.GetZipBoundaryGeoJson("30375")).Returns((string?)null);
        var response = await _client.GetAsync("/api/v1/Location/zip/30375/boundary");
        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact]
    public async Task ZipCoordinates_ReturnsMatchMethod()
    {
        _factory.LocationService.Setup(x => x.GetZipFromCoordinates(33.749, -84.388, false))
            .Returns(new ZipInfo { Name = "30303", MatchMethod = "polygon", TimeZone = "America/New_York" });

        var zip = await _client.GetFromJsonAsync<ZipInfo>("/api/v1/Location/zip/coordinates?latitude=33.749&longitude=-84.388&isExact=false");

        Assert.Equal("polygon", zip!.MatchMethod);
        Assert.Equal("America/New_York", zip.TimeZone);
    }
}
