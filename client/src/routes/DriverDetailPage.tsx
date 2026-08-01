import { useEffect, useState, type CSSProperties } from 'react'
import { Link, useParams } from 'react-router-dom'
import { getDriverById, type DriverDetail } from '../api/client'
import { ArrowExternalIcon, ArrowLeftIcon } from '../components/icons'
import './DriverDetailPage.css'

type LoadState = 'loading' | 'not-found' | 'error' | 'ready'

function formatDate(iso: string | null): string {
  if (!iso) return '—'
  const date = new Date(iso)
  return date.toLocaleDateString('en-GB', { day: 'numeric', month: 'long', year: 'numeric' })
}

function hostLabel(url: string): string {
  try {
    return new URL(url).hostname.replace(/^www\./, '')
  } catch {
    return url
  }
}

function BackLink() {
  return (
    <Link to="/" className="detail__back">
      <ArrowLeftIcon size={14} />
      All drivers
    </Link>
  )
}

export function DriverDetailPage() {
  const { driverId } = useParams<{ driverId: string }>()
  const [driver, setDriver] = useState<DriverDetail | null>(null)
  const [state, setState] = useState<LoadState>('loading')
  const [photoLoaded, setPhotoLoaded] = useState(false)

  useEffect(() => {
    let cancelled = false
    setState('loading')
    setDriver(null)
    setPhotoLoaded(false)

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
      <main className="detail">
        <BackLink />
        <div className="detail__skeleton" role="status" aria-label="Loading driver">
          <span className="skeleton detail__skeleton-eyebrow" />
          <span className="skeleton detail__skeleton-name" />
          <span className="skeleton detail__skeleton-row" />
          <span className="skeleton detail__skeleton-row" />
          <span className="skeleton detail__skeleton-row" />
        </div>
      </main>
    )
  }

  if (state === 'not-found' || state === 'error' || !driver) {
    const notFound = state === 'not-found'
    return (
      <main className="detail">
        <BackLink />
        <div className="detail__notice rise" role="alert">
          <h1 className="detail__notice-title">
            {notFound ? 'Driver not found' : 'Something went wrong'}
          </h1>
          <p className="detail__notice-body">
            {notFound ? (
              <>
                No driver matches <code className="mono">{driverId}</code> in the archive.
              </>
            ) : (
              'This driver could not be loaded. Please try again shortly.'
            )}
          </p>
        </div>
      </main>
    )
  }

  const facts = [
    { label: 'Code', value: driver.code ?? '—', mono: true },
    {
      label: 'Car number',
      value: driver.permanentNumber !== null ? String(driver.permanentNumber) : '—',
      mono: true,
    },
    { label: 'Nationality', value: driver.nationality ?? '—', mono: false },
    { label: 'Born', value: formatDate(driver.dateOfBirth), mono: false },
  ]

  return (
    <main className="detail">
      <BackLink />

      <header className="detail__header rise">
        {driver.photoUrl && (
          <div className="detail__photo-frame">
            <img
              src={driver.photoUrl}
              alt={`${driver.givenName} ${driver.familyName}`}
              className={photoLoaded ? 'detail__photo detail__photo--loaded' : 'detail__photo'}
              onLoad={() => setPhotoLoaded(true)}
            />
          </div>
        )}
        <div className="detail__heading">
          <span className="mono detail__eyebrow">{driver.driverId}</span>
          <h1 className="detail__name">
            <span className="detail__given">{driver.givenName}</span>{' '}
            <span className="detail__family">{driver.familyName}</span>
          </h1>
        </div>
      </header>

      <dl className="detail__facts">
        {facts.map((fact, index) => (
          <div className="detail__fact" key={fact.label} style={{ '--i': index } as CSSProperties}>
            <dt className="detail__fact-label">{fact.label}</dt>
            <dd className={fact.mono ? 'mono detail__fact-value' : 'detail__fact-value'}>
              {fact.value}
            </dd>
          </div>
        ))}
      </dl>

      {driver.url && (
        <a href={driver.url} target="_blank" rel="noreferrer" className="detail__reference">
          <span className="detail__reference-label">Read more</span>
          <span className="detail__reference-host">{hostLabel(driver.url)}</span>
          <ArrowExternalIcon size={13} />
        </a>
      )}
    </main>
  )
}
