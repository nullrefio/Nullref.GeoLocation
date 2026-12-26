using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Nullref.Geolocation.LocationService;

namespace Nullref.Geolocation.ApiGateway.Tests;

public class CustomWebApplicationFactory : WebApplicationFactory<Program>
{
    /// <summary>The mocked location service; tests set it up per case.</summary>
    public Mock<IGeoLocationService> LocationService { get; } = new();

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.ConfigureTestServices(services =>
        {
            // Replace the real location service (which needs a DB) with a no-op mock.
            services.Replace(ServiceDescriptor.Scoped(_ => LocationService.Object));
        });
    }
}
