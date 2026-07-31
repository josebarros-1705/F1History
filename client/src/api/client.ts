export interface DriverSummary {
  driverId: string
  givenName: string
  familyName: string
  code: string | null
  permanentNumber: number | null
  nationality: string | null
}

export interface PagedDrivers {
  items: DriverSummary[]
  totalCount: number
  page: number
  pageSize: number
}

export interface DriverDetail extends DriverSummary {
  dateOfBirth: string | null
  url: string | null
  photoUrl: string | null
}

const BASE = '/api/drivers'

export async function getDrivers(page = 1, pageSize = 50): Promise<PagedDrivers> {
  const res = await fetch(`${BASE}?page=${page}&pageSize=${pageSize}`)
  if (!res.ok) throw new Error(`Failed to fetch drivers: ${res.status}`)
  return res.json()
}

export async function getDriverById(driverId: string): Promise<DriverDetail | null> {
  const res = await fetch(`${BASE}/${driverId}`)
  if (res.status === 404) return null
  if (!res.ok) throw new Error(`Failed to fetch driver: ${res.status}`)
  return res.json()
}
