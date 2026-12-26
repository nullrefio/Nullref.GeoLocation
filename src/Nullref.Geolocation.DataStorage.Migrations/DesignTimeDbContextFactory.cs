using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;
using Nullref.Geolocation.DataStorage;

namespace Nullref.Geolocation.DataStorage.Migrations;

/// <summary>
/// Design-time factory used by <c>dotnet ef</c> to build a GeoLocationDataContext against
/// PostgreSQL. Set the connection string via the POSTGRES_CONNECTION_STRING environment
/// variable (or pass it explicitly when invoking the tool). No live database connection is
/// required just to scaffold migrations - only "dotnet ef database update" actually connects.
///
/// Usage from this project's folder:
///   $env:POSTGRES_CONNECTION_STRING = "Host=localhost;Database=geolocation;Username=postgres;Password=postgres"
///   dotnet ef migrations add InitialCreate
///   dotnet ef database update
/// </summary>
public class DesignTimeDbContextFactory : IDesignTimeDbContextFactory<GeoLocationDataContext>
{
    public GeoLocationDataContext CreateDbContext(string[] args)
    {
        var connectionString = Environment.GetEnvironmentVariable("POSTGRES_CONNECTION_STRING")
            ?? "Host=localhost;Database=geolocation;Username=postgres;Password=postgres";

        var options = new DbContextOptionsBuilder<GeoLocationDataContext>()
            .UseNpgsql(connectionString, b =>
            {
                b.MigrationsAssembly("Nullref.Geolocation.DataStorage.Migrations");
                b.UseNetTopologySuite();
            })
            .Options;

        return new GeoLocationDataContext(options);
    }
}
