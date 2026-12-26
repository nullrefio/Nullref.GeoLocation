import { screen } from '@testing-library/react'
import { describe, expect, it } from 'vitest'
import { Route, Routes } from 'react-router-dom'
import { json, mockFetch, renderApp } from '../test/render'
import CountyPage from './CountyPage'

const fulton = {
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

const metro = {
  id: 2,
  code: '12060',
  title: 'Atlanta-Sandy Springs-Alpharetta, GA',
  type: 'metro',
  population: 6411149,
  counties: [fulton, { id: 3, fips: '13089', name: 'DeKalb County', state: 'GA' }],
}

const page = (fips: string) =>
  renderApp(
    <Routes>
      <Route path="/county/:fips" element={<CountyPage />} />
    </Routes>,
    `/county/${fips}`,
  )

describe('CountyPage', () => {
  it('shows the county facts and the other counties in its metro area', async () => {
    mockFetch((url) =>
      url.pathname.endsWith('/county/13121')
        ? json(fulton)
        : url.pathname.endsWith('/metro/12060')
          ? json(metro)
          : undefined,
    )
    page('13121')

    expect(await screen.findByRole('heading', { name: 'Fulton County, GA' })).toBeInTheDocument()
    expect(screen.getByText('1,066,710')).toBeInTheDocument()
    expect(screen.getByText('526.7 sq mi')).toBeInTheDocument()
    expect(await screen.findByText('Relatively High')).toBeInTheDocument()
    expect(screen.getByText('Tornado')).toBeInTheDocument()
    expect(await screen.findByRole('link', { name: /DeKalb County/ })).toHaveAttribute(
      'href',
      '/county/13089',
    )
  })

  it('says so when the county does not exist', async () => {
    mockFetch(() => new Response(null, { status: 404 }))
    page('00000')
    expect(await screen.findByRole('heading', { name: 'No such county' })).toBeInTheDocument()
  })

  it('shows an error with retry when the API is down', async () => {
    mockFetch(() => new Response(null, { status: 503 }))
    page('13121')
    expect(
      await screen.findByRole('heading', { name: 'Could not load the county' }),
    ).toBeInTheDocument()
    expect(screen.getByRole('button', { name: 'Try again' })).toBeInTheDocument()
  })
})
