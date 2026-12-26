import { useQueries } from '@tanstack/react-query'
import { useState } from 'react'
import type { FormEvent } from 'react'
import { Link, useSearchParams } from 'react-router-dom'
import { Notice } from '../components/Notice'
import {
  fetchCityDetails,
  fetchCityProfile,
  fetchCounty,
  fetchCountyProfile,
  fetchZipInfo,
  fetchZipProfile,
} from '../lib/api'
import type { ProfileInfo } from '../lib/api'
import {
  MAX_COMPARE,
  itemToParam,
  parseItem,
  parseItems,
  splitCity,
  toParams,
} from '../lib/compare'
import type { CompareItem, CompareKind } from '../lib/compare'
import { formatArea, formatCount, formatDensity } from '../lib/geo'
import { PROFILE_METRICS, show } from '../lib/profileMetrics'
import { queryKeys, useCounties, useStates } from '../lib/queries'
import { useDocumentMeta } from '../lib/useDocumentMeta'

interface Column {
  item: CompareItem
  label: string
  href: string
  pending: boolean
  error: string | null
  found: boolean
  population: number | null
  area: number | null
  density: number | null
  risk: string | null
  profile: ProfileInfo | null
}

const nullable = (v: number | null | undefined) => (typeof v === 'number' ? v : null)

type Fetch = (signal?: AbortSignal) => Promise<unknown>
const option = (queryKey: readonly unknown[], fetcher: Fetch) => ({
  queryKey,
  queryFn: ({ signal }: { signal: AbortSignal }) => fetcher(signal),
})

function useColumns(items: CompareItem[]): Column[] {
  const results = useQueries({
    queries: items.flatMap((item) => {
      if (item.kind === 'zip') {
        return [
          option(queryKeys.zipInfo(item.key), (s) => fetchZipInfo(item.key, s)),
          option(queryKeys.zipProfile(item.key), (s) => fetchZipProfile(item.key, s)),
        ]
      }
      if (item.kind === 'city') {
        const { city, state } = splitCity(item.key)
        return [
          option(queryKeys.cityDetails(city, state), (s) => fetchCityDetails(city, state, s)),
          option(queryKeys.cityProfile(city, state), (s) => fetchCityProfile(city, state, s)),
        ]
      }
      return [
        option(queryKeys.county(item.key), (s) => fetchCounty(item.key, s)),
        option(queryKeys.countyProfile(item.key), (s) => fetchCountyProfile(item.key, s)),
      ]
    }),
  })

  return items.map((item, i) => {
    const base = results[i * 2]
    const prof = results[i * 2 + 1]
    // Both results are a different type per kind; read the fields common to all of them.
    const d = (base.data ?? null) as {
      name?: string | null
      city?: string | null
      state?: string | null
      population?: number | null
      landAreaSqMi?: number | null
      density?: number | null
      nriRiskRating?: string | null
    } | null
    let label = item.key
    let href = '/lookup'
    if (item.kind === 'zip') {
      label = d ? `${item.key} ${d.city ?? ''}, ${d.state ?? ''}`.replace(/\s+,/, ',') : item.key
      href = `/zip/${item.key}`
    } else if (item.kind === 'city') {
      const { city, state } = splitCity(item.key)
      label = `${city}, ${state}`
      href = `/city/${state}/${encodeURIComponent(city)}`
    } else {
      label = d ? `${d.name}, ${d.state}` : `County ${item.key}`
      href = `/county/${item.key}`
    }
    const profile = (prof.data as { profile?: ProfileInfo } | null | undefined)?.profile ?? null
    return {
      item,
      label,
      href,
      pending: base.isPending || prof.isPending,
      error: base.error?.message ?? prof.error?.message ?? null,
      found: !!d,
      population: nullable(d?.population),
      area: nullable(d?.landAreaSqMi),
      density: nullable(d?.density),
      risk: d?.nriRiskRating ?? null,
      profile,
    }
  })
}

function AddForm({ onAdd, full }: { onAdd: (item: CompareItem) => void; full: boolean }) {
  const [kind, setKind] = useState<CompareKind>('zip')
  const [text, setText] = useState('')
  const [state, setState] = useState('')
  const [fips, setFips] = useState('')
  const [problem, setProblem] = useState('')
  const states = useStates()
  const counties = useCounties(kind === 'county' ? state || null : null)

  const submit = (e: FormEvent) => {
    e.preventDefault()
    const item = parseItem(kind === 'county' ? `county:${fips}` : `${kind}:${text}`)
    if (!item) {
      setProblem(
        kind === 'zip'
          ? 'Enter a five-digit ZIP code.'
          : kind === 'city'
            ? 'Enter a city and state, like Atlanta, GA.'
            : 'Pick a state, then a county.',
      )
      return
    }
    setProblem('')
    setText('')
    setFips('')
    onAdd(item)
  }

  return (
    <form className="card explore-controls" onSubmit={submit} aria-label="Add a place">
      <div className="field">
        <label htmlFor="cmp-kind">Compare a</label>
        <select id="cmp-kind" value={kind} onChange={(e) => setKind(e.target.value as CompareKind)}>
          <option value="zip">ZIP code</option>
          <option value="city">City</option>
          <option value="county">County</option>
        </select>
      </div>
      {kind === 'county' ? (
        <>
          <div className="field">
            <label htmlFor="cmp-state">State</label>
            <select
              id="cmp-state"
              value={state}
              onChange={(e) => {
                setState(e.target.value)
                setFips('')
              }}
            >
              <option value="">Pick a state</option>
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
            <label htmlFor="cmp-county">County</label>
            <select
              id="cmp-county"
              value={fips}
              onChange={(e) => setFips(e.target.value)}
              disabled={!state}
            >
              <option value="">{counties.isPending && state ? 'Loading…' : 'Pick a county'}</option>
              {(counties.data ?? []).map((c) => (
                <option key={c.fips} value={c.fips ?? ''}>
                  {c.name}
                </option>
              ))}
            </select>
          </div>
        </>
      ) : (
        <div className="field">
          <label htmlFor="cmp-text">{kind === 'zip' ? 'ZIP code' : 'City, state'}</label>
          <input
            id="cmp-text"
            value={text}
            onChange={(e) => setText(e.target.value)}
            inputMode={kind === 'zip' ? 'numeric' : 'text'}
            placeholder={kind === 'zip' ? '30301' : 'Atlanta, GA'}
            autoComplete="off"
          />
        </div>
      )}
      <div className="field">
        <button type="submit" className="btn" disabled={full}>
          Add to comparison
        </button>
      </div>
      {problem ? (
        <p className="field-error" role="alert">
          {problem}
        </p>
      ) : null}
      {full ? (
        <p className="muted">
          You can compare up to {MAX_COMPARE} places. Remove one to add another.
        </p>
      ) : null}
    </form>
  )
}

const money = (v: number | null) => (v === null ? '—' : formatCount(v))

/** /compare - up to four ZIP codes, cities or counties side by side. */
export default function ComparePage() {
  const [params, setParams] = useSearchParams()
  const items = parseItems(params)
  const columns = useColumns(items)
  useDocumentMeta(
    'Compare places | GeoLocation Lookup',
    'Compare ZIP codes, cities and counties side by side: population, density, income, home values and more.',
  )

  const update = (next: CompareItem[]) => setParams(toParams(next))
  const add = (item: CompareItem) => {
    if (
      items.length < MAX_COMPARE &&
      !items.some((i) => itemToParam(i).toLowerCase() === itemToParam(item).toLowerCase())
    )
      update([...items, item])
  }

  const failed = columns.filter((c) => c.error)

  return (
    <div>
      <div className="page-head">
        <h1>Compare places</h1>
        <p>
          Put up to {MAX_COMPARE} ZIP codes, cities or counties side by side. Every figure is a call
          to the API, and the address bar keeps the comparison so you can share it.
        </p>
      </div>

      <AddForm onAdd={add} full={items.length >= MAX_COMPARE} />

      {items.length === 0 ? (
        <section aria-labelledby="cmp-try">
          <h2 id="cmp-try">Try one of these</h2>
          <ul className="chips">
            <li>
              <Link
                className="chip"
                to="/compare?p=city:Atlanta,GA&p=city:Austin,TX&p=city:Denver,CO"
              >
                Atlanta, Austin, Denver
              </Link>
            </li>
            <li>
              <Link className="chip" to="/compare?p=county:13121&p=county:48201&p=county:17031">
                Fulton, Harris, Cook counties
              </Link>
            </li>
            <li>
              <Link className="chip" to="/compare?p=zip:10001&p=zip:90210&p=zip:60601">
                Three famous ZIP codes
              </Link>
            </li>
          </ul>
        </section>
      ) : (
        <>
          {failed.length > 0 ? (
            <Notice tone="error" title="Some places did not load">
              {failed.map((c) => `${c.label}: ${c.error}`).join(' ')}
            </Notice>
          ) : null}
          <div className="table-scroll">
            <table className="profile-table compare-table">
              <caption className="sr-only">Selected places side by side</caption>
              <thead>
                <tr>
                  <th scope="col">
                    <span className="sr-only">Measure</span>
                  </th>
                  {columns.map((c) => (
                    <th scope="col" key={itemToParam(c.item)}>
                      <Link to={c.href}>{c.label}</Link>
                      <button
                        type="button"
                        className="btn btn-quiet btn-small compare-remove"
                        aria-label={`Remove ${c.label}`}
                        onClick={() => update(items.filter((i) => i !== c.item))}
                      >
                        Remove
                      </button>
                    </th>
                  ))}
                </tr>
              </thead>
              <tbody>
                <tr>
                  <th scope="row">Type</th>
                  {columns.map((c) => (
                    <td key={itemToParam(c.item)}>
                      {c.pending ? 'Loading…' : !c.found ? 'Not found' : c.item.kind}
                    </td>
                  ))}
                </tr>
                <tr>
                  <th scope="row">Population</th>
                  {columns.map((c) => (
                    <td key={itemToParam(c.item)}>{money(c.population)}</td>
                  ))}
                </tr>
                <tr>
                  <th scope="row">Land area</th>
                  {columns.map((c) => (
                    <td key={itemToParam(c.item)}>{c.area === null ? '—' : formatArea(c.area)}</td>
                  ))}
                </tr>
                <tr>
                  <th scope="row">Density</th>
                  {columns.map((c) => (
                    <td key={itemToParam(c.item)}>
                      {c.density === null ? '—' : formatDensity(c.density)}
                    </td>
                  ))}
                </tr>
                {columns.some((c) => c.item.kind === 'county') ? (
                  <tr>
                    <th scope="row">Natural hazard risk</th>
                    {columns.map((c) => (
                      <td key={itemToParam(c.item)}>
                        {c.item.kind === 'county' ? (c.risk ?? '—') : 'n/a'}
                      </td>
                    ))}
                  </tr>
                ) : null}
                {PROFILE_METRICS.map((m) => (
                  <tr key={m.label}>
                    <th scope="row">{m.label}</th>
                    {columns.map((c) => (
                      <td key={itemToParam(c.item)}>{show(m, c.profile)}</td>
                    ))}
                  </tr>
                ))}
              </tbody>
            </table>
          </div>
          <p className="fact-note">
            Population and area: Census Population Estimates and Gazetteer. Everything below them:
            American Community Survey 5-year estimates, which carry wide margins of error for small
            areas. A dash means no published value; hazard risk is available for counties only.
          </p>
        </>
      )}
    </div>
  )
}
