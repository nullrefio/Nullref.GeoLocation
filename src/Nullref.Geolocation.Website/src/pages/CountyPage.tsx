import { Link, useParams } from 'react-router-dom'
import { Notice } from '../components/Notice'
import { ProfilePanel } from '../components/ProfilePanel'
import { SkeletonRows } from '../components/Skeleton'
import { formatArea, formatCoordinate, formatCount, formatDensity } from '../lib/geo'
import { useCountyProfile, useCounty, useMetro } from '../lib/queries'
import { useDocumentMeta } from '../lib/useDocumentMeta'

const MISSING = '—'

export default function CountyPage() {
  const { fips = '' } = useParams()
  const county = useCounty(fips)
  const metro = useMetro(county.data?.cbsaCode)
  const profile = useCountyProfile(fips)
  const name = county.data ? `${county.data.name}, ${county.data.state}` : 'County'
  useDocumentMeta(
    `${name} | GeoLocation Lookup`,
    `Population, area and metro area for ${name} from the GeoLocation API.`,
  )

  if (county.isPending) return <SkeletonRows rows={4} label="Loading county" />
  if (county.isError) {
    return (
      <Notice
        tone="error"
        title="Could not load the county"
        action={
          <button
            type="button"
            className="btn btn-quiet btn-small"
            onClick={() => county.refetch()}
          >
            Try again
          </button>
        }
      >
        {county.error.message}
      </Notice>
    )
  }
  if (!county.data) {
    return (
      <Notice title="No such county">
        There is no county with FIPS code “{fips}”. <Link to="/states">Browse the states</Link>.
      </Notice>
    )
  }

  const c = county.data
  return (
    <div>
      <div className="page-head">
        <h1>{name}</h1>
        <p>
          County FIPS {c.fips}
          {c.state ? (
            <>
              {' · '}
              <Link to={`/lookup?mode=city&state=${c.state}`}>Look up a city in {c.state}</Link>
              {' · '}
              <Link to={`/explore?state=${c.state}`}>Map the counties of {c.state}</Link>
              {' · '}
              <Link to={`/compare?p=county:${c.fips}`}>Compare</Link>
            </>
          ) : null}
        </p>
      </div>
      <section className="card result" aria-label="County facts">
        <dl className="facts">
          <div>
            <dt>Population</dt>
            <dd>
              {typeof c.population === 'number' ? formatCount(c.population) : MISSING}
              {c.populationYear ? (
                <span className="fact-note"> · Census estimate, July 1 {c.populationYear}</span>
              ) : null}
            </dd>
          </div>
          <div>
            <dt>Land area</dt>
            <dd>{typeof c.landAreaSqMi === 'number' ? formatArea(c.landAreaSqMi) : MISSING}</dd>
          </div>
          <div>
            <dt>Density</dt>
            <dd>{typeof c.density === 'number' ? formatDensity(c.density) : MISSING}</dd>
          </div>
          <div>
            <dt>Metro area</dt>
            <dd>
              {c.metro && c.cbsaCode ? (
                <Link to={`/metro/${c.cbsaCode}`}>{c.metro}</Link>
              ) : (
                (c.metro ?? MISSING)
              )}
            </dd>
          </div>
          <div>
            <dt>Latitude</dt>
            <dd>{typeof c.latitude === 'number' ? formatCoordinate(c.latitude) : MISSING}</dd>
          </div>
          <div>
            <dt>Longitude</dt>
            <dd>{typeof c.longitude === 'number' ? formatCoordinate(c.longitude) : MISSING}</dd>
          </div>
        </dl>
      </section>

      {c.nriRiskRating ? (
        <section className="card result" aria-labelledby="risk-title">
          <h2 id="risk-title">Natural hazard risk</h2>
          <p>
            FEMA National Risk Index: <strong>{c.nriRiskRating}</strong>
            {typeof c.nriRiskScore === 'number'
              ? ` (score ${c.nriRiskScore.toFixed(1)} of 100)`
              : ''}
          </p>
          {c.topHazards && c.topHazards.length > 0 ? (
            <ol>
              {c.topHazards.map((h) => (
                <li key={h.hazard}>
                  {h.hazard}
                  {h.riskRating ? <span className="fact-note"> · {h.riskRating}</span> : null}
                </li>
              ))}
            </ol>
          ) : null}
          <p className="fact-note">Source: FEMA National Risk Index. Public domain.</p>
        </section>
      ) : null}

      {profile.data ? <ProfilePanel profile={profile.data} /> : null}

      {metro.data && metro.data.counties && metro.data.counties.length > 1 ? (
        <section className="card" aria-label="Counties in the same metro area">
          <h2>
            In the <Link to={`/metro/${metro.data.code}`}>{metro.data.title}</Link>
          </h2>
          <p className="muted">
            {typeof metro.data.population === 'number'
              ? `${formatCount(metro.data.population)} people across ${metro.data.counties.length} counties.`
              : `${metro.data.counties.length} counties.`}
          </p>
          <ul className="state-grid">
            {metro.data.counties.map((m) => (
              <li key={m.fips}>
                <Link className="state-card" to={`/county/${m.fips}`}>
                  <span>{m.name}</span>
                  <span className="state-abbr">{m.state}</span>
                </Link>
              </li>
            ))}
          </ul>
        </section>
      ) : null}
    </div>
  )
}
