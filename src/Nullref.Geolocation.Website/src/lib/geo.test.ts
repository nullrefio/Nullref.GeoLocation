import { describe, expect, it } from 'vitest'
import {
  acsPeriod,
  coordinatesOf,
  formatCount,
  formatMiles,
  formatPlace,
  milesBetween,
  openStreetMapUrl,
  zipPopulationLabel,
} from './geo'

describe('milesBetween', () => {
  it('is zero for the same point', () => {
    const p = { latitude: 33.749, longitude: -84.388 }
    expect(milesBetween(p, p)).toBe(0)
  })

  it('matches the known Atlanta to Savannah distance (about 215 miles by air)', () => {
    const atlanta = { latitude: 33.749, longitude: -84.388 }
    const savannah = { latitude: 32.0809, longitude: -81.0912 }
    expect(milesBetween(atlanta, savannah)).toBeGreaterThan(205)
    expect(milesBetween(atlanta, savannah)).toBeLessThan(225)
  })

  it('is symmetric', () => {
    const a = { latitude: 40.7128, longitude: -74.006 }
    const b = { latitude: 34.0522, longitude: -118.2437 }
    expect(milesBetween(a, b)).toBeCloseTo(milesBetween(b, a), 6)
  })
})

describe('formatting', () => {
  it('formats miles with one decimal under 10', () => {
    expect(formatMiles(3.46)).toBe('3.5 mi')
    expect(formatMiles(24.6)).toBe('25 mi')
  })

  it('leaves out what the record does not have', () => {
    expect(formatPlace({ city: 'Atlanta', state: 'GA', name: '30301' })).toBe('Atlanta, GA 30301')
    expect(formatPlace({ city: 'Atlanta', state: 'GA', name: null })).toBe('Atlanta, GA')
    expect(formatPlace({ name: '30301' })).toBe('30301')
  })

  it('returns coordinates only when both exist', () => {
    expect(coordinatesOf({ latitude: 1, longitude: 2 })).toEqual({ latitude: 1, longitude: 2 })
    expect(coordinatesOf({ latitude: 1 })).toBeNull()
    expect(coordinatesOf({})).toBeNull()
  })

  it('builds an OpenStreetMap link', () => {
    expect(openStreetMapUrl(33.749, -84.388)).toContain('mlat=33.749&mlon=-84.388')
  })
})

describe('zip population', () => {
  it('formats counts and the ACS period', () => {
    expect(formatCount(1234567)).toBe('1,234,567')
    expect(acsPeriod(2024)).toBe('2020-2024')
  })

  it('shows the ACS figure with its source and year', () => {
    expect(
      zipPopulationLabel({ population: 19314, populationYear: 2024, isResidential: true }),
    ).toEqual({
      value: '19,314',
      note: 'Census ACS 2020-2024',
    })
  })

  it('labels PO-box ZIPs instead of showing a number', () => {
    expect(
      zipPopulationLabel({ population: null, isResidential: false, parentZcta: '30303' }),
    ).toEqual({
      value: 'PO box / non-residential ZIP',
      note: 'Inside ZIP area 30303',
    })
  })

  it('shows nothing when the API has no population information', () => {
    expect(zipPopulationLabel({})).toBeNull()
  })
})

describe('area and density', () => {
  it('formats square miles and density', async () => {
    const { formatArea, formatDensity } = await import('./geo')
    expect(formatArea(526.74)).toBe('526.7 sq mi')
    expect(formatArea(2.345)).toBe('2.35 sq mi')
    expect(formatDensity(3052.4)).toBe('3,052 / sq mi')
  })
})
