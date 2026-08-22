export type DeviceStatus = 'in_stock' | 'installed' | 'maintenance' | 'retired'
export type CableStatus = 'planned' | 'installed' | 'active' | 'retired'

export interface Device {
  id: number
  deviceCode: string
  type: string
  model: string | null
  serialNumber: string | null
  status: DeviceStatus
  description: string | null
  gpsLat: number | null
  gpsLng: number | null
  customerId: number | null
  customerFullName: string | null
  installedAt: string | null
  costCents: number | null
  createdAt: string
  updatedAt: string
}

export interface Cable {
  id: number
  cableCode: string
  type: string
  lengthMeters: number
  fromLabel: string
  toLabel: string
  fromLat: number | null
  fromLng: number | null
  toLat: number | null
  toLng: number | null
  description: string | null
  status: CableStatus
  customerId: number | null
  customerFullName: string | null
  installedAt: string | null
  costCents: number | null
  createdAt: string
  updatedAt: string
}

export interface PagedDevices {
  items: Device[]
  totalCount: number
  page: number
  pageSize: number
  totalPages: number
}

export interface PagedCables {
  items: Cable[]
  totalCount: number
  page: number
  pageSize: number
  totalPages: number
}

export interface DeviceStats {
  total: number
  inStock: number
  installed: number
  maintenance: number
  retired: number
}

export interface CableStats {
  total: number
  planned: number
  installed: number
  active: number
  retired: number
}

export interface CreateDevicePayload {
  deviceCode: string
  type: string
  model: string | null
  serialNumber: string | null
  status: DeviceStatus
  description: string | null
  gpsLat: number | null
  gpsLng: number | null
  customerId: number | null
  installedAt: string | null
  costCents: number | null
}

export interface UpdateDevicePayload {
  deviceCode?: string
  type?: string
  model?: string | null
  serialNumber?: string | null
  status?: DeviceStatus
  description?: string | null
  gpsLat?: number | null
  gpsLng?: number | null
  customerId?: number | null
  installedAt?: string | null
  costCents?: number | null
}

export interface CreateCablePayload {
  cableCode: string
  type: string
  lengthMeters: number
  fromLabel: string
  toLabel: string
  fromLat: number | null
  fromLng: number | null
  toLat: number | null
  toLng: number | null
  description: string | null
  status: CableStatus
  customerId: number | null
  installedAt: string | null
  costCents: number | null
}

export interface UpdateCablePayload {
  cableCode?: string
  type?: string
  lengthMeters?: number
  fromLabel?: string
  toLabel?: string
  fromLat?: number | null
  fromLng?: number | null
  toLat?: number | null
  toLng?: number | null
  description?: string | null
  status?: CableStatus
  customerId?: number | null
  installedAt?: string | null
  costCents?: number | null
}
