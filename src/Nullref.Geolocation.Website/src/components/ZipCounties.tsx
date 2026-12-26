import { Link } from 'react-router-dom'
import { formatPct } from '../lib/geo'
import { useZipCounties } from '../lib/queries'

/**
 * The counties a ZIP code spans, with the share of its addresses in each (HUD-USPS crosswalk). Shown only when a
 * ZIP crosses a county line, because a single county is already on the result card.
 */
export function ZipCounties({ zip }: { zip: string }) {
  const q = useZipCounties(zip)
  const rows = q.data ?? []
  if (rows.length < 2) return null
  return (
    <section className="card" aria-labelledby="zip-counties-title">
      <h2 id="zip-counties-title">Counties this ZIP code spans</h2>
      <p className="muted">
        ZIP code {zip} crosses {rows.length} counties. Shares are of the addresses in the ZIP.
      </p>
      <div className="table-scroll">
        <table className="profile-table">
          <thead>
            <tr>
              <th scope="col">County</th>
              <th scope="col">All addresses</th>
              <th scope="col">Residential</th>
              <th scope="col">Business</th>
            </tr>
          </thead>
          <tbody>
            {rows.map((r) => (
              <tr key={r.countyFips}>
                <th scope="row">
                  <Link to={`/county/${r.countyFips}`}>
                    {r.county}, {r.state}
                  </Link>
                </th>
                <td>{formatPct((r.totRatio ?? 0) * 100)}</td>
                <td>{formatPct((r.resRatio ?? 0) * 100)}</td>
                <td>{formatPct((r.busRatio ?? 0) * 100)}</td>
              </tr>
            ))}
          </tbody>
        </table>
      </div>
    </section>
  )
}
