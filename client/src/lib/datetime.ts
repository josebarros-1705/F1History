/**
 * All API timestamps are UTC. The homepage renders them in the visitor's own timezone
 * (spec FPL-002) — an enthusiast wants to know when to watch, not what UTC says.
 */

const localZone = Intl.DateTimeFormat().resolvedOptions().timeZone

export function formatSessionTime(utc: string): string {
  return new Date(utc).toLocaleString(undefined, {
    weekday: 'short',
    hour: '2-digit',
    minute: '2-digit',
  })
}

export function formatRaceDate(isoDate: string): string {
  // A bare yyyy-mm-dd parses as UTC midnight; adding the time-free parts back as local
  // avoids the date shifting a day for visitors west of Greenwich.
  const [year, month, day] = isoDate.split('-').map(Number)
  return new Date(year, month - 1, day).toLocaleDateString(undefined, {
    day: 'numeric',
    month: 'short',
  })
}

export function formatFullDate(utc: string | null, isoDate: string): string {
  if (utc) {
    return new Date(utc).toLocaleString(undefined, {
      weekday: 'long',
      day: 'numeric',
      month: 'long',
      hour: '2-digit',
      minute: '2-digit',
    })
  }

  const [year, month, day] = isoDate.split('-').map(Number)
  return new Date(year, month - 1, day).toLocaleDateString(undefined, {
    weekday: 'long',
    day: 'numeric',
    month: 'long',
  })
}

export function formatAsOf(utc: string | null): string | null {
  if (!utc) return null
  return new Date(utc).toLocaleDateString(undefined, {
    day: 'numeric',
    month: 'short',
    year: 'numeric',
  })
}

export { localZone }
