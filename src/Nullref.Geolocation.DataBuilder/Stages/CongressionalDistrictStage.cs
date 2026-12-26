using Nullref.Geolocation.DataBuilder.Infrastructure;

namespace Nullref.Geolocation.DataBuilder.Stages;

/// <summary>
/// Phase 3.5: congressional district per ZIP from the HUD zip-cd crosswalk (decision 4: use whatever HUD publishes).
/// The Congress number HUD's current quarter reflects is not in the response, so it defaults to 119 and can be
/// overridden with HUD_CONGRESS; set it to 120 once HUD switches.
/// </summary>
public sealed class CongressionalDistrictStage : IStage
{
    public string Name => "congressional districts (HUD)";
    public int Phase => 3;

    public async Task RunAsync(BuildContext ctx)
    {
        var congress = int.TryParse(Environment.GetEnvironmentVariable("HUD_CONGRESS"), out var c) ? c : 119;
        var rows = await new HudApi(ctx).GetAsync(5);

        var zips = ctx.Table("zip");
        zips.UsesSource(ctx.Sources, "hud-usps");
        var index = zips.IndexBy("name");

        var table = Schema.ZipCongressionalDistrict();
        table.UsesSource(ctx.Sources, "hud-usps");
        var perZip = new Dictionary<string, List<(string District, HudRow Row)>>();
        var skipped = 0;
        foreach (var r in rows.Where(r => r.CountyOrOther != null && index.ContainsKey(r.Zip)))
        {
            var district = Label(r.CountyOrOther!);
            if (district == null) { skipped++; continue; }
            if (!perZip.TryGetValue(r.Zip, out var list)) perZip[r.Zip] = list = [];
            list.Add((district, r));
        }

        foreach (var (zip, list) in perZip.OrderBy(k => k.Key, StringComparer.Ordinal))
        {
            // The same district can appear twice if HUD lists it for two counties: merge by summing ratios.
            var merged = list.GroupBy(x => x.District).Select(g => (District: g.Key, Res: Math.Min(1, g.Sum(x => x.Row.Res)), Tot: Math.Min(1, g.Sum(x => x.Row.Tot))))
                .OrderByDescending(x => x.Res).ThenByDescending(x => x.Tot).ThenBy(x => x.District, StringComparer.Ordinal).ToList();
            foreach (var m in merged.OrderBy(m => m.District, StringComparer.Ordinal))
            {
                var r = table.Add();
                r["zip"] = zip;
                r["district"] = m.District;
                r["congress"] = congress;
                r["res_ratio"] = m.Res;
                r["tot_ratio"] = m.Tot;
            }
            index[zip]["congressional_district"] = merged[0].District;
            index[zip]["congress"] = congress;
        }
        // ZIPs HUD does not list inherit the district of their parent ZCTA (flagged by having no zip_congressional_district row).
        var inherited = 0;
        foreach (var z in index.Values.Where(z => z.S("congressional_district") == null && z.S("parent_zcta") != null))
        {
            if (!index.TryGetValue(z.S("parent_zcta")!, out var parent) || parent.S("congressional_district") is not { } pd) continue;
            z["congressional_district"] = pd;
            z["congress"] = congress;
            inherited++;
        }
        if (inherited > 0) ctx.Note($"{inherited} ZIPs with no HUD district inherit the district of their parent ZCTA");
        ctx.Tables["zip_congressional_district"] = table;
        ctx.Note($"{perZip.Count} ZIPs have a congressional district (Congress {congress}); {skipped} HUD rows with an unreadable district code skipped");
    }

    /// <summary>HUD codes districts as state FIPS + 2-digit district ("4807" = TX-07, "0200" = Alaska at-large).</summary>
    private static string? Label(string code)
    {
        code = code.Trim();
        if (code.Length != 4 || !code.All(char.IsDigit)) return null;
        if (!FipsCodes.ByFips.TryGetValue(code[..2], out var abbr)) return null;
        var d = code[2..];
        return d switch
        {
            "00" => $"{abbr}-AL",
            "98" => $"{abbr}-DEL", // non-voting delegate (DC, territories)
            _ => $"{abbr}-{d}",
        };
    }
}
