import type { CountyInfo } from './api'
import { formatArea, formatCount, formatDensity } from './geo'

export type MetricKey = 'population' | 'density' | 'landArea' | 'risk'

export interface Metric {
  key: MetricKey
  label: string
  /** One sentence shown under the map. */
  note: string
  value: (c: CountyInfo) => number | null
  format: (v: number) => string
}

const num = (v: number | null | undefined): number | null =>
  typeof v === 'number' && Number.isFinite(v) ? v : null

export const METRICS: Metric[] = [
  {
    key: 'population',
    label: 'Population',
    note: 'Census Population Estimates, July 1 2025.',
    value: (c) => num(c.population),
    format: formatCount,
  },
  {
    key: 'density',
    label: 'Density',
    note: 'Residents per square mile of land.',
    value: (c) => num(c.density),
    format: formatDensity,
  },
  {
    key: 'landArea',
    label: 'Land area',
    note: 'Square miles of land, from the Census Gazetteer.',
    value: (c) => num(c.landAreaSqMi),
    format: formatArea,
  },
  {
    key: 'risk',
    label: 'Natural hazard risk',
    note: 'FEMA National Risk Index composite score, 0 to 100.',
    value: (c) => num(c.nriRiskScore),
    format: (v) => v.toFixed(1),
  },
]

export const metricByKey = (key: string | null | undefined): Metric =>
  METRICS.find((m) => m.key === key) ?? METRICS[0]

/** Five-step sequential ramp, light to dark; readable on the map's light OpenStreetMap tiles. */
export const RAMP = ['#cfe3f6', '#8fc1ea', '#4a95d6', '#1f66ad', '#0b3d6e']

/** FEMA's rating names, lowest to highest. */
export const RISK_RATINGS = [
  'Very Low',
  'Relatively Low',
  'Relatively Moderate',
  'Relatively High',
  'Very High',
]

/**
 * Upper bounds of each colour bin, so the bins hold roughly equal numbers of counties. County data is heavily
 * skewed (Los Angeles is 10 million, many counties are under 5,000), so equal-width bins would paint almost
 * every county the lightest colour.
 */
export function quantileBreaks(values: number[], bins = RAMP.length): number[] {
  const sorted = values.filter(Number.isFinite).sort((a, b) => a - b)
  if (sorted.length === 0) return []
  const breaks: number[] = []
  for (let i = 1; i <= bins; i++) {
    const idx = Math.min(sorted.length - 1, Math.ceil((i / bins) * sorted.length) - 1)
    breaks.push(sorted[idx])
  }
  return breaks
}

/** The bin index (0-based) a value falls in. */
export function binOf(value: number, breaks: number[]): number {
  for (let i = 0; i < breaks.length; i++) if (value <= breaks[i]) return i
  return Math.max(0, breaks.length - 1)
}

/** Marker radius in pixels: area proportional to population, clamped so tiny counties stay visible. */
export function markerRadius(population: number | null | undefined): number {
  if (typeof population !== 'number' || population <= 0) return 3
  return Math.max(3, Math.min(26, Math.sqrt(population) / 38))
}

export interface CountyFilter {
  /** State abbreviation, or '' for every state. */
  state: string
  /** Part of a county or metro name, case-insensitive. */
  text: string
  /** A FEMA rating name, or '' for any. */
  risk: string
}

export function filterCounties(counties: CountyInfo[], f: CountyFilter): CountyInfo[] {
  const needle = f.text.trim().toLowerCase()
  return counties.filter((c) => {
    if (f.state && c.state?.toLowerCase() !== f.state.toLowerCase()) return false
    if (f.risk && c.nriRiskRating !== f.risk) return false
    if (needle) {
      const hay = `${c.name ?? ''} ${c.metro ?? ''}`.toLowerCase()
      if (!hay.includes(needle)) return false
    }
    return true
  })
}

/** Highest value first; counties with no value last. */
export function sortByMetric(counties: CountyInfo[], metric: Metric): CountyInfo[] {
  return [...counties].sort((a, b) => {
    const av = metric.value(a)
    const bv = metric.value(b)
    if (av === null && bv === null) return (a.name ?? '').localeCompare(b.name ?? '')
    if (av === null) return 1
    if (bv === null) return -1
    return bv - av
  })
}

/** Counties that can be drawn: those with coordinates. */
export const hasPoint = (
  c: CountyInfo,
): c is CountyInfo & { latitude: number; longitude: number } =>
  typeof c.latitude === 'number' && typeof c.longitude === 'number'

/** Sum of populations, ignoring counties with none. */
export const totalPopulation = (counties: CountyInfo[]): number =>
  counties.reduce((sum, c) => sum + (c.population ?? 0), 0)
