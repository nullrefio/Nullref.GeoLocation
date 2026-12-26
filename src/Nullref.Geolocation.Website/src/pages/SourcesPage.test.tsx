import { screen } from '@testing-library/react'
import { describe, expect, it } from 'vitest'
import { json, mockFetch, renderApp } from '../test/render'
import SourcesPage from './SourcesPage'

describe('SourcesPage', () => {
  it('lists each source with its vintage, licence and attribution', async () => {
    mockFetch((url) =>
      url.pathname.endsWith('/sources')
        ? json([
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
          ])
        : undefined,
    )
    renderApp(<SourcesPage />, '/sources')

    expect(await screen.findByRole('link', { name: 'GeoNames postal codes (US)' })).toBeInTheDocument()
    expect(screen.getByText(/Vintage 2026-10 · CC BY 4.0/)).toBeInTheDocument()
    expect(screen.getByText(/Postal code data from GeoNames/)).toBeInTheDocument()
  })

  it('shows an error with retry when the API is down', async () => {
    mockFetch(() => new Response(null, { status: 503 }))
    renderApp(<SourcesPage />, '/sources')
    expect(await screen.findByRole('heading', { name: 'Could not load the sources' })).toBeInTheDocument()
  })
})
