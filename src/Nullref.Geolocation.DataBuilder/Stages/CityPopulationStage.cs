using Nullref.Geolocation.DataBuilder.Infrastructure;

namespace Nullref.Geolocation.DataBuilder.Stages;

/// <summary>One Census place / county subdivision a postal city name can be matched to.</summary>
public sealed record PlaceCandidate(string State, string Geoid, string CensusName, string Type, int Tier, int SubTier, int Population, int Year, string Source, double? Lat, double? Lon);

/// <summary>
/// Phase 1.3: city population is the population of the Census place the postal city name matches
/// (Vintage 2025 estimates for incorporated places, consolidated cities and county subdivisions; ACS 5-year for
/// CDPs; NYC boroughs from county estimates). The old sum-of-ZIPs figure is kept as postal_area_population.
/// </summary>
public sealed class CityPopulationStage : IStage
{
    public string Name => "city population (Census places)";
    public int Phase => 1;

    private const double MaxMiles = 50;

    private static readonly (string Name, string County)[] NycBoroughs =
    [
        ("brooklyn", "36047"), ("manhattan", "36061"), ("queens", "36081"), ("bronx", "36005"), ("staten island", "36085"),
    ];

    public async Task RunAsync(BuildContext ctx)
    {
        var estYear = CensusApi.EndYear(ctx.Sources["popest-places"].Vintage);
        var acsYear = CensusApi.EndYear(ctx.Sources["acs5"].Vintage);

        var gazPlaces = (await Gazetteer.LoadAsync(ctx, "gazetteer-place")).ToDictionary(g => g.Geoid, g => g, StringComparer.Ordinal);
        var gazSubs = (await Gazetteer.LoadAsync(ctx, "gazetteer-cousubs")).ToDictionary(g => g.Geoid, g => g, StringComparer.Ordinal);
        ctx.Items["gaz.place"] = gazPlaces;
        ctx.Items["gaz.cousubs"] = gazSubs;

        var candidates = new List<PlaceCandidate>();
        var subEstPath = await ctx.Downloader.GetFileAsync(ctx.Sources["popest-places"].Url, "popest/sub-est2025.csv");
        var estCol = "POPESTIMATE" + estYear;
        var placeGeoids = new HashSet<string>();
        foreach (var r in Csv.ReadDictsFile(subEstPath, ',', Csv.Latin1))
        {
            var lev = r["SUMLEV"].Trim().TrimStart('0');
            if (lev is not ("162" or "170" or "172" or "61")) continue;
            if (!FipsCodes.ByFips.TryGetValue(r["STATE"].Trim().PadLeft(2, '0'), out var abbr)) continue;
            if (!int.TryParse(r[estCol], out var pop)) continue;

            var st = r["STATE"].Trim().PadLeft(2, '0');
            string geoid;
            int tier, sub;
            switch (lev)
            {
                case "162": geoid = st + r["PLACE"].Trim().PadLeft(5, '0'); tier = 1; sub = 0; placeGeoids.Add(geoid); break;
                case "172": geoid = st + r["PLACE"].Trim().PadLeft(5, '0'); tier = 2; sub = 0; placeGeoids.Add(geoid); break;
                case "170": geoid = st + r["CONCIT"].Trim().PadLeft(5, '0'); tier = 2; sub = 1; break;
                default: geoid = st + r["COUNTY"].Trim().PadLeft(3, '0') + r["COUSUB"].Trim().PadLeft(5, '0'); tier = 3; sub = 0; break;
            }
            var name = r["NAME"].Trim();
            GazRecord? gaz = tier == 3 ? gazSubs.GetValueOrDefault(geoid) : gazPlaces.GetValueOrDefault(geoid);
            candidates.Add(new PlaceCandidate(abbr, geoid, name, PlaceNames.PlaceType(name, tier == 3 ? "town" : "city"), tier, sub, pop, estYear, "popest-v2025", gaz?.Lat, gaz?.Lon));
        }
        ctx.Log($"  Vintage {estYear} places/subdivisions: {candidates.Count}");

        // CDPs and anything else not in the annual estimates: ACS place-level population.
        var acsPlaces = await new CensusApi(ctx).QueryAsync("acs5", "NAME,B01003_001E", "place:*", "state:*", "acs5-place-population.json");
        var cdp = 0;
        foreach (var r in acsPlaces)
        {
            var st = r["state"]!.PadLeft(2, '0');
            var geoid = st + r["place"]!.PadLeft(5, '0');
            if (placeGeoids.Contains(geoid)) continue;
            if (!FipsCodes.ByFips.TryGetValue(st, out var abbr)) continue;
            var pop = CensusApi.Estimate(r["B01003_001E"]);
            if (pop == null) continue;
            var name = r["NAME"]!;
            var comma = name.LastIndexOf(", ", StringComparison.Ordinal);
            if (comma > 0) name = name[..comma];
            var gaz = gazPlaces.GetValueOrDefault(geoid);
            candidates.Add(new PlaceCandidate(abbr, geoid, name, PlaceNames.PlaceType(name, "CDP"), 4, 0, pop.Value, acsYear, $"acs5-{acsYear}", gaz?.Lat, gaz?.Lon));
            cdp++;
        }
        ctx.Log($"  ACS places not in the estimates (CDPs): {cdp}");

        // NYC boroughs are not county subdivisions in the estimates; they are the five counties.
        var countyPath = await ctx.Downloader.GetFileAsync(ctx.Sources["popest-counties"].Url, "popest/co-est2025-alldata.csv");
        var countyPop = new Dictionary<string, int>();
        foreach (var r in Csv.ReadDictsFile(countyPath, ',', Csv.Latin1))
            if (r.TryGetValue("SUMLEV", out var lev) && lev.Trim().TrimStart('0') == "50" &&
                int.TryParse(r[estCol], out var p))
                countyPop[r["STATE"].Trim().PadLeft(2, '0') + r["COUNTY"].Trim().PadLeft(3, '0')] = p;
        foreach (var (borough, county) in NycBoroughs)
            if (countyPop.TryGetValue(county, out var p))
                candidates.Add(new PlaceCandidate("NY", county, borough, "borough", 3, 1, p, estYear, "popest-v2025", null, null));
        ctx.Items["popest.counties"] = countyPop;

        var index = candidates
            .SelectMany(c => (c.Type == "borough" ? new[] { PlaceNames.Normalize(c.CensusName) } : PlaceNames.Keys(c.CensusName).ToArray()).Distinct().Select(k => (Key: (c.State, k), Candidate: c)))
            .ToLookup(x => x.Key, x => x.Candidate);
        ctx.Items["places.index"] = index;
        ctx.Items["places.candidates"] = candidates;

        // --- match every postal city ---
        var zips = ctx.Table("zip");
        var cities = ctx.Table("city");
        cities.UsesSource(ctx.Sources, "popest-places", "popest-counties", "acs5", "gazetteer-place", "gazetteer-cousubs");

        var zipsByCity = zips.Rows.GroupBy(z => (Text.Fold(z.S("city")!), z.S("state")!)).ToDictionary(g => g.Key, g => g.ToList());
        int matched = 0;
        var unmatched = new List<(string City, string State, int PostalPop)>();

        foreach (var city in cities.Rows)
        {
            var name = city.S("name")!;
            var state = city.S("state")!;
            zipsByCity.TryGetValue((Text.Fold(name), state), out var cityZips);
            cityZips ??= [];

            // postal-area population = sum of ZCTA populations of the ZIPs using this postal city name
            var zctaPops = cityZips.Where(z => z.S("zcta") != null && z.I("population") != null).Select(z => z.I("population")!.Value).ToList();
            var postalPop = zctaPops.Count > 0 ? zctaPops.Sum() : (int?)null;
            city["postal_area_population"] = postalPop;
            city["population"] = null;

            var pick = Match(PlaceNames.PostalKey(name), state, index, cityZips);
            if (pick == null)
            {
                unmatched.Add((name, state, postalPop ?? 0));
                continue;
            }
            matched++;
            city["population"] = pick.Population;
            city["population_year"] = pick.Year;
            city["population_source"] = pick.Source;
            city["place_geoid"] = pick.Geoid;
            city["place_type"] = pick.Type;
        }

        var report = Path.Combine(ctx.Paths.Seed, "unmatched-cities.txt");
        File.WriteAllLines(report, unmatched.OrderByDescending(u => u.PostalPop).Select(u => $"{u.City}, {u.State}\t{u.PostalPop}"));
        ctx.Note($"{matched} of {cities.Rows.Count} postal cities matched a Census place; {unmatched.Count} unmatched (list: {report})");
        ctx.Items["cities.unmatched"] = unmatched;
    }

    private static PlaceCandidate? Match(string key, string state, ILookup<(string, string), PlaceCandidate> index, List<Row> cityZips)
    {
        var options = index[(state, key)].Distinct().ToList();
        if (options.Count == 0) return null;

        var points = cityZips.Where(z => z.D("latitude") != null && z.D("longitude") != null)
            .Select(z => (Lat: z.D("latitude")!.Value, Lon: z.D("longitude")!.Value)).ToList();

        double Distance(PlaceCandidate c)
        {
            if (c.Lat == null || c.Lon == null || points.Count == 0) return 0; // unknown: accept, lowest priority tie-break
            return points.Min(p => GeoMath.Miles(p.Lat, p.Lon, c.Lat.Value, c.Lon.Value));
        }

        // Candidates near the city's ZIPs, best tier first (incorporated place, consolidated city, subdivision, CDP);
        // within a tier the nearest to the city's ZIP centroids wins.
        return options
            .Select(c => (Candidate: c, Distance: Distance(c)))
            .Where(x => x.Distance <= MaxMiles)
            .OrderBy(x => x.Candidate.Tier).ThenBy(x => x.Candidate.SubTier).ThenBy(x => x.Distance)
            .Select(x => x.Candidate)
            .FirstOrDefault();
    }
}
