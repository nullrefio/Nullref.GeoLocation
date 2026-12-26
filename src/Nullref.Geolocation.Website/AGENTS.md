# AGENTS.md

## What this is

The public React 18 + TypeScript + Vite website for the GeoLocation platform: look up a ZIP code by city and state, a city by ZIP, search as you type, find the ZIP nearest a coordinate, and list ZIP codes within a radius. It has a marketing home page, a lookup page, a states page, a county explorer map, metro pages and a compare tool. **It has no backend of its own: it only exercises the GeoLocation API** (`Nullref.Geolocation.ApiGateway`). No login, no accounts. Not part of `Nullref.GeoLocation.slnx`.

Master rules: [`../../AGENTS.md`](../../AGENTS.md) and the coding standard `C:\code\standards.md` (section 26, Frontend, applies). Stack and config follow the sibling Nullref sites.

## Layout

- `src/lib/api.ts`: the only code that calls `fetch`. Wire types come from `src/lib/api-schema.d.ts` (generated, do not edit). `lookupRequest(state)` turns the lookup form state into the one request to make (or null while the inputs are invalid) and its URL, which the "API request" panel shows.
- `src/lib/queries.ts`: TanStack Query hooks and the single `queryKeys` factory.
- `src/lib/lookupParams.ts`: lookup state <-> URL (`/lookup?mode=city&city=Atlanta&state=GA`), validation, and where free text from the home page is routed. Every lookup is a shareable URL.
- `src/lib/geo.ts`: formatters, haversine distance (display only, next to the API's radius results), OpenStreetMap link.
- `src/lib/theme.ts`: the one place that sets `data-theme` (stored in `localStorage` key `geo-theme`, else the system setting). `index.html` has an inline script that sets it before first paint; keep the two in step.
- `src/index.css`: design tokens (light on `:root`, dark on `[data-theme='dark']`) and all component styles. The dark palette is (near-black `#0a0a11`, indigo `#5b4cf0`, mint `#36e6a0`, amber/pink/sky/violet brights; Inter Tight, Inter, JetBrains Mono). The light palette keeps the same hues, darkened where text sits on a pale background.
- `src/components/`, `src/pages/` (all routes lazy-loaded): Home (marketing), Lookup (with a lazy-loaded Leaflet/OpenStreetMap `ZipMap`), States, County (`/county/:fips`), ZIP and city demographic profiles (`/zip/:zip`, `/city/:state/:city`), Sources (`/sources`), Explore (`/explore`: all counties on a canvas Leaflet map, `CountyMap`, coloured by population, density, land area or FEMA risk in quantile bins, with state/rating/name filters kept in the URL and a bordered, paginated ranked table: `CountyTable` + `lib/paging.ts`, 10 rows per page with Previous/Next, mirroring the platform's `PagingCriteriaModel` default; paging is client-side because the API has no all-counties call), Metro (`/metro/:cbsa`), Compare (`/compare?p=zip:30301&p=city:Atlanta,GA&p=county:13121`, up to four places), NotFound. A ZIP lookup also shows the counties the ZIP spans (`ZipCounties`).

## API endpoints used

`Location/zip` (free text), `zip/city-state`, `zip/coordinates` (`isExact=false`), `zip/radius`, `lookup` (type-ahead), `states`, `county/{fips}`, `counties` (one call per state for the explorer; there is no all-counties call), `metro/{cbsa}`, `zip/{zip}/county-split`, `zip/{zip}/boundary` (GeoJSON for the map), `zip/{zip}/profile`, `city/profile`, `city/details`, `county/{fips}/demographic-profile`, `sources`. Not used by the UI: `zip/validate` and `state` (the lookups already answer both; they are listed in the marketing page's endpoint list).

A 404 from a lookup endpoint means "no match" and is shown as such, not as an error.

## Commands

```
npm install
npm run dev          # Vite on :5174, proxies /api (incl. /api/swagger) to http://localhost:5200 (VITE_API_TARGET overrides)
npm run verify       # typecheck, lint, test, build
npm run e2e:install  # once: downloads Chromium for Playwright
npm run e2e          # Playwright specs in e2e/ (starts Vite on port 47161 itself; the API is mocked)
npm run api:types    # regenerate src/lib/api-schema.d.ts from ../Nullref.Geolocation.ApiGateway/generated/swagger.json
```

Run the ApiGateway first (`dotnet run` in `Nullref.Geolocation.ApiGateway`, port 5200). The committed contract is `generated/swagger.json`, written by `ApiGateway.Tests/ApiSpecTest`; regenerate the types whenever it changes.

## Conventions

- Components never call `fetch`; they use hooks from `queries.ts`.
- Colours only through `var(--color-*)`. `themeTokens.test.ts` fails on a hex value outside the token blocks, and checks WCAG AA for every text/background pair in both themes. Adding a token means adding it to both themes.
- Never show stub data on error. Loading, error, empty and no-match states are explicit (`Notice`, `SkeletonRows`).
- Links that leave the site use `ExternalLink` (`target="_blank"`, `rel="noopener noreferrer"`).
- Prettier: no semicolons, single quotes, width 100; `endOfLine: auto` keeps the repo's CRLF.

## Tests

`e2e/` holds the Playwright specs: one file per area (shell, home, lookup, states, county/metro, profiles, explore incl. the paginated, bordered ranked grid, compare, sources, responsive). `e2e/settings.ts` is the single place for the e2e web port (47161, override with `E2E_WEB_PORT`); `e2e/mockApi.ts` holds the fixtures and per-test overrides (a status code or a handler). Map tiles are blocked, so specs check the Leaflet container, not tiles.

`npm test` (Vitest, about 160 tests; `contract.test.tsx` fails when the client calls, or the home page lists, a route missing from the committed swagger.json, or a swagger route is missing from the home page list): URL round-trips and validation, API client (paths, 404 as null, error messages, network failure), distance maths, theme resolution and toggle, contrast of every token pair in both themes, the lookup form, type-ahead keyboard use, and the home, lookup and states pages against a mocked `fetch`.

## Deployment

The site is live at https://geolookup.cc/ (HTTPS, Let's Encrypt). The API has no CORS configuration, so the site is served from the same origin as `/api`: a reverse proxy serves the built files from `~/geolocation/dist` (bind-mounted as `/usr/share/nginx/html-geo`) and reverse-proxies `/api/` (incl. `/api/swagger`) to `geo-api`. The repo-root `deploy.bat` builds it (`npm ci` + `npm run build`) and ships `dist/` with the API; no `VITE_API_URL` is needed in production.

## Known gaps / verification status

- Built and tested in the agent workspace: typecheck, lint, 120 Vitest tests and the production build pass. Pages were also screenshotted in headless Chromium (light, dark, 390px wide, no horizontal overflow) **against a mock API, not the real ApiGateway or database**.
- Not verified against the real API: response shapes come from the committed swagger and the service source. Notably `GetZip` for non-numeric, comma-less terms groups by city and may return a record without a ZIP (`name`); the result card shows "—" for any missing field.
- Radius lookups at 100 miles in dense areas can return thousands of rows in one response (no paging in the API); the list renders 48 at a time.
- The Playwright specs run against the Vite dev server with the API mocked at the network layer (`e2e/mockApi.ts`), so they exercise the real UI and routing but not the real ApiGateway or database. They passed in Chromium (desktop and a Pixel 7 viewport) in the agent workspace; they are not wired into CI.
