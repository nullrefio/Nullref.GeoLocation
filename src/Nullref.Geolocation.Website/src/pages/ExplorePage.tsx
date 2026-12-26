import { lazy, Suspense, useMemo } from 'react'
import { Link, useNavigate, useSearchParams } from 'react-router-dom'
import { CountyTable } from '../components/CountyTable'
import { MapLegend } from '../components/MapLegend'
import { Notice } from '../components/Notice'
import { SkeletonRows } from '../components/Skeleton'
import { METRICS, RISK_RATINGS, filterCounties, metricByKey, totalPopulation } from '../lib/explore'
import { formatCount } from '../lib/geo'
import { useAllCounties, useStates } from '../lib/queries'
import { useDocumentMeta } from '../lib/useDocumentMeta'

const CountyMap = lazy(() => import('../components/CountyMap'))

/** /explore - every county on one map, coloured by a chosen measure, with filters and a ranked table. */
export default function ExplorePage() {
  const [params, setParams] = useSearchParams()
  const navigate = useNavigate()
  const metric = metricByKey(params.get('metric'))
  const state = (params.get('state') ?? '').toUpperCase()
  const risk = params.get('risk') ?? ''
  const text = params.get('q') ?? ''
  useDocumentMeta(
    'Explore U.S. counties | GeoLocation Lookup',
    'Map every U.S. county by population, density, land area or natural hazard risk, filter by state, and rank them.',
  )

  const states = useStates()
  const abbrs = useMemo(
    () => (states.data ?? []).map((s) => s.abbr).filter((a): a is string => !!a),
    [states.data],
  )
  // One request per state; with a state chosen, only that state's counties are needed.
  const wanted = useMemo(() => (state ? abbrs.filter((a) => a === state) : abbrs), [abbrs, state])
  const all = useAllCounties(wanted)
  const shown = useMemo(
    () => filterCounties(all.counties, { state, text, risk }),
    [all.counties, state, text, risk],
  )

  const set = (key: string, value: string) => {
    const next = new URLSearchParams(params)
    if (value) next.set(key, value)
    else next.delete(key)
    setParams(next, { replace: true })
  }
  const loading = states.isPending || (all.total > 0 && all.loaded + all.failed < all.total)

  return (
    <div>
      <div className="page-head">
        <h1>Explore U.S. counties</h1>
        <p>
          Every county on one map. Colour it by population, density, land area or natural hazard
          risk, narrow it by state or risk rating, and click a county for its page. The URL keeps
          your choices, so you can share a view.
        </p>
      </div>

      <form
        className="card explore-controls"
        onSubmit={(e) => e.preventDefault()}
        aria-label="Map controls"
      >
        <div className="field">
          <label htmlFor="ex-metric">Colour by</label>
          <select id="ex-metric" value={metric.key} onChange={(e) => set('metric', e.target.value)}>
            {METRICS.map((m) => (
              <option key={m.key} value={m.key}>
                {m.label}
              </option>
            ))}
          </select>
        </div>
        <div className="field">
          <label htmlFor="ex-state">State</label>
          <select id="ex-state" value={state} onChange={(e) => set('state', e.target.value)}>
            <option value="">All states</option>
            {(states.data ?? [])
              .filter((s) => s.abbr)
              .sort((a, b) => (a.name ?? '').localeCompare(b.name ?? ''))
              .map((s) => (
                <option key={s.id} value={s.abbr ?? ''}>
                  {s.name}
                </option>
              ))}
          </select>
        </div>
        <div className="field">
          <label htmlFor="ex-risk">Hazard rating</label>
          <select id="ex-risk" value={risk} onChange={(e) => set('risk', e.target.value)}>
            <option value="">Any</option>
            {RISK_RATINGS.map((r) => (
              <option key={r} value={r}>
                {r}
              </option>
            ))}
          </select>
        </div>
        <div className="field">
          <label htmlFor="ex-text">County or metro name</label>
          <input
            id="ex-text"
            type="search"
            value={text}
            onChange={(e) => set('q', e.target.value)}
            placeholder="e.g. Cook, or Atlanta"
            autoComplete="off"
          />
        </div>
      </form>

      {states.isError ? (
        <Notice tone="error" title="Could not load the states">
          {states.error.message}
        </Notice>
      ) : null}
      {all.failed > 0 ? (
        <Notice tone="error" title="Some states did not load">
          {all.failed} of {all.total} states could not be loaded, so the map is incomplete. Reload
          the page to try again.
        </Notice>
      ) : null}
      {loading ? (
        <p className="muted" role="status">
          Loading counties… {all.loaded} of {all.total} states
        </p>
      ) : null}

      {!loading && shown.length === 0 && all.failed === 0 ? (
        <Notice title="No counties match">
          Nothing matches those filters. Try another rating, or clear the name.
        </Notice>
      ) : null}

      {shown.length > 0 ? (
        <>
          <p className="muted" role="status">
            {formatCount(shown.length)} counties · {formatCount(totalPopulation(shown))} people
          </p>
          <Suspense fallback={<SkeletonRows label="Loading the map" />}>
            <CountyMap
              counties={shown}
              metric={metric}
              onOpen={(fips) => navigate(`/county/${fips}`)}
              label={`Map of counties by ${metric.label.toLowerCase()}`}
            />
          </Suspense>
          <MapLegend counties={shown} metric={metric} />
          <h2>Ranked by {metric.label.toLowerCase()}</h2>
          <CountyTable
            key={`${metric.key}${state}${risk}${text}`}
            counties={shown}
            metric={metric}
          />
        </>
      ) : null}

      <p className="muted">
        More ways in: <Link to="/compare">compare places side by side</Link>,{' '}
        <Link to="/states">browse the states</Link>, or <Link to="/lookup">look up a ZIP code</Link>
        .
      </p>
    </div>
  )
}
