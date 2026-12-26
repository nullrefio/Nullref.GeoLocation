using Nullref.Common.SwaggerConfiguration;

namespace Nullref.Geolocation.ApiGateway.Installers;

public static class SwaggerInstaller
{
    /// <summary>Registers swagger generation with annotations and NodaTime schemas.</summary>
    public static IServiceCollection InstallSwagger(this IServiceCollection services)
    {
        services.AddEndpointsApiExplorer();
        SwaggerSetup.Configure(
            services,
            new SwaggerInfo
            {
                Title = "Nullref GeoLocation API",
                Company = "Nullref",
                CompanyUrl = "https://nullref.io",
                ContactUrl = "https://nullref.io",
                TermsUrl = "https://nullref.io",
                Email = "info@nullref.io",
                AppVersion = "v1",
                ApiVersion = "v1",
                Description = "REST API wrapper for the GeoLocation service.",
                AllowAuthorization = false,
                EnableAnnotationsForInheritance = true,
                EnableAnnotationsForPolymorphism = true,
                ForceDateTimeOffsetToUtc = true,
            },
            _ => { });
        return services;
    }
}
