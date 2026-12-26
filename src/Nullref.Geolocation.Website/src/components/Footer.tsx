import { Link } from 'react-router-dom'
import { ExternalLink } from './ExternalLink'

export function Footer() {
  return (
    <footer className="site-footer">
      <div className="container">
        <div className="footer-columns">
          <div>
            <h2>GeoLocation Lookup</h2>
            <p>
              Find a U.S. ZIP code from a city and state, a city from a ZIP code, or the ZIP codes
              near any point, then go further: counties, metro areas, demographics and natural
              hazard risk, on a map or side by side. Every answer on this site is a live call to the
              Nullref GeoLocation API.
            </p>
          </div>
          <div>
            <h2>Explore</h2>
            <ul>
              <li>
                <Link to="/lookup">Look up a place</Link>
              </li>
              <li>
                <Link to="/explore">Explore counties on a map</Link>
              </li>
              <li>
                <Link to="/compare">Compare places</Link>
              </li>
              <li>
                <Link to="/states">States and territories</Link>
              </li>
              <li>
                <Link to="/sources">Data sources</Link>
              </li>
              <li>
                <ExternalLink href="/api/swagger">API reference</ExternalLink>
              </li>
            </ul>
          </div>
          <div>
            <h2>Lookups</h2>
            <ul>
              <li>City and state</li>
              <li>ZIP code</li>
              <li>Coordinates and radius</li>
              <li>County and metro area</li>
              <li>Demographics and hazard risk</li>
            </ul>
          </div>
        </div>
        <div className="footer-fine">
          Postal code data from{' '}
          <ExternalLink href="https://www.geonames.org">GeoNames</ExternalLink>, licensed{' '}
          <ExternalLink href="https://creativecommons.org/licenses/by/4.0/">CC BY 4.0</ExternalLink>
          . This product uses the Census Bureau Data API but is not endorsed or certified by the
          Census Bureau. Maps &copy;{' '}
          <ExternalLink href="https://www.openstreetmap.org/copyright">OpenStreetMap</ExternalLink>{' '}
          contributors. Census, HUD, BTS, USGS and FEMA data are public domain. Locations are
          approximate: a ZIP code is a mail delivery area, not a boundary. Built by{' '}
          <ExternalLink href="https://nullref.io">Nullref.io</ExternalLink>
        </div>
      </div>
    </footer>
  )
}
