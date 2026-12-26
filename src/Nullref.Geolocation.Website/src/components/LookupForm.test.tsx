import { screen } from '@testing-library/react'
import userEvent from '@testing-library/user-event'
import { describe, expect, it, vi } from 'vitest'
import { EMPTY_LOOKUP } from '../lib/lookupParams'
import { json, mockFetch, renderApp, states } from '../test/render'
import { LookupForm } from './LookupForm'

const withStates = () =>
  mockFetch((url) => (url.pathname.endsWith('/states') ? json(states) : json([])))

describe('LookupForm', () => {
  it('submits a city and state', async () => {
    withStates()
    const onSubmit = vi.fn()
    renderApp(<LookupForm value={EMPTY_LOOKUP} onSubmit={onSubmit} />)

    await userEvent.type(screen.getByLabelText('City'), 'Atlanta')
    await screen.findByRole('option', { name: 'Georgia (GA)' })
    await userEvent.selectOptions(screen.getByLabelText('State'), 'GA')
    await userEvent.click(screen.getByRole('button', { name: 'Look up' }))

    expect(onSubmit).toHaveBeenCalledWith({ ...EMPTY_LOOKUP, city: 'Atlanta', state: 'GA' })
  })

  it('shows field errors on submit and does not call the API', async () => {
    withStates()
    const onSubmit = vi.fn()
    renderApp(<LookupForm value={EMPTY_LOOKUP} onSubmit={onSubmit} />)

    await userEvent.click(screen.getByRole('button', { name: 'Look up' }))

    expect(onSubmit).not.toHaveBeenCalled()
    expect(screen.getByText('Enter a city.')).toBeInTheDocument()
    expect(screen.getByText('Choose a state.')).toBeInTheDocument()
    expect(screen.getByLabelText('City')).toHaveAttribute('aria-invalid', 'true')
  })

  it('switches to ZIP code and validates five digits', async () => {
    withStates()
    const onSubmit = vi.fn()
    renderApp(<LookupForm value={EMPTY_LOOKUP} onSubmit={onSubmit} />)

    await userEvent.click(screen.getByRole('radio', { name: 'ZIP code' }))
    await userEvent.type(screen.getByRole('textbox', { name: 'ZIP code' }), '303')
    await userEvent.click(screen.getByRole('button', { name: 'Look up' }))
    expect(screen.getByText('Enter a 5-digit ZIP code.')).toBeInTheDocument()
    expect(onSubmit).not.toHaveBeenCalled()

    await userEvent.type(screen.getByRole('textbox', { name: 'ZIP code' }), '01')
    await userEvent.click(screen.getByRole('button', { name: 'Look up' }))
    expect(onSubmit).toHaveBeenCalledWith({ ...EMPTY_LOOKUP, mode: 'zip', zip: '30301' })
  })

  it('falls back to a text box for the state when the state list fails', async () => {
    mockFetch(() => new Response(null, { status: 500 }))
    renderApp(<LookupForm value={EMPTY_LOOKUP} onSubmit={vi.fn()} />)
    const input = await screen.findByPlaceholderText('GA')
    expect(input.tagName).toBe('INPUT')
  })

  it('picks a suggestion with the keyboard and submits it', async () => {
    mockFetch((url) =>
      url.pathname.endsWith('/lookup')
        ? json(['Atlanta, GA 30301', 'Atlantic City, NJ 08401'])
        : json(states),
    )
    const onSubmit = vi.fn()
    renderApp(<LookupForm value={{ ...EMPTY_LOOKUP, mode: 'search' }} onSubmit={onSubmit} />)

    await userEvent.type(screen.getByRole('combobox'), 'atl')
    await screen.findByRole('option', { name: 'Atlanta, GA 30301' })
    await userEvent.keyboard('{ArrowDown}{Enter}')

    expect(onSubmit).toHaveBeenCalledWith({
      ...EMPTY_LOOKUP,
      mode: 'search',
      term: 'Atlanta, GA 30301',
    })
  })
})
