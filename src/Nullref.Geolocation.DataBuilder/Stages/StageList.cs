using Nullref.Geolocation.DataBuilder.Infrastructure;

namespace Nullref.Geolocation.DataBuilder.Stages;

public static class StageList
{
    /// <summary>All stages in execution order; each is skipped when its phase is above the build phase.</summary>
    public static IEnumerable<IStage> All()
    {
        yield return new BaseStage();
        // Phase 1: correct population
        yield return new HudCityStage();
        yield return new ZctaPopulationStage();
        yield return new ParentZctaStage();
        yield return new StatePopulationStage();
        yield return new CityPopulationStage();
        yield return new Phase1GateStage();
        // Phase 2: county, metro, area, density
        yield return new HudCrosswalkStage();
        yield return new CountyMetroStage();
        yield return new AreaDensityStage();
        yield return new Phase2GateStage();
        // Phase 3: time zone, elevation, congressional district (boundaries are loaded by the migrations job)
        yield return new TimeZoneStage();
        yield return new CongressionalDistrictStage();
        yield return new ElevationStage();
        yield return new Phase3GateStage();
        // Phase 4: ACS demographic profiles
        yield return new ProfileStage();
        yield return new Phase4GateStage();
        // Phase 5: Wikidata city enrichment and FEMA National Risk Index
        yield return new WikidataStage();
        yield return new NriStage();
        yield return new Phase5GateStage();
    }
}
