using ClosedXML.Excel;
using Nullref.Geolocation.DataBuilder.Infrastructure;

namespace Nullref.Geolocation.DataBuilder.Stages;

/// <summary>
/// Phase 2.2: the county and CBSA tables (names from the Gazetteer and the OMB delineation file, populations from the
/// Vintage 2025 estimates), zip_county rows, and state land area + capital.
/// </summary>
public sealed class CountyMetroStage : IStage
{
    public string Name => "counties, metro areas, zip_county";
    public int Phase => 2;

    private static readonly Dictionary<string, string> Capitals = new()
    {
        ["AL"] = "Montgomery", ["AK"] = "Juneau", ["AZ"] = "Phoenix", ["AR"] = "Little Rock", ["CA"] = "Sacramento",
        ["CO"] = "Denver", ["CT"] = "Hartford", ["DE"] = "Dover", ["DC"] = "Washington", ["FL"] = "Tallahassee",
        ["GA"] = "Atlanta", ["HI"] = "Honolulu", ["ID"] = "Boise", ["IL"] = "Springfield", ["IN"] = "Indianapolis",
        ["IA"] = "Des Moines", ["KS"] = "Topeka", ["KY"] = "Frankfort", ["LA"] = "Baton Rouge", ["ME"] = "Augusta",
        ["MD"] = "Annapolis", ["MA"] = "Boston", ["MI"] = "Lansing", ["MN"] = "Saint Paul", ["MS"] = "Jackson",
        ["MO"] = "Jefferson City", ["MT"] = "Helena", ["NE"] = "Lincoln", ["NV"] = "Carson City", ["NH"] = "Concord",
        ["NJ"] = "Trenton", ["NM"] = "Santa Fe", ["NY"] = "Albany", ["NC"] = "Raleigh", ["ND"] = "Bismarck",
        ["OH"] = "Columbus", ["OK"] = "Oklahoma City", ["OR"] = "Salem", ["PA"] = "Harrisburg", ["RI"] = "Providence",
        ["SC"] = "Columbia", ["SD"] = "Pierre", ["TN"] = "Nashville", ["TX"] = "Austin", ["UT"] = "Salt Lake City",
        ["VT"] = "Montpelier", ["VA"] = "Richmond", ["WA"] = "Olympia", ["WV"] = "Charleston", ["WI"] = "Madison",
        ["WY"] = "Cheyenne", ["PR"] = "San Juan", ["GU"] = "Hagatna", ["VI"] = "Charlotte Amalie",
        ["AS"] = "Pago Pago", ["MP"] = "Saipan",
    };

    public async Task RunAsync(BuildContext ctx)
    {
        var year = CensusApi.EndYear(ctx.Sources["popest-counties"].Vintage);
        var popCol = "POPESTIMATE" + year;

        // --- counties: Gazetteer + Vintage estimates ---
        var gaz = await Gazetteer.LoadAsync(ctx, "gazetteer-counties");
        ctx.Items["gaz.counties"] = gaz.ToDictionary(g => g.Geoid, g => g);

        var countyPath = await ctx.Downloader.GetFileAsync(ctx.Sources["popest-counties"].Url, "popest/co-est2025-alldata.csv");
        var countyPop = new Dictionary<string, int>();
        foreach (var r in Csv.ReadDictsFile(countyPath, ',', Csv.Latin1))
            if (r.TryGetValue("SUMLEV", out var lev) && lev.Trim().TrimStart('0') == "50" && int.TryParse(r[popCol], out var p))
                countyPop[r["STATE"].Trim().PadLeft(2, '0') + r["COUNTY"].Trim().PadLeft(3, '0')] = p;

        // --- CBSA delineation (xlsx) ---
        var delinPath = await ctx.Downloader.GetFileAsync(ctx.Sources["cbsa-delineation"].Url, "omb/list1_2023.xlsx");
        var (cbsas, countyToCbsa) = ReadDelineation(delinPath);

        // --- CBSA populations ---
        var cbsaPath = await ctx.Downloader.GetFileAsync(ctx.Sources["popest-cbsa"].Url, "popest/cbsa-est2025-alldata.csv");
        var cbsaPop = new Dictionary<string, int>();
        foreach (var r in Csv.ReadDictsFile(cbsaPath, ',', Csv.Latin1))
            if (r.TryGetValue("LSAD", out var lsad) && lsad.Contains("Statistical Area", StringComparison.OrdinalIgnoreCase) &&
                int.TryParse(r[popCol], out var p))
                cbsaPop[r["CBSA"].Trim().PadLeft(5, '0')] = p;

        var counties = Schema.County();
        counties.UsesSource(ctx.Sources, "gazetteer-counties", "popest-counties", "cbsa-delineation");
        foreach (var g in gaz.OrderBy(g => g.Geoid, StringComparer.Ordinal))
        {
            var r = counties.Add();
            r["fips"] = g.Geoid;
            r["name"] = g.Name;
            r["state"] = g.State;
            if (countyPop.TryGetValue(g.Geoid, out var p)) { r["population"] = p; r["population_year"] = year; }
            r["land_area_sq_mi"] = g.LandSqMi;
            r["water_area_sq_mi"] = g.WaterSqMi;
            r["latitude"] = g.Lat;
            r["longitude"] = g.Lon;
            if (countyToCbsa.TryGetValue(g.Geoid, out var cbsa)) r["cbsa_code"] = cbsa;
        }
        ctx.Tables["county"] = counties;

        var cbsaTable = Schema.Cbsa();
        cbsaTable.UsesSource(ctx.Sources, "cbsa-delineation", "popest-cbsa");
        foreach (var c in cbsas.Values.OrderBy(c => c.Code, StringComparer.Ordinal))
        {
            var r = cbsaTable.Add();
            r["code"] = c.Code;
            r["title"] = c.Title;
            r["type"] = c.Type;
            r["csa_code"] = c.CsaCode;
            r["csa_title"] = c.CsaTitle;
            if (cbsaPop.TryGetValue(c.Code, out var p)) { r["population"] = p; r["population_year"] = year; }
        }
        ctx.Tables["cbsa"] = cbsaTable;

        // --- zip_county ---
        var known = counties.Rows.Select(r => r.S("fips")!).ToHashSet();
        var zipCounty = Schema.ZipCounty();
        zipCounty.UsesSource(ctx.Sources, "hud-usps");
        var dropped = 0;
        var byZip = (Dictionary<string, List<HudRow>>)ctx.Items["hud.zipcounty"];
        foreach (var (zip, rows) in byZip.OrderBy(k => k.Key, StringComparer.Ordinal))
            foreach (var h in rows.OrderBy(r => r.CountyOrOther, StringComparer.Ordinal))
            {
                var fips = h.CountyOrOther!.PadLeft(5, '0');
                if (!known.Contains(fips)) { dropped++; continue; }
                var r = zipCounty.Add();
                r["zip"] = zip;
                r["county_fips"] = fips;
                r["res_ratio"] = h.Res;
                r["bus_ratio"] = h.Bus;
                r["oth_ratio"] = h.Oth;
                r["tot_ratio"] = h.Tot;
            }
        ctx.Tables["zip_county"] = zipCounty;
        if (dropped > 0) ctx.Note($"{dropped} HUD ZIP-county rows reference a county FIPS that is not in the Gazetteer (e.g. Connecticut's old counties) and were dropped");

        // Primary county / metro must exist in the tables too.
        foreach (var z in ctx.Table("zip").Rows)
        {
            if (z.S("county_fips") is { } cf && !known.Contains(cf)) z["county_fips"] = null;
            if (z.S("cbsa_code") is { } cb && !cbsas.ContainsKey(cb)) z["cbsa_code"] = null;
        }

        // ZIPs HUD does not list (PO-box and unique ZIPs) inherit the county and metro area of the ZCTA their point
        // falls in, so every ZIP resolves to a county.
        var zipIndex = ctx.Table("zip").IndexBy("name");
        var inherited = 0;
        foreach (var z in ctx.Table("zip").Rows.Where(z => z.S("county_fips") == null && z.S("parent_zcta") != null))
        {
            if (!zipIndex.TryGetValue(z.S("parent_zcta")!, out var parent) || parent.S("county_fips") is not { } pc) continue;
            z["county_fips"] = pc;
            if (z.S("cbsa_code") == null && parent.S("cbsa_code") is { } pb) z["cbsa_code"] = pb;
            inherited++;
        }
        if (inherited > 0) ctx.Note($"{inherited} ZIPs with no HUD county inherit the county of their parent ZCTA");

        // --- states: land area + capital ---
        foreach (var s in ctx.Table("state").Rows)
        {
            var abbr = s.S("abbr")!;
            var area = counties.Rows.Where(c => c.S("state") == abbr).Sum(c => c.D("land_area_sq_mi") ?? 0);
            if (area > 0) s["land_area_sq_mi"] = Math.Round(area, 3);
            if (Capitals.TryGetValue(abbr, out var cap)) s["capital_city"] = cap;
        }
        ctx.Table("state").UsesSource(ctx.Sources, "gazetteer-counties");
        ctx.Note($"{counties.Rows.Count} counties, {cbsaTable.Rows.Count} metro/micro areas, {zipCounty.Rows.Count} zip_county rows");
    }

    private sealed record CbsaInfo(string Code, string Title, string Type, string? CsaCode, string? CsaTitle);

    private static (Dictionary<string, CbsaInfo> Cbsas, Dictionary<string, string> CountyToCbsa) ReadDelineation(string path)
    {
        using var wb = new XLWorkbook(path);
        var ws = wb.Worksheets.First();
        var rows = ws.RowsUsed().ToList();
        var headerRow = rows.First(r => r.Cells().Any(c => c.GetString().Trim() == "CBSA Code"));
        var cols = headerRow.Cells().ToDictionary(c => c.GetString().Trim(), c => c.Address.ColumnNumber);
        int Col(string name) => cols.TryGetValue(name, out var n) ? n : throw new InvalidDataException($"Delineation file has no '{name}' column.");
        int cCode = Col("CBSA Code"), cTitle = Col("CBSA Title"), cType = Col("Metropolitan/Micropolitan Statistical Area"),
            cCsaCode = cols.GetValueOrDefault("CSA Code"), cCsaTitle = cols.GetValueOrDefault("CSA Title"),
            cState = Col("FIPS State Code"), cCounty = Col("FIPS County Code");

        var cbsas = new Dictionary<string, CbsaInfo>();
        var countyToCbsa = new Dictionary<string, string>();
        foreach (var r in rows.Where(r => r.RowNumber() > headerRow.RowNumber()))
        {
            var code = r.Cell(cCode).GetString().Trim();
            if (code.Length != 5 || !code.All(char.IsDigit)) continue; // footer notes
            var st = r.Cell(cState).GetString().Trim().PadLeft(2, '0');
            var co = r.Cell(cCounty).GetString().Trim().PadLeft(3, '0');
            string? Opt(int c) => c == 0 ? null : (r.Cell(c).GetString().Trim() is { Length: > 0 } v ? v : null);
            cbsas.TryAdd(code, new CbsaInfo(code, r.Cell(cTitle).GetString().Trim(),
                r.Cell(cType).GetString().Contains("Metropolitan", StringComparison.OrdinalIgnoreCase) ? "metro" : "micro",
                Opt(cCsaCode), Opt(cCsaTitle)));
            countyToCbsa[st + co] = code;
        }
        return (cbsas, countyToCbsa);
    }
}
