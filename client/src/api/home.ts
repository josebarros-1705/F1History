export type RaceState = 'completed' | 'next' | 'upcoming'

export interface CalendarRace {
  round: number
  raceName: string
  circuitId: string
  circuitName: string
  locality: string | null
  country: string | null
  raceDate: string
  raceStartUtc: string | null
  state: RaceState
  winnerGivenName: string | null
  winnerFamilyName: string | null
  winnerConstructorName: string | null
  trackPath: string | null
  trackViewBox: string | null
  isSprintWeekend: boolean
}

export interface SeasonCalendar {
  season: number
  races: CalendarRace[]
  asOf: string | null
}

export interface RaceSession {
  name: string
  startUtc: string
}

export interface CircuitInfo {
  circuitId: string
  name: string
  locality: string | null
  country: string | null
  latitude: number
  longitude: number
  trackPath: string | null
  trackViewBox: string | null
}

export interface NextRace {
  isFallback: boolean
  race: {
    season: number
    round: number
    raceName: string
    raceDate: string
    raceStartUtc: string | null
    circuit: CircuitInfo
    sessions: RaceSession[]
  }
  winner: { givenName: string; familyName: string; constructorName: string } | null
  asOf: string | null
}

export interface DriverStandingRow {
  position: number
  driverId: string
  code: string | null
  givenName: string
  familyName: string
  constructorId: string
  constructorName: string
  constructorColour: string | null
  points: number
  wins: number
}

export interface ConstructorStandingRow {
  position: number
  constructorId: string
  name: string
  nationality: string | null
  colour: string | null
  points: number
  wins: number
}

export interface StandingsResponse<TRow> {
  season: number
  round: number
  standings: TRow[]
  isPreviousSeason: boolean
  asOf: string | null
}

export interface CircuitWinner {
  season: number
  round: number
  raceName: string
  raceDate: string
  driverId: string
  givenName: string
  familyName: string
  constructorName: string
}

export interface CircuitWinners {
  circuitId: string
  circuitName: string
  totalRaces: number
  winners: CircuitWinner[]
}

async function getJson<T>(url: string): Promise<T> {
  const res = await fetch(url)
  if (!res.ok) throw new Error(`Request failed: ${res.status}`)
  return res.json()
}

export function getSeasonCalendar(season?: number): Promise<SeasonCalendar> {
  return getJson(season ? `/api/races?season=${season}` : '/api/races')
}

export function getNextRace(): Promise<NextRace> {
  return getJson('/api/races/next')
}

export function getDriverStandings(): Promise<StandingsResponse<DriverStandingRow>> {
  return getJson('/api/standings/drivers')
}

export function getConstructorStandings(): Promise<StandingsResponse<ConstructorStandingRow>> {
  return getJson('/api/standings/constructors')
}

export function getCircuitWinners(circuitId: string, take = 5): Promise<CircuitWinners> {
  return getJson(`/api/circuits/${circuitId}/winners?take=${take}`)
}
