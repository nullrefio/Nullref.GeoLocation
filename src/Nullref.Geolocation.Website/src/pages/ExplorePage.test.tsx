import { screen, within } from '@testing-library/react'
import userEvent from '@testing-library/user-event'
import { describe, expect, it, vi } from 'vitest'
import { json, mockFetch, renderApp, states } from '../test/render'
import ExplorePage from './ExplorePage'

// Leaflet needs a real canvas; the map is covered by the data helpers' tests and by hand.
vi.mock('../components/CountyMap', () => ({
  default: ({ counties, metric }: { counties: unknown[]; metric: { key: string } }) => (
    <div data-testid="map">{`${counties.length} on map by ${metric.key}`}</div>
  ),
}))

const ga = [
  {
    fips: '13121',
    name: 'Fulton County',
    state: 'GA',
    population: 1100000,
    density: 2100,
    landAreaSqMi: 526,
    latitude: 33.8,
    longitude: -84.4,
    nriRiskRating: 'Relatively Moderate',
    nriRiskScore: 70,
    cbsaCode: '12060',
    metro: 'Atlanta, GA',
  },
  {
    fips: '13135',
    name: 'Gwinnett County',
    state: 'GA',
    population: 980000,
    density: 2300,
    landAreaSqMi: 430,
    latitude: 33.9,
    longitude: -84.0,
    nriRiskRating: 'Relatively Low',
    nriRiskScore: 40,
    cbsaCode: '12060',
    metro: 'Atlanta, GA',
  },
]
const tx = [
  {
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
]

function api(url: URL) {
  if (url.pathname.endsWith('/states')) return json(states)
  if (url.pathname.endsWith('/counties')) {
    return json(url.searchParams.get('state') === 'GA' ? ga : tx)
  }
}

describe('ExplorePage', () => {
  it('loads every state, ranks the counties and filters them', async () => {
    mockFetch(api)
    renderApp(<ExplorePage />, '/explore')

    expect(await screen.findByTestId('map')).toHaveTextContent('3 on map by population')
    const table = screen.getByRole('table')
    const rows = within(table).getAllByRole('row').slice(1)
    expect(rows[0]).toHaveTextContent('Harris County, TX')
    expect(rows[1]).toHaveTextContent('Fulton County, GA')
    expect(screen.getByText(/3 counties · 6,880,000 people/)).toBeInTheDocument()
    expect(within(table).getAllByRole('link', { name: 'Atlanta, GA' })[0]).toHaveAttribute(
      'href',
      '/metro/12060',
    )

    await userEvent.selectOptions(screen.getByLabelText('Colour by'), 'risk')
    expect(screen.getByTestId('map')).toHaveTextContent('by risk')

    await userEvent.selectOptions(screen.getByLabelText('Hazard rating'), 'Very High')
    expect(screen.getByTestId('map')).toHaveTextContent('1 on map')
    expect(screen.getByText(/1 counties/)).toBeInTheDocument()
  })

  it('starts from the filters in the URL and says when nothing matches', async () => {
    mockFetch(api)
    renderApp(<ExplorePage />, '/explore?state=GA&q=zzz')
    expect(await screen.findByRole('heading', { name: 'No counties match' })).toBeInTheDocument()
    expect(screen.getByLabelText('State')).toHaveValue('GA')
    expect(screen.getByLabelText('County or metro name')).toHaveValue('zzz')
  })

  it('reports states that failed to load', async () => {
    mockFetch((url) =>
      url.pathname.endsWith('/states') ? json(states) : new Response(null, { status: 503 }),
    )
    renderApp(<ExplorePage />, '/explore')
    expect(
      await screen.findByRole('heading', { name: 'Some states did not load' }),
    ).toBeInTheDocument()
  })
})
