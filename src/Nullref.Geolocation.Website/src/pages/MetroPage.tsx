import { lazy, Suspense } from 'react'
import { Link, useNavigate, useParams } from 'react-router-dom'
import { CountyTable } from '../components/CountyTable'
import { MapLegend } from '../components/MapLegend'
import { Notice } from '../components/Notice'
import { SkeletonRows } from '../components/Skeleton'
import { metricByKey } from '../lib/explore'
import { formatCount } from '../lib/geo'
import { useMetro } from '../lib/queries'
import { useDocumentMeta } from '../lib/useDocumentMeta'

const CountyMap = lazy(() => import('../components/CountyMap'))
const POPULATION = metricByKey('population')

/** /metro/:cbsa - a metropolitan or micropolitan area with its counties on a map. */
export default function MetroPage() {
  const { cbsa = '' } = useParams()
  const navigate = useNavigate()
  const q = useMetro(cbsa)
  useDocumentMeta(
    `${q.data?.title ?? 'Metro area'} | GeoLocation Lookup`,
    `Counties, population and hazard risk for the ${q.data?.title ?? 'metro area'}.`,
  )

  if (q.isPending) return <SkeletonRows rows={4} label="Loading the metro area" />
  if (q.isError) {
    return (
      <Notice
        tone="error"
        title="Could not load the metro area"
        action={
          <button type="button" className="btn btn-quiet btn-small" onClick={() => q.refetch()}>
            Try again
          </button>
        }
      >
        {q.error.message}
      </Notice>
    )
  }
  if (!q.data) {
    return (
      <Notice title="No such metro area">
        There is no metro or micro area with code “{cbsa}”.{' '}
        <Link to="/explore">Explore the counties</Link>.
      </Notice>
    )
  }

  const m = q.data
  const counties = m.counties ?? []
  return (
    <div>
      <div className="page-head">
        <h1>{m.title}</h1>
        <p>
          {m.type ?? 'Metro area'} · CBSA {m.code}
          {m.csaTitle ? ` · part of the ${m.csaTitle} combined area` : ''}
          {typeof m.population === 'number'
            ? ` · ${formatCount(m.population)} people${m.populationYear ? ` (${m.populationYear})` : ''}`
            : ''}
          {' · '}
          <Link to="/explore">Explore all counties</Link>
        </p>
      </div>
      {counties.length > 0 ? (
        <>
          <Suspense fallback={<SkeletonRows label="Loading the map" />}>
            <CountyMap
              counties={counties}
              metric={POPULATION}
              onOpen={(fips) => navigate(`/county/${fips}`)}
              label={`Map of the counties in ${m.title}`}
            />
          </Suspense>
          <MapLegend counties={counties} metric={POPULATION} />
          <h2>Counties</h2>
          <CountyTable counties={counties} metric={POPULATION} />
        </>
      ) : (
        <Notice title="No counties listed">This area has no counties in the data.</Notice>
      )}
    </div>
  )
}
