using System.Collections.Concurrent;
using Microsoft.EntityFrameworkCore;
using Nullref.Geolocation.DataStorage;
using Nullref.Geolocation.DataStorage.Entity;
using Nullref.Geolocation.LocationService.Models;

namespace Nullref.Geolocation.LocationService;

public interface IGeoLocationService
{
    /// <summary>Resolve a location from a free-form term (ZIP, "city, state", or partial text).</summary>
    ZipInfo? GetZip(string term);

    /// <summary>Resolve the ZIP nearest to a coordinate. When <paramref name="isExact"/> is true only an exact coordinate match is returned.</summary>
    ZipInfo? GetZipFromCoordinates(double latitude, double longitude, bool isExact = true);

    /// <summary>Resolve a ZIP from an explicit city and state (state may be a name or two-letter abbreviation).</summary>
    ZipInfo? GetZipFromCityState(string city, string state);

    /// <summary>True when the supplied value resolves to a known location.</summary>
    bool IsZipValid(string zipCode);

    /// <summary>Look up a single state by name or abbreviation.</summary>
    StateInfo? GetStateInfo(string name);

    /// <summary>Return all states.</summary>
    List<StateInfo> GetStateList();

    /// <summary>Return formatted "City, State Zip" strings matching the term, ordered by population.</summary>
    List<string> GetLookup(string term);

    /// <summary>Return the ZIP codes within <paramref name="radiusMiles"/> of a coordinate, ordered by distance.</summary>
    List<ZipInfo> GetZipsInRadius(double latitude, double longitude, double radiusMiles);

    /// <summary>The simplified boundary of a ZIP's ZCTA as a GeoJSON Feature, or null when the ZIP has no boundary.</summary>
    string? GetZipBoundaryGeoJson(string zipCode);

    /// <summary>Look up a county by its 5-digit state + county FIPS code.</summary>
    CountyInfo? GetCounty(string fips);

    /// <summary>Return the counties of a state (name or abbreviation), ordered by name.</summary>
    List<CountyInfo> GetCounties(string state);

    /// <summary>Look up a metropolitan / micropolitan area (CBSA) by code, with its counties.</summary>
    MetroInfo? GetMetro(string cbsaCode);

    /// <summary>Return every county a ZIP touches, with the share of its addresses in each (largest first).</summary>
    List<ZipCountyInfo> GetZipCounties(string zipCode);

    /// <summary>ACS demographic profile of a ZIP's ZCTA (or its parent ZCTA for PO-box ZIPs), with state and national figures.</summary>
    AreaProfile? GetZipProfile(string zipCode);

    /// <summary>ACS demographic profile of a city (its Census place), with state and national figures.</summary>
    AreaProfile? GetCityProfile(string city, string state);

    /// <summary>ACS demographic profile of a county, with state and national figures.</summary>
    AreaProfile? GetCountyProfile(string fips);

    /// <summary>A city (Census place) with official population and Wikidata links, or null when the city is unknown.</summary>
    CityDetails? GetCityDetails(string city, string state);

    /// <summary>The upstream data sources behind the data, with the vintage loaded and the licence of each.</summary>
    List<SourceInfo> GetSources();
}

/// <summary>
/// Plain library re-implementation of the former WCF Lookup service.
/// Resolves city / state / ZIP values against the GeoLocation database.
/// </summary>
public class GeoLocationService : IGeoLocationService
{
    private readonly IDbContextFactory<GeoLocationDataContext> _contextFactory;
    private readonly ConcurrentDictionary<string, ZipInfo?> _cache = new();

    // The model's string columns use the nondeterministic "ci_collation" (case/accent insensitive).
    // PostgreSQL (before 18) rejects LIKE/ILIKE on nondeterministic collations, so substring searches
    // override the column to this deterministic collation and use ILIKE for case-insensitivity.
    // Equality (==) is unaffected and keeps using ci_collation.
    private const string DeterministicCollation = "default";

    /// <summary>Builds an ILIKE "contains" pattern, escaping LIKE wildcards in the user's text.</summary>
    private static string ContainsPattern(string term) =>
        "%" + term.Replace("\\", "\\\\").Replace("%", "\\%").Replace("_", "\\_") + "%";
    public GeoLocationService(IDbContextFactory<GeoLocationDataContext> contextFactory)
    {
        _contextFactory = contextFactory;
    }

    public ZipInfo? GetZip(string term)
    {
        if (string.IsNullOrEmpty(term))
            return null;

        if (_cache.TryGetValue(term, out var cached))
            return cached;

        var item = Lookup(term).FirstOrDefault();
        var retval = item?.ToZipInfo();
        if (retval != null)
        {
            using var context = _contextFactory.CreateDbContext();
            Enrich(context, [retval]);
        }
        _cache.TryAdd(term, retval);
        return retval;
    }

    public ZipInfo? GetZipFromCoordinates(double latitude, double longitude, bool isExact = true)
    {
        using var context = _contextFactory.CreateDbContext();

        var z = context.Zip.FirstOrDefault(x => x.Latitude == latitude && x.Longitude == longitude);
        var method = "exact";
        if (isExact && z == null) return null;

        if (z == null)
        {
            // 1. Point in polygon: the ZIP whose ZCTA boundary contains the point (a centroid can be nearer to the
            //    neighbouring ZIP, which is wrong close to a ZIP border).
            z = FindByPolygon(context, latitude, longitude);
            method = "polygon";
        }

        if (z == null)
        {
            // 2. No polygon (outside every ZCTA, or boundaries not loaded): let the database find the nearest ZIP.
            // GeoLocationDataContext.CalcDistance maps to the public.calc_distance SQL function, so the
            // ordering and TOP 1 are evaluated server-side rather than pulling every row into memory.
            z = context.Zip
                .Where(x => x.Latitude != null && x.Longitude != null)
                .OrderBy(x => GeoLocationDataContext.CalcDistance(latitude, longitude, x.Latitude!.Value, x.Longitude!.Value))
                .FirstOrDefault();
            method = "nearest";

            if (z == null) return null;
        }

        var info = z.ToZipInfo();
        info.MatchMethod = method;
        Enrich(context, [info]);
        return info;
    }

    private static Zip? FindByPolygon(GeoLocationDataContext context, double latitude, double longitude)
    {
        try
        {
            var point = new NetTopologySuite.Geometries.Point(longitude, latitude) { SRID = 4326 };
            var zcta = context.ZctaBoundary.Where(b => b.Geom.Contains(point)).Select(b => b.Zcta).FirstOrDefault();
            return zcta == null ? null : context.Zip.FirstOrDefault(x => x.Zcta == zcta);
        }
        catch (Npgsql.PostgresException)
        {
            // PostGIS or the boundary table is not there (older database): behave as before.
            return null;
        }
    }

    public string? GetZipBoundaryGeoJson(string zipCode)
    {
        if (string.IsNullOrWhiteSpace(zipCode)) return null;
        using var context = _contextFactory.CreateDbContext();

        var zcta = context.Zip.Where(x => x.Name == zipCode.Trim()).Select(x => x.Zcta).FirstOrDefault();
        if (zcta == null) return null;

        string? geometry;
        try
        {
            geometry = context.Database
                .SqlQuery<string>($"SELECT ST_AsGeoJSON(COALESCE(b.geom_simplified, b.geom), 5) AS \"Value\" FROM zcta_boundary b WHERE b.zcta = {zcta}")
                .FirstOrDefault();
        }
        catch (Npgsql.PostgresException)
        {
            return null;
        }
        if (geometry == null) return null;

        var zipJson = System.Text.Json.JsonSerializer.Serialize(zipCode.Trim());
        var zctaJson = System.Text.Json.JsonSerializer.Serialize(zcta);
        return "{\"type\":\"Feature\",\"properties\":{\"zip\":" + zipJson + ",\"zcta\":" + zctaJson + "},\"geometry\":" + geometry + "}";
    }

    public ZipInfo? GetZipFromCityState(string city, string state)
    {
        if (string.IsNullOrEmpty(state)) return null;

        using var context = _contextFactory.CreateDbContext();

        // If it is not an abbreviation then resolve the name to an abbreviation.
        if (state.Length != 2)
            state = context.State.Where(x => x.Name == state).Select(x => x.Abbr).FirstOrDefault() ?? state;

        var match = context.Zip.FirstOrDefault(x => x.City == city && x.State == state);
        var info = match?.ToZipInfo();
        if (info != null) Enrich(context, [info]);
        return info;
    }

    public bool IsZipValid(string zipCode) => GetZip(zipCode) != null;

    public StateInfo? GetStateInfo(string name)
    {
        if (string.IsNullOrEmpty(name))
            return null;

        using var context = _contextFactory.CreateDbContext();
        var state = context.State.FirstOrDefault(x => x.Name == name || x.Abbr == name);
        return state?.ToStateInfo(context.County.Count(c => c.State == state.Abbr));
    }

    public List<StateInfo> GetStateList()
    {
        using var context = _contextFactory.CreateDbContext();
        var counts = context.County.GroupBy(c => c.State).Select(g => new { State = g.Key, Count = g.Count() }).ToList()
            .ToDictionary(x => x.State, x => x.Count, StringComparer.OrdinalIgnoreCase);
        return context.State.ToList()
            .Select(x => x.ToStateInfo(counts.GetValueOrDefault(x.Abbr)))
            .ToList();
    }

    public List<string> GetLookup(string term)
        => Lookup(term).Select(x => $"{x.City}, {x.State} {x.Name}".Trim()).ToList();

    public List<ZipInfo> GetZipsInRadius(double latitude, double longitude, double radiusMiles)
    {
        using var context = _contextFactory.CreateDbContext();

        // GeoLocationDataContext.CalcDistance maps to the public.calc_distance SQL function, so the
        // filtering and ordering are evaluated server-side rather than pulling every row into memory.
        return context.Zip
            .Where(x => x.Latitude != null && x.Longitude != null)
            .Where(x => GeoLocationDataContext.CalcDistance(latitude, longitude, x.Latitude!.Value, x.Longitude!.Value) <= radiusMiles)
            .OrderBy(x => GeoLocationDataContext.CalcDistance(latitude, longitude, x.Latitude!.Value, x.Longitude!.Value))
            .ToList()
            .Select(x => x.ToZipInfo())
            .ToList()
            .Also(list => Enrich(context, list));
    }

    public CountyInfo? GetCounty(string fips)
    {
        if (string.IsNullOrWhiteSpace(fips)) return null;
        using var context = _contextFactory.CreateDbContext();
        var county = context.County.FirstOrDefault(x => x.Fips == fips.Trim());
        if (county == null) return null;
        var metro = county.CbsaCode == null ? null : context.Cbsa.Where(x => x.Code == county.CbsaCode).Select(x => x.Title).FirstOrDefault();
        var info = county.ToCountyInfo(metro);
        info.TopHazards = context.CountyHazard.Where(x => x.CountyFips == county.Fips)
            .OrderByDescending(x => x.RiskScore).ThenBy(x => x.Hazard)
            .Select(x => new CountyHazardInfo { Hazard = x.Hazard, RiskRating = x.RiskRating, RiskScore = x.RiskScore })
            .ToList();
        return info;
    }

    public List<CountyInfo> GetCounties(string state)
    {
        if (string.IsNullOrWhiteSpace(state)) return [];
        using var context = _contextFactory.CreateDbContext();

        // Accept a name or an abbreviation.
        var abbr = state.Length == 2
            ? state
            : context.State.Where(x => x.Name == state).Select(x => x.Abbr).FirstOrDefault() ?? state;

        var counties = context.County.Where(x => x.State == abbr).OrderBy(x => x.Name).ToList();
        var titles = MetroTitles(context, counties.Select(x => x.CbsaCode));
        return counties.Select(x => x.ToCountyInfo(x.CbsaCode != null ? titles.GetValueOrDefault(x.CbsaCode) : null)).ToList();
    }

    public MetroInfo? GetMetro(string cbsaCode)
    {
        if (string.IsNullOrWhiteSpace(cbsaCode)) return null;
        using var context = _contextFactory.CreateDbContext();
        var cbsa = context.Cbsa.FirstOrDefault(x => x.Code == cbsaCode.Trim());
        if (cbsa == null) return null;

        return new MetroInfo
        {
            Id = cbsa.CbsaId,
            Code = cbsa.Code,
            Title = cbsa.Title,
            Type = cbsa.Type,
            CsaCode = cbsa.CsaCode,
            CsaTitle = cbsa.CsaTitle,
            Population = cbsa.Population,
            PopulationYear = cbsa.PopulationYear,
            Counties = context.County.Where(x => x.CbsaCode == cbsa.Code).OrderBy(x => x.Name).ToList()
                .Select(x => x.ToCountyInfo(cbsa.Title)).ToList(),
        };
    }

    public List<SourceInfo> GetSources()
    {
        using var context = _contextFactory.CreateDbContext();
        var versions = context.DatasetVersion.AsNoTracking().OrderBy(x => x.Dataset).ToList();
        var result = new Dictionary<string, SourceInfo>(StringComparer.OrdinalIgnoreCase);
        foreach (var version in versions)
        {
            Dictionary<string, string>? vintages = null;
            if (!string.IsNullOrWhiteSpace(version.SourceVintages))
            {
                try { vintages = System.Text.Json.JsonSerializer.Deserialize<Dictionary<string, string>>(version.SourceVintages); }
                catch (System.Text.Json.JsonException) { /* an unreadable vintage list just omits the sources */ }
            }
            foreach (var (id, vintage) in vintages ?? [])
            {
                if (!result.TryGetValue(id, out var info))
                {
                    SourceCatalog.Entries.TryGetValue(id, out var entry);
                    result[id] = info = new SourceInfo
                    {
                        Id = id,
                        Name = entry?.Name ?? id,
                        Url = entry?.Url,
                        License = entry?.License,
                        Attribution = entry?.Attribution,
                        Vintage = vintage,
                    };
                }
                info.Datasets.Add(version.Dataset);
                var loadedAt = version.LoadedAt.EnsureUtc().ToLocalDateTime();
                if (info.LoadedAt == null || loadedAt > info.LoadedAt) info.LoadedAt = loadedAt;
            }
        }
        return result.Values.OrderBy(x => x.Name, StringComparer.OrdinalIgnoreCase).ToList();
    }

    public CityDetails? GetCityDetails(string city, string state)
    {
        if (string.IsNullOrWhiteSpace(city) || string.IsNullOrWhiteSpace(state)) return null;
        using var context = _contextFactory.CreateDbContext();
        var abbr = state.Trim().Length == 2
            ? state.Trim()
            : context.State.Where(x => x.Name == state.Trim()).Select(x => x.Abbr).FirstOrDefault() ?? state.Trim();
        var c = context.City.FirstOrDefault(x => x.Name == city.Trim() && x.State == abbr);
        if (c == null) return null;
        var county = c.CountyFips == null ? null : context.County.Where(x => x.Fips == c.CountyFips).Select(x => x.Name).FirstOrDefault();
        var metro = c.CbsaCode == null ? null : context.Cbsa.Where(x => x.Code == c.CbsaCode).Select(x => x.Title).FirstOrDefault();
        return new CityDetails
        {
            Name = c.Name,
            State = c.State,
            Population = c.Population,
            PopulationYear = c.PopulationYear,
            PopulationSource = c.PopulationSource,
            PlaceType = c.PlaceType,
            LandAreaSqMi = c.LandAreaSqMi,
            Density = c.DensityPerSqMi,
            Latitude = c.Latitude,
            Longitude = c.Longitude,
            CountyFips = c.CountyFips,
            County = county,
            Metro = metro,
            TimeZone = c.TimeZone,
            ElevationFt = c.ElevationFt,
            Description = c.Description,
            WikidataId = c.WikidataId,
            WikipediaUrl = c.WikipediaUrl,
            Website = c.Website,
            IsCountySeat = c.IsCountySeat,
        };
    }

    public AreaProfile? GetZipProfile(string zipCode)
    {
        if (string.IsNullOrWhiteSpace(zipCode)) return null;
        using var context = _contextFactory.CreateDbContext();
        var zip = context.Zip.FirstOrDefault(x => x.Name == zipCode.Trim());
        var zcta = zip?.Zcta ?? zip?.ParentZcta;
        if (zip == null || zcta == null) return null;
        var row = context.ZctaProfile.FirstOrDefault(x => x.Zcta == zcta);
        if (row == null) return null;
        return Compose(context, "zcta", zcta, zip.Name, zip.State, row);
    }

    public AreaProfile? GetCityProfile(string city, string state)
    {
        if (string.IsNullOrWhiteSpace(city) || string.IsNullOrWhiteSpace(state)) return null;
        using var context = _contextFactory.CreateDbContext();
        var abbr = state.Trim().Length == 2
            ? state.Trim()
            : context.State.Where(x => x.Name == state.Trim()).Select(x => x.Abbr).FirstOrDefault() ?? state.Trim();
        var place = context.City.FirstOrDefault(x => x.Name == city.Trim() && x.State == abbr);
        if (place?.PlaceGeoid == null) return null;
        var row = context.PlaceProfile.FirstOrDefault(x => x.PlaceGeoid == place.PlaceGeoid);
        if (row == null) return null;
        return Compose(context, "place", place.PlaceGeoid, place.Name, place.State, row);
    }

    public AreaProfile? GetCountyProfile(string fips)
    {
        if (string.IsNullOrWhiteSpace(fips)) return null;
        using var context = _contextFactory.CreateDbContext();
        var county = context.County.FirstOrDefault(x => x.Fips == fips.Trim());
        if (county == null) return null;
        var row = context.CountyProfile.FirstOrDefault(x => x.CountyFips == county.Fips);
        if (row == null) return null;
        return Compose(context, "county", county.Fips, county.Name, county.State, row);
    }

    private static AreaProfile Compose(GeoLocationDataContext context, string level, string key, string? name, string? state, ProfileBase row)
    {
        var abbrs = new[] { state ?? "", "US" };
        var comparisons = context.StateProfile.Where(x => abbrs.Contains(x.StateAbbr)).ToList();
        return new AreaProfile
        {
            Level = level,
            Key = key,
            Name = name,
            State = state,
            Profile = row.ToProfileInfo(),
            StateProfile = comparisons.FirstOrDefault(x => x.StateAbbr == state)?.ToProfileInfo(),
            National = comparisons.FirstOrDefault(x => x.StateAbbr == "US")?.ToProfileInfo(),
        };
    }

    public List<ZipCountyInfo> GetZipCounties(string zipCode)
    {
        if (string.IsNullOrWhiteSpace(zipCode)) return [];
        using var context = _contextFactory.CreateDbContext();
        var rows = context.ZipCounty.Where(x => x.Zip == zipCode.Trim()).ToList();
        var fips = rows.Select(x => x.CountyFips).ToList();
        var counties = context.County.Where(x => fips.Contains(x.Fips)).ToList().ToDictionary(x => x.Fips, x => x);
        return rows
            .OrderByDescending(x => x.ResRatio).ThenByDescending(x => x.TotRatio)
            .Select(x => new ZipCountyInfo
            {
                CountyFips = x.CountyFips,
                County = counties.GetValueOrDefault(x.CountyFips)?.Name,
                State = counties.GetValueOrDefault(x.CountyFips)?.State,
                ResRatio = x.ResRatio,
                BusRatio = x.BusRatio,
                OthRatio = x.OthRatio,
                TotRatio = x.TotRatio,
            })
            .ToList();
    }

    /// <summary>Fills in the county name and metro title (which live in their own tables) on a batch of ZIPs.</summary>
    private static void Enrich(GeoLocationDataContext context, IList<ZipInfo> infos)
    {
        var fips = infos.Select(x => x.CountyFips).Where(x => x != null).Distinct().ToList();
        var counties = fips.Count == 0
            ? new Dictionary<string, string>()
            : context.County.Where(x => fips.Contains(x.Fips)).Select(x => new { x.Fips, x.Name }).ToList()
                .ToDictionary(x => x.Fips, x => x.Name);
        var metros = MetroTitles(context, infos.Select(x => x.CbsaCode));

        foreach (var info in infos)
        {
            if (info.CountyFips != null && counties.TryGetValue(info.CountyFips, out var county)) info.County = county;
            if (info.CbsaCode != null && metros.TryGetValue(info.CbsaCode, out var metro)) info.Metro = metro;
        }
    }

    private static Dictionary<string, string> MetroTitles(GeoLocationDataContext context, IEnumerable<string?> codes)
    {
        var distinct = codes.Where(x => x != null).Select(x => x!).Distinct().ToList();
        if (distinct.Count == 0) return new Dictionary<string, string>();
        return context.Cbsa.Where(x => distinct.Contains(x.Code)).Select(x => new { x.Code, x.Title }).ToList()
            .ToDictionary(x => x.Code, x => x.Title);
    }

    // PostgreSQL sorts NULLs first for DESC, so every population ordering that runs in SQL first pushes
    // NULL populations (PO-box ZIPs, unmatched places) to the end: OrderBy(p == null).ThenByDescending(p).
    private List<Zip> Lookup(string term)
    {
        var retval = new List<Zip>();
        if (string.IsNullOrEmpty(term)) return retval;

        // Strip trailing comma in case the state has not been entered yet.
        term = term.TrimEnd(',');

        using var context = _contextFactory.CreateDbContext();

        // If numeric then assume it is a ZIP code.
        if (int.TryParse(term, out _))
        {
            // Exact match first (fast path).
            retval.AddRange(context.Zip
                .Where(x => x.Name == term)
                .OrderBy(x => x.Population == null)
                .ThenByDescending(x => x.Population)
                .ToList());

            // Fall back to a fuzzy match.
            if (retval.Count == 0)
            {
                var termPattern = ContainsPattern(term);
                retval.AddRange(context.Zip
                    .Where(x => EF.Functions.ILike(EF.Functions.Collate(x.Name, DeterministicCollation), termPattern))
                    .OrderBy(x => x.Population == null)
                    .ThenByDescending(x => x.Population)
                    .ToList());
            }

            return retval;
        }

        // If two comma-separated strings then assume "city, state".
        var arr = term.Split(',');
        if (arr.Length == 2)
        {
            var cityValue = arr[0].Trim();
            var stateValue = arr[1].Trim();
            var zipValue = string.Empty;
            var cityPattern = ContainsPattern(cityValue);
            var statePattern = ContainsPattern(stateValue);

            // If there is a numeric ZIP on the end then split it out too.
            var arr2 = stateValue.Split(' ');
            if (arr2.Length == 2 && arr2[1].ToInt32() > 0)
            {
                stateValue = arr2[0].Trim();
                zipValue = arr2[1].Trim();
            }

            // A ZIP can span cities so there may be multiple.
            var zipItems = context.Zip
                .Where(x => x.Name == zipValue)
                .ToList();

            Zip? singleZip = null;

            // If a ZIP was supplied but is not a single match, try to disambiguate by city.
            if (!string.IsNullOrEmpty(zipValue) && zipItems.Count > 1)
            {
                var byCity = zipItems.Where(x => x.City.ToLower() == cityValue.ToLower()).ToList();
                if (byCity.Count == 1)
                    singleZip = byCity.First();
            }

            if (singleZip == null && zipItems.Count == 1)
            {
                singleZip = zipItems.FirstOrDefault();
            }
            else if (singleZip == null) // Look for a specific city, state.
            {
                singleZip = context.Zip.FirstOrDefault(x => x.City == cityValue && x.State == stateValue)
                    ?? context.Zip.FirstOrDefault(x => EF.Functions.ILike(EF.Functions.Collate(x.City, DeterministicCollation), cityPattern) && x.State == stateValue);
            }

            if (singleZip != null)
                retval.Add(singleZip);

            // If nothing matched then look again, less specifically.
            if (retval.Count == 0)
            {
                var state = context.State.FirstOrDefault(x => EF.Functions.ILike(EF.Functions.Collate(x.Name, DeterministicCollation), statePattern) || x.Abbr == stateValue);
                if (state != null)
                {
                    stateValue = state.Abbr;
                    statePattern = ContainsPattern(stateValue);
                }

                // (city AND state) match OR (city AND ZIP) match, ordered by city population.
                var list = (from z in context.Zip
                            join c in context.City on new { z.City, z.State } equals new { City = c.Name!, State = c.State! } into q
                            from c in q.DefaultIfEmpty()
                            where (EF.Functions.ILike(EF.Functions.Collate(z.City, DeterministicCollation), cityPattern) && EF.Functions.ILike(EF.Functions.Collate(z.State, DeterministicCollation), statePattern)) ||
                                  (EF.Functions.ILike(EF.Functions.Collate(z.City, DeterministicCollation), cityPattern) && EF.Functions.ILike(EF.Functions.Collate(z.Name, DeterministicCollation), statePattern))
                            orderby c.Population == null, c.Population descending
                            select new { z, c })
                    .ToList()
                    .Select(x => new Zip
                    {
                        City = x.z.City,
                        State = x.z.State,
                        CityPopulation = x.c?.Population,
                        CountyFips = x.z.CountyFips,
                        CbsaCode = x.z.CbsaCode,
                        Latitude = x.z.Latitude,
                        Longitude = x.z.Longitude,
                    })
                    .Distinct(new ZipComparer())
                    .OrderByDescending(x => x.CityPopulation)
                    .Take(50)
                    .ToList();

                retval.AddRange(list);
            }
        }
        else
        {
            var termPattern = ContainsPattern(term);

            // Group by city/state, summing population, so ordering reflects overall city size.
            var list = (from z in context.Zip
                        join c in context.City on new { z.City, z.State } equals new { City = c.Name!, State = c.State! } into q
                        from c in q.DefaultIfEmpty()
                        where EF.Functions.ILike(EF.Functions.Collate(z.City, DeterministicCollation), termPattern) ||
                              EF.Functions.ILike(EF.Functions.Collate(z.Name, DeterministicCollation), termPattern) ||
                              EF.Functions.ILike(EF.Functions.Collate(z.State, DeterministicCollation), termPattern)
                        orderby c.Population == null, c.Population descending
                        select new { z, c })
                .ToList()
                .Select(x => new Zip
                {
                    City = x.z.City,
                    State = x.z.State,
                    CityPopulation = x.c?.Population,
                    CountyFips = x.z.CountyFips,
                    CbsaCode = x.z.CbsaCode,
                    Latitude = x.z.Latitude,
                    Longitude = x.z.Longitude,
                })
                .OrderByDescending(x => x.CityPopulation)
                .Distinct(new ZipComparer())
                .Take(50)
                .ToList();

            retval.AddRange(list);
        }

        return retval;
    }
}
