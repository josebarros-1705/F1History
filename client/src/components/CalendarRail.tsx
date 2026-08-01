import { useEffect, useRef, useState } from 'react'
import type { CalendarRace } from '../api/home'
import { formatRaceDate } from '../lib/datetime'
import './CalendarRail.css'

interface CalendarRailProps {
  races: CalendarRace[]
  season: number
}

export function CalendarRail({ races, season }: CalendarRailProps) {
  const [expanded, setExpanded] = useState<number | null>(null)
  const nextRef = useRef<HTMLLIElement>(null)
  const listRef = useRef<HTMLOListElement>(null)

  // The next round matters more than round 1, so bring it into view on arrival (AC-3).
  // Scrolls the list itself rather than calling scrollIntoView: once the layout stacks,
  // the rail is no longer its own scroll container, and scrollIntoView would scroll the
  // document instead — landing the visitor mid-calendar rather than on the race panel.
  useEffect(() => {
    const list = listRef.current
    const next = nextRef.current

    if (!list || !next || list.scrollHeight <= list.clientHeight) {
      return
    }

    list.scrollTop = next.offsetTop - list.offsetTop - (list.clientHeight - next.clientHeight) / 2
  }, [races])

  return (
    <section className="calendar" aria-labelledby="calendar-heading">
      <header className="calendar__header">
        <h2 id="calendar-heading" className="calendar__title">
          Calendar
        </h2>
        <span className="calendar__season">{season}</span>
      </header>

      <ol className="calendar__list" ref={listRef}>
        {races.map((race) => {
          const isCompleted = race.state === 'completed'
          const isOpen = expanded === race.round

          return (
            <li
              key={race.round}
              ref={race.state === 'next' ? nextRef : undefined}
              className={`calendar__item calendar__item--${race.state}`}
            >
              {/* Only completed rounds are activatable — an upcoming round has nothing to
                  reveal, so it is not a control at all (AC-4). */}
              {isCompleted ? (
                <button
                  type="button"
                  className="calendar__row calendar__row--button"
                  aria-expanded={isOpen}
                  onClick={() => setExpanded(isOpen ? null : race.round)}
                >
                  <CalendarRow race={race} />
                </button>
              ) : (
                <div className="calendar__row">
                  <CalendarRow race={race} />
                </div>
              )}

              {isOpen && race.winnerFamilyName && (
                <p className="calendar__winner">
                  <span className="calendar__winner-label">Winner</span>
                  <span className="calendar__winner-name">
                    {race.winnerGivenName} {race.winnerFamilyName}
                  </span>
                  <span className="calendar__winner-team">{race.winnerConstructorName}</span>
                </p>
              )}

              {isOpen && !race.winnerFamilyName && (
                <p className="calendar__winner calendar__winner--empty">No result recorded</p>
              )}
            </li>
          )
        })}
      </ol>
    </section>
  )
}

function CalendarRow({ race }: { race: CalendarRace }) {
  return (
    <>
      <span className="calendar__round">{String(race.round).padStart(2, '0')}</span>
      <CalendarTrackGlyph
        trackPath={race.trackPath}
        trackViewBox={race.trackViewBox}
        circuitName={race.circuitName}
      />
      <span className="calendar__name">
        <span className="calendar__name-row">
          {race.raceName}
          {race.isSprintWeekend && <span className="calendar__sprint-badge">Sprint</span>}
        </span>
        {race.country && <span className="calendar__country">{race.country}</span>}
      </span>
      <span className="calendar__date">{formatRaceDate(race.raceDate)}</span>
    </>
  )
}

/** Reuses the circuit outline geometry that already backs TrackMap, shrunk to a per-row
 *  identity glyph. Circuits without imported geometry fall back to a plain dot so the
 *  grid stays aligned rather than leaving a hole. */
function CalendarTrackGlyph({
  trackPath,
  trackViewBox,
  circuitName,
}: {
  trackPath: string | null
  trackViewBox: string | null
  circuitName: string
}) {
  if (trackPath && trackViewBox) {
    return (
      <svg
        className="calendar__glyph"
        viewBox={trackViewBox}
        role="img"
        aria-label={`Track layout of ${circuitName}`}
        preserveAspectRatio="xMidYMid meet"
      >
        <path d={trackPath} />
      </svg>
    )
  }

  return (
    <svg className="calendar__glyph calendar__glyph--empty" viewBox="0 0 24 24" role="presentation">
      <circle cx="12" cy="12" r="3" />
    </svg>
  )
}
