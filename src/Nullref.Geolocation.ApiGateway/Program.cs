using System.Globalization;
using Nullref.Geolocation.ApiGateway.Infrastructure;
using Nullref.Geolocation.ApiGateway.Installers;
using Serilog;

CultureInfo.DefaultThreadCurrentCulture = new CultureInfo("en-US");

// Bootstrap logger: active during startup until the fully configured logger (built from
// appsettings' "Serilog" section, below) replaces it.
Log.Logger = new LoggerConfiguration()
    .WriteTo.Console()
    .CreateLogger();

try
{
    var builder = WebApplication.CreateBuilder(args);

    builder.Host.UseSerilog((context, services, configuration) => configuration
        .ReadFrom.Configuration(context.Configuration)
        .ReadFrom.Services(services)
        .Enrich.FromLogContext());

    builder.Services.InstallControllers();
    builder.Services.InstallSwagger();

    // Register the GeoLocation data storage and service (PostgreSQL).
    builder.Services.AddGeoLocationServices(builder.Configuration.GetConnectionString("GeoLocation")!);

    var app = builder.Build();

    // Swagger is intentionally public in every environment (no auth/accounts on this API).
    app.UseSwagger(c =>
    {
        c.RouteTemplate = "api/swagger/{documentName}/swagger.json";
    });
    app.UseSwaggerUI(c =>
    {
        c.RoutePrefix = "api/swagger";
        c.SwaggerEndpoint("v1/swagger.json", "Nullref GeoLocation API v1");
    });

    app.UseDeveloperExceptionPage();
    app.ConfigureExceptionHandler();

    app.UseSerilogRequestLogging();

    // Optional: if a built website is present in wwwroot (the Docker image copies it there), serve it
    // at the site root with SPA fallback. No wwwroot (production, tests) = no change in behaviour.
    var serveWebsite = Directory.Exists(app.Environment.WebRootPath ?? string.Empty);
    if (serveWebsite)
    {
        app.UseDefaultFiles();
        app.UseStaticFiles();
    }

    app.UseRouting();
    app.MapControllers();
    if (serveWebsite)
    {
        // Client-side routes (e.g. /lookup) -> index.html; never swallow unknown /api/* paths.
        app.MapFallbackToFile("{*path:regex(^(?!api/).*$)}", "index.html");
    }

    app.Run();
}
catch (Exception ex)
{
    Log.Fatal(ex, "Application terminated unexpectedly");
}
finally
{
    Log.CloseAndFlush();
}

public partial class Program { }
