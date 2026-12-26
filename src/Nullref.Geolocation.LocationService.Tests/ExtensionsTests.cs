namespace Nullref.Geolocation.LocationService.Tests;

public class ExtensionsTests
{
    [Theory]
    [InlineData(1000, 10.0, 100.0)]
    [InlineData(1, 3.0, 0.3)]
    public void Density_ValidInputs_ReturnsRoundedDensity(int population, double land, double expected)
    {
        // Act
        var result = Extensions.Density(population, land);

        // Assert
        Assert.Equal(expected, result);
    }

    [Theory]
    [InlineData(null, 10.0)]
    [InlineData(100, null)]
    [InlineData(0, 10.0)]
    [InlineData(100, 0.0)]
    public void Density_MissingOrZeroInput_ReturnsNull(int? population, double? land)
    {
        // Act
        var result = Extensions.Density(population, land);

        // Assert
        Assert.Null(result);
    }

    [Theory]
    [InlineData(null, 0)]
    [InlineData("abc", 0)]
    [InlineData("", 0)]
    [InlineData("42", 42)]
    public void ToInt32_Value_ParsesOrReturnsZero(string? value, int expected)
    {
        // Act
        var result = value.ToInt32();

        // Assert
        Assert.Equal(expected, result);
    }
}
