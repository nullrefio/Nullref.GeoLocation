using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Nullref.Geolocation.DataStorage;

namespace Nullref.Geolocation.LocationService;

/// <summary>
/// DI wiring for consumers of the Nullref.Geolocation.LocationService NuGet package
/// (e.g. another web app) that want ZIP/city/state lookups against the GeoLocation
/// PostgreSQL database without hand-wiring the DbContext themselves.
/// </summary>
public static class ServiceCollectionExtensions
{
    /// <summary>
    /// Registers <see cref="GeoLocationDataContext"/> (as a pooled <see cref="IDbContextFactory{TContext}"/>)
    /// and <see cref="IGeoLocationService"/> against the given PostgreSQL connection string.
    /// </summary>
    /// <param name="connectionString">
    /// Npgsql connection string for the GeoLocation database, e.g.
    /// "Host=localhost;Database=geolocation;Username=postgres;Password=postgres".
    /// </param>
    public static IServiceCollection AddGeoLocationServices(this IServiceCollection services, string connectionString)
    {
        services.AddDbContextFactory<GeoLocationDataContext>(options =>
            options.UseNpgsql(connectionString, npgsql => npgsql.UseNetTopologySuite()));

        services.AddScoped<IGeoLocationService, GeoLocationService>();

        return services;
    }
}
