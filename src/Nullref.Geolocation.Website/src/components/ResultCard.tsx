import { Link } from 'react-router-dom'
import type { ZipInfo } from '../lib/api'
import {
  coordinatesOf,
  formatCoordinates,
  formatArea,
  formatCoordinate,
  formatCount,
  formatDensity,
  localTime,
  openStreetMapUrl,
  zipPopulationLabel,
} from '../lib/geo'
import { CopyButton } from './CopyButton'
import { ExternalLink } from './ExternalLink'

const MISSING = '—'

export function ResultCard({ zip, stateName }: { zip: ZipInfo; stateName?: string }) {
  const coords = coordinatesOf(zip)
  const place = [zip.city, zip.state].filter(Boolean).join(', ')
  const population = zipPopulationLabel(zip)
  return (
    <section className="card result" aria-labelledby="result-title">
      <div className="result-head">
        <div>
          <span className="kicker">Match</span>
          <h2 id="result-title" className="result-place">
            {place || 'Unnamed place'}
          </h2>
        </div>
        {zip.name ? <span className="result-zip">{zip.name}</span> : null}
      </div>
      <dl className="facts">
        <div>
          <dt>ZIP code</dt>
          <dd>{zip.name || MISSING}</dd>
        </div>
        <div>
          <dt>City</dt>
          <dd>{zip.city || MISSING}</dd>
        </div>
        <div>
          <dt>State</dt>
          <dd>{zip.state ? (stateName ? `${stateName} (${zip.state})` : zip.state) : MISSING}</dd>
        </div>
        <div>
          <dt>ZIP population</dt>
          <dd>
            {population ? population.value : MISSING}
            {population?.note ? <span className="fact-note"> · {population.note}</span> : null}
          </dd>
        </div>
        {zip.county ? (
          <div>
            <dt>County</dt>
            <dd>
              {zip.countyFips ? (
                <Link to={`/county/${zip.countyFips}`}>{zip.county}</Link>
              ) : (
                zip.county
              )}
            </dd>
          </div>
        ) : null}
        {zip.metro ? (
          <div>
            <dt>Metro area</dt>
            <dd>
              {zip.cbsaCode ? <Link to={`/metro/${zip.cbsaCode}`}>{zip.metro}</Link> : zip.metro}
            </dd>
          </div>
        ) : null}
        {typeof zip.landAreaSqMi === 'number' ? (
          <div>
            <dt>Land area</dt>
            <dd>{formatArea(zip.landAreaSqMi)}</dd>
          </div>
        ) : null}
        {typeof zip.density === 'number' ? (
          <div>
            <dt>Density</dt>
            <dd>{formatDensity(zip.density)}</dd>
          </div>
        ) : null}
        {localTime(zip.timeZone) ? (
          <div>
            <dt>Local time</dt>
            <dd>
              {localTime(zip.timeZone)}
              <span className="fact-note"> · {zip.timeZone}</span>
            </dd>
          </div>
        ) : null}
        {typeof zip.elevationFt === 'number' ? (
          <div>
            <dt>Elevation</dt>
            <dd>{formatCount(Math.round(zip.elevationFt))} ft</dd>
          </div>
        ) : null}
        {zip.congressionalDistrict ? (
          <div>
            <dt>Congressional district</dt>
            <dd>{zip.congressionalDistrict}</dd>
          </div>
        ) : null}
        <div>
          <dt>Latitude</dt>
          <dd>{coords ? formatCoordinate(coords.latitude) : MISSING}</dd>
        </div>
        <div>
          <dt>Longitude</dt>
          <dd>{coords ? formatCoordinate(coords.longitude) : MISSING}</dd>
        </div>
        <div>
          <dt>Country</dt>
          <dd>{zip.country || MISSING}</dd>
        </div>
      </dl>
      <div className="actions">
        {zip.name ? <CopyButton text={zip.name} label="Copy ZIP" /> : null}
        {coords ? (
          <CopyButton
            text={formatCoordinates(coords.latitude, coords.longitude)}
            label="Copy coordinates"
          />
        ) : null}
        <CopyButton text={JSON.stringify(zip, null, 2)} label="Copy JSON" />
        {zip.name ? (
          <Link className="btn btn-quiet btn-small" to={`/zip/${zip.name}`}>
            Demographics
          </Link>
        ) : null}
        {zip.name ? (
          <Link className="btn btn-quiet btn-small" to={`/compare?p=zip:${zip.name}`}>
            Compare
          </Link>
        ) : null}
        {coords ? (
          <ExternalLink
            className="btn btn-quiet btn-small"
            href={openStreetMapUrl(coords.latitude, coords.longitude)}
          >
            Open map
          </ExternalLink>
        ) : null}
      </div>
    </section>
  )
}
