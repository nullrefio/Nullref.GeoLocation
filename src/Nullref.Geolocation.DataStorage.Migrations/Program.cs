using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Nullref.Geolocation.DataStorage;
using Nullref.Geolocation.DataStorage.Migrations;
using Nullref.Geolocation.DataStorage.Migrations.Seeding;
using Nullref.Geolocation.DataStorage.Migrations.Spatial;

var configuration = new ConfigurationBuilder()
    .SetBasePath(AppContext.BaseDirectory)
    .AddJsonFile("appsettings.json", optional: false, reloadOnChange: false)
    .AddJsonFile("appsettings.development.json", optional: true, reloadOnChange: false)
    // Lets ConnectionStrings__GeoLocation be overridden by an environment variable
    // (e.g. for a container/CI deploy) without touching the checked-in appsettings files.
    .AddEnvironmentVariables()
    .Build();

var connectionString = configuration.GetConnectionString("GeoLocation");
if (string.IsNullOrWhiteSpace(connectionString))
{
    Console.Error.WriteLine(
        "No ConnectionStrings:GeoLocation value found. " +
        "Set it in appsettings.json, or add it to appsettings.development.json and run with " +
        "DOTNET_ENVIRONMENT=Development.");
    Environment.Exit(1);
    return;
}

var options = new DbContextOptionsBuilder<GeoLocationDataContext>()
    .UseNpgsql(connectionString, b =>
    {
        b.MigrationsAssembly("Nullref.Geolocation.DataStorage.Migrations");
        b.UseNetTopologySuite();
    })
    .Options;

using (var context = new GeoLocationDataContext(options))
{
    Console.WriteLine("Applying migrations to database...");
    context.Database.Migrate();
    Console.WriteLine("Migrations applied successfully.");
}

await CalcDistanceFunction.EnsureAsync(connectionString);

// Seed folder: GEO_SEED_DIR, then GEO_DATA_DIR\seed (default D:\geo\seed), then SeedData next to the exe.
var bundledSeedDirectory = Path.Combine(AppContext.BaseDirectory, "SeedData");
await GeoDataSeeder.SeedAsync(connectionString, bundledSeedDirectory);

// PostGIS: ZIP points and the ZCTA boundary polygons (downloaded here, not stored in git).
await SpatialLoader.RunAsync(connectionString);
