import api from './api'
import type {
  Cable,
  CablePoint,
  CableStats,
  CreateCablePayload,
  CreateDevicePayload,
  Device,
  DeviceStats,
  PagedCables,
  PagedDevices,
  UpdateCablePayload,
  UpdateDevicePayload,
} from '@/types/network.types'

export interface DevicesQuery {
  page?: number
  pageSize?: number
  search?: string
  type?: string
  status?: string
  sortBy?: string
  sortDesc?: boolean
}

export interface CablesQuery {
  page?: number
  pageSize?: number
  search?: string
  type?: string
  status?: string
  sortBy?: string
  sortDesc?: boolean
}

// ── Devices ──
export async function getDevices(query: DevicesQuery = {}): Promise<PagedDevices> {
  const res = await api.get('/devices', {
    params: {
      page: query.page ?? 1,
      pageSize: query.pageSize ?? 10,
      search: query.search || undefined,
      type: query.type || undefined,
      status: query.status || undefined,
      sortBy: query.sortBy || undefined,
      sortDesc: query.sortDesc || undefined,
    },
  })
  return res.data as PagedDevices
}

export async function getDeviceStats(): Promise<DeviceStats> {
  const res = await api.get('/devices/stats')
  return res.data as DeviceStats
}

export async function getDeviceById(id: number): Promise<Device> {
  const res = await api.get(`/devices/${id}`)
  return res.data as Device
}

export async function createDevice(payload: CreateDevicePayload): Promise<Device> {
  const res = await api.post('/devices', payload)
  return res.data as Device
}

export async function updateDevice(id: number, payload: UpdateDevicePayload): Promise<Device> {
  const res = await api.put(`/devices/${id}`, payload)
  return res.data as Device
}

export async function deleteDevice(id: number): Promise<void> {
  await api.delete(`/devices/${id}`)
}

// ── Cables ──
export async function getCables(query: CablesQuery = {}): Promise<PagedCables> {
  const res = await api.get('/cables', {
    params: {
      page: query.page ?? 1,
      pageSize: query.pageSize ?? 10,
      search: query.search || undefined,
      type: query.type || undefined,
      status: query.status || undefined,
      sortBy: query.sortBy || undefined,
      sortDesc: query.sortDesc || undefined,
    },
  })
  return res.data as PagedCables
}

export async function getCableStats(): Promise<CableStats> {
  const res = await api.get('/cables/stats')
  return res.data as CableStats
}

export async function getCableById(id: number): Promise<Cable> {
  const res = await api.get(`/cables/${id}`)
  return res.data as Cable
}

export async function createCable(payload: CreateCablePayload): Promise<Cable> {
  const res = await api.post('/cables', payload)
  return res.data as Cable
}

export async function updateCable(id: number, payload: UpdateCablePayload): Promise<Cable> {
  const res = await api.put(`/cables/${id}`, payload)
  return res.data as Cable
}

export async function deleteCable(id: number): Promise<void> {
  await api.delete(`/cables/${id}`)
}

// ── Cable points (post-to-post path) ──
export async function getCablePoints(cableId: number): Promise<CablePoint[]> {
  const res = await api.get(`/cables/${cableId}/points`)
  return res.data as CablePoint[]
}

export async function addCablePoint(cableId: number, payload: { label?: string | null; lat: number; lng: number }): Promise<CablePoint> {
  const res = await api.post(`/cables/${cableId}/points`, payload)
  return res.data as CablePoint
}

export async function updateCablePoint(pointId: number, payload: { label?: string | null; lat?: number; lng?: number }): Promise<CablePoint> {
  const res = await api.put(`/cables/points/${pointId}`, payload)
  return res.data as CablePoint
}

export async function deleteCablePoint(pointId: number): Promise<void> {
  await api.delete(`/cables/points/${pointId}`)
}

// ── Network Map ──
export interface NetworkMapCustomer {
  id: number
  fullName: string
  customerCode: string
  gpsLat: number | null
  gpsLng: number | null
}

export interface NetworkMapDevice {
  id: number
  deviceCode: string
  type: string
  status: string
  gpsLat: number | null
  gpsLng: number | null
}

export interface NetworkMapCable {
  id: number
  cableCode: string
  type: string
  status: string
  fromLabel: string
  toLabel: string
  fromLat: number | null
  fromLng: number | null
  toLat: number | null
  toLng: number | null
  points: { sequence: number; label: string | null; lat: number; lng: number }[]
}

export interface NetworkMapData {
  customers: NetworkMapCustomer[]
  devices: NetworkMapDevice[]
  cables: NetworkMapCable[]
}

export async function getNetworkMap(): Promise<NetworkMapData> {
  const res = await api.get('/network/map')
  return res.data as NetworkMapData
}
