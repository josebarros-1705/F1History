import { Link, NavLink, useLocation } from 'react-router-dom'
import { ThemeToggle } from './ThemeToggle'
import './SiteHeader.css'

export function SiteHeader() {
  // DESIGN.md: the header shares its page's measure so the wordmark and the page's left
  // edge sit on the same line. The homepage is the one page wider than --shell, so the
  // header widens with it rather than floating narrower than the content beneath.
  const isWideRoute = useLocation().pathname === '/'

  return (
    <header className="site-header">
      <div className={`site-header__inner${isWideRoute ? ' site-header__inner--wide' : ''}`}>
        <Link to="/" className="site-header__mark">
          <span className="site-header__mark-accent">F1</span> Portal
        </Link>

        <nav className="site-header__nav" aria-label="Sections">
          <NavLink
            to="/tracks"
            className={({ isActive }) =>
              `site-header__link${isActive ? ' site-header__link--active' : ''}`
            }
          >
            Tracks
          </NavLink>
          <NavLink
            to="/drivers"
            className={({ isActive }) =>
              `site-header__link${isActive ? ' site-header__link--active' : ''}`
            }
          >
            Drivers
          </NavLink>
        </nav>

        <div className="site-header__actions">
          <ThemeToggle />
        </div>
      </div>
    </header>
  )
}
