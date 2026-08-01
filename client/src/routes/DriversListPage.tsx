import { useEffect, useState, type CSSProperties } from 'react'
import { Link, useSearchParams } from 'react-router-dom'
import { getDrivers, type DriverSummary } from '../api/client'
import { ChevronLeftIcon, ChevronRightIcon } from '../components/icons'
import './DriversListPage.css'

const PAGE_SIZE = 50
const SKELETON_ROWS = 10

export function DriversListPage() {
  const [searchParams, setSearchParams] = useSearchParams()
  const page = Math.max(1, Number(searchParams.get('page') ?? '1') || 1)

  const [items, setItems] = useState<DriverSummary[] | null>(null)
  const [totalCount, setTotalCount] = useState(0)
  const [error, setError] = useState<string | null>(null)

  useEffect(() => {
    let cancelled = false
    setItems(null)
    setError(null)

    getDrivers(page, PAGE_SIZE)
      .then((data) => {
        if (cancelled) return
        setItems(data.items)
        setTotalCount(data.totalCount)
      })
      .catch((err: Error) => {
        if (cancelled) return
        setError(err.message)
      })

    return () => {
      cancelled = true
    }
  }, [page])

  const totalPages = Math.max(1, Math.ceil(totalCount / PAGE_SIZE))

  function goToPage(next: number) {
    setSearchParams(next === 1 ? {} : { page: String(next) })
    window.scrollTo({ top: 0, behavior: 'smooth' })
  }

  return (
    <main className="drivers">
      <div className="drivers__intro rise">
        <h1 className="drivers__title">Drivers</h1>
        <p className="drivers__subtitle">
          {totalCount > 0
            ? `${totalCount.toLocaleString('en-GB')} drivers, 1950 to present`
            : 'Every driver to have entered a world championship race'}
        </p>
      </div>

      {error && (
        <div className="drivers__notice drivers__notice--error rise" role="alert">
          <strong>Could not load drivers.</strong>
          <span className="muted">{error}</span>
        </div>
      )}

      {!error && items && items.length === 0 && (
        <div className="drivers__notice rise">
          <strong>The archive is empty.</strong>
          <span className="muted">
            Run <code className="mono">POST /api/drivers/import</code> to populate it.
          </span>
        </div>
      )}

      {!error && (items === null || items.length > 0) && (
        <div className="drivers__table">
          <div className="drivers__row drivers__head" aria-hidden="true">
            <span>Code</span>
            <span>Driver</span>
            <span className="drivers__nationality">Nationality</span>
            <span className="drivers__number">No.</span>
            <span className="drivers__chevron" />
          </div>

          {items === null ? (
            <div className="drivers__list">
              {Array.from({ length: SKELETON_ROWS }, (_, index) => (
                <div
                  key={index}
                  className="drivers__row drivers__row--skeleton"
                  style={{ '--i': index } as CSSProperties}
                >
                  <span className="skeleton skeleton--code" />
                  <span className="skeleton skeleton--name" />
                  <span className="skeleton skeleton--nat drivers__nationality" />
                  <span className="skeleton skeleton--num drivers__number" />
                  <span className="drivers__chevron" />
                </div>
              ))}
              <span className="visually-hidden" role="status">
                Loading drivers
              </span>
            </div>
          ) : (
            <ul className="drivers__list" key={page}>
              {items.map((driver, index) => (
                <li key={driver.driverId} style={{ '--i': index } as CSSProperties}>
                  <Link to={`/drivers/${driver.driverId}`} className="drivers__row drivers__link">
                    <span className="mono drivers__code">{driver.code ?? '—'}</span>
                    <span className="drivers__name">
                      {driver.givenName} <strong>{driver.familyName}</strong>
                    </span>
                    <span className="drivers__nationality">{driver.nationality ?? '—'}</span>
                    <span className="mono drivers__number">{driver.permanentNumber ?? '—'}</span>
                    <ChevronRightIcon className="drivers__chevron" size={14} />
                  </Link>
                </li>
              ))}
            </ul>
          )}
        </div>
      )}

      {!error && items && items.length > 0 && totalPages > 1 && (
        <nav className="pager" aria-label="Pagination">
          <button
            type="button"
            onClick={() => goToPage(page - 1)}
            disabled={page <= 1}
            className="pager__btn"
          >
            <ChevronLeftIcon size={14} />
            Previous
          </button>
          <span className="pager__status">
            Page <span className="mono">{page}</span> of <span className="mono">{totalPages}</span>
          </span>
          <button
            type="button"
            onClick={() => goToPage(page + 1)}
            disabled={page >= totalPages}
            className="pager__btn"
          >
            Next
            <ChevronRightIcon size={14} />
          </button>
        </nav>
      )}
    </main>
  )
}
