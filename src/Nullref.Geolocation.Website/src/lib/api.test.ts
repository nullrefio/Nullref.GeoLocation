import { describe, expect, it, vi } from 'vitest'
import {
  ApiError,
  endpoint,
  fetchNearby,
  fetchStates,
  fetchSuggestions,
  lookupRequest,
  request,
  requestOptional,
} from './api'
import { EMPTY_LOOKUP } from './lookupParams'
import { atlanta, json, mockFetch, states } from '../test/render'

describe('lookupRequest', () => {
  it('is null until the inputs are valid', () => {
    expect(lookupRequest(EMPTY_LOOKUP)).toBeNull()
    expect(lookupRequest({ ...EMPTY_LOOKUP, mode: 'zip', zip: '123' })).toBeNull()
  })

  it('targets the right endpoint for each mode', () => {
    const path = (state: Parameters<typeof lookupRequest>[0]) => lookupRequest(state)?.path
    expect(path({ ...EMPTY_LOOKUP, mode: 'city', city: 'St. Louis', state: 'MO' })).toBe(
      '/api/v1/Location/zip/city-state?city=St.+Louis&state=MO',
    )
    expect(path({ ...EMPTY_LOOKUP, mode: 'zip', zip: '30301' })).toBe(
      '/api/v1/Location/zip?term=30301',
    )
    expect(path({ ...EMPTY_LOOKUP, mode: 'search', term: 'Atlanta, GA' })).toBe(
      '/api/v1/Location/zip?term=Atlanta%2C+GA',
    )
    expect(path({ ...EMPTY_LOOKUP, mode: 'coords', lat: '33.749', lng: '-84.388' })).toBe(
      '/api/v1/Location/zip/coordinates?latitude=33.749&longitude=-84.388&isExact=false',
    )
  })

  it('returns the place, and null for a 404', async () => {
    const calls = mockFetch((url) =>
      url.searchParams.get('term') === '30301'
        ? json(atlanta)
        : new Response(null, { status: 404 }),
    )
    const found = lookupRequest({ ...EMPTY_LOOKUP, mode: 'zip', zip: '30301' })
    const missing = lookupRequest({ ...EMPTY_LOOKUP, mode: 'zip', zip: '00000' })
    await expect(found?.run()).resolves.toEqual(atlanta)
    await expect(missing?.run()).resolves.toBeNull()
    expect(calls).toHaveBeenCalledTimes(2)
  })
})

describe('request errors', () => {
  it('turns a ProblemDetails body into the error message', async () => {
    mockFetch(() => json({ Title: 'Bad Request', Detail: 'term is required' }, 400))
    await expect(request(endpoint('zip'))).rejects.toMatchObject({
      status: 400,
      message: 'term is required',
    })
  })

  it('falls back to the status when the body is not JSON', async () => {
    mockFetch(() => new Response('oops', { status: 503 }))
    await expect(request('/x')).rejects.toMatchObject({
      status: 503,
      message: 'Request failed with status 503',
    })
  })

  it('has a friendly message for a rate limit', async () => {
    mockFetch(() => new Response(null, { status: 429 }))
    await expect(request('/x')).rejects.toThrow(/Too many requests/)
  })

  it('reports an unreachable service', async () => {
    vi.stubGlobal('fetch', vi.fn().mockRejectedValue(new TypeError('Failed to fetch')))
    const error = await request('/x').catch((e: unknown) => e)
    expect(error).toBeInstanceOf(ApiError)
    expect(error).toMatchObject({ status: 0, message: 'Could not reach the GeoLocation service.' })
  })

  it('still throws a non-404 error from requestOptional', async () => {
    mockFetch(() => new Response(null, { status: 500 }))
    await expect(requestOptional('/x')).rejects.toBeInstanceOf(ApiError)
  })
})

describe('list endpoints', () => {
  it('calls states, suggestions and radius with the documented parameters', async () => {
    const calls = mockFetch((url) => {
      if (url.pathname.endsWith('/states')) return json(states)
      if (url.pathname.endsWith('/lookup')) return json(['Atlanta, GA 30301'])
      if (url.pathname.endsWith('/zip/radius')) return json([atlanta])
      return undefined
    })
    await expect(fetchStates()).resolves.toEqual(states)
    await expect(fetchSuggestions('atl')).resolves.toEqual(['Atlanta, GA 30301'])
    await expect(fetchNearby(33.749, -84.388, 25)).resolves.toEqual([atlanta])
    const urls = calls.mock.calls.map(([u]) => String(u))
    expect(urls).toContain('/api/v1/Location/lookup?term=atl')
    expect(urls).toContain(
      '/api/v1/Location/zip/radius?latitude=33.749&longitude=-84.388&radiusMiles=25',
    )
  })
})
