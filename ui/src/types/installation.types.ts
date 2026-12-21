export type InstallationType = 'customer' | 'expansion'
export type InstallationStatus = 'assigned' | 'in_progress' | 'completed' | 'cancelled'
export type MaintenanceAction = 'installed' | 'maintained' | 'repaired' | 'inspected'

export interface AttachedDevice {
  id: number
  deviceCode: string
  type: string
  status: string
  gpsLat: number | null
  gpsLng: number | null
  installedAt: string | null
}

export interface AttachedCable {
  id: number
  cableCode: string
  type: string
  status: string
  lengthMeters: number
  fromLat: number | null
  fromLng: number | null
  toLat: number | null
  toLng: number | null
  pointsCount: number
}

export interface Installation {
  id: number
  title: string
  type: InstallationType
  description: string | null
  status: InstallationStatus
  assignedToUserId: number
  assignedToFullName: string
  customerId: number | null
  customerFullName: string | null
  gpsStartLat: number | null
  gpsStartLng: number | null
  gpsEndLat: number | null
  gpsEndLng: number | null
  expectedBy: string | null
  startedAt: string | null
  completedAt: string | null
  devices: AttachedDevice[]
  cables: AttachedCable[]
  createdBy: number | null
  createdAt: string
  updatedAt: string
}

export interface PagedInstallations {
  items: Installation[]
  totalCount: number
  page: number
  pageSize: number
  totalPages: number
}

export interface MaintenanceLog {
  id: number
  entityType: 'device' | 'cable'
  entityId: number
  action: MaintenanceAction
  notes: string | null
  performedByUserId: number
  performedByFullName: string
  workedAt: string
  createdAt: string
}

export interface Technician {
  userId: number
  fullName: string
  roleName: string
  openTasks: number
}

export interface CreateInstallationPayload {
  title: string
  type: InstallationType
  description: string | null
  status?: InstallationStatus
  assignedToUserId: number
  customerId: number | null
  gpsStartLat: number | null
  gpsStartLng: number | null
  gpsEndLat: number | null
  gpsEndLng: number | null
  expectedBy: string | null
  deviceIds?: number[]
  cableIds?: number[]
}

export interface UpdateInstallationPayload {
  title?: string
  type?: InstallationType
  description?: string | null
  status?: InstallationStatus
  assignedToUserId?: number
  customerId?: number | null
  gpsStartLat?: number | null
  gpsStartLng?: number | null
  gpsEndLat?: number | null
  gpsEndLng?: number | null
  expectedBy?: string | null
  deviceIds?: number[]
  cableIds?: number[]
}

export interface CreateMaintenancePayload {
  entityType: 'device' | 'cable'
  entityId: number
  action: MaintenanceAction
  notes: string | null
  workedAt: string | null
}

export interface UpdateMaintenancePayload {
  action?: MaintenanceAction
  notes?: string | null
  workedAt?: string | null
}
