using System.Text.Json.Serialization;
using NodaTime;
using NodaTime.Serialization.SystemTextJson;

namespace Nullref.Geolocation.ApiGateway.Installers;

public static class JsonInstaller
{
    /// <summary>Controllers with enums as names and NodaTime types on the wire.</summary>
    public static IServiceCollection InstallControllers(this IServiceCollection services)
    {
        services.AddControllers()
            .AddJsonOptions(o =>
            {
                o.JsonSerializerOptions.Converters.Add(new JsonStringEnumConverter());
                o.JsonSerializerOptions.ConfigureForNodaTime(DateTimeZoneProviders.Tzdb);
            });
        return services;
    }
}
