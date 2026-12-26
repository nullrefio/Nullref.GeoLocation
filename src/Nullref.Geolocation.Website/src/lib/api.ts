import type { Feature } from 'geojson'
import type { components } from './api-schema'
import { parseCoordinate, validateLookup } from './lookupParams'
import type { LookupState } from './lookupParams'

/** Every wire type comes from the generated api-schema.d.ts; nothing here redeclares a response. */
type Schemas = components['schemas']
export type ZipInfo = Schemas['ZipInfo']
export type StateInfo = Schemas['StateInfo']
export type CountyInfo = Schemas['CountyInfo']
export type MetroInfo = Schemas['MetroInfo']
export type ZipCountyInfo = Schemas['ZipCountyInfo']
export type CityDetails = Schemas['CityDetails']
export type SourceInfo = Schemas['SourceInfo']
export type AreaProfile = Schemas['AreaProfile']
export type ProfileInfo = Schemas['ProfileInfo']

const BASE = (import.meta.env?.VITE_API_URL as string | undefined) ?? '/api/v1'

export class ApiError extends Error {
  readonly status: number

  constructor(status: number, message: string) {
    super(message)
    this.status = status
  }
}

/** The request URL for a Location endpoint: also what the "API request" panel shows. */
export function endpoint(name: string, params: Record<string, string | number | boolean> = {}) {
  const query = new URLSearchParams()
  for (const [key, value] of Object.entries(params)) query.set(key, String(value))
  const qs = query.toString()
  return `${BASE}/Location/${name}${qs ? `?${qs}` : ''}`
}

async function send(url: string, signal?: AbortSignal): Promise<Response> {
  try {
    return await fetch(url, { signal, headers: { Accept: 'application/json' } })
  } catch (error) {
    if (error instanceof DOMException && error.name === 'AbortError') throw error
    throw new ApiError(0, 'Could not reach the GeoLocation service.')
  }
}

async function failure(res: Response): Promise<ApiError> {
  let message = `Request failed with status ${res.status}`
  try {
    // ProblemDetails: read keys case-insensitively.
    const raw = (await res.json()) as Record<string, unknown>
    const body = Object.fromEntries(Object.entries(raw).map(([k, v]) => [k.toLowerCase(), v]))
    const text = body.detail ?? body.title
    if (typeof text === 'string' && text) message = text
  } catch {
    // not JSON: keep the status message
  }
  if (res.status === 429) message = 'Too many requests. Wait a moment and try again.'
  return new ApiError(res.status, message)
}

export async function request<T>(url: string, signal?: AbortSignal): Promise<T> {
  const res = await send(url, signal)
  if (!res.ok) throw await failure(res)
  return (await res.json()) as T
}

/** For endpoints that answer 404 when there is simply no match: that is an answer, not an error. */
export async function requestOptional<T>(url: string, signal?: AbortSignal): Promise<T | null> {
  const res = await send(url, signal)
  if (res.status === 404) return null
  if (!res.ok) throw await failure(res)
  return (await res.json()) as T
}

export interface LookupRequest {
  /** The request URL (path and query), shown to the user and used as the cache key. */
  path: string
  run: (signal?: AbortSignal) => Promise<ZipInfo | null>
}

/** The single-location request for a lookup, or null while the inputs are incomplete or invalid. */
export function lookupRequest(state: LookupState): LookupRequest | null {
  if (Object.keys(validateLookup(state)).length > 0) return null
  let path: string
  switch (state.mode) {
    case 'city':
      path = endpoint('zip/city-state', { city: state.city.trim(), state: state.state.trim() })
      break
    case 'zip':
      path = endpoint('zip', { term: state.zip.trim() })
      break
    case 'search':
      path = endpoint('zip', { term: state.term.trim() })
      break
    case 'coords':
      // isExact=false: the nearest ZIP to the point, not only an exact coordinate match.
      path = endpoint('zip/coordinates', {
        latitude: parseCoordinate(state.lat) as number,
        longitude: parseCoordinate(state.lng) as number,
        isExact: false,
      })
      break
  }
  return { path, run: (signal) => requestOptional<ZipInfo>(path, signal) }
}

export const nearbyPath = (latitude: number, longitude: number, radiusMiles: number) =>
  endpoint('zip/radius', { latitude, longitude, radiusMiles })

export const fetchNearby = (latitude: number, longitude: number, radiusMiles: number) =>
  request<ZipInfo[]>(nearbyPath(latitude, longitude, radiusMiles))

/** "City, State Zip" strings for a partial term, ordered by population. */
export const fetchSuggestions = (term: string, signal?: AbortSignal) =>
  request<string[]>(endpoint('lookup', { term }), signal)

export const fetchStates = () => request<StateInfo[]>(endpoint('states'))

export const countyPath = (fips: string) => endpoint(`county/${encodeURIComponent(fips)}`)

/** 404 means no such county. */
export const fetchCounty = (fips: string, signal?: AbortSignal) =>
  requestOptional<CountyInfo>(countyPath(fips), signal)

export const fetchCounties = (state: string, signal?: AbortSignal) =>
  request<CountyInfo[]>(endpoint('counties', { state }), signal)

export const fetchMetro = (cbsa: string, signal?: AbortSignal) =>
  requestOptional<MetroInfo>(endpoint(`metro/${encodeURIComponent(cbsa)}`), signal)

export const fetchZipCounties = (zip: string, signal?: AbortSignal) =>
  request<ZipCountyInfo[]>(endpoint(`zip/${encodeURIComponent(zip)}/county-split`), signal)

/** One ZIP code's record; 404 means the ZIP is not in the data. */
export const fetchZipInfo = (zip: string, signal?: AbortSignal) =>
  requestOptional<ZipInfo>(endpoint('zip', { term: zip }), signal)

/** The ZIP's ZCTA outline as GeoJSON; 404 means no boundary is loaded for it. */
export const fetchZipBoundary = (zip: string, signal?: AbortSignal) =>
  requestOptional<Feature>(endpoint(`zip/${encodeURIComponent(zip)}/boundary`), signal)

/** 404 means the ZIP has no ACS profile (no ZCTA, or the Census suppressed it). */
export const fetchZipProfile = (zip: string, signal?: AbortSignal) =>
  requestOptional<AreaProfile>(endpoint(`zip/${encodeURIComponent(zip)}/profile`), signal)

export const fetchCityProfile = (city: string, state: string, signal?: AbortSignal) =>
  requestOptional<AreaProfile>(endpoint('city/profile', { city, state }), signal)

export const fetchCountyProfile = (fips: string, signal?: AbortSignal) =>
  requestOptional<AreaProfile>(
    endpoint(`county/${encodeURIComponent(fips)}/demographic-profile`),
    signal,
  )

/** 404 means the city is unknown. */
export const fetchCityDetails = (city: string, state: string, signal?: AbortSignal) =>
  requestOptional<CityDetails>(endpoint('city/details', { city, state }), signal)

export const fetchSources = () => request<SourceInfo[]>(endpoint('sources'))
