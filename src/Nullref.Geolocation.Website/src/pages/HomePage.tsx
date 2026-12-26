import { useState } from 'react'
import type { FormEvent, ReactNode } from 'react'
import { Link, useNavigate } from 'react-router-dom'
import { ExternalLink } from '../components/ExternalLink'
import { SuggestBox } from '../components/SuggestBox'
import { EMPTY_LOOKUP, POPULAR_LOOKUPS, lookupLink, lookupStateForText } from '../lib/lookupParams'
import { useStates } from '../lib/queries'
import { useDocumentMeta } from '../lib/useDocumentMeta'

function Icon({ children }: { children: ReactNode }) {
  return (
    <span className="feature-icon" aria-hidden="true">
      <svg
        width="22"
        height="22"
        viewBox="0 0 24 24"
        fill="none"
        stroke="currentColor"
        strokeWidth="1.8"
        strokeLinecap="round"
        strokeLinejoin="round"
      >
        {children}
      </svg>
    </span>
  )
}

const FEATURES: { title: string; text: string; icon: ReactNode; to: string }[] = [
  {
    title: 'City and state to ZIP',
    text: 'Type a city and pick a state. Get the ZIP code, its coordinates, county, metro area, time zone and elevation back in one request.',
    icon: <path d="M3 21h18M5 21V8l7-4 7 4v13M9 21v-6h6v6M9 11h.01M15 11h.01" />,
    to: '/lookup?mode=city',
  },
  {
    title: 'ZIP to city, county and metro',
    text: 'Enter a five-digit ZIP and see the city, county, metro area, congressional district, local time and the counties it crosses.',
    icon: (
      <path d="M12 21s7-6.2 7-11a7 7 0 10-14 0c0 4.8 7 11 7 11zM12 12a2.5 2.5 0 100-5 2.5 2.5 0 000 5z" />
    ),
    to: '/lookup?mode=zip',
  },
  {
    title: 'Maps with ZIP outlines',
    text: 'Every result is on an interactive map with the ZIP code’s real boundary and the ZIP codes around it.',
    icon: <path d="M9 4L3 6v14l6-2 6 2 6-2V4l-6 2-6-2zM9 4v14M15 6v14" />,
    to: '/lookup?mode=city&city=Atlanta&state=GA',
  },
  {
    title: 'Explore every county',
    text: 'One map of all U.S. counties. Colour by population, density, land area or hazard risk; filter by state or rating; rank them in a table.',
    icon: <path d="M4 20V10M10 20V4M16 20v-7M22 20H2" />,
    to: '/explore',
  },
  {
    title: 'Demographics',
    text: 'Median age, income, home values, rent, education, poverty and unemployment for a ZIP, city or county, next to the state and national figures.',
    icon: (
      <path d="M17 21v-2a4 4 0 00-4-4H7a4 4 0 00-4 4v2M10 11a4 4 0 100-8 4 4 0 000 8zM21 21v-2a4 4 0 00-3-3.9M16 3.1a4 4 0 010 7.8" />
    ),
    to: '/zip/30301',
  },
  {
    title: 'Natural hazard risk',
    text: 'FEMA National Risk Index rating, score and the worst hazards for every county, from wildfire to hurricane.',
    icon: <path d="M12 3l9 16H3L12 3zM12 10v4M12 17h.01" />,
    to: '/explore?metric=risk',
  },
  {
    title: 'Metro areas',
    text: 'See every county in a metro or micro area on a map, with the combined population and the larger combined area it belongs to.',
    icon: <path d="M3 21V9l6-3v15M9 21V12l6-3v12M15 21V6l6-3v18" />,
    to: '/metro/12060',
  },
  {
    title: 'Compare places',
    text: 'Put up to four ZIP codes, cities or counties side by side, and share the comparison as a link.',
    icon: (
      <path d="M8 3H5a2 2 0 00-2 2v14a2 2 0 002 2h3M16 3h3a2 2 0 012 2v14a2 2 0 01-2 2h-3M12 2v20" />
    ),
    to: '/compare',
  },
  {
    title: 'ZIP codes nearby',
    text: 'Pick a radius from 5 to 100 miles and list the ZIP codes around a place, nearest first. Or start from a coordinate.',
    icon: (
      <path d="M12 12m-2 0a2 2 0 104 0 2 2 0 10-4 0M12 12m-6 0a6 6 0 1012 0 6 6 0 10-12 0M12 12m-10 0a10 10 0 1020 0 10 10 0 10-20 0" />
    ),
    to: '/lookup?mode=coords',
  },
  {
    title: 'Search as you type',
    text: 'Suggestions appear as you type, ordered by population, as “City, ST ZIP” ready to use.',
    icon: <path d="M11 4a7 7 0 100 14 7 7 0 000-14zM21 21l-4.3-4.3" />,
    to: '/lookup?mode=search',
  },
  {
    title: 'Sources you can check',
    text: 'Every dataset, its licence and its vintage is listed, so you know where a number came from and how old it is.',
    icon: <path d="M4 4h12a4 4 0 014 4v12H8a4 4 0 01-4-4V4zM8 9h8M8 13h6" />,
    to: '/sources',
  },
  {
    title: 'See the real request',
    text: 'Every result shows the exact API call behind it and the JSON that came back.',
    icon: <path d="M8 9l-4 3 4 3M16 9l4 3-4 3M13.5 6l-3 12" />,
    to: '/lookup?mode=zip&zip=30301',
  },
]

const USES = [
  {
    title: 'Checkout and sign-up forms',
    text: 'Ask for a ZIP code and fill in the city and state, so people type less and make fewer mistakes.',
  },
  {
    title: 'Store and service-area finders',
    text: 'Start from a customer’s ZIP and list the ZIP codes within a radius to see who you can reach.',
  },
  {
    title: 'Data clean-up and enrichment',
    text: 'Turn city-and-state text in a spreadsheet or database into ZIP codes, coordinates, counties and metro areas.',
  },
  {
    title: 'Site selection and market sizing',
    text: 'Compare candidate cities or counties on population, income, home values and hazard risk before you commit.',
  },
  {
    title: 'Risk, insurance and planning',
    text: 'Pull a county’s natural hazard rating and demographics into underwriting, grants or emergency planning.',
  },
]

const STEPS = [
  {
    title: 'Pick a starting point',
    text: 'A ZIP code, a city and state, a few letters of a city, a coordinate, or a whole-country county map.',
  },
  {
    title: 'One REST call',
    text: 'The site sends a plain GET request to the GeoLocation API. No server of its own.',
  },
  {
    title: 'Slice it your way',
    text: 'Map it, rank it, compare it, or follow links from a ZIP to its county, metro area and demographics.',
  },
]

const ENDPOINTS = [
  ['zip?term=', 'free-text lookup: ZIP, “City, ST”, or part of a name'],
  ['zip/city-state', 'ZIP for a city and state'],
  ['zip/coordinates', 'nearest ZIP to a latitude and longitude'],
  ['zip/radius', 'ZIP codes within a radius, nearest first'],
  ['zip/validate', 'is this a known ZIP code?'],
  ['lookup?term=', 'type-ahead suggestions'],
  ['state', 'one state by name or abbreviation'],
  ['states', 'every state and territory'],
  ['county/{fips}', 'a county, with population, area and hazard risk'],
  ['counties?state=', 'the counties of a state'],
  ['metro/{cbsa}', 'a metro or micro area and its counties'],
  ['zip/{zip}/county-split', 'every county a ZIP touches, with the share of addresses in each'],
  ['zip/{zip}/boundary', 'the ZIP’s outline as GeoJSON'],
  ['zip/{zip}/profile', 'demographics for a ZIP, with state and U.S. figures'],
  ['city/profile?city=&state=', 'demographics for a city'],
  ['city/details?city=&state=', 'a city with Wikipedia and website links'],
  ['county/{fips}/demographic-profile', 'demographics for a county'],
  ['sources', 'data sources, licences and vintages'],
]

export default function HomePage() {
  const [text, setText] = useState('')
  const navigate = useNavigate()
  const states = useStates()
  useDocumentMeta(
    'GeoLocation Lookup | ZIP codes, cities and coordinates',
    'Look up any U.S. ZIP code, city and state, or coordinate, and find the ZIP codes around it. A front end for the Nullref GeoLocation API.',
  )

  const go = (value: string) => {
    if (value.trim()) navigate(lookupLink(lookupStateForText(value)))
  }
  const submit = (e: FormEvent) => {
    e.preventDefault()
    go(text)
  }
  const origin = typeof window !== 'undefined' ? window.location.origin : ''

  return (
    <div className="home">
      <section className="hero" aria-labelledby="home-title">
        <div className="hero-copy">
          <span className="eyebrow">U.S. location data API</span>
          <h1 id="home-title">
            From a ZIP code to a place, <span className="mint">in one request.</span>
          </h1>
          <p className="hero-sub">
            Look up a U.S. ZIP code, city or coordinate, then go further: its county and metro area,
            demographics, natural hazard risk, time zone and map. Explore every county or compare
            places side by side. Fast, structured and ready for your app.
          </p>
          <nav aria-label="Lookup by" className="mode-links">
            <ul className="chips">
              <li>
                <Link className="chip" to={lookupLink({ ...EMPTY_LOOKUP, mode: 'zip' })}>
                  ZIP code
                </Link>
              </li>
              <li>
                <Link className="chip" to={lookupLink({ ...EMPTY_LOOKUP, mode: 'city' })}>
                  City &amp; state
                </Link>
              </li>
              <li>
                <Link className="chip" to={lookupLink({ ...EMPTY_LOOKUP, mode: 'coords' })}>
                  Coordinates
                </Link>
              </li>
              <li>
                <Link className="chip" to="/explore">
                  County map
                </Link>
              </li>
              <li>
                <Link className="chip" to="/compare">
                  Compare
                </Link>
              </li>
            </ul>
          </nav>
          <form className="hero-form" onSubmit={submit} role="search">
            <SuggestBox
              id="home-q"
              label="City, state or ZIP"
              labelHidden
              value={text}
              onChange={setText}
              onPick={(value) => go(value)}
              placeholder="Try “Atlanta, GA” or 30301"
            />
            <button type="submit" className="btn">
              Look up
            </button>
          </form>
          <p className="hero-meta muted">
            <Link to="/lookup">Use the full lookup</Link>
            {states.isSuccess ? ` · covers ${states.data.length} states and territories` : ''}
          </p>
        </div>
        <div className="hero-card" role="group" aria-label="Example request and response">
          <div className="hero-card-bar">
            <span>GET /api/v1/Location/zip?term=30301</span>
            <b>Example</b>
          </div>
          <pre className="code">
            <code>{`{\n  "name": "30301",\n  "city": "Atlanta",\n  "state": "GA",\n  "county": "Fulton County",\n  "metro": "Atlanta-Sandy Springs-Roswell, GA",\n  "timeZone": "America/New_York",\n  "latitude": 33.749,\n  "longitude": -84.388\n}`}</code>
          </pre>
          <p className="hero-card-note">
            Illustrative response, shortened. The live API returns more fields; every result on this
            site comes straight from it.
          </p>
        </div>
      </section>

      <section aria-labelledby="home-popular">
        <h2 id="home-popular" className="section-title">
          Popular lookups
        </h2>
        <ul className="chips">
          {POPULAR_LOOKUPS.map((q) => (
            <li key={q.label}>
              <Link className="chip" to={lookupLink(q.state)}>
                {q.label}
              </Link>
            </li>
          ))}
        </ul>
      </section>

      <section aria-labelledby="home-features">
        <h2 id="home-features" className="section-title">
          From a ZIP code to the whole picture
        </h2>
        <ul className="features">
          {FEATURES.map((f) => (
            <li key={f.title} className="feature">
              <Icon>{f.icon}</Icon>
              <h3>
                <Link to={f.to}>{f.title}</Link>
              </h3>
              <p>{f.text}</p>
            </li>
          ))}
        </ul>
      </section>

      <section aria-labelledby="home-how">
        <h2 id="home-how" className="section-title">
          How it works
        </h2>
        <ol className="steps">
          {STEPS.map((s, i) => (
            <li key={s.title} className="step">
              <span className="step-number">STEP {i + 1}</span>
              <h3>{s.title}</h3>
              <p>{s.text}</p>
            </li>
          ))}
        </ol>
      </section>

      <section aria-labelledby="home-uses">
        <h2 id="home-uses" className="section-title">
          Built for real work
        </h2>
        <ul className="uses">
          {USES.map((u) => (
            <li key={u.title} className="use">
              <h3>{u.title}</h3>
              <p>{u.text}</p>
            </li>
          ))}
        </ul>
      </section>

      <section className="api-band" aria-labelledby="home-api">
        <div>
          <span className="kicker">For developers</span>
          <h2 id="home-api">Everything here is one REST API.</h2>
          <p>
            This site has no server of its own. It only calls the GeoLocation API, so anything you
            see here you can do from your own code.
          </p>
          <ul className="endpoint-list">
            {ENDPOINTS.map(([path, text]) => (
              <li key={path}>
                <code>/api/v1/Location/{path}</code>
                <span className="muted">{text}</span>
              </li>
            ))}
          </ul>
          <ExternalLink className="btn btn-mint" href="/api/swagger">
            Explore the API
          </ExternalLink>
        </div>
        <pre className="code" aria-label="Example requests">
          <code>{`curl "${origin}/api/v1/Location/zip/city-state?city=Atlanta&state=GA"\n\ncurl "${origin}/api/v1/Location/zip?term=30301"\n\ncurl "${origin}/api/v1/Location/zip/radius?latitude=33.749&longitude=-84.388&radiusMiles=10"\n\ncurl "${origin}/api/v1/Location/county/13121"\n\ncurl "${origin}/api/v1/Location/zip/30301/profile"`}</code>
        </pre>
      </section>

      <section className="callout" aria-labelledby="home-cta">
        <div>
          <h2 id="home-cta">Try it with your own ZIP code.</h2>
          <p>
            Enter a ZIP code or a city and see the result, and the request behind it, in seconds.
          </p>
        </div>
        <Link className="btn" to="/lookup">
          Look up a place
        </Link>
      </section>
    </div>
  )
}
