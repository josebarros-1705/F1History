import { useEffect, useState } from 'react'
import { Link, useParams } from 'react-router-dom'
import { getDriverById, type DriverDetail } from '../api/client'
import { ArrowExternalIcon, ArrowLeftIcon } from '../components/icons'
import './DriverDetailPage.css'

type LoadState = 'loading' | 'not-found' | 'error' | 'ready'

function formatDate(iso: string | null): string {
  if (!iso) return '-'
  const date = new Date(iso)
  return date.toLocaleDateString('en-GB', { day: '2-digit', month: 'short', year: 'numeric' })
}

export function DriverDetailPage() {
  const { driverId } = useParams<{ driverId: string }>()
  const [driver, setDriver] = useState<DriverDetail | null>(null)
  const [state, setState] = useState<LoadState>('loading')

  useEffect(() => {
    let cancelled = false
    setState('loading')
    setDriver(null)

    if (!driverId) return

    getDriverById(driverId)
      .then((data) => {
        if (cancelled) return
        if (data === null) {
          setState('not-found')
        } else {
          setDriver(data)
          setState('ready')
        }
      })
      .catch(() => {
        if (!cancelled) setState('error')
      })

    return () => {
      cancelled = true
    }
  }, [driverId])

  if (state === 'loading') {
    return (
      <main className="driver-detail">
        <p className="label driver-detail__status">Loading dossier…</p>
      </main>
    )
  }

  if (state === 'not-found') {
    return (
      <main className="driver-detail">
        <p className="driver-detail__status driver-detail__status--error">
          No driver found for “{driverId}”.
        </p>
        <Link to="/" className="driver-detail__back">
          <ArrowLeftIcon /> Back to roster
        </Link>
      </main>
    )
  }

  if (state === 'error' || !driver) {
    return (
      <main className="driver-detail">
        <p className="driver-detail__status driver-detail__status--error">
          Could not load this driver. Try again shortly.
        </p>
        <Link to="/" className="driver-detail__back">
          <ArrowLeftIcon /> Back to roster
        </Link>
      </main>
    )
  }

  const fields = [
    { label: 'Code', value: driver.code ?? '-' },
    { label: 'Number', value: driver.permanentNumber !== null ? `#${driver.permanentNumber}` : '-' },
    { label: 'Nationality', value: driver.nationality ?? '-' },
    { label: 'Born', value: formatDate(driver.dateOfBirth) },
  ]

  return (
    <main className="driver-detail">
      <Link to="/" className="driver-detail__back">
        <ArrowLeftIcon /> Back to roster
      </Link>

      <header className="driver-detail__header">
        <span className="mono driver-detail__id">{driver.driverId}</span>
        <h1 className="driver-detail__name">
          {driver.givenName} <strong>{driver.familyName}</strong>
        </h1>
      </header>

      <div className={driver.photoUrl ? 'driver-detail__body driver-detail__body--with-photo' : 'driver-detail__body'}>
        {driver.photoUrl && (
          <div className="driver-detail__photo-frame">
            <img
              src={driver.photoUrl}
              alt={`${driver.givenName} ${driver.familyName}`}
              className="driver-detail__photo"
            />
          </div>
        )}

        <div className="driver-detail__wire">
          {fields.map((field) => (
            <div className="driver-detail__node" key={field.label}>
              <span className="driver-detail__node-dot" aria-hidden="true" />
              <span className="label driver-detail__node-label">{field.label}</span>
              <span className="mono driver-detail__node-value">{field.value}</span>
            </div>
          ))}
        </div>
      </div>

      {driver.url && (
        <a
          href={driver.url}
          target="_blank"
          rel="noreferrer"
          className="driver-detail__reference"
        >
          <span className="label">External reference</span>
          <span className="driver-detail__reference-url">
            {driver.url.replace(/^https?:\/\//, '')} <ArrowExternalIcon />
          </span>
        </a>
      )}
    </main>
  )
}
