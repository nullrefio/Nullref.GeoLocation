using Nullref.Geolocation.DataBuilder.Infrastructure;

namespace Nullref.Geolocation.DataBuilder.Stages;

/// <summary>Phase 5 gates. Both sources are optional, so these report instead of failing when a source was skipped.</summary>
public sealed class Phase5GateStage : IStage
{
    public string Name => "phase 5 gates";
    public int Phase => 5;

    public Task RunAsync(BuildContext ctx)
    {
        var withWiki = ctx.Table("city").Rows.Count(c => c.S("wikidata_id") != null);
        var matched = ctx.Table("city").Rows.Count(c => c.S("place_geoid") != null);
        ctx.Note($"{withWiki} of {matched} Census-matched cities have a Wikidata item");
        if (withWiki > 0)
            ctx.Gate(withWiki >= matched * 0.5, $">= 50% of matched cities have a Wikidata item ({withWiki}/{matched})");

        var rated = ctx.Table("county").Rows.Count(c => c.S("nri_risk_rating") != null);
        if (rated > 0)
            ctx.Gate(rated >= ctx.Table("county").Rows.Count * 0.95, $">= 95% of counties have an NRI rating ({rated})");
        return Task.CompletedTask;
    }
}
