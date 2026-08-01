import { useEffect, useState } from 'react'
import {
  getCircuitWinners,
  getConstructorStandings,
  getDriverStandings,
  getNextRace,
  getSeasonCalendar,
  type CircuitWinners,
  type ConstructorStandingRow,
  type DriverStandingRow,
  type NextRace,
  type SeasonCalendar,
  type StandingsResponse,
} from '../api/home'
import { CalendarRail } from '../components/CalendarRail'
import { NextRacePanel } from '../components/NextRacePanel'
import { StandingsPanel } from '../components/StandingsPanel'
import { formatAsOf } from '../lib/datetime'
import './HomePage.css'

type Loadable<T> = { status: 'loading' } | { status: 'ok'; data: T } | { status: 'error' }

function useLoadable<T>(load: () => Promise<T>, deps: unknown[] = []): Loadable<T> {
  const [state, setState] = useState<Loadable<T>>({ status: 'loading' })

  useEffect(() => {
    let cancelled = false
    setState({ status: 'loading' })

    load()
      .then((data) => !cancelled && setState({ status: 'ok', data }))
      .catch(() => !cancelled && setState({ status: 'error' }))

    return () => {
      cancelled = true
    }
    // eslint-disable-next-line react-hooks/exhaustive-deps
  }, deps)

  return state
}

export function HomePage() {
  // Each panel loads independently so one failing endpoint cannot blank the page (AC-19).
  const calendar = useLoadable<SeasonCalendar>(() => getSeasonCalendar())
  const nextRace = useLoadable<NextRace>(() => getNextRace())
  const drivers = useLoadable<StandingsResponse<DriverStandingRow>>(() => getDriverStandings())
  const constructors = useLoadable<StandingsResponse<ConstructorStandingRow>>(() => getConstructorStandings())

  const circuitId = nextRace.status === 'ok' ? nextRace.data.race.circuit.circuitId : null
  const winners = useLoadable<CircuitWinners | null>(
    () => (circuitId ? getCircuitWinners(circuitId, 5) : Promise.resolve(null)),
    [circuitId],
  )

  const asOf =
    (drivers.status === 'ok' && drivers.data.asOf) ||
    (calendar.status === 'ok' && calendar.data.asOf) ||
    null

  return (
    <main className="home">
      <div className="home__grid">
        <aside className="home__rail home__rail--calendar">
          <Panel state={calendar} label="calendar">
            {(data) => <CalendarRail races={data.races} season={data.season} />}
          </Panel>
        </aside>

        <div className="home__main">
          <Panel state={nextRace} label="next race">
            {(data) => (
              <NextRacePanel data={data} winners={winners.status === 'ok' ? winners.data : null} />
            )}
          </Panel>
        </div>

        <aside className="home__rail home__rail--standings">
          {drivers.status === 'ok' && constructors.status === 'ok' ? (
            <StandingsPanel drivers={drivers.data} constructors={constructors.data} />
          ) : drivers.status === 'error' || constructors.status === 'error' ? (
            <PanelError label="standings" />
          ) : (
            <PanelSkeleton />
          )}
        </aside>
      </div>

      {asOf && (
        <p className="home__as-of">
          Data as of {formatAsOf(asOf)}
        </p>
      )}
    </main>
  )
}

function Panel<T>({
  state,
  label,
  children,
}: {
  state: Loadable<T>
  label: string
  children: (data: T) => React.ReactNode
}) {
  if (state.status === 'loading') return <PanelSkeleton />
  if (state.status === 'error') return <PanelError label={label} />
  return <>{children(state.data)}</>
}

function PanelSkeleton() {
  return (
    <div className="home__skeleton" aria-hidden="true">
      <span />
      <span />
      <span />
      <span />
    </div>
  )
}

function PanelError({ label }: { label: string }) {
  return (
    <p className="home__error" role="status">
      Could not load the {label}.
    </p>
  )
}
