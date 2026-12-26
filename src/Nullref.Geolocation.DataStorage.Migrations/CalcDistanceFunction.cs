using Npgsql;

namespace Nullref.Geolocation.DataStorage.Migrations;

/// <summary>
/// Creates (or replaces) the public.calc_distance SQL function that
/// GeoLocationDataContext.CalcDistance maps to. Kept out of the EF migration itself since
/// "dotnet ef migrations add" only scaffolds table/column changes from the model - it has no way
/// to know about this hand-written SQL. Idempotent: safe to run on every deploy.
/// </summary>
public static class CalcDistanceFunction
{
    private const string Sql = """
        CREATE OR REPLACE FUNCTION public.calc_distance(
            lat1 double precision,
            lon1 double precision,
            lat2 double precision,
            lon2 double precision
        )
        RETURNS double precision
        LANGUAGE sql
        IMMUTABLE
        PARALLEL SAFE
        AS $$
            -- Haversine great-circle distance, in miles (earth radius = 3959 mi).
            -- The LEAST/GREATEST clamp guards against acos() domain errors from floating-point
            -- rounding when two points are (nearly) identical.
            SELECT 3959 * acos(
                LEAST(1.0, GREATEST(-1.0,
                    cos(radians(lat1)) * cos(radians(lat2)) * cos(radians(lon2) - radians(lon1)) +
                    sin(radians(lat1)) * sin(radians(lat2))
                ))
            )
        $$;
        """;

    public static async Task EnsureAsync(string connectionString)
    {
        await using var connection = new NpgsqlConnection(connectionString);
        await connection.OpenAsync();
        await using var cmd = new NpgsqlCommand(Sql, connection);
        await cmd.ExecuteNonQueryAsync();
        Console.WriteLine("public.calc_distance function is up to date.");
    }
}
