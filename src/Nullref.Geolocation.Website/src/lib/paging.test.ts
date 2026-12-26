import { describe, expect, it } from 'vitest'
import { DEFAULT_PAGE_SIZE, paginate } from './paging'

const list = Array.from({ length: 23 }, (_, i) => i + 1)

describe('paginate', () => {
  it('defaults to a page size of 10', () => {
    expect(DEFAULT_PAGE_SIZE).toBe(10)
    const p = paginate(list, 1)
    expect(p.items).toHaveLength(10)
    expect(p.totalPages).toBe(3)
    expect(p.firstIndex).toBe(1)
  })
  it('returns the short last page', () => {
    const p = paginate(list, 3)
    expect(p.items).toEqual([21, 22, 23])
    expect(p.firstIndex).toBe(21)
  })
  it('clamps out-of-range and invalid page numbers', () => {
    expect(paginate(list, 99).pageNumber).toBe(3)
    expect(paginate(list, 0).pageNumber).toBe(1)
    expect(paginate(list, Number.NaN).pageNumber).toBe(1)
  })
  it('handles an empty list', () => {
    const p = paginate([], 1)
    expect(p.items).toEqual([])
    expect(p.totalPages).toBe(1)
  })
})
