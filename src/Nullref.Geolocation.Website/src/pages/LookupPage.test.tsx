import { screen, within } from '@testing-library/react'
import userEvent from '@testing-library/user-event'
import { describe, expect, it, vi } from 'vitest'
import { atlanta, json, mockFetch, renderApp, states } from '../test/render'
import LookupPage from './LookupPage'

// Leaflet needs a real layout engine; the map has its own coverage in the browser.
vi.mock('../components/ZipMap', () => ({ default: () => <div data-testid="zip-map" /> }))

const marietta = {
  id: 11,
  name: '30060',
  city: 'Marietta',
  state: 'GA',
  latitude: 33.95,
  longitude: -84.55,
}

function api(overrides: (url: URL) => Response | undefined = () => undefined) {
  return mockFetch(
    (url) =>
      overrides(url) ??
      (url.pathname.endsWith('/states')
        ? json(states)
        : url.pathname.endsWith('/zip/city-state')
          ? json(atlanta)
          : url.pathname.endsWith('/zip/radius')
            ? json([atlanta, marietta])
            : url.pathname.endsWith('/zip')
              ? url.searchParams.get('term') === '30301'
                ? json(atlanta)
                : new Response(null, { status: 404 })
              : undefined),
  )
}

describe('LookupPage', () => {
  it('starts with a prompt and examples, and calls nothing', () => {
    const calls = api()
    renderApp(<LookupPage />, '/lookup')
    expect(screen.getByRole('heading', { name: 'Try one of these' })).toBeInTheDocument()
    expect(screen.getByRole('link', { name: 'Atlanta, GA' })).toHaveAttribute(
      'href',
      '/lookup?mode=city&city=Atlanta&state=GA',
    )
    expect(calls.mock.calls.every(([u]) => String(u).endsWith('/states'))).toBe(true)
  })

  it('shows the match, the nearby ZIPs and the request for a city lookup in the URL', async () => {
    api()
    renderApp(<LookupPage />, '/lookup?mode=city&city=Atlanta&state=GA')

    expect(await screen.findByRole('heading', { name: 'Atlanta, GA' })).toBeInTheDocument()
    expect(await screen.findByText('Georgia (GA)', { selector: 'dd' })).toBeInTheDocument()
    expect(screen.getByText('33.7490')).toBeInTheDocument()

    const nearby = await screen.findByRole('region', { name: 'Nearby ZIP codes' })
    expect(within(nearby).getByText('1 other ZIP codes within 25 miles')).toBeInTheDocument()
    expect(within(nearby).getByRole('link', { name: /30060/ })).toHaveAttribute(
      'href',
      '/lookup?mode=zip&zip=30060',
    )
    // the origin ZIP is not listed as its own neighbour
    expect(within(nearby).queryByRole('link', { name: /30301/ })).not.toBeInTheDocument()

    expect(screen.getByText(/city-state\?city=Atlanta&state=GA/)).toBeInTheDocument()
  })

  it('asks the API for the chosen radius', async () => {
    const calls = api()
    renderApp(<LookupPage />, '/lookup?mode=zip&zip=30301')
    await screen.findByRole('region', { name: 'Nearby ZIP codes' })

    await userEvent.selectOptions(screen.getByLabelText('Radius'), '50')

    await screen.findByText(/within 50 miles/)
    const urls = calls.mock.calls.map(([u]) => String(u))
    expect(urls.some((u) => u.includes('radiusMiles=50'))).toBe(true)
  })

  it('says so when nothing matches, instead of showing a result', async () => {
    api()
    renderApp(<LookupPage />, '/lookup?mode=zip&zip=00000')
    expect(await screen.findByRole('heading', { name: 'No match found' })).toBeInTheDocument()
    expect(screen.queryByRole('heading', { name: 'Atlanta, GA' })).not.toBeInTheDocument()
  })

  it('shows the error and a retry when the API fails, with no stub data', async () => {
    api((url) => (url.pathname.endsWith('/zip') ? new Response(null, { status: 500 }) : undefined))
    renderApp(<LookupPage />, '/lookup?mode=zip&zip=30301')
    expect(await screen.findByRole('heading', { name: 'The lookup failed' })).toBeInTheDocument()
    expect(screen.getByRole('button', { name: 'Try again' })).toBeInTheDocument()
    expect(screen.queryByText('30301', { selector: '.result-zip' })).not.toBeInTheDocument()
  })

  it('explains an incomplete URL instead of calling the API', async () => {
    const calls = api()
    renderApp(<LookupPage />, '/lookup?mode=zip&zip=12')
    expect(
      await screen.findByRole('heading', { name: 'That lookup is incomplete' }),
    ).toBeInTheDocument()
    expect(calls.mock.calls.some(([u]) => String(u).includes('/zip?'))).toBe(false)
  })

  it('runs a lookup from the form and shows the result', async () => {
    api()
    renderApp(<LookupPage />, '/lookup')
    await userEvent.click(screen.getByRole('radio', { name: 'ZIP code' }))
    await userEvent.type(screen.getByRole('textbox', { name: 'ZIP code' }), '30301')
    await userEvent.click(screen.getByRole('button', { name: 'Look up' }))
    expect(await screen.findByRole('heading', { name: 'Atlanta, GA' })).toBeInTheDocument()
  })
})
