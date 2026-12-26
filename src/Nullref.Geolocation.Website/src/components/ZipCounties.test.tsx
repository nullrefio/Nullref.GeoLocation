import { screen } from '@testing-library/react'
import { describe, expect, it } from 'vitest'
import { json, mockFetch, renderApp } from '../test/render'
import { ZipCounties } from './ZipCounties'

describe('ZipCounties', () => {
  it('lists the counties a ZIP spans with address shares', async () => {
    const fn = mockFetch(() =>
      json([
        {
          countyFips: '13089',
          county: 'DeKalb County',
          state: 'GA',
          totRatio: 0.7,
          resRatio: 0.8,
          busRatio: 0.2,
        },
        {
          countyFips: '13121',
          county: 'Fulton County',
          state: 'GA',
          totRatio: 0.3,
          resRatio: 0.2,
          busRatio: 0.8,
        },
      ]),
    )
    renderApp(<ZipCounties zip="30030" />)
    expect(await screen.findByRole('link', { name: 'DeKalb County, GA' })).toHaveAttribute(
      'href',
      '/county/13089',
    )
    expect(screen.getByText('70.0%')).toBeInTheDocument()
    expect(String(fn.mock.calls[0][0])).toContain('/zip/30030/county-split')
  })

  it('shows nothing for a ZIP in a single county', async () => {
    mockFetch(() =>
      json([{ countyFips: '13121', county: 'Fulton County', state: 'GA', totRatio: 1 }]),
    )
    const { container } = renderApp(<ZipCounties zip="30301" />)
    await new Promise((r) => setTimeout(r, 50))
    expect(container).toBeEmptyDOMElement()
  })
})
