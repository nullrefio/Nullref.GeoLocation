// @vitest-environment jsdom
import { readFileSync } from 'node:fs'
import { resolve } from 'node:path'
import { describe, expect, it } from 'vitest'
import HomePage from '../pages/HomePage'
import { json, mockFetch, renderApp } from '../test/render'
import * as api from './api'

/**
 * The committed swagger.json is the API's contract. These tests fail when the website calls, or advertises, a route
 * the API does not serve (for instance after a route is renamed).
 */
const swagger = JSON.parse(
  readFileSync(
    resolve(__dirname, '../../../Nullref.Geolocation.ApiGateway/generated/swagger.json'),
    'utf8',
  ),
) as { paths: Record<string, unknown> }

const templates = Object.keys(swagger.paths).map((p) => p.replace('/api/v1/Location/', ''))
const matcher = (template: string) => new RegExp(`^${template.replace(/\{[^}]+\}/g, '[^/]+')}$`)

const served = (path: string) => templates.some((t) => matcher(t).test(path))

describe('API contract', () => {
  it('every request the client can make is a route in swagger.json', async () => {
    const seen: string[] = []
    mockFetch((url) => {
      seen.push(url.pathname.replace(/^\/api\/v1\/Location\//, ''))
      return json({})
    })
    await Promise.all([
      api.fetchNearby(1, 2, 10),
      api.fetchSuggestions('atl'),
      api.fetchStates(),
      api.fetchCounty('13121'),
      api.fetchCounties('GA'),
      api.fetchMetro('12060'),
      api.fetchZipCounties('30301'),
      api.fetchZipInfo('30301'),
      api.fetchZipBoundary('30301'),
      api.fetchZipProfile('30301'),
      api.fetchCityProfile('Atlanta', 'GA'),
      api.fetchCountyProfile('13121'),
      api.fetchCityDetails('Atlanta', 'GA'),
      api.fetchSources(),
    ])
    expect(seen.length).toBe(14)
    for (const path of seen) expect(served(path), `${path} is not in swagger.json`).toBe(true)
  })

  it('every endpoint listed on the home page is a route in swagger.json', () => {
    renderApp(<HomePage />)
    const listed = Array.from(document.querySelectorAll('.endpoint-list code')).map((el) =>
      (el.textContent ?? '').replace('/api/v1/Location/', '').replace(/\?.*$/, ''),
    )
    expect(listed.length).toBeGreaterThan(15)
    for (const path of listed) expect(served(path), `${path} is not in swagger.json`).toBe(true)
  })

  it('every public route is listed on the home page', () => {
    renderApp(<HomePage />)
    const text = Array.from(document.querySelectorAll('.endpoint-list code'))
      .map((el) => el.textContent ?? '')
      .join('\n')
    for (const template of templates) {
      expect(text, `${template} is missing from the home page endpoint list`).toContain(template)
    }
  })
})
