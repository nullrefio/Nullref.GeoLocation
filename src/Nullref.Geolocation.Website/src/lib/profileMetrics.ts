import type { ProfileInfo } from './api'
import { formatCount, formatMoney, formatPct } from './geo'

const MISSING = '—'

export interface ProfileMetric {
  label: string
  value: (p: ProfileInfo) => number | null | undefined
  format: (v: number) => string
}

export const PROFILE_METRICS: ProfileMetric[] = [
  { label: 'Median age', value: (p) => p.medianAge, format: (v) => v.toFixed(1) },
  { label: 'Median household income', value: (p) => p.medianHouseholdIncome, format: formatMoney },
  { label: 'Per-capita income', value: (p) => p.perCapitaIncome, format: formatMoney },
  { label: 'Median home value', value: (p) => p.medianHomeValue, format: formatMoney },
  { label: 'Median gross rent', value: (p) => p.medianGrossRent, format: formatMoney },
  { label: 'Households', value: (p) => p.households, format: formatCount },
  { label: 'Housing units', value: (p) => p.housingUnits, format: formatCount },
  { label: 'Owner-occupied homes', value: (p) => p.ownerOccupiedPct, format: formatPct },
  { label: "Bachelor's degree or higher", value: (p) => p.bachelorsOrHigherPct, format: formatPct },
  { label: 'Below poverty line', value: (p) => p.povertyPct, format: formatPct },
  { label: 'Unemployment rate', value: (p) => p.unemploymentPct, format: formatPct },
]

export const show = (m: ProfileMetric, p: ProfileInfo | null | undefined): string => {
  const v = p ? m.value(p) : null
  return typeof v === 'number' ? m.format(v) : MISSING
}
