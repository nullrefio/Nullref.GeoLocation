import { render, screen } from '@testing-library/react'
import userEvent from '@testing-library/user-event'
import { MemoryRouter } from 'react-router-dom'
import { describe, expect, it } from 'vitest'
import type { CountyInfo } from '../lib/api'
import { metricByKey } from '../lib/explore'
import { CountyTable } from './CountyTable'

const POPULATION = metricByKey('population')
const counties = Array.from({ length: 23 }, (_, i) => ({
  fips: String(10001 + i),
  name: `County ${i + 1}`,
  state: 'GA',
  population: 1000 - i,
})) as CountyInfo[]

function setup() {
  render(
    <MemoryRouter>
      <CountyTable counties={counties} metric={POPULATION} />
    </MemoryRouter>,
  )
}

describe('CountyTable paging', () => {
  it('shows 10 rows per page with a bordered wrapper', () => {
    setup()
    expect(screen.getAllByRole('row')).toHaveLength(11)
    expect(screen.getByRole('table').closest('.table-bordered')).not.toBeNull()
    expect(screen.getByRole('status')).toHaveTextContent('Page 1 of 3')
    expect(screen.getByRole('button', { name: 'Previous' })).toBeDisabled()
  })

  it('moves between pages and keeps the rank continuing', async () => {
    setup()
    await userEvent.click(screen.getByRole('button', { name: 'Next' }))
    expect(screen.getByRole('cell', { name: '11' })).toBeInTheDocument()
    await userEvent.click(screen.getByRole('button', { name: 'Next' }))
    expect(screen.getAllByRole('row')).toHaveLength(4)
    expect(screen.getByRole('button', { name: 'Next' })).toBeDisabled()
    expect(screen.getByRole('status')).toHaveTextContent('21–23 of 23')
  })
})
