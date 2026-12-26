import { describe, expect, it } from 'vitest'
import type { CountyInfo } from './api'
import {
  METRICS,
  binOf,
  filterCounties,
  markerRadius,
  metricByKey,
  quantileBreaks,
  sortByMetric,
  totalPopulation,
} from './explore'

const counties: CountyInfo[] = [
  {
    fips: '13121',
    name: 'Fulton County',
    state: 'GA',
    population: 1100000,
    density: 2100,
    nriRiskRating: 'Relatively Moderate',
    nriRiskScore: 70,
    metro: 'Atlanta-Sandy Springs-Roswell, GA',
  },
  {
    fips: '13135',
    name: 'Gwinnett County',
    state: 'GA',
    population: 980000,
    density: 2300,
    nriRiskRating: 'Relatively Low',
    nriRiskScore: 40,
    metro: 'Atlanta-Sandy Springs-Roswell, GA',
  },
  {
    fips: '48201',
    name: 'Harris County',
    state: 'TX',
    population: 4800000,
    density: 2800,
    nriRiskRating: 'Very High',
    nriRiskScore: 99,
  },
  { fips: '48301', name: 'Loving County', state: 'TX', population: null, density: null },
]

describe('quantileBreaks and binOf', () => {
  it('splits skewed values into bins of similar size', () => {
    const values = Array.from({ length: 100 }, (_, i) => (i + 1) ** 2)
    const breaks = quantileBreaks(values, 5)
    expect(breaks).toHaveLength(5)
    expect(breaks[4]).toBe(10000)
    const counts = [0, 0, 0, 0, 0]
    for (const v of values) counts[binOf(v, breaks)]++
    expect(counts).toEqual([20, 20, 20, 20, 20])
  })

  it('returns no breaks for no values and clamps out-of-range values', () => {
    expect(quantileBreaks([])).toEqual([])
    expect(binOf(5, [1, 2, 3])).toBe(2)
    expect(binOf(0, [1, 2, 3])).toBe(0)
  })
})

describe('markerRadius', () => {
  it('grows with population and stays within bounds', () => {
    expect(markerRadius(null)).toBe(3)
    expect(markerRadius(100)).toBe(3)
    expect(markerRadius(1000000)).toBeGreaterThan(markerRadius(100000))
    expect(markerRadius(500000000)).toBe(26)
  })
})

describe('filterCounties', () => {
  it('filters by state, rating and name or metro text', () => {
    expect(filterCounties(counties, { state: 'GA', text: '', risk: '' })).toHaveLength(2)
    expect(
      filterCounties(counties, { state: '', text: '', risk: 'Very High' }).map((c) => c.fips),
    ).toEqual(['48201'])
    expect(filterCounties(counties, { state: '', text: 'atlanta', risk: '' })).toHaveLength(2)
    expect(filterCounties(counties, { state: '', text: 'gwinnett', risk: '' })).toHaveLength(1)
  })
})

describe('sortByMetric', () => {
  it('sorts highest first with missing values last', () => {
    const sorted = sortByMetric(counties, metricByKey('population'))
    expect(sorted.map((c) => c.fips)).toEqual(['48201', '13121', '13135', '48301'])
  })

  it('falls back to population for an unknown metric key', () => {
    expect(metricByKey('nope')).toBe(METRICS[0])
    expect(metricByKey('risk').value(counties[2])).toBe(99)
  })
})

describe('totalPopulation', () => {
  it('ignores counties without a population', () => {
    expect(totalPopulation(counties)).toBe(6880000)
  })
})
