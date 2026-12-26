import { screen } from '@testing-library/react'
import userEvent from '@testing-library/user-event'
import { describe, expect, it } from 'vitest'
import { json, mockFetch, renderApp, states } from '../test/render'
import StatesPage from './StatesPage'

describe('StatesPage', () => {
  it('lists the states from the API and filters them', async () => {
    mockFetch(() => json(states))
    renderApp(<StatesPage />, '/states')

    const georgia = await screen.findByRole('link', { name: /Georgia/ })
    expect(georgia).toHaveAttribute('href', '/lookup?mode=city&state=GA')
    expect(screen.getByRole('link', { name: /Texas/ })).toBeInTheDocument()

    await userEvent.type(screen.getByLabelText('Filter'), 'tex')
    expect(screen.queryByRole('link', { name: /Georgia/ })).not.toBeInTheDocument()
    expect(screen.getByRole('link', { name: /Texas/ })).toBeInTheDocument()

    await userEvent.clear(screen.getByLabelText('Filter'))
    await userEvent.type(screen.getByLabelText('Filter'), 'zzz')
    expect(screen.getByText(/No state matches/)).toBeInTheDocument()
  })

  it('shows an error with retry when the API is down', async () => {
    mockFetch(() => new Response(null, { status: 503 }))
    renderApp(<StatesPage />, '/states')
    expect(
      await screen.findByRole('heading', { name: 'Could not load the states' }),
    ).toBeInTheDocument()
    expect(screen.getByRole('button', { name: 'Try again' })).toBeInTheDocument()
  })
})
