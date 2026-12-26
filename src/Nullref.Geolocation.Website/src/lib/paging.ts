/** Mirrors the platform's PagingCriteriaModel: 1-based PageNumber, PageSize defaulting to 10. */
export const DEFAULT_PAGE_SIZE = 10

export interface PageSlice<T> {
  items: T[]
  pageNumber: number
  pageSize: number
  totalItems: number
  totalPages: number
  /** 1-based rank of the first item on the page. */
  firstIndex: number
}

/** Slices an in-memory list; an out-of-range page number is clamped to the nearest valid page. */
export function paginate<T>(
  list: readonly T[],
  pageNumber: number,
  pageSize = DEFAULT_PAGE_SIZE,
): PageSlice<T> {
  const size = Math.max(1, Math.floor(pageSize))
  const totalPages = Math.max(1, Math.ceil(list.length / size))
  const page = Math.min(Math.max(1, Math.floor(pageNumber) || 1), totalPages)
  const start = (page - 1) * size
  return {
    items: list.slice(start, start + size),
    pageNumber: page,
    pageSize: size,
    totalItems: list.length,
    totalPages,
    firstIndex: start + 1,
  }
}
