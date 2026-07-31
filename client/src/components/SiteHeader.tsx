import { Link } from 'react-router-dom'
import './SiteHeader.css'

export function SiteHeader() {
  return (
    <header className="site-header">
      <Link to="/" className="site-header__mark">
        <span className="site-header__dot" aria-hidden="true" />
        F1PORTAL
      </Link>
      <span className="site-header__tag label">DRIVER ARCHIVE — 1950–PRESENT</span>
    </header>
  )
}
