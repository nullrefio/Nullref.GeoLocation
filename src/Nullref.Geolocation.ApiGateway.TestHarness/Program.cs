using Microsoft.Extensions.Configuration;
using Nullref.Geolocation.ApiGateway.ApiClient;
using Serilog;

namespace Nullref.Geolocation.ApiGateway.TestHarness;

/// <summary>
/// Looks up ZIP codes through <see cref="LocationClient"/>.
/// </summary>
/// <remarks>
/// This app deliberately consumes Nullref.Geolocation.ApiGateway.ApiClient as a NuGet package
/// (see the csproj) rather than a project reference, so it exercises the client exactly the way
/// an unrelated external application would after installing the package from the nullref-nuget
/// feed (../nuget.config). Point it at a running Nullref.Geolocation.ApiGateway instance and pass
/// one or more ZIP codes to look up.
/// </remarks>
public class Program
{
    public static async Task<int> Main(string[] args)
    {
        var configuration = new ConfigurationBuilder()
            .SetBasePath(AppContext.BaseDirectory)
            .AddJsonFile("appsettings.json", optional: false, reloadOnChange: false)
            .AddJsonFile("appsettings.development.json", optional: true, reloadOnChange: false)
            .AddEnvironmentVariables()
            .Build();

        Log.Logger = new LoggerConfiguration()
            .ReadFrom.Configuration(configuration)
            .Enrich.FromLogContext()
            .CreateLogger();

        try
        {
            var baseUrl = configuration["GeoLocationApi:BaseUrl"];
            if (string.IsNullOrWhiteSpace(baseUrl))
            {
                Log.Fatal(
                    "No GeoLocationApi:BaseUrl configured. Set it in appsettings.json, or override it with " +
                    "the GeoLocationApi__BaseUrl environment variable.");
                return 1;
            }

            var zipCodes = args.Length > 0 ? args : new[] { "30301", "10001", "90210" };

            Log.Information("Nullref.Geolocation.ApiGateway.ApiClient test harness");
            Log.Information("API base URL: {BaseUrl}", baseUrl);

            using var httpClient = new HttpClient();
            var client = new LocationClient(baseUrl, httpClient);

            var exitCode = 0;

            foreach (var zip in zipCodes)
            {
                try
                {
                    var zipInfo = await client.ZipAsync(zip);
                    Log.Information(
                        "{Zip} -> {City}, {State} (lat {Latitude}, lng {Longitude}, country {Country})",
                        zip, zipInfo.City, zipInfo.State, zipInfo.Latitude, zipInfo.Longitude, zipInfo.Country);
                }
                catch (ApiException apiEx)
                {
                    exitCode = 1;
                    Log.Error(apiEx, "{Zip} -> API returned an error (status {StatusCode})", zip, apiEx.StatusCode);
                }
                catch (HttpRequestException httpEx)
                {
                    exitCode = 1;
                    Log.Error(
                        httpEx,
                        "{Zip} -> Could not reach the API at {BaseUrl}. Is Nullref.Geolocation.ApiGateway running?",
                        zip, baseUrl);
                    break;
                }
            }

            // Radius search: find every ZIP within N miles of a coordinate (uses the calc_distance
            // SQL function server-side via GeoLocationService.GetZipsInRadius).
            try
            {
                const double latitude = 33.7490;   // Atlanta, GA
                const double longitude = -84.3880;
                const double radiusMiles = 25;

                var zipsInRadius = await client.RadiusAsync(latitude, longitude, radiusMiles);
                Log.Information(
                    "Radius search: {Count} ZIP(s) within {RadiusMiles} miles of ({Latitude}, {Longitude})",
                    zipsInRadius.Count, radiusMiles, latitude, longitude);

                foreach (var zipInfo in zipsInRadius)
                {
                    Log.Information(
                        "  {Name} -> {City}, {State} (lat {Latitude}, lng {Longitude})",
                        zipInfo.Name, zipInfo.City, zipInfo.State, zipInfo.Latitude, zipInfo.Longitude);
                }
            }
            catch (ApiException apiEx)
            {
                exitCode = 1;
                Log.Error(apiEx, "Radius search -> API returned an error (status {StatusCode})", apiEx.StatusCode);
            }
            catch (HttpRequestException httpEx)
            {
                exitCode = 1;
                Log.Error(
                    httpEx,
                    "Radius search -> Could not reach the API at {BaseUrl}. Is Nullref.Geolocation.ApiGateway running?",
                    baseUrl);
            }

            return exitCode;
        }
        catch (Exception ex)
        {
            Log.Fatal(ex, "Test harness failed");
            return 1;
        }
        finally
        {
            Log.CloseAndFlush();
        }
    }
}
