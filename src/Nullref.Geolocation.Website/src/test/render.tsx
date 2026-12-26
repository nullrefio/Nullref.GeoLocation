import { QueryClient, QueryClientProvider } from '@tanstack/react-query'
import { render } from '@testing-library/react'
import type { ReactElement } from 'react'
import { MemoryRouter } from 'react-router-dom'
import { vi } from 'vitest'

export const json = (body: unknown, status = 200) =>
  new Response(JSON.stringify(body), { status, headers: { 'Content-Type': 'application/json' } })

/** Replaces fetch. The handler gets the parsed URL and returns a Response, or undefined for a 500. */
export function mockFetch(handler: (url: URL) => Response | undefined) {
  const fn = vi.fn(async (input: RequestInfo | URL) => {
    const url = new URL(String(input), 'http://localhost')
    return handler(url) ?? new Response('{}', { status: 500 })
  })
  vi.stubGlobal('fetch', fn)
  return fn
}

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

/** Retries are off so a failing call surfaces at once. */
export function renderApp(ui: ReactElement, route = '/') {
  const client = new QueryClient({ defaultOptions: { queries: { retry: false } } })
  return render(
    <QueryClientProvider client={client}>
      <MemoryRouter initialEntries={[route]}>{ui}</MemoryRouter>
    </QueryClientProvider>,
  )
}
