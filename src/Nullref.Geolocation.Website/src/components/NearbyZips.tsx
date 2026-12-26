import { useState } from 'react'
import { Link } from 'react-router-dom'
import type { ZipInfo } from '../lib/api'
import { coordinatesOf, formatMiles, milesBetween } from '../lib/geo'
import { EMPTY_LOOKUP, RADIUS_OPTIONS, lookupLink } from '../lib/lookupParams'
import { useNearby } from '../lib/queries'
import { Notice } from './Notice'
import { SkeletonRows } from './Skeleton'

const PAGE = 48

interface NearbyZipsProps {
  origin: ZipInfo
  radius: number
  onRadiusChange: (radius: number) => void
}

export function NearbyZips({ origin, radius, onRadiusChange }: NearbyZipsProps) {
  const coords = coordinatesOf(origin)
  const nearby = useNearby(coords?.latitude ?? null, coords?.longitude ?? null, radius)
  const [visible, setVisible] = useState(PAGE)

  if (!coords) {
    return (
      <Notice title="No coordinates for this place">
        The API did not return a latitude and longitude, so nearby ZIP codes cannot be listed.
      </Notice>
    )
  }

  // The API orders by distance from the point and includes the origin itself.
  const others = (nearby.data ?? []).filter((z) => z.name && z.name !== origin.name)
  const shown = others.slice(0, visible)

  return (
    <section className="card result" aria-labelledby="nearby-title">
      <div className="nearby-head">
        <div>
          <h2 id="nearby-title">Nearby ZIP codes</h2>
          <p className="hint" aria-live="polite">
            {nearby.isSuccess
              ? `${others.length.toLocaleString('en-US')} other ZIP codes within ${radius} miles`
              : 'Searching…'}
          </p>
        </div>
        <div className="field">
          <label htmlFor="nearby-radius">Radius</label>
          <select
            id="nearby-radius"
            value={radius}
            onChange={(e) => {
              setVisible(PAGE)
              onRadiusChange(Number(e.target.value))
            }}
          >
            {RADIUS_OPTIONS.map((miles) => (
              <option key={miles} value={miles}>
                {miles} miles
              </option>
            ))}
          </select>
        </div>
      </div>

      {nearby.isPending ? <SkeletonRows rows={2} label="Loading nearby ZIP codes" /> : null}
      {nearby.isError ? (
        <Notice
          tone="error"
          title="Could not load nearby ZIP codes"
          action={
            <button
              type="button"
              className="btn btn-quiet btn-small"
              onClick={() => nearby.refetch()}
            >
              Try again
            </button>
          }
        >
          {nearby.error.message}
        </Notice>
      ) : null}
      {nearby.isSuccess && others.length === 0 ? (
        <p className="muted">No other ZIP codes within {radius} miles. Try a larger radius.</p>
      ) : null}

      {shown.length > 0 ? (
        <ul className="nearby-list">
          {shown.map((z, index) => {
            const at = coordinatesOf(z)
            const zipState = { ...EMPTY_LOOKUP, mode: 'zip' as const, zip: z.name ?? '', radius }
            return (
              <li key={z.id ?? index}>
                <Link className="nearby-item" to={lookupLink(zipState)}>
                  <span>
                    <span className="nearby-zip">{z.name}</span>
                    <br />
                    <span className="nearby-city">
                      {[z.city, z.state].filter(Boolean).join(', ')}
                    </span>
                  </span>
                  {at ? (
                    <span className="nearby-miles">{formatMiles(milesBetween(coords, at))}</span>
                  ) : null}
                </Link>
              </li>
            )
          })}
        </ul>
      ) : null}
      {others.length > visible ? (
        <button type="button" className="btn btn-quiet" onClick={() => setVisible((v) => v + PAGE)}>
          Show more ({(others.length - visible).toLocaleString('en-US')} left)
        </button>
      ) : null}
    </section>
  )
}
