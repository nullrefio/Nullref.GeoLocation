using Nullref.Geolocation.DataBuilder.Infrastructure;

namespace Nullref.Geolocation.DataBuilder.Stages;

/// <summary>Phase 1.4: state FIPS code and Vintage 2025 population estimate.</summary>
public sealed class StatePopulationStage : IStage
{
    public string Name => "state population (Vintage 2025)";
    public int Phase => 1;

    public async Task RunAsync(BuildContext ctx)
    {
        var src = ctx.Sources["popest-states"];
        var path = await ctx.Downloader.GetFileAsync(src.Url, "popest/NST-EST2025-ALLDATA.csv");
        var year = CensusApi.EndYear(src.Vintage);
        var column = "POPESTIMATE" + year;

        var byFips = new Dictionary<string, int>();
        foreach (var r in Csv.ReadDictsFile(path, ',', Csv.Latin1))
        {
            if (!r.TryGetValue("SUMLEV", out var lev) || lev.Trim().TrimStart('0') != "40") continue;
            if (r.TryGetValue("STATE", out var st) && r.TryGetValue(column, out var pop) && int.TryParse(pop, out var p))
                byFips[st.Trim().PadLeft(2, '0')] = p;
        }
        ctx.Items["popest.states"] = byFips;

        var states = ctx.Table("state");
        states.UsesSource(ctx.Sources, "popest-states");
        foreach (var s in states.Rows)
        {
            if (!FipsCodes.ByAbbr.TryGetValue(s.S("abbr")!, out var fips)) continue;
            s["fips"] = fips;
            if (byFips.TryGetValue(fips, out var p))
            {
                s["population"] = p;
                s["population_year"] = year;
            }
        }
        ctx.Note($"{byFips.Count} state populations loaded");
    }
}
