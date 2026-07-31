import { useEffect, useState } from 'react'
import { Link, useSearchParams } from 'react-router-dom'
import { getDrivers, type DriverSummary } from '../api/client'
import { ArrowLeftIcon, ArrowRightIcon } from '../components/icons'
import './DriversListPage.css'

const PAGE_SIZE = 50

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
  }

  return (
    <main className="drivers-list">
      <div className="drivers-list__masthead">
        <h1 className="drivers-list__title">Drivers</h1>
        <span className="mono drivers-list__count">
          {totalCount > 0 ? `${totalCount} ENTRIES` : '—'}
        </span>
      </div>

      {error && (
        <p className="drivers-list__error" role="alert">
          Could not load drivers — {error}
        </p>
      )}

      {!error && !items && <p className="drivers-list__loading label">Loading roster…</p>}

      {!error && items && items.length === 0 && (
        <p className="drivers-list__empty">
          No drivers found. Run <code className="mono">POST /api/drivers/import</code> to
          populate the archive.
        </p>
      )}

      {!error && items && items.length > 0 && (
        <>
          <div className="drivers-list__grid" role="table">
            <div className="drivers-list__row drivers-list__row--head label" role="row">
              <span role="columnheader">Code</span>
              <span role="columnheader">Driver</span>
              <span className="drivers-list__nationality" role="columnheader">
                Nationality
              </span>
              <span role="columnheader">№</span>
            </div>
            {items.map((driver) => (
              <Link
                key={driver.driverId}
                to={`/drivers/${driver.driverId}`}
                className="drivers-list__row drivers-list__row--data"
                role="row"
              >
                <span className="mono drivers-list__code" role="cell">
                  {driver.code ?? '-'}
                </span>
                <span role="cell">
                  {driver.givenName} <strong>{driver.familyName}</strong>
                </span>
                <span className="drivers-list__nationality" role="cell">
                  {driver.nationality ?? '-'}
                </span>
                <span className="mono" role="cell">
                  {driver.permanentNumber ?? '-'}
                </span>
              </Link>
            ))}
          </div>

          <nav className="drivers-list__pager" aria-label="Pagination">
            <button
              type="button"
              onClick={() => goToPage(page - 1)}
              disabled={page <= 1}
              className="drivers-list__pager-btn"
            >
              <ArrowLeftIcon /> PREV
            </button>
            <span className="mono drivers-list__pager-count">
              {String(page).padStart(2, '0')} / {String(totalPages).padStart(2, '0')}
            </span>
            <button
              type="button"
              onClick={() => goToPage(page + 1)}
              disabled={page >= totalPages}
              className="drivers-list__pager-btn"
            >
              NEXT <ArrowRightIcon />
            </button>
          </nav>
        </>
      )}
    </main>
  )
}
