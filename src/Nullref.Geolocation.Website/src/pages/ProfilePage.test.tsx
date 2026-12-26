import { screen } from '@testing-library/react'
import { describe, expect, it } from 'vitest'
import { Route, Routes } from 'react-router-dom'
import { json, mockFetch, renderApp } from '../test/render'
import { CityProfilePage, ZipProfilePage } from './ProfilePage'

const profile = {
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

describe('ZipProfilePage', () => {
  const page = (zip: string) =>
    renderApp(
      <Routes>
        <Route path="/zip/:zip" element={<ZipProfilePage />} />
      </Routes>,
      `/zip/${zip}`,
    )

  it('shows the profile next to state and national figures, with the margin of error', async () => {
    mockFetch((url) => (url.pathname.endsWith('/zip/30301/profile') ? json(profile) : undefined))
    page('30301')

    expect(await screen.findByRole('heading', { name: 'ZIP code 30301' })).toBeInTheDocument()
    expect(screen.getByText('34.5')).toBeInTheDocument()
    expect(screen.getByText('37.1')).toBeInTheDocument()
    expect(screen.getByText('39.1')).toBeInTheDocument()
    expect(screen.getByText(/± \$25,000 \(imprecise\)/)).toBeInTheDocument()
    expect(screen.getByText('12.3%')).toBeInTheDocument()
  })

  it('explains when a ZIP has no profile', async () => {
    mockFetch(() => new Response(null, { status: 404 }))
    page('30375')
    expect(
      await screen.findByRole('heading', { name: 'No demographic profile for this ZIP' }),
    ).toBeInTheDocument()
  })
})

describe('CityProfilePage', () => {
  it('loads the profile for the city in the URL', async () => {
    mockFetch((url) =>
      url.pathname.endsWith('/city/profile') &&
      url.searchParams.get('city') === 'Atlanta' &&
      url.searchParams.get('state') === 'GA'
        ? json({ ...profile, level: 'place' })
        : url.pathname.endsWith('/city/details')
          ? json({
              name: 'Atlanta',
              state: 'GA',
              description: 'capital of Georgia',
              wikipediaUrl: 'https://en.wikipedia.org/wiki/Atlanta',
              isCountySeat: true,
              county: 'Fulton County',
            })
          : undefined,
    )
    renderApp(
      <Routes>
        <Route path="/city/:state/:city" element={<CityProfilePage />} />
      </Routes>,
      '/city/GA/Atlanta',
    )
    expect(await screen.findByRole('heading', { name: 'Atlanta, GA' })).toBeInTheDocument()
    expect(await screen.findByText('$61,000')).toBeInTheDocument()
    expect(await screen.findByText('capital of Georgia')).toBeInTheDocument()
    expect(screen.getByRole('link', { name: /Wikipedia/ })).toHaveAttribute(
      'href',
      'https://en.wikipedia.org/wiki/Atlanta',
    )
    expect(screen.getByText(/County seat of Fulton County/)).toBeInTheDocument()
  })
})
