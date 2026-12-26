import { screen, within } from '@testing-library/react'
import userEvent from '@testing-library/user-event'
import { describe, expect, it } from 'vitest'
import { json, mockFetch, renderApp, states } from '../test/render'
import ComparePage from './ComparePage'

const county = {
  fips: '13121',
  name: 'Fulton County',
  state: 'GA',
  population: 1100000,
  density: 2100,
  landAreaSqMi: 526,
  nriRiskRating: 'Relatively Moderate',
}
const zip = {
  name: '30301',
  city: 'Atlanta',
  state: 'GA',
  population: 2000,
  landAreaSqMi: 1.5,
  density: 1333,
}
const profile = (income: number) => ({
  profile: { medianHouseholdIncome: income, medianAge: 35.5, povertyPct: 12.3 },
})

function api(url: URL) {
  const path = url.pathname
  if (path.endsWith('/states')) return json(states)
  if (path.endsWith('/county/13121')) return json(county)
  if (path.endsWith('/county/13121/demographic-profile')) return json(profile(80000))
  if (path.endsWith('/zip') && url.searchParams.get('term') === '30301') return json(zip)
  if (path.endsWith('/zip/30301/profile')) return json(profile(50000))
  if (path.endsWith('/city/details'))
    return json({
      name: 'Austin',
      state: 'TX',
      population: 970000,
      landAreaSqMi: 300,
      density: 3200,
    })
  if (path.endsWith('/city/profile')) return json(profile(90000))
  return new Response(null, { status: 404 })
}

describe('ComparePage', () => {
  it('shows chosen places side by side', async () => {
    mockFetch(api)
    renderApp(<ComparePage />, '/compare?p=county:13121&p=zip:30301&p=city:Austin,TX')
    const table = await screen.findByRole('table')
    expect(await within(table).findByText('1,100,000')).toBeInTheDocument()
    expect(within(table).getByRole('link', { name: 'Fulton County, GA' })).toHaveAttribute(
      'href',
      '/county/13121',
    )
    expect(within(table).getByRole('link', { name: 'Austin, TX' })).toBeInTheDocument()
    expect(within(table).getByText('$80,000', { exact: false })).toBeInTheDocument()
    expect(within(table).getByText('$90,000', { exact: false })).toBeInTheDocument()
    expect(within(table).getByText('Relatively Moderate')).toBeInTheDocument()
  })

  it('offers examples when empty, and ignores invalid places in the URL', async () => {
    mockFetch(api)
    renderApp(<ComparePage />, '/compare?p=zip:12&p=nonsense')
    expect(screen.getByRole('link', { name: 'Atlanta, Austin, Denver' })).toBeInTheDocument()
    expect(screen.queryByRole('table')).not.toBeInTheDocument()
  })

  it('adds a place from the form and rejects a bad ZIP code', async () => {
    mockFetch(api)
    renderApp(<ComparePage />, '/compare')
    await userEvent.type(screen.getByLabelText('ZIP code'), '12')
    await userEvent.click(screen.getByRole('button', { name: 'Add to comparison' }))
    expect(screen.getByRole('alert')).toHaveTextContent('five-digit ZIP')

    await userEvent.clear(screen.getByLabelText('ZIP code'))
    await userEvent.type(screen.getByLabelText('ZIP code'), '30301')
    await userEvent.click(screen.getByRole('button', { name: 'Add to comparison' }))
    expect(await screen.findByRole('table')).toBeInTheDocument()
    expect(await screen.findByText('$50,000', { exact: false })).toBeInTheDocument()

    await userEvent.click(screen.getByRole('button', { name: /^Remove/ }))
    expect(screen.queryByRole('table')).not.toBeInTheDocument()
  })
})
