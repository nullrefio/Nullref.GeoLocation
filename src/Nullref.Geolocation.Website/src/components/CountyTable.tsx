import { useState } from 'react'
import { Link } from 'react-router-dom'
import type { CountyInfo } from '../lib/api'
import { formatArea, formatCount, formatDensity } from '../lib/geo'
import { sortByMetric } from '../lib/explore'
import type { Metric } from '../lib/explore'
import { paginate } from '../lib/paging'

/** Counties ranked by the chosen metric, one page at a time (page size per the platform standard). */
export function CountyTable({
  counties,
  metric,
  showState = true,
}: {
  counties: CountyInfo[]
  metric: Metric
  showState?: boolean
}) {
  const [pageNumber, setPageNumber] = useState(1)
  const ranked = sortByMetric(counties, metric)
  if (ranked.length === 0) return null
  const page = paginate(ranked, pageNumber)
  return (
    <div>
      <div className="table-scroll table-bordered">
        <table className="profile-table county-table">
          <caption className="sr-only">Counties ranked by {metric.label.toLowerCase()}</caption>
          <thead>
            <tr>
              <th scope="col">#</th>
              <th scope="col">County</th>
              <th scope="col">Population</th>
              <th scope="col">Density</th>
              <th scope="col">Land area</th>
              <th scope="col">Hazard risk</th>
              <th scope="col">Metro area</th>
            </tr>
          </thead>
          <tbody>
            {page.items.map((c, i) => (
              <tr key={c.fips}>
                <td>{page.firstIndex + i}</td>
                <th scope="row">
                  <Link to={`/county/${c.fips}`}>
                    {c.name}
                    {showState ? `, ${c.state}` : ''}
                  </Link>
                </th>
                <td>{typeof c.population === 'number' ? formatCount(c.population) : '—'}</td>
                <td>{typeof c.density === 'number' ? formatDensity(c.density) : '—'}</td>
                <td>{typeof c.landAreaSqMi === 'number' ? formatArea(c.landAreaSqMi) : '—'}</td>
                <td>{c.nriRiskRating ?? '—'}</td>
                <td>
                  {c.cbsaCode && c.metro ? <Link to={`/metro/${c.cbsaCode}`}>{c.metro}</Link> : '—'}
                </td>
              </tr>
            ))}
          </tbody>
        </table>
      </div>
      <nav className="pager" aria-label="County pages">
        <button
          type="button"
          className="btn btn-quiet btn-small"
          disabled={page.pageNumber <= 1}
          onClick={() => setPageNumber(page.pageNumber - 1)}
        >
          Previous
        </button>
        <span className="muted" role="status">
          Page {formatCount(page.pageNumber)} of {formatCount(page.totalPages)} ·{' '}
          {formatCount(page.firstIndex)}–{formatCount(page.firstIndex + page.items.length - 1)} of{' '}
          {formatCount(page.totalItems)}
        </span>
        <button
          type="button"
          className="btn btn-quiet btn-small"
          disabled={page.pageNumber >= page.totalPages}
          onClick={() => setPageNumber(page.pageNumber + 1)}
        >
          Next
        </button>
      </nav>
    </div>
  )
}
