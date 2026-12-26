import { lazy, Suspense, useMemo } from 'react'
import { Link, useSearchParams } from 'react-router-dom'
import { ApiPanel } from '../components/ApiPanel'
import { LookupForm } from '../components/LookupForm'
import { NearbyZips } from '../components/NearbyZips'
import { Notice } from '../components/Notice'
import { ResultCard } from '../components/ResultCard'
import { SkeletonRows } from '../components/Skeleton'
import { ZipCounties } from '../components/ZipCounties'
import { lookupRequest } from '../lib/api'
import {
  POPULAR_LOOKUPS,
  isLookupBlank,
  lookupLink,
  parseLookupParams,
  toLookupParams,
  validateLookup,
} from '../lib/lookupParams'
import type { LookupMode } from '../lib/lookupParams'
import { useLookup, useNearby, useStates } from '../lib/queries'
import { coordinatesOf, formatPlace } from '../lib/geo'
import { useDocumentMeta } from '../lib/useDocumentMeta'

const ZipMap = lazy(() => import('../components/ZipMap'))

const NO_MATCH: Record<LookupMode, string> = {
  city: 'Check the spelling of the city, or pick the state again. Try the Search tab to match part of a name.',
  zip: 'That ZIP code is not in the data. Check the digits, or try a nearby one.',
  search: 'Nothing matched. Try a 5-digit ZIP, “City, ST”, or fewer letters.',
  coords: 'No ZIP code could be found near that point.',
}

export default function LookupPage() {
  const [params, setParams] = useSearchParams()
  const search = params.toString()
  const state = useMemo(() => parseLookupParams(new URLSearchParams(search)), [search])
  const request = useMemo(() => lookupRequest(state), [state])
  const lookup = useLookup(request)
  const states = useStates()

  const zip = lookup.data ?? null
  useDocumentMeta(
    zip
      ? `${formatPlace(zip)} | GeoLocation Lookup`
      : 'Look up a ZIP code or city | GeoLocation Lookup',
    'Look up a U.S. ZIP code by city and state, find the city for a ZIP code, search as you type, or find the ZIP code nearest a coordinate.',
  )

  const stateName = zip?.state
    ? states.data?.find((s) => s.abbr?.toLowerCase() === zip.state?.toLowerCase())?.name
    : undefined
  const origin = zip ? coordinatesOf(zip) : null
  const nearby = useNearby(origin?.latitude ?? null, origin?.longitude ?? null, state.radius)
  const incomplete = !request && !isLookupBlank(state)

  return (
    <div>
      <div className="page-head">
        <h1>Look up a place</h1>
        <p>
          Search by city and state or by ZIP code, search as you type, or start from a coordinate.
          Each lookup is one call to the GeoLocation API.
        </p>
      </div>

      <LookupForm value={state} onSubmit={(next) => setParams(toLookupParams(next))} />

      {!request && !incomplete ? (
        <section aria-labelledby="try-title">
          <h2 id="try-title">Try one of these</h2>
          <ul className="chips" style={{ marginBottom: '1.5rem' }}>
            {POPULAR_LOOKUPS.map((q) => (
              <li key={q.label}>
                <Link className="chip" to={lookupLink(q.state)}>
                  {q.label}
                </Link>
              </li>
            ))}
          </ul>
        </section>
      ) : null}

      {incomplete ? (
        <Notice title="That lookup is incomplete">
          {Object.values(validateLookup(state)).join(' ')}
        </Notice>
      ) : null}

      {request && lookup.isPending ? <SkeletonRows label="Looking up the place" /> : null}

      {request && lookup.isError ? (
        <Notice
          tone="error"
          title="The lookup failed"
          action={
            <button
              type="button"
              className="btn btn-quiet btn-small"
              onClick={() => lookup.refetch()}
            >
              Try again
            </button>
          }
        >
          {lookup.error.message}
        </Notice>
      ) : null}

      {request && lookup.isSuccess && lookup.data === null ? (
        <Notice title="No match found">{NO_MATCH[state.mode]}</Notice>
      ) : null}

      {request && zip ? (
        <>
          <ResultCard zip={zip} stateName={stateName ?? undefined} />
          {origin ? (
            <Suspense fallback={<SkeletonRows label="Loading the map" />}>
              <ZipMap zip={zip} nearby={nearby.data ?? undefined} />
            </Suspense>
          ) : null}
          {zip.name ? <ZipCounties zip={zip.name} /> : null}
          <NearbyZips
            origin={zip}
            radius={state.radius}
            onRadiusChange={(radius) =>
              setParams(toLookupParams({ ...state, radius }), { replace: true })
            }
          />
        </>
      ) : null}

      {request && lookup.isSuccess ? <ApiPanel path={request.path} data={zip} /> : null}
    </div>
  )
}
