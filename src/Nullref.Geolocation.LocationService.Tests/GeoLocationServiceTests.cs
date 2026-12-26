using Nullref.Geolocation.DataStorage;
using Nullref.Geolocation.DataStorage.Entity;

namespace Nullref.Geolocation.LocationService.Tests;

public class GeoLocationServiceTests : TestBase
{
    private readonly GeoLocationService _sut;

    public GeoLocationServiceTests()
    {
        _sut = CreateSut();
    }

    [Fact]
    public void Context_Builds_ModelCreated()
    {
        // Arrange
        using var context = CreateContext();

        // Act
        var model = context.Model;

        // Assert
        Assert.NotNull(model.FindEntityType(typeof(Zip)));
    }

    [Fact]
    public void GetCounty_Known_ReturnsCountyWithHazardsOrderedByScore()
    {
        // Arrange
        Seed(c =>
        {
            c.County.Add(new County { Fips = "13121", Name = "Fulton", State = "GA" });
            c.CountyHazard.Add(new CountyHazard { CountyFips = "13121", Hazard = "Flood", RiskScore = 10 });
            c.CountyHazard.Add(new CountyHazard { CountyFips = "13121", Hazard = "Heat", RiskScore = 90 });
        });

        // Act
        var result = _sut.GetCounty(" 13121 ");

        // Assert
        Assert.NotNull(result);
        Assert.Equal("Fulton", result.Name);
        Assert.Equal(["Heat", "Flood"], result.TopHazards.Select(x => x.Hazard));
    }

    [Fact]
    public void GetCounty_Unknown_ReturnsNull()
    {
        // Act
        var result = _sut.GetCounty("99999");

        // Assert
        Assert.Null(result);
    }

    [Theory]
    [InlineData("")]
    [InlineData("  ")]
    public void GetCounty_Blank_ReturnsNull(string fips)
    {
        // Act
        var result = _sut.GetCounty(fips);

        // Assert
        Assert.Null(result);
    }

    [Fact]
    public void GetStateList_CountiesSeeded_ReturnsCountyCounts()
    {
        // Arrange
        Seed(c =>
        {
            c.State.Add(new State { Abbr = "GA", Name = "Georgia" });
            c.County.Add(new County { Fips = "13121", Name = "Fulton", State = "GA" });
            c.County.Add(new County { Fips = "13089", Name = "DeKalb", State = "GA" });
        });

        // Act
        var result = _sut.GetStateList();

        // Assert
        var georgia = Assert.Single(result);
        Assert.Equal(2, georgia.CountyCount);
    }
}
