import type { Page, Route } from '@playwright/test'

export const states = [
  { id: 1, name: 'Georgia', abbr: 'GA' },
  { id: 2, name: 'Texas', abbr: 'TX' },
]

export const atlanta = {
  id: 10,
  name: '30301',
  city: 'Atlanta',
  state: 'GA',
  latitude: 33.749,
  longitude: -84.388,
  country: 'US',
}

export const marietta = {
  id: 11,
  name: '30060',
  city: 'Marietta',
  state: 'GA',
  latitude: 33.95,
  longitude: -84.55,
  country: 'US',
}

export const fulton = {
  id: 1,
  fips: '13121',
  name: 'Fulton County',
  state: 'GA',
  population: 1066710,
  populationYear: 2025,
  landAreaSqMi: 526.7,
  density: 2025.2,
  latitude: 33.79,
  longitude: -84.47,
  cbsaCode: '12060',
  metro: 'Atlanta-Sandy Springs-Alpharetta, GA',
  nriRiskRating: 'Relatively High',
  nriRiskScore: 91.2,
  topHazards: [{ hazard: 'Tornado', riskRating: 'Relatively High', riskScore: 88 }],
}

const dekalb = { id: 3, fips: '13089', name: 'DeKalb County', state: 'GA', population: 764382 }

export const metro = {
  id: 2,
  code: '12060',
  title: 'Atlanta-Sandy Springs-Alpharetta, GA',
  type: 'Metropolitan Statistical Area',
  population: 6411149,
  populationYear: 2025,
  counties: [fulton, dekalb],
}

/** 23 Georgia counties (Fulton first) and 2 Texas ones: 25 in all, so the ranked grid has three pages of 10. */
export const georgiaCounties = [
  fulton,
  ...Array.from({ length: 22 }, (_, i) => ({
    id: 100 + i,
    fips: String(13200 + i),
    name: `Sample ${String(i + 1).padStart(2, '0')} County`,
    state: 'GA',
    population: 900000 - i * 30000,
    density: 100 + i,
    landAreaSqMi: 300 + i,
    latitude: 32 + i * 0.05,
    longitude: -83 - i * 0.05,
    nriRiskRating: 'Relatively Low',
    nriRiskScore: 20 + i,
  })),
]

export const texasCounties = [
  {
    id: 300,
    fips: '48201',
    name: 'Harris County',
    state: 'TX',
    population: 4800000,
    density: 2800,
    landAreaSqMi: 1700,
    latitude: 29.8,
    longitude: -95.4,
    nriRiskRating: 'Very High',
    nriRiskScore: 99,
  },
  {
    id: 301,
    fips: '48113',
    name: 'Dallas County',
    state: 'TX',
    population: 2600000,
    density: 3000,
    landAreaSqMi: 870,
    latitude: 32.8,
    longitude: -96.8,
    nriRiskRating: 'Very High',
    nriRiskScore: 95,
  },
]

export const profile = {
  level: 'zcta',
  key: '30301',
  name: 'Atlanta',
  state: 'GA',
  profile: {
    survey: 'acs5-2024',
    medianAge: 34.5,
    medianHouseholdIncome: 61000,
    medianHouseholdIncomeMoe: 25000,
    households: 1200,
    povertyPct: 12.3,
  },
  stateProfile: { survey: 'acs5-2024', medianAge: 37.1, medianHouseholdIncome: 72000 },
  national: { survey: 'acs5-2024', medianAge: 39.1, medianHouseholdIncome: 80000 },
}

export const sources = [
  {
    id: 'geonames-us',
    name: 'GeoNames postal codes (US)',
    url: 'https://download.geonames.org/export/zip/US.zip',
    license: 'CC BY 4.0',
    attribution: 'Postal code data from GeoNames (geonames.org), licensed CC BY 4.0.',
    vintage: '2026-10',
    datasets: ['zip'],
    loadedAt: '2026-10-29T12:00:00',
  },
]

type Handler = (url: URL) => unknown | undefined
export type ApiOverrides = Record<string, number | Handler>

const json = (route: Route, body: unknown, status = 200) =>
  route.fulfill({ status, contentType: 'application/json', body: JSON.stringify(body) })

function defaultHandler(url: URL): unknown | undefined {
  const p = url.pathname.replace(/^.*\/Location\//, '')
  const q = url.searchParams
  if (p === 'states') return states
  if (p === 'zip') return q.get('term') === '30301' ? atlanta : undefined
  if (p === 'zip/city-state') return q.get('city') === 'Atlanta' ? atlanta : undefined
  if (p === 'zip/coordinates') return atlanta
  if (p === 'zip/radius') return [atlanta, marietta]
  if (p === 'lookup') return ['Atlanta, GA 30301', 'Atlantic Beach, FL 32233']
  if (p === 'zip/30301/profile') return profile
  if (p === 'zip/30301/county-split')
    return [{ fips: '13121', county: 'Fulton County', state: 'GA', share: 1 }]
  if (p === 'county/13121') return fulton
  if (p === 'county/13121/demographic-profile')
    return { profile: { medianHouseholdIncome: 80000, medianAge: 35.5, povertyPct: 12.3 } }
  if (p === 'metro/12060') return metro
  if (p === 'counties') return q.get('state') === 'TX' ? texasCounties : georgiaCounties
  if (p === 'city/profile') return { ...profile, level: 'place' }
  if (p === 'city/details') {
    return q.get('city') === 'Atlanta'
      ? {
          name: 'Atlanta',
          state: 'GA',
          description: 'capital of Georgia',
          wikipediaUrl: 'https://en.wikipedia.org/wiki/Atlanta',
          isCountySeat: true,
          county: 'Fulton County',
        }
      : { name: 'Austin', state: 'TX', population: 970000, landAreaSqMi: 300, density: 3200 }
  }
  if (p === 'sources') return sources
  return undefined
}

/**
 * Serves the GeoLocation API from fixtures. `overrides` maps an endpoint (e.g. 'sources') to a status code to
 * return with no body, or to a handler returning a body (undefined = 404). Requests are recorded in `calls`.
 */
export async function mockApi(page: Page, overrides: ApiOverrides = {}) {
  const calls: string[] = []
  await page.route('**/api/v1/Location/**', async (route) => {
    const url = new URL(route.request().url())
    calls.push(url.pathname.replace(/^.*\/Location\//, '') + url.search)
    const name = url.pathname.replace(/^.*\/Location\//, '')
    const override = overrides[name]
    if (typeof override === 'number') return route.fulfill({ status: override })
    const body = (typeof override === 'function' ? override : defaultHandler)(url)
    if (body === undefined) return route.fulfill({ status: 404 })
    return json(route, body)
  })
  // No network for the map tiles or the Swagger UI; the specs only check that links point there.
  await page.route('**/tile.openstreetmap.org/**', (route) => route.abort())
  await page.route('**/api/swagger**', (route) =>
    route.fulfill({ status: 200, contentType: 'text/html', body: '<h1>swagger</h1>' }),
  )
  return { calls }
}
