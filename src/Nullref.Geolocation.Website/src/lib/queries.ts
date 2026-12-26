import { keepPreviousData, useQueries, useQuery } from '@tanstack/react-query'
import {
  fetchCityDetails,
  fetchCityProfile,
  fetchCountyProfile,
  fetchCounties,
  fetchCounty,
  fetchMetro,
  fetchNearby,
  fetchSources,
  fetchStates,
  fetchSuggestions,
  fetchZipBoundary,
  fetchZipCounties,
  fetchZipProfile,
} from './api'
import type { LookupRequest } from './api'

export const queryKeys = {
  lookup: (path: string) => ['lookup', path] as const,
  nearby: (latitude: number, longitude: number, radiusMiles: number) =>
    ['nearby', latitude, longitude, radiusMiles] as const,
  suggestions: (term: string) => ['suggestions', term] as const,
  states: () => ['states'] as const,
  sources: () => ['sources'] as const,
  county: (fips: string) => ['county', fips] as const,
  counties: (state: string) => ['counties', state] as const,
  metro: (cbsa: string) => ['metro', cbsa] as const,
  zipCounties: (zip: string) => ['zip-counties', zip] as const,
  zipInfo: (zip: string) => ['zip-info', zip] as const,
  zipBoundary: (zip: string) => ['zip-boundary', zip] as const,
  zipProfile: (zip: string) => ['zip-profile', zip] as const,
  cityProfile: (city: string, state: string) => ['city-profile', city, state] as const,
  countyProfile: (fips: string) => ['county-profile', fips] as const,
  cityDetails: (city: string, state: string) => ['city-details', city, state] as const,
}

/** Runs the lookup for the current inputs. `request` is null until the inputs are valid. */
export function useLookup(request: LookupRequest | null) {
  return useQuery({
    queryKey: queryKeys.lookup(request?.path ?? ''),
    queryFn: ({ signal }) => (request as LookupRequest).run(signal),
    enabled: request !== null,
  })
}

export const useNearby = (latitude: number | null, longitude: number | null, radiusMiles: number) =>
  useQuery({
    queryKey: queryKeys.nearby(latitude ?? 0, longitude ?? 0, radiusMiles),
    queryFn: () => fetchNearby(latitude as number, longitude as number, radiusMiles),
    enabled: latitude !== null && longitude !== null,
  })

export const useSuggestions = (term: string) =>
  useQuery({
    queryKey: queryKeys.suggestions(term),
    queryFn: ({ signal }) => fetchSuggestions(term, signal),
    enabled: term.trim().length >= 2,
    placeholderData: keepPreviousData,
    retry: false,
  })

/** The state list barely changes: fetch once per session. */
export const useStates = () =>
  useQuery({ queryKey: queryKeys.states(), queryFn: fetchStates, staleTime: Infinity })

export const useCounty = (fips: string) =>
  useQuery({ queryKey: queryKeys.county(fips), queryFn: ({ signal }) => fetchCounty(fips, signal) })

export const useCounties = (state: string | null) =>
  useQuery({
    queryKey: queryKeys.counties(state ?? ''),
    queryFn: ({ signal }) => fetchCounties(state as string, signal),
    enabled: !!state,
  })

export const useMetro = (cbsa: string | null | undefined) =>
  useQuery({
    queryKey: queryKeys.metro(cbsa ?? ''),
    queryFn: ({ signal }) => fetchMetro(cbsa as string, signal),
    enabled: !!cbsa,
  })

export const useZipCounties = (zip: string | null | undefined) =>
  useQuery({
    queryKey: queryKeys.zipCounties(zip ?? ''),
    queryFn: ({ signal }) => fetchZipCounties(zip as string, signal),
    enabled: !!zip,
  })

export const useZipBoundary = (zip: string | null | undefined) =>
  useQuery({
    queryKey: queryKeys.zipBoundary(zip ?? ''),
    queryFn: ({ signal }) => fetchZipBoundary(zip as string, signal),
    enabled: !!zip,
    staleTime: Infinity,
  })

export const useZipProfile = (zip: string) =>
  useQuery({
    queryKey: queryKeys.zipProfile(zip),
    queryFn: ({ signal }) => fetchZipProfile(zip, signal),
  })

export const useCityProfile = (city: string, state: string) =>
  useQuery({
    queryKey: queryKeys.cityProfile(city, state),
    queryFn: ({ signal }) => fetchCityProfile(city, state, signal),
  })

export const useCountyProfile = (fips: string) =>
  useQuery({
    queryKey: queryKeys.countyProfile(fips),
    queryFn: ({ signal }) => fetchCountyProfile(fips, signal),
  })

export const useCityDetails = (city: string, state: string) =>
  useQuery({
    queryKey: queryKeys.cityDetails(city, state),
    queryFn: ({ signal }) => fetchCityDetails(city, state, signal),
  })

/** The sources change only when the data is reloaded: fetch once per session. */
export const useSources = () =>
  useQuery({ queryKey: queryKeys.sources(), queryFn: fetchSources, staleTime: Infinity })

/**
 * Every county of the given states, fetched one state per request (the API has no all-counties call) and
 * cached for the session. `loaded` counts finished states so a page can show progress.
 */
export function useAllCounties(states: string[]) {
  return useQueries({
    queries: states.map((s) => ({
      queryKey: queryKeys.counties(s),
      queryFn: ({ signal }: { signal: AbortSignal }) => fetchCounties(s, signal),
      staleTime: Infinity,
    })),
    combine: (results) => ({
      counties: results.flatMap((r) => r.data ?? []),
      loaded: results.filter((r) => r.isSuccess).length,
      failed: results.filter((r) => r.isError).length,
      total: results.length,
    }),
  })
}
