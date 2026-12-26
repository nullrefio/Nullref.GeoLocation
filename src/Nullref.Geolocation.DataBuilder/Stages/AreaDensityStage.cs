using Nullref.Geolocation.DataBuilder.Infrastructure;

namespace Nullref.Geolocation.DataBuilder.Stages;

/// <summary>
/// Phase 2.3: land/water area from the Census Gazetteer for ZCTAs and places, population density, city
/// coordinates (Gazetteer internal point), and each city's county / metro area.
/// </summary>
public sealed class AreaDensityStage : IStage
{
    public string Name => "area, density, city county/metro";
    public int Phase => 2;

    public async Task RunAsync(BuildContext ctx)
    {
        var zctaGaz = (await Gazetteer.LoadAsync(ctx, "gazetteer-zcta")).ToDictionary(g => g.Geoid, g => g, StringComparer.Ordinal);
        var zips = ctx.Table("zip");
        zips.UsesSource(ctx.Sources, "gazetteer-zcta");

        foreach (var z in zips.Rows)
        {
            var zcta = z.S("zcta");
            if (zcta == null || !zctaGaz.TryGetValue(zcta, out var g)) continue;
            z["land_area_sq_mi"] = g.LandSqMi;
            z["water_area_sq_mi"] = g.WaterSqMi;
            z["density_per_sq_mi"] = Density(z.I("population"), g.LandSqMi);
        }

        var places = (Dictionary<string, GazRecord>)ctx.Items["gaz.place"];
        var subs = (Dictionary<string, GazRecord>)ctx.Items["gaz.cousubs"];
        var counties = (Dictionary<string, GazRecord>)ctx.Items["gaz.counties"];
        var cities = ctx.Table("city");
        cities.UsesSource(ctx.Sources, "gazetteer-place", "gazetteer-cousubs", "gazetteer-counties", "hud-usps");

        var zipsByCity = zips.Rows.GroupBy(z => (Text.Fold(z.S("city")!), z.S("state")!)).ToDictionary(g => g.Key, g => g.ToList());
        foreach (var c in cities.Rows)
        {
            zipsByCity.TryGetValue((Text.Fold(c.S("name")!), c.S("state")!), out var cityZips);
            cityZips ??= [];

            GazRecord? g = null;
            var geoid = c.S("place_geoid");
            if (geoid != null)
                g = geoid.Length switch { 7 => places.GetValueOrDefault(geoid), 10 => subs.GetValueOrDefault(geoid), 5 => counties.GetValueOrDefault(geoid), _ => null };

            if (g != null)
            {
                c["land_area_sq_mi"] = g.LandSqMi;
                c["density_per_sq_mi"] = Density(c.I("population"), g.LandSqMi);
                c["latitude"] = g.Lat;
                c["longitude"] = g.Lon;
            }
            if (c.D("latitude") == null)
            {
                var pts = cityZips.Where(z => z.D("latitude") != null && z.D("longitude") != null).ToList();
                if (pts.Count > 0)
                {
                    c["latitude"] = Math.Round(pts.Average(z => z.D("latitude")!.Value), 5);
                    c["longitude"] = Math.Round(pts.Average(z => z.D("longitude")!.Value), 5);
                }
            }

            // County / metro: the one covering most of the city's ZIP population (ZIP count when nobody lives there).
            c["county_fips"] = Modal(cityZips, "county_fips");
            c["cbsa_code"] = Modal(cityZips, "cbsa_code");
        }
        ctx.Note($"{cities.Rows.Count(c => c.D("land_area_sq_mi") != null)} cities have a land area");
    }

    private static double? Density(int? population, double? landSqMi)
        => population is > 0 && landSqMi is > 0 ? Math.Round(population.Value / landSqMi.Value, 1) : null;

    private static string? Modal(List<Row> rows, string column)
        => rows.Where(r => r.S(column) != null)
               .GroupBy(r => r.S(column)!)
               .OrderByDescending(g => g.Sum(r => (double)(r.I("population") ?? 0)))
               .ThenByDescending(g => g.Count())
               .ThenBy(g => g.Key, StringComparer.Ordinal)
               .Select(g => g.Key).FirstOrDefault();
}
