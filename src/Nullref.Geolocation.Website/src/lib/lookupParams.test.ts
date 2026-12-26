import { describe, expect, it } from 'vitest'
import {
  DEFAULT_RADIUS,
  EMPTY_LOOKUP,
  isLookupBlank,
  lookupLink,
  lookupStateForText,
  parseCoordinate,
  parseLookupParams,
  toLookupParams,
  validateLookup,
} from './lookupParams'

const parse = (query: string) => parseLookupParams(new URLSearchParams(query))

describe('parseLookupParams / toLookupParams', () => {
  it('defaults to an empty city lookup', () => {
    expect(parse('')).toEqual(EMPTY_LOOKUP)
  })

  it('ignores an unknown mode and an unsupported radius', () => {
    const state = parse('mode=nonsense&radius=7')
    expect(state.mode).toBe('city')
    expect(state.radius).toBe(DEFAULT_RADIUS)
  })

  it('round-trips each mode through the URL', () => {
    const cases = [
      { ...EMPTY_LOOKUP, mode: 'city' as const, city: 'Atlanta', state: 'GA' },
      { ...EMPTY_LOOKUP, mode: 'zip' as const, zip: '30301', radius: 50 },
      { ...EMPTY_LOOKUP, mode: 'search' as const, term: 'atl' },
      { ...EMPTY_LOOKUP, mode: 'coords' as const, lat: '33.749', lng: '-84.388' },
    ]
    for (const state of cases) expect(parse(toLookupParams(state).toString())).toEqual(state)
  })

  it('writes only the current mode, trimmed, and omits the default radius', () => {
    const params = toLookupParams({
      ...EMPTY_LOOKUP,
      mode: 'zip',
      zip: ' 30301 ',
      city: 'Stale',
      term: 'stale',
    })
    expect(params.toString()).toBe('mode=zip&zip=30301')
  })

  it('builds a lookup link', () => {
    expect(lookupLink({ ...EMPTY_LOOKUP, mode: 'city', city: 'St. Louis', state: 'MO' })).toBe(
      '/lookup?mode=city&city=St.+Louis&state=MO',
    )
  })
})

describe('validateLookup', () => {
  it('requires a city and a state', () => {
    expect(Object.keys(validateLookup(EMPTY_LOOKUP)).sort()).toEqual(['city', 'state'])
    expect(validateLookup({ ...EMPTY_LOOKUP, city: 'Atlanta', state: 'GA' })).toEqual({})
  })

  it.each([
    ['30301', true],
    ['3030', false],
    ['303011', false],
    ['abcde', false],
    ['', false],
  ])('ZIP %j valid=%s', (zip, valid) => {
    const errors = validateLookup({ ...EMPTY_LOOKUP, mode: 'zip', zip })
    expect(Object.keys(errors).length === 0).toBe(valid)
  })

  it('needs two characters to search', () => {
    expect(validateLookup({ ...EMPTY_LOOKUP, mode: 'search', term: 'a' }).term).toBeDefined()
    expect(validateLookup({ ...EMPTY_LOOKUP, mode: 'search', term: 'at' })).toEqual({})
  })

  it.each([
    ['33.7', '-84.3', true],
    ['90', '180', true],
    ['91', '0', false],
    ['0', '-181', false],
    ['', '0', false],
    ['abc', '0', false],
  ])('coordinates %s, %s valid=%s', (lat, lng, valid) => {
    const errors = validateLookup({ ...EMPTY_LOOKUP, mode: 'coords', lat, lng })
    expect(Object.keys(errors).length === 0).toBe(valid)
  })
})

describe('helpers', () => {
  it('parses coordinates strictly', () => {
    expect(parseCoordinate(' -84.388 ')).toBe(-84.388)
    expect(parseCoordinate('')).toBeNull()
    expect(parseCoordinate('12abc')).toBeNull()
    expect(parseCoordinate('Infinity')).toBeNull()
  })

  it('knows when the URL asks for nothing', () => {
    expect(isLookupBlank(EMPTY_LOOKUP)).toBe(true)
    expect(isLookupBlank({ ...EMPTY_LOOKUP, zip: '3' })).toBe(false)
  })

  it('routes home-page text to the right lookup', () => {
    expect(lookupStateForText('30301')).toMatchObject({ mode: 'zip', zip: '30301' })
    expect(lookupStateForText('Atlanta, ga')).toMatchObject({
      mode: 'city',
      city: 'Atlanta',
      state: 'GA',
    })
    expect(lookupStateForText('Atlanta, GA 30301')).toMatchObject({
      mode: 'search',
      term: 'Atlanta, GA 30301',
    })
    expect(lookupStateForText('  atl ')).toMatchObject({ mode: 'search', term: 'atl' })
  })
})
