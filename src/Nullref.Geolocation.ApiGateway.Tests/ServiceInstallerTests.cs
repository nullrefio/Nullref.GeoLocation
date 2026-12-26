using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Hosting;
using Nullref.Geolocation.LocationService;

namespace Nullref.Geolocation.ApiGateway.Tests;

public class ServiceInstallerTests : IClassFixture<CustomWebApplicationFactory>
{
    private readonly CustomWebApplicationFactory _factory;

    public ServiceInstallerTests(CustomWebApplicationFactory factory)
    {
        _factory = factory;
    }

    [Fact]
    public void Controllers_AreResolvable_AllConstructorDependenciesRegistered()
    {
        // Arrange
        using var scope = _factory.Services.CreateScope();

        // Act
        var controller = ActivatorUtilities.CreateInstance<Controllers.LocationController>(scope.ServiceProvider);

        // Assert
        Assert.NotNull(controller);
    }

    [Fact]
    public void GeoLocationService_IsRegistered()
    {
        // Act
        using var scope = _factory.Services.CreateScope();
        var service = scope.ServiceProvider.GetService<IGeoLocationService>();

        // Assert
        Assert.NotNull(service);
    }
}
