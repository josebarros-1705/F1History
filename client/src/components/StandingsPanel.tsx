import { useState } from 'react'
import type { ConstructorStandingRow, DriverStandingRow, StandingsResponse } from '../api/home'
import { constructorCode } from '../lib/constructors'
import './StandingsPanel.css'

interface StandingsPanelProps {
  drivers: StandingsResponse<DriverStandingRow>
  constructors: StandingsResponse<ConstructorStandingRow>
}

type Tab = 'drivers' | 'constructors'

export function StandingsPanel({ drivers, constructors }: StandingsPanelProps) {
  const [tab, setTab] = useState<Tab>('drivers')
  const active = tab === 'drivers' ? drivers : constructors

  return (
    <section className="standings" aria-labelledby="standings-heading">
      <header className="standings__header">
        <h2 id="standings-heading" className="standings__title">
          Standings
        </h2>
        <span className="standings__season">{active.season}</span>
      </header>

      <div className="standings__tabs" role="tablist" aria-label="Championship">
        <button
          type="button"
          role="tab"
          id="tab-drivers"
          aria-selected={tab === 'drivers'}
          aria-controls="panel-standings"
          className={`standings__tab${tab === 'drivers' ? ' standings__tab--active' : ''}`}
          onClick={() => setTab('drivers')}
        >
          Drivers
        </button>
        <button
          type="button"
          role="tab"
          id="tab-constructors"
          aria-selected={tab === 'constructors'}
          aria-controls="panel-standings"
          className={`standings__tab${tab === 'constructors' ? ' standings__tab--active' : ''}`}
          onClick={() => setTab('constructors')}
        >
          Constructors
        </button>
      </div>

      {active.isPreviousSeason && (
        <p className="standings__note">
          {active.season} final standings — the new season has not started.
        </p>
      )}

      <div
        className="standings__scroll"
        id="panel-standings"
        role="tabpanel"
        aria-labelledby={tab === 'drivers' ? 'tab-drivers' : 'tab-constructors'}
      >
        {tab === 'drivers' ? (
          <DriverTable rows={drivers.standings} />
        ) : (
          <ConstructorTable rows={constructors.standings} />
        )}
      </div>
    </section>
  )
}

/**
 * A team's official colour, used in place of a logo — team logos are trademarks with no
 * freely licensed source, while the colour is factual data from OpenF1. Decorative, so it
 * is hidden from assistive technology; the team name beside it already carries the meaning.
 */
function TeamColour({ colour, name }: { colour: string | null; name: string }) {
  if (!colour) return null

  return (
    <span
      className="standings__colour"
      style={{ backgroundColor: `#${colour}` }}
      title={name}
      aria-hidden="true"
    />
  )
}

function DriverTable({ rows }: { rows: DriverStandingRow[] }) {
  if (rows.length === 0) return <p className="standings__empty">No standings recorded yet.</p>

  return (
    <table className="standings__table">
      <thead>
        <tr>
          <th scope="col" className="standings__pos">
            #
          </th>
          <th scope="col">Driver</th>
          <th scope="col" className="standings__code-col">
            Constructor
          </th>
          <th scope="col" className="standings__num">
            Pts
          </th>
          <th scope="col" className="standings__num">
            Wins
          </th>
        </tr>
      </thead>
      <tbody>
        {rows.map((row) => (
          <tr key={row.driverId}>
            <td className="standings__pos">{row.position}</td>
            <td className="standings__driver">
              <span className="standings__given">{row.givenName}</span>{' '}
              <span className="standings__family">{row.familyName}</span>
            </td>
            {/* The constructor is abbreviated here: it repeats down the table, so the code
                is enough to identify it while the driver's full name gets the room. */}
            <td className="standings__code" title={row.constructorName}>
              <TeamColour colour={row.constructorColour} name={row.constructorName} />
              {constructorCode(row.constructorId, row.constructorName)}
            </td>
            <td className="standings__num">{row.points}</td>
            <td className="standings__num">{row.wins}</td>
          </tr>
        ))}
      </tbody>
    </table>
  )
}

function ConstructorTable({ rows }: { rows: ConstructorStandingRow[] }) {
  if (rows.length === 0) return <p className="standings__empty">No standings recorded yet.</p>

  return (
    <table className="standings__table">
      <thead>
        <tr>
          <th scope="col" className="standings__pos">
            #
          </th>
          <th scope="col">Constructor</th>
          <th scope="col" className="standings__num">
            Pts
          </th>
          <th scope="col" className="standings__num">
            Wins
          </th>
        </tr>
      </thead>
      <tbody>
        {rows.map((row) => (
          <tr key={row.constructorId}>
            <td className="standings__pos">{row.position}</td>
            <td className="standings__team">
              <TeamColour colour={row.colour} name={row.name} />
              {row.name}
            </td>
            <td className="standings__num">{row.points}</td>
            <td className="standings__num">{row.wins}</td>
          </tr>
        ))}
      </tbody>
    </table>
  )
}
