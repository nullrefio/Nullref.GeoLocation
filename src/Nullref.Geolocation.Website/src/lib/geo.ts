const EARTH_RADIUS_MILES = 3958.8

const toRadians = (degrees: number) => (degrees * Math.PI) / 180

/** Great-circle distance in miles (haversine), for display next to the API's radius results. */
export function milesBetween(
  a: { latitude: number; longitude: number },
  b: { latitude: number; longitude: number },
): number {
  const dLat = toRadians(b.latitude - a.latitude)
  const dLng = toRadians(b.longitude - a.longitude)
  const h =
    Math.sin(dLat / 2) ** 2 +
    Math.cos(toRadians(a.latitude)) * Math.cos(toRadians(b.latitude)) * Math.sin(dLng / 2) ** 2
  return 2 * EARTH_RADIUS_MILES * Math.asin(Math.min(1, Math.sqrt(h)))
}

export const formatMiles = (miles: number): string =>
  miles < 10 ? `${miles.toFixed(1)} mi` : `${Math.round(miles)} mi`

export const formatCoordinate = (value: number): string => value.toFixed(4)

export const formatCoordinates = (latitude: number, longitude: number): string =>
  `${formatCoordinate(latitude)}, ${formatCoordinate(longitude)}`

export const openStreetMapUrl = (latitude: number, longitude: number): string =>
  `https://www.openstreetmap.org/?mlat=${latitude}&mlon=${longitude}#map=12/${latitude}/${longitude}`

/** "Atlanta, GA 30301", leaving out whatever the record does not have. */
export function formatPlace(place: {
  city?: string | null
  state?: string | null
  name?: string | null
}): string {
  const cityState = [place.city, place.state].filter(Boolean).join(', ')
  return [cityState, place.name].filter(Boolean).join(' ')
}

/** The record's coordinates, or null when the API left either one out. */
export function coordinatesOf(place: {
  latitude?: number
  longitude?: number
}): { latitude: number; longitude: number } | null {
  if (typeof place.latitude !== 'number' || typeof place.longitude !== 'number') return null
  return { latitude: place.latitude, longitude: place.longitude }
}

/** 1234567 -> "1,234,567". */
export const formatCount = (value: number): string => value.toLocaleString('en-US')

/** The ACS 5-year period ending in `year`: 2024 -> "2020-2024". */
export const acsPeriod = (year: number): string => `${year - 4}-${year}`

/**
 * What to show for a ZIP's population. A ZIP that is not a ZCTA (PO box, unique, military) has no residents of
 * its own, so it is labelled instead of showing a number.
 */
export function zipPopulationLabel(zip: {
  population?: number | null
  populationYear?: number | null
  isResidential?: boolean | null
  parentZcta?: string | null
}): { value: string; note?: string } | null {
  if (typeof zip.population === 'number') {
    return {
      value: formatCount(zip.population),
      note: zip.populationYear ? `Census ACS ${acsPeriod(zip.populationYear)}` : 'Census ACS',
    }
  }
  if (zip.isResidential === false) {
    return {
      value: 'PO box / non-residential ZIP',
      note: zip.parentZcta ? `Inside ZIP area ${zip.parentZcta}` : undefined,
    }
  }
  return null
}

/** Square miles with a sensible number of decimals: 1234.5678 -> "1,234.6 sq mi". */
export const formatArea = (sqMi: number): string =>
  `${sqMi.toLocaleString('en-US', { maximumFractionDigits: sqMi < 10 ? 2 : 1 })} sq mi`

/** People per square mile: 3052.4 -> "3,052 / sq mi". */
export const formatDensity = (perSqMi: number): string =>
  `${Math.round(perSqMi).toLocaleString('en-US')} / sq mi`

/** Current local time at a place, from its IANA zone, e.g. "3:42 PM EDT". Null for an unknown zone. */
export function localTime(timeZone: string | null | undefined, now: Date = new Date()): string | null {
  if (!timeZone) return null
  try {
    return new Intl.DateTimeFormat('en-US', {
      timeZone,
      hour: 'numeric',
      minute: '2-digit',
      timeZoneName: 'short',
    }).format(now)
  } catch {
    return null
  }
}

/** 61000 -> "$61,000". */
export const formatMoney = (value: number): string => `$${Math.round(value).toLocaleString('en-US')}`

/** 34.56 -> "34.6%". */
export const formatPct = (value: number): string => `${value.toFixed(1)}%`

/** An estimate whose margin of error is over `threshold` of its value is too imprecise to trust to the digit. */
export const isImprecise = (
  estimate: number | null | undefined,
  moe: number | null | undefined,
  threshold = 0.3,
): boolean => typeof estimate === 'number' && typeof moe === 'number' && estimate > 0 && moe / estimate > threshold

/** The year a survey id such as "acs5-2024" ends in, or null. */
export function surveyYear(survey: string | null | undefined): number | null {
  const year = Number(survey?.slice(-4))
  return Number.isInteger(year) && year > 1900 ? year : null
}
