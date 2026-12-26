import { screen } from '@testing-library/react'
import userEvent from '@testing-library/user-event'
import { describe, expect, it } from 'vitest'
import { Route, Routes, useLocation } from 'react-router-dom'
import { json, mockFetch, renderApp, states } from '../test/render'
import HomePage from './HomePage'

function Where() {
  const location = useLocation()
  return <p data-testid="where">{`${location.pathname}${location.search}`}</p>
}

function renderHome() {
  mockFetch((url) => (url.pathname.endsWith('/states') ? json(states) : json([])))
  return renderApp(
    <Routes>
      <Route path="/" element={<HomePage />} />
      <Route path="*" element={<Where />} />
    </Routes>,
  )
}

describe('HomePage', () => {
  it('markets the product and the API', async () => {
    renderHome()
    expect(screen.getByRole('heading', { level: 1 })).toHaveTextContent('in one request')
    expect(screen.getByRole('heading', { name: 'How it works' })).toBeInTheDocument()
    expect(screen.getByRole('link', { name: 'Explore the API' })).toHaveAttribute(
      'target',
      '_blank',
    )
    expect(screen.getByRole('link', { name: 'Explore the API' })).toHaveAttribute(
      'rel',
      'noopener noreferrer',
    )
    expect(await screen.findByText(/covers 2 states and territories/)).toBeInTheDocument()
  })

  it.each([
    ['30301', '/lookup?mode=zip&zip=30301'],
    ['Atlanta, GA', '/lookup?mode=city&city=Atlanta&state=GA'],
    ['atl', '/lookup?mode=search&term=atl'],
  ])('routes %j to %s', async (text, target) => {
    renderHome()
    await userEvent.type(screen.getByRole('combobox'), text)
    await userEvent.click(screen.getByRole('button', { name: 'Look up' }))
    expect(await screen.findByTestId('where')).toHaveTextContent(target)
  })

  it('does nothing for an empty search', async () => {
    renderHome()
    await userEvent.click(screen.getByRole('button', { name: 'Look up' }))
    expect(screen.queryByTestId('where')).not.toBeInTheDocument()
  })
})

describe('HomePage features', () => {
  it('presents the explorer, compare, demographics and hazard features with links', () => {
    renderApp(<HomePage />)
    expect(screen.getByRole('link', { name: 'Explore every county' })).toHaveAttribute(
      'href',
      '/explore',
    )
    expect(screen.getByRole('link', { name: 'Compare places' })).toHaveAttribute('href', '/compare')
    expect(screen.getByRole('link', { name: 'Natural hazard risk' })).toHaveAttribute(
      'href',
      '/explore?metric=risk',
    )
    expect(screen.getByRole('link', { name: 'Sources you can check' })).toHaveAttribute(
      'href',
      '/sources',
    )
    expect(screen.getByRole('link', { name: 'Demographics' })).toBeInTheDocument()
  })
})
