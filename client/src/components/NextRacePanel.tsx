import type { CircuitWinners, NextRace } from '../api/home'
import { formatFullDate, formatSessionTime, localZone } from '../lib/datetime'
import { TrackMap } from './TrackMap'
import './NextRacePanel.css'

interface NextRacePanelProps {
  data: NextRace
  winners: CircuitWinners | null
}

export function NextRacePanel({ data, winners }: NextRacePanelProps) {
  const { race, isFallback, winner } = data
  const { circuit } = race

  return (
    <section className="next-race" aria-labelledby="next-race-heading">
      <p className="next-race__eyebrow">
        {isFallback ? 'Last race' : 'Next race'}
        <span className="next-race__round">Round {race.round}</span>
      </p>

      <h1 id="next-race-heading" className="next-race__title">
        {race.raceName}
      </h1>

      <p className="next-race__meta">
        {circuit.name}
        {circuit.locality && `, ${circuit.locality}`}
        {circuit.country && ` · ${circuit.country}`}
      </p>

      <p className="next-race__date">{formatFullDate(race.raceStartUtc, race.raceDate)}</p>

      <TrackMap
        trackPath={circuit.trackPath}
        trackViewBox={circuit.trackViewBox}
        latitude={circuit.latitude}
        longitude={circuit.longitude}
        circuitName={circuit.name}
      />

      {isFallback && winner && (
        <p className="next-race__won-by">
          Won by <strong>{winner.givenName} {winner.familyName}</strong> · {winner.constructorName}
        </p>
      )}

      {!isFallback && race.sessions.length > 0 && (
        <div className="next-race__sessions">
          <h2 className="next-race__subheading">
            Sessions <span className="next-race__zone">{localZone}</span>
          </h2>
          <ul className="next-race__session-list">
            {race.sessions.map((session) => (
              <li key={session.name} className="next-race__session">
                <span className="next-race__session-name">{session.name}</span>
                <span className="next-race__session-time">{formatSessionTime(session.startUtc)}</span>
              </li>
            ))}
          </ul>
        </div>
      )}

      <div className="next-race__winners">
        <h2 className="next-race__subheading">Recent winners here</h2>
        <WinnerList winners={winners} />
      </div>
    </section>
  )
}

function WinnerList({ winners }: { winners: CircuitWinners | null }) {
  if (!winners) {
    return <p className="next-race__empty">Winner history unavailable.</p>
  }

  // A circuit hosting its first race shows an explicit state rather than an empty table
  // or padded rows (AC-13).
  if (winners.winners.length === 0) {
    return <p className="next-race__empty">First race at this circuit.</p>
  }

  return (
    <ul className="next-race__winner-list">
      {winners.winners.map((win) => (
        <li key={`${win.season}-${win.round}`} className="next-race__winner">
          <span className="next-race__winner-season">{win.season}</span>
          <span className="next-race__winner-name">
            {win.givenName} {win.familyName}
          </span>
          <span className="next-race__winner-team">{win.constructorName}</span>
        </li>
      ))}
    </ul>
  )
}
