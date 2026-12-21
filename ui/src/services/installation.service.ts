import api from './api'
import type {
  CreateInstallationPayload,
  CreateMaintenancePayload,
  Installation,
  MaintenanceLog,
  PagedInstallations,
  Technician,
  UpdateInstallationPayload,
  UpdateMaintenancePayload,
} from '@/types/installation.types'

export interface InstallationsQuery {
  page?: number
  pageSize?: number
  search?: string
  status?: string
  type?: string
  sortBy?: string
  sortDesc?: boolean
}

// ── Installations ──
export async function getInstallations(query: InstallationsQuery = {}): Promise<PagedInstallations> {
  const res = await api.get('/installations', {
    params: {
      page: query.page ?? 1,
      pageSize: query.pageSize ?? 10,
      search: query.search || undefined,
      status: query.status || undefined,
      type: query.type || undefined,
      sortBy: query.sortBy || undefined,
      sortDesc: query.sortDesc || undefined,
    },
  })
  return res.data as PagedInstallations
}

export async function getMyInstallations(query: InstallationsQuery = {}): Promise<PagedInstallations> {
  const res = await api.get('/installations/my', {
    params: {
      page: query.page ?? 1,
      pageSize: query.pageSize ?? 10,
      search: query.search || undefined,
      status: query.status || undefined,
      sortBy: query.sortBy || undefined,
      sortDesc: query.sortDesc || undefined,
    },
  })
  return res.data as PagedInstallations
}

export async function getInstallationById(id: number): Promise<Installation> {
  const res = await api.get(`/installations/${id}`)
  return res.data as Installation
}

export async function createInstallation(payload: CreateInstallationPayload): Promise<Installation> {
  const res = await api.post('/installations', payload)
  return res.data as Installation
}

export async function updateInstallation(id: number, payload: UpdateInstallationPayload): Promise<Installation> {
  const res = await api.put(`/installations/${id}`, payload)
  return res.data as Installation
}

export async function updateInstallationStatus(id: number, status: string): Promise<Installation> {
  const res = await api.patch(`/installations/${id}/status`, { status })
  return res.data as Installation
}

export async function updateInstallationAssets(id: number, deviceIds: number[], cableIds: number[]): Promise<Installation> {
  const res = await api.patch(`/installations/${id}/assets`, { deviceIds, cableIds })
  return res.data as Installation
}

// ── Field attach / detach (stock devices & cables) ──
export async function installDeviceOnInstallation(
  id: number,
  deviceId: number,
  gpsLat: number | null,
  gpsLng: number | null,
): Promise<Installation> {
  const res = await api.post(`/installations/${id}/devices`, { deviceId, gpsLat, gpsLng })
  return res.data as Installation
}

export async function removeDeviceFromInstallation(id: number, deviceId: number): Promise<Installation> {
  const res = await api.delete(`/installations/${id}/devices/${deviceId}`)
  return res.data as Installation
}

export async function installCableOnInstallation(
  id: number,
  cableId: number,
  fromLat: number | null,
  fromLng: number | null,
): Promise<Installation> {
  const res = await api.post(`/installations/${id}/cables`, { cableId, fromLat, fromLng })
  return res.data as Installation
}

export async function removeCableFromInstallation(id: number, cableId: number): Promise<Installation> {
  const res = await api.delete(`/installations/${id}/cables/${cableId}`)
  return res.data as Installation
}

export async function deleteInstallation(id: number): Promise<void> {
  await api.delete(`/installations/${id}`)
}

export async function getTechnicians(): Promise<Technician[]> {
  const res = await api.get('/technicians')
  return res.data as Technician[]
}

// ── Maintenance ──
export async function getMaintenanceLogs(entityType: 'device' | 'cable', entityId: number): Promise<MaintenanceLog[]> {
  const res = await api.get('/maintenance', { params: { entityType, entityId } })
  return res.data as MaintenanceLog[]
}

export async function createMaintenanceLog(payload: CreateMaintenancePayload): Promise<MaintenanceLog> {
  const res = await api.post('/maintenance', payload)
  return res.data as MaintenanceLog
}

export async function updateMaintenanceLog(id: number, payload: UpdateMaintenancePayload): Promise<MaintenanceLog> {
  const res = await api.put(`/maintenance/${id}`, payload)
  return res.data as MaintenanceLog
}

export async function deleteMaintenanceLog(id: number): Promise<void> {
  await api.delete(`/maintenance/${id}`)
}
