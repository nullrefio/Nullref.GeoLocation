import { describe, expect, it } from 'vitest'
import { MAX_COMPARE, itemToParam, parseItem, parseItems, splitCity, toParams } from './compare'

describe('parseItem', () => {
  it('accepts a ZIP, a city and a county', () => {
    expect(parseItem('zip:30301')).toEqual({ kind: 'zip', key: '30301' })
    expect(parseItem('county:13121')).toEqual({ kind: 'county', key: '13121' })
    expect(parseItem('city:Atlanta , ga')).toEqual({ kind: 'city', key: 'Atlanta,GA' })
  })

  it('rejects malformed values', () => {
    for (const bad of [
      '',
      'zip',
      'zip:123',
      'zip:abcde',
      'county:1',
      'city:Atlanta',
      'planet:Mars',
      'city:,GA',
    ]) {
      expect(parseItem(bad)).toBeNull()
    }
  })
})

describe('parseItems and toParams', () => {
  it('round-trips, drops invalid and duplicate entries and caps the count', () => {
    const params = new URLSearchParams()
    for (const v of [
      'zip:30301',
      'ZIP:30301',
      'zip:30301',
      'bad',
      'city:Austin,TX',
      'county:48201',
      'zip:10001',
      'zip:60601',
    ]) {
      params.append('p', v)
    }
    const items = parseItems(params)
    expect(items.map(itemToParam)).toEqual([
      'zip:30301',
      'city:Austin,TX',
      'county:48201',
      'zip:10001',
    ])
    expect(items).toHaveLength(MAX_COMPARE)
    expect(parseItems(toParams(items))).toEqual(items)
  })
})

describe('splitCity', () => {
  it('splits on the last comma', () => {
    expect(splitCity('Winston-Salem,NC')).toEqual({ city: 'Winston-Salem', state: 'NC' })
  })
})
