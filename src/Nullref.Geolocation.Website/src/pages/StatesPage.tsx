import { useState } from 'react'
import { Link } from 'react-router-dom'
import { Notice } from '../components/Notice'
import { SkeletonRows } from '../components/Skeleton'
import { formatCount } from '../lib/geo'
import { EMPTY_LOOKUP, lookupLink } from '../lib/lookupParams'
import { useStates } from '../lib/queries'
import { useDocumentMeta } from '../lib/useDocumentMeta'

export default function StatesPage() {
  const states = useStates()
  const [filter, setFilter] = useState('')
  useDocumentMeta(
    'States and territories | GeoLocation Lookup',
    'Every state and territory the GeoLocation API covers. Pick one to look up a city.',
  )

  const needle = filter.trim().toLowerCase()
  const list = (states.data ?? [])
    .filter(
      (s) => !needle || s.name?.toLowerCase().includes(needle) || s.abbr?.toLowerCase() === needle,
    )
    .sort((a, b) => (a.name ?? '').localeCompare(b.name ?? ''))

  return (
    <div>
      <div className="page-head">
        <h1>States and territories</h1>
        <p>
          Everything the API covers. Pick one to look up a city in it, or{' '}
          <Link to="/explore">map every county</Link>.
          {states.isSuccess ? ` ${states.data.length} in total.` : ''}
        </p>
      </div>

      <div className="field filter-row">
        <label htmlFor="state-filter">Filter</label>
        <input
          id="state-filter"
          type="search"
          value={filter}
          onChange={(e) => setFilter(e.target.value)}
          placeholder="Name or abbreviation"
          autoComplete="off"
        />
      </div>

      {states.isPending ? <SkeletonRows rows={4} label="Loading states" /> : null}
      {states.isError ? (
        <Notice
          tone="error"
          title="Could not load the states"
          action={
            <button
              type="button"
              className="btn btn-quiet btn-small"
              onClick={() => states.refetch()}
            >
              Try again
            </button>
          }
        >
          {states.error.message}
        </Notice>
      ) : null}
      {states.isSuccess && list.length === 0 ? (
        <p className="muted" role="status">
          No state matches “{filter}”.
        </p>
      ) : null}
      {list.length > 0 ? (
        <ul className="state-grid">
          {list.map((s) => (
            <li key={s.id}>
              <Link
                className="state-card"
                to={lookupLink({ ...EMPTY_LOOKUP, mode: 'city', state: s.abbr ?? '' })}
              >
                <span>
                  {s.name}
                  {typeof s.population === 'number' ? (
                    <span className="state-pop">{formatCount(s.population)} people</span>
                  ) : null}
                  {typeof s.countyCount === 'number' ? (
                    <span className="state-pop">{s.countyCount} counties</span>
                  ) : null}
                </span>
                <span className="state-abbr">{s.abbr}</span>
              </Link>
            </li>
          ))}
        </ul>
      ) : null}
    </div>
  )
}
