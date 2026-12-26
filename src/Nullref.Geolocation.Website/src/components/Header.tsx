import { Link, NavLink } from 'react-router-dom'
import { ExternalLink } from './ExternalLink'
import { ThemeToggle } from './ThemeToggle'

export function Header() {
  return (
    <header className="site-header">
      <div className="container header-row">
        <Link to="/" className="brand">
          <span className="brand-mark" aria-hidden="true">
            <svg
              width="26"
              height="26"
              viewBox="0 0 24 24"
              fill="none"
              stroke="currentColor"
              strokeWidth="1.8"
            >
              <circle cx="12" cy="12" r="9" />
              <path d="M12 3v18M3 12h18" />
              <circle cx="12" cy="12" r="3" fill="currentColor" />
            </svg>
          </span>
          GeoLocation Lookup
        </Link>
        <nav aria-label="Main" className="nav">
          <NavLink to="/lookup">Lookup</NavLink>
          <NavLink to="/explore">Explore</NavLink>
          <NavLink to="/compare">Compare</NavLink>
          <NavLink to="/states">States</NavLink>
          <ExternalLink href="/api/swagger">API</ExternalLink>
          <ThemeToggle />
          <Link className="nav-cta" to="/lookup">
            Look up a place
          </Link>
        </nav>
      </div>
    </header>
  )
}
