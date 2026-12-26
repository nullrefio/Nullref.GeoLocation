import { Link, useParams } from 'react-router-dom'
import { ExternalLink } from '../components/ExternalLink'
import { Notice } from '../components/Notice'
import { ProfilePanel } from '../components/ProfilePanel'
import { SkeletonRows } from '../components/Skeleton'
import { EMPTY_LOOKUP, lookupLink } from '../lib/lookupParams'
import { useCityDetails, useCityProfile, useZipProfile } from '../lib/queries'
import { useDocumentMeta } from '../lib/useDocumentMeta'

interface QueryLike {
  isPending: boolean
  isError: boolean
  error: Error | null
  refetch: () => unknown
}

function LoadFailure({ q, what }: { q: QueryLike; what: string }) {
  return (
    <Notice
      tone="error"
      title={`Could not load the ${what}`}
      action={
        <button type="button" className="btn btn-quiet btn-small" onClick={() => q.refetch()}>
          Try again
        </button>
      }
    >
      {q.error?.message}
    </Notice>
  )
}

/** /zip/:zip - the demographic profile of a ZIP code. */
export function ZipProfilePage() {
  const { zip = '' } = useParams()
  const q = useZipProfile(zip)
  useDocumentMeta(
    `ZIP ${zip} demographics | GeoLocation Lookup`,
    `Median age, income, home value and more for ZIP code ${zip}, compared with the state and the U.S.`,
  )
  if (q.isPending) return <SkeletonRows rows={6} label="Loading the profile" />
  if (q.isError) return <LoadFailure q={q} what="profile" />
  const link = lookupLink({ ...EMPTY_LOOKUP, mode: 'zip', zip })
  if (!q.data) {
    return (
      <Notice title="No demographic profile for this ZIP">
        ZIP code {zip} has no published profile: it may be a PO-box or unique ZIP, or too small for
        the Census Bureau to report. <Link to={link}>Look up the ZIP code</Link>.
      </Notice>
    )
  }
  return (
    <div>
      <div className="page-head">
        <h1>ZIP code {zip}</h1>
        <p>
          {q.data.key && q.data.key !== zip ? `Figures are for ZIP area ${q.data.key}. ` : ''}
          <Link to={link}>See the lookup and map</Link>
          {' · '}
          <Link to={`/compare?p=zip:${zip}`}>Compare</Link>
        </p>
      </div>
      <ProfilePanel profile={q.data} />
    </div>
  )
}

/** /city/:state/:city - the demographic profile of a city (Census place). */
export function CityProfilePage() {
  const { state = '', city = '' } = useParams()
  const q = useCityProfile(city, state)
  const details = useCityDetails(city, state).data
  const place = `${city}, ${state.toUpperCase()}`
  useDocumentMeta(
    `${place} demographics | GeoLocation Lookup`,
    `Median age, income, home value and more for ${place}, compared with the state and the U.S.`,
  )
  if (q.isPending) return <SkeletonRows rows={6} label="Loading the profile" />
  if (q.isError) return <LoadFailure q={q} what="profile" />
  const link = lookupLink({ ...EMPTY_LOOKUP, mode: 'city', city, state })
  if (!q.data) {
    return (
      <Notice title="No demographic profile for this city">
        {place} has no published profile. <Link to={link}>Look up the city</Link>.
      </Notice>
    )
  }
  return (
    <div>
      <div className="page-head">
        <h1>{place}</h1>
        {details?.description ? <p>{details.description}</p> : null}
        <p>
          <Link to={link}>See the ZIP code and map</Link>
          {' · '}
          <Link to={`/compare?p=city:${encodeURIComponent(`${city},${state.toUpperCase()}`)}`}>
            Compare
          </Link>
          {details?.wikipediaUrl ? (
            <>
              {' · '}
              <ExternalLink href={details.wikipediaUrl}>Wikipedia</ExternalLink>
            </>
          ) : null}
          {details?.website ? (
            <>
              {' · '}
              <ExternalLink href={details.website}>Official website</ExternalLink>
            </>
          ) : null}
          {details?.isCountySeat && details.county ? ` · County seat of ${details.county}` : ''}
        </p>
      </div>
      <ProfilePanel profile={q.data} />
    </div>
  )
}
