export type CompareKind = 'zip' | 'city' | 'county'

export interface CompareItem {
  kind: CompareKind
  /** ZIP code, "City,ST", or county FIPS. */
  key: string
}

export const MAX_COMPARE = 4

const KINDS: CompareKind[] = ['zip', 'city', 'county']

/** "zip:30301", "city:Atlanta,GA" or "county:13121" -> an item, or null when it is not valid. */
export function parseItem(text: string): CompareItem | null {
  const i = text.indexOf(':')
  if (i < 0) return null
  const kind = text.slice(0, i) as CompareKind
  const key = text.slice(i + 1).trim()
  if (!KINDS.includes(kind) || !key) return null
  if (kind === 'zip' && !/^\d{5}$/.test(key)) return null
  if (kind === 'county' && !/^\d{5}$/.test(key)) return null
  if (kind === 'city' && !/^.+,\s*[A-Za-z]{2}$/.test(key)) return null
  return { kind, key: kind === 'city' ? normalizeCity(key) : key }
}

/** "atlanta , ga" -> "atlanta,GA". Case of the city is left for the API, which ignores it. */
function normalizeCity(key: string): string {
  const at = key.lastIndexOf(',')
  return `${key.slice(0, at).trim()},${key
    .slice(at + 1)
    .trim()
    .toUpperCase()}`
}

export const itemToParam = (item: CompareItem): string => `${item.kind}:${item.key}`

/** Valid, de-duplicated items from the `p` parameters, at most MAX_COMPARE. */
export function parseItems(params: URLSearchParams): CompareItem[] {
  const seen = new Set<string>()
  const items: CompareItem[] = []
  for (const raw of params.getAll('p')) {
    const item = parseItem(raw)
    if (!item) continue
    const id = itemToParam(item).toLowerCase()
    if (seen.has(id)) continue
    seen.add(id)
    items.push(item)
    if (items.length === MAX_COMPARE) break
  }
  return items
}

export function toParams(items: CompareItem[]): URLSearchParams {
  const params = new URLSearchParams()
  for (const item of items) params.append('p', itemToParam(item))
  return params
}

/** The city and state of a "City,ST" key. */
export function splitCity(key: string): { city: string; state: string } {
  const at = key.lastIndexOf(',')
  return { city: key.slice(0, at).trim(), state: key.slice(at + 1).trim() }
}
