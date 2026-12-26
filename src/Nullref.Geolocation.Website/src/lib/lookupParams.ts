/** Lookup state <-> URL. Every lookup is a shareable URL: /lookup?mode=city&city=Atlanta&state=GA */

export type LookupMode = 'city' | 'zip' | 'coords' | 'search'

export const LOOKUP_MODES: readonly { value: LookupMode; label: string }[] = [
  { value: 'city', label: 'City & state' },
  { value: 'zip', label: 'ZIP code' },
  { value: 'search', label: 'Search' },
  { value: 'coords', label: 'Coordinates' },
]

export const DEFAULT_RADIUS = 25
export const RADIUS_OPTIONS = [5, 10, 25, 50, 100] as const

export interface LookupState {
  mode: LookupMode
  city: string
  /** Two-letter abbreviation, or a full state name typed by the user. */
  state: string
  zip: string
  term: string
  lat: string
  lng: string
  radius: number
}

export const EMPTY_LOOKUP: LookupState = {
  mode: 'city',
  city: '',
  state: '',
  zip: '',
  term: '',
  lat: '',
  lng: '',
  radius: DEFAULT_RADIUS,
}

export type LookupField = 'city' | 'state' | 'zip' | 'term' | 'lat' | 'lng'
export type LookupErrors = Partial<Record<LookupField, string>>

const isMode = (value: string | null): value is LookupMode =>
  LOOKUP_MODES.some((m) => m.value === value)

export function parseLookupParams(params: URLSearchParams): LookupState {
  const mode = params.get('mode')
  const radius = Number(params.get('radius'))
  return {
    mode: isMode(mode) ? mode : 'city',
    city: params.get('city') ?? '',
    state: params.get('state') ?? '',
    zip: params.get('zip') ?? '',
    term: params.get('term') ?? '',
    lat: params.get('lat') ?? '',
    lng: params.get('lng') ?? '',
    radius: (RADIUS_OPTIONS as readonly number[]).includes(radius) ? radius : DEFAULT_RADIUS,
  }
}

/** Only the current mode's fields are written, so a URL never carries stale inputs from another tab. */
export function toLookupParams(state: LookupState): URLSearchParams {
  const out = new URLSearchParams()
  const put = (key: string, value: string) => {
    const trimmed = value.trim()
    if (trimmed) out.set(key, trimmed)
  }
  out.set('mode', state.mode)
  switch (state.mode) {
    case 'city':
      put('city', state.city)
      put('state', state.state)
      break
    case 'zip':
      put('zip', state.zip)
      break
    case 'search':
      put('term', state.term)
      break
    case 'coords':
      put('lat', state.lat)
      put('lng', state.lng)
      break
  }
  if (state.radius !== DEFAULT_RADIUS) out.set('radius', String(state.radius))
  return out
}

export const lookupLink = (state: LookupState): string =>
  `/lookup?${toLookupParams(state).toString()}`

/** A coordinate string to a number, or null when it is blank or not finite. */
export function parseCoordinate(text: string): number | null {
  const trimmed = text.trim()
  if (!trimmed) return null
  const value = Number(trimmed)
  return Number.isFinite(value) ? value : null
}

const ZIP_PATTERN = /^\d{5}$/

/** Messages for the fields the current mode needs. An empty object means the lookup can run. */
export function validateLookup(state: LookupState): LookupErrors {
  const errors: LookupErrors = {}
  switch (state.mode) {
    case 'city':
      if (!state.city.trim()) errors.city = 'Enter a city.'
      if (!state.state.trim()) errors.state = 'Choose a state.'
      break
    case 'zip':
      if (!ZIP_PATTERN.test(state.zip.trim())) errors.zip = 'Enter a 5-digit ZIP code.'
      break
    case 'search':
      if (state.term.trim().length < 2) errors.term = 'Enter at least 2 characters.'
      break
    case 'coords': {
      const lat = parseCoordinate(state.lat)
      const lng = parseCoordinate(state.lng)
      if (lat === null || lat < -90 || lat > 90) errors.lat = 'Latitude is a number from -90 to 90.'
      if (lng === null || lng < -180 || lng > 180)
        errors.lng = 'Longitude is a number from -180 to 180.'
      break
    }
  }
  return errors
}

export const isLookupReady = (state: LookupState): boolean =>
  Object.keys(validateLookup(state)).length === 0

/** True when the URL asks for nothing yet (a fresh visit to /lookup). */
export const isLookupBlank = (state: LookupState): boolean =>
  !state.city.trim() &&
  !state.state.trim() &&
  !state.zip.trim() &&
  !state.term.trim() &&
  !state.lat.trim() &&
  !state.lng.trim()

/**
 * Where free text typed on the home page should go: a 5-digit ZIP and "City, ST" get their own
 * structured lookup; anything else goes to the free-form search.
 */
export function lookupStateForText(text: string): LookupState {
  const value = text.trim()
  if (ZIP_PATTERN.test(value)) return { ...EMPTY_LOOKUP, mode: 'zip', zip: value }
  const cityState = /^(.+?),\s*([A-Za-z]{2})$/.exec(value)
  if (cityState)
    return {
      ...EMPTY_LOOKUP,
      mode: 'city',
      city: cityState[1].trim(),
      state: cityState[2].toUpperCase(),
    }
  return { ...EMPTY_LOOKUP, mode: 'search', term: value }
}

/** Example lookups for the home page and the empty lookup page. Results always come live from the API. */
export const POPULAR_LOOKUPS: readonly { label: string; state: LookupState }[] = [
  { label: 'Atlanta, GA', state: { ...EMPTY_LOOKUP, mode: 'city', city: 'Atlanta', state: 'GA' } },
  { label: 'Austin, TX', state: { ...EMPTY_LOOKUP, mode: 'city', city: 'Austin', state: 'TX' } },
  { label: 'Denver, CO', state: { ...EMPTY_LOOKUP, mode: 'city', city: 'Denver', state: 'CO' } },
  { label: 'Seattle, WA', state: { ...EMPTY_LOOKUP, mode: 'city', city: 'Seattle', state: 'WA' } },
  { label: 'ZIP 10001', state: { ...EMPTY_LOOKUP, mode: 'zip', zip: '10001' } },
  { label: 'ZIP 90210', state: { ...EMPTY_LOOKUP, mode: 'zip', zip: '90210' } },
]
