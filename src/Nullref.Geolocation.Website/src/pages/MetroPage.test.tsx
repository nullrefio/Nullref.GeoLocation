import { screen } from '@testing-library/react'
import { Route, Routes } from 'react-router-dom'
import { describe, expect, it, vi } from 'vitest'
import { json, mockFetch, renderApp } from '../test/render'
import MetroPage from './MetroPage'

vi.mock('../components/CountyMap', () => ({
  default: ({ counties }: { counties: unknown[] }) => (
    <div data-testid="map">{counties.length} counties</div>
  ),
}))

const metro = {
  code: '12060',
  title: 'Atlanta-Sandy Springs-Roswell, GA',
  type: 'Metropolitan Statistical Area',
  csaTitle: 'Atlanta--Athens-Clarke County--Sandy Springs, GA',
  population: 6411149,
  populationYear: 2025,
  counties: [
    { fips: '13121', name: 'Fulton County', state: 'GA', population: 1100000 },
    { fips: '13135', name: 'Gwinnett County', state: 'GA', population: 980000 },
  ],
}

const page = () => (
  <Routes>
    <Route path="/metro/:cbsa" element={<MetroPage />} />
  </Routes>
)

describe('MetroPage', () => {
  it('shows the metro area, its map and its counties', async () => {
    const fn = mockFetch(() => json(metro))
    renderApp(page(), '/metro/12060')
    expect(await screen.findByRole('heading', { name: metro.title })).toBeInTheDocument()
    expect(screen.getByText(/6,411,149 people \(2025\)/)).toBeInTheDocument()
    expect(screen.getByTestId('map')).toHaveTextContent('2 counties')
    expect(screen.getByRole('link', { name: 'Fulton County, GA' })).toHaveAttribute(
      'href',
      '/county/13121',
    )
    expect(String(fn.mock.calls[0][0])).toContain('/Location/metro/12060')
  })

  it('says so when the metro area does not exist', async () => {
    mockFetch(() => new Response(null, { status: 404 }))
    renderApp(page(), '/metro/00000')
    expect(await screen.findByRole('heading', { name: 'No such metro area' })).toBeInTheDocument()
  })
})
