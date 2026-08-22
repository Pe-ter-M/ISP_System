<script setup lang="ts">
import { ref, computed, onMounted, watch } from 'vue'
import { getDevices, getDeviceStats, createDevice, updateDevice, deleteDevice } from '@/services/network.service'
import { getMaintenanceLogs, createMaintenanceLog, deleteMaintenanceLog } from '@/services/installation.service'
import { formatPrice } from '@/types/plan.types'
import { formatDateTime } from '@/utils/format'
import { deviceStatusColor, deviceTypeColor, DEVICE_STATUS_LABELS, DEVICE_TYPES } from '@/utils/network'
import { useToastStore } from '@/stores/toast.store'
import { useAuthStore } from '@/stores/auth.store'
import Can from '@/components/Can.vue'
import FieldTip from '@/components/FieldTip.vue'
import MapView, { type MapMarker } from '@/components/MapView.vue'
import type { Device, DeviceStatus } from '@/types/network.types'
import type { CreateDevicePayload, UpdateDevicePayload } from '@/types/network.types'
import type { MaintenanceLog, MaintenanceAction } from '@/types/installation.types'

const toast = useToastStore()
const auth = useAuthStore()

const devices = ref<Device[]>([])
const loading = ref(true)
const refreshing = ref(false)
const error = ref<string | null>(null)

const page = ref(1)
const pageSize = ref(10)
const totalCount = ref(0)
const totalPages = ref(0)
const search = ref('')
const typeFilter = ref('all')
const statusFilter = ref<'all' | DeviceStatus>('all')
const sortField = ref<string>('code')
const sortDir = ref<'asc' | 'desc'>('desc')

const stats = ref({ total: 0, inStock: 0, installed: 0, maintenance: 0, retired: 0 })

// ── Form modal ──
const CUSTOM_TYPE = '__custom__'
const customTypeName = ref('')
const isCustomType = computed(() => form.value.type === CUSTOM_TYPE)

const showForm = ref(false)
const formMode = ref<'create' | 'edit'>('create')
const editingId = ref<number | null>(null)
const formSaving = ref(false)
const formError = ref('')
const formValidation = ref<Record<string, string>>({})
const form = ref({
  deviceCode: '',
  type: 'FAT',
  model: '',
  serialNumber: '',
  status: 'in_stock' as DeviceStatus,
  description: '',
  gpsLat: null as number | null,
  gpsLng: null as number | null,
  installedAt: '',
  costCents: null as number | null,
})

// ── Detail modal ──
const showDetail = ref(false)
const detailLoading = ref(false)
const selectedDevice = ref<Device | null>(null)

// ── Map view modal ──
const showMap = ref(false)

// ── Delete modal ──
const showDelete = ref(false)
const deleteTarget = ref<Device | null>(null)
const deleteLoading = ref(false)

const pageNumbers = computed(() => {
  const pages: number[] = []
  for (let i = 1; i <= totalPages.value; i++) pages.push(i)
  return pages
})

const mapMarkers = computed<MapMarker[]>(() =>
  devices.value
    .filter(d => d.gpsLat != null && d.gpsLng != null)
    .map(d => ({
      lat: d.gpsLat!,
      lng: d.gpsLng!,
      label: d.deviceCode,
      sublabel: `${d.type} · ${DEVICE_STATUS_LABELS[d.status] ?? d.status}`,
      color: deviceTypeColor(d.type),
    })),
)

async function fetchDevices() {
  loading.value = true
  error.value = null
  try {
    const result = await getDevices({
      page: page.value,
      pageSize: pageSize.value,
      search: search.value || undefined,
      type: typeFilter.value === 'all' ? undefined : typeFilter.value,
      status: statusFilter.value === 'all' ? undefined : statusFilter.value,
      sortBy: sortField.value,
      sortDesc: sortDir.value === 'desc',
    })
    devices.value = result.items
    totalCount.value = result.totalCount
    totalPages.value = result.totalPages
  } catch (e: unknown) {
    error.value = errMsg(e, 'Failed to load devices')
  } finally {
    loading.value = false
    refreshing.value = false
  }
}

async function fetchStats() {
  try {
    stats.value = await getDeviceStats()
  } catch {
    // non-critical
  }
}

async function refresh() {
  if (refreshing.value) return
  refreshing.value = true
  await Promise.all([fetchDevices(), fetchStats()])
}

onMounted(() => {
  fetchDevices()
  fetchStats()
})

let debounceTimer: ReturnType<typeof setTimeout> | null = null
watch(search, () => {
  if (debounceTimer) clearTimeout(debounceTimer)
  debounceTimer = setTimeout(() => {
    page.value = 1
    fetchDevices()
  }, 300)
})

function onFilterChange() {
  page.value = 1
  fetchDevices()
}

function toggleSort(field: string) {
  if (sortField.value === field) sortDir.value = sortDir.value === 'asc' ? 'desc' : 'asc'
  else { sortField.value = field; sortDir.value = 'asc' }
  page.value = 1
  fetchDevices()
}
function sortIcon(field: string) {
  if (sortField.value !== field) return '↕'
  return sortDir.value === 'asc' ? '↑' : '↓'
}

function goToPage(p: number) {
  page.value = p
  fetchDevices()
}
function clearFilters() {
  search.value = ''
  typeFilter.value = 'all'
  statusFilter.value = 'all'
  page.value = 1
  fetchDevices()
}

function errMsg(e: unknown, fallback: string): string {
  if (e && typeof e === 'object') {
    const msg = (e as { message?: unknown }).message
    if (typeof msg === 'string' && msg) return msg
    const err = (e as { error?: unknown }).error
    if (typeof err === 'string' && err) return err
  }
  return fallback
}

function statusBadge(status: string): string {
  switch (status) {
    case 'in_stock': return 'bg-gray-100 text-gray-600 dark:bg-gray-800 dark:text-gray-400'
    case 'installed': return 'bg-green-100 text-green-700 dark:bg-green-900/30 dark:text-green-300'
    case 'maintenance': return 'bg-yellow-100 text-yellow-700 dark:bg-yellow-900/30 dark:text-yellow-300'
    case 'retired': return 'bg-red-100 text-red-700 dark:bg-red-900/30 dark:text-red-300'
    default: return 'bg-gray-100 text-gray-600 dark:bg-gray-800 dark:text-gray-400'
  }
}

// ── Form ──
function todayStr(): string {
  const d = new Date()
  const y = d.getFullYear()
  const m = String(d.getMonth() + 1).padStart(2, '0')
  const day = String(d.getDate()).padStart(2, '0')
  return `${y}-${m}-${day}`
}

function resetForm() {
  form.value = {
    deviceCode: '', type: 'FAT', model: '', serialNumber: '',
    status: 'in_stock', description: '', gpsLat: null, gpsLng: null,
    installedAt: todayStr(), costCents: null,
  }
  customTypeName.value = ''
}

function openCreate() {
  formMode.value = 'create'
  editingId.value = null
  resetForm()
  formError.value = ''
  formValidation.value = {}
  showForm.value = true
}

function openEdit(d: Device) {
  formMode.value = 'edit'
  editingId.value = d.id
  const known = DEVICE_TYPES.some(t => t.toLowerCase() === d.type.toLowerCase())
  form.value = {
    deviceCode: d.deviceCode,
    type: known ? d.type : CUSTOM_TYPE,
    model: d.model ?? '',
    serialNumber: d.serialNumber ?? '',
    status: d.status,
    description: d.description ?? '',
    gpsLat: d.gpsLat,
    gpsLng: d.gpsLng,
    installedAt: d.installedAt ? d.installedAt.slice(0, 10) : todayStr(),
    costCents: d.costCents,
  }
  customTypeName.value = known ? '' : d.type
  formError.value = ''
  formValidation.value = {}
  showForm.value = true
}

function closeForm() {
  if (formSaving.value) return
  showForm.value = false
}

function onMapSelect(p: { lat: number; lng: number }) {
  form.value.gpsLat = Number(p.lat.toFixed(6))
  form.value.gpsLng = Number(p.lng.toFixed(6))
}

function effectiveType(): string {
  return form.value.type === CUSTOM_TYPE ? customTypeName.value.trim() : form.value.type.trim()
}

function validateForm(): boolean {
  const v: Record<string, string> = {}
  if (!form.value.deviceCode.trim()) v.deviceCode = 'Device code is required'
  if (!effectiveType()) v.type = 'Device type is required'
  formValidation.value = v
  return Object.keys(v).length === 0
}

async function submitForm() {
  if (!validateForm()) return
  formSaving.value = true
  formError.value = ''
  const costCents = form.value.costCents != null ? Math.round(Number(form.value.costCents) * 100) : null
  const installedAt = form.value.installedAt ? new Date(form.value.installedAt + 'T12:00:00').toISOString() : null

  try {
    if (formMode.value === 'create') {
      const payload: CreateDevicePayload = {
        deviceCode: form.value.deviceCode.trim(),
        type: effectiveType(),
        model: form.value.model || null,
        serialNumber: form.value.serialNumber || null,
        status: form.value.status,
        description: form.value.description || null,
        gpsLat: form.value.gpsLat,
        gpsLng: form.value.gpsLng,
        installedAt,
        costCents,
      }
      const created = await createDevice(payload)
      devices.value.unshift(created)
      totalCount.value++
      toast.success(`Device ${created.deviceCode} created`)
    } else if (editingId.value != null) {
      const payload: UpdateDevicePayload = {
        deviceCode: form.value.deviceCode.trim(),
        type: effectiveType(),
        model: form.value.model || null,
        serialNumber: form.value.serialNumber || null,
        status: form.value.status,
        description: form.value.description || null,
        gpsLat: form.value.gpsLat,
        gpsLng: form.value.gpsLng,
        installedAt,
        costCents,
      }
      const updated = await updateDevice(editingId.value, payload)
      const idx = devices.value.findIndex(x => x.id === updated.id)
      if (idx !== -1) devices.value[idx] = updated
      toast.success(`Device ${updated.deviceCode} updated`)
    }
    showForm.value = false
    fetchStats()
    fetchDevices()
  } catch (e: unknown) {
    formError.value = errMsg(e, 'Failed to save device')
    toast.error(formError.value)
  } finally {
    formSaving.value = false
  }
}

// ── Detail ──
const detailTab = ref<'info' | 'work'>('info')
const maintenanceLogs = ref<MaintenanceLog[]>([])
const maintenanceLoading = ref(false)
const maintenanceSaving = ref(false)
const maintenanceError = ref('')
const maintenanceForm = ref({ action: 'maintained' as MaintenanceAction, notes: '' })

async function openDetail(d: Device) {
  selectedDevice.value = d
  detailTab.value = 'info'
  showDetail.value = true
}
function closeDetail() {
  showDetail.value = false
  selectedDevice.value = null
  maintenanceLogs.value = []
}
function editFromDetail() {
  if (selectedDevice.value) openEdit(selectedDevice.value)
  closeDetail()
}

async function switchDetailTab(tab: 'info' | 'work') {
  detailTab.value = tab
  if (tab === 'work') await loadMaintenance()
}

async function loadMaintenance() {
  if (!selectedDevice.value) return
  maintenanceLoading.value = true
  maintenanceError.value = ''
  try {
    maintenanceLogs.value = await getMaintenanceLogs('device', selectedDevice.value.id)
  } catch (e: unknown) {
    maintenanceError.value = errMsg(e, 'Failed to load work history')
  } finally {
    maintenanceLoading.value = false
  }
}

async function addMaintenance() {
  if (!selectedDevice.value) return
  maintenanceSaving.value = true
  maintenanceError.value = ''
  try {
    await createMaintenanceLog({
      entityType: 'device',
      entityId: selectedDevice.value.id,
      action: maintenanceForm.value.action,
      notes: maintenanceForm.value.notes || null,
      workedAt: null,
    })
    maintenanceForm.value.notes = ''
    await loadMaintenance()
    toast.success('Work entry recorded')
  } catch (e: unknown) {
    maintenanceError.value = errMsg(e, 'Failed to record work')
  } finally {
    maintenanceSaving.value = false
  }
}

async function removeMaintenance(id: number) {
  try {
    await deleteMaintenanceLog(id)
    maintenanceLogs.value = maintenanceLogs.value.filter(l => l.id !== id)
    toast.success('Entry removed')
  } catch (e: unknown) {
    toast.error(errMsg(e, 'Failed to remove entry'))
  }
}

// ── Delete ──
function openDelete(d: Device) {
  deleteTarget.value = d
  deleteError.value = ''
  showDelete.value = true
}
const deleteError = ref('')
function cancelDelete() {
  deleteTarget.value = null
  deleteError.value = ''
  showDelete.value = false
}
async function confirmDelete() {
  if (!deleteTarget.value) return
  deleteLoading.value = true
  deleteError.value = ''
  try {
    await deleteDevice(deleteTarget.value.id)
    devices.value = devices.value.filter(x => x.id !== deleteTarget.value!.id)
    totalCount.value = Math.max(0, totalCount.value - 1)
    toast.success(`Device ${deleteTarget.value.deviceCode} deleted`)
    cancelDelete()
    fetchStats()
  } catch (e: unknown) {
    deleteError.value = errMsg(e, 'Failed to delete device')
  } finally {
    deleteLoading.value = false
  }
}
</script>

<template>
  <div>
    <!-- ── Header ── -->
    <div class="flex items-center justify-between mb-6 flex-wrap gap-4">
      <div>
        <h1 class="text-2xl font-bold text-gray-800 dark:text-gray-100">Devices</h1>
        <p class="text-sm text-gray-500 dark:text-gray-400 mt-1">{{ totalCount }} total devices</p>
      </div>
      <div class="flex items-center gap-2 flex-wrap">
        <div class="relative">
          <svg class="absolute left-3 top-1/2 -translate-y-1/2 w-4 h-4 text-gray-400" fill="none" viewBox="0 0 24 24" stroke="currentColor" stroke-width="2">
            <path stroke-linecap="round" stroke-linejoin="round" d="M21 21l-6-6m2-5a7 7 0 11-14 0 7 7 0 0114 0z" />
          </svg>
          <input v-model="search" type="text" placeholder="Search code, type, model, serial..."
            class="pl-10 pr-4 py-2 rounded-lg border border-gray-300 dark:border-gray-600 bg-white dark:bg-gray-800 text-gray-900 dark:text-gray-100 text-sm focus:ring-2 focus:ring-blue-500 outline-none transition w-64" />
        </div>
        <select v-model="typeFilter" @change="onFilterChange"
          class="px-3 py-2 rounded-lg border border-gray-300 dark:border-gray-600 bg-white dark:bg-gray-800 text-gray-900 dark:text-gray-100 text-sm cursor-pointer">
          <option value="all">All types</option>
          <option v-for="t in DEVICE_TYPES" :key="t" :value="t">{{ t }}</option>
        </select>
        <select v-model="statusFilter" @change="onFilterChange"
          class="px-3 py-2 rounded-lg border border-gray-300 dark:border-gray-600 bg-white dark:bg-gray-800 text-gray-900 dark:text-gray-100 text-sm cursor-pointer">
          <option value="all">All statuses</option>
          <option value="in_stock">In stock</option>
          <option value="installed">Installed</option>
          <option value="maintenance">Maintenance</option>
          <option value="retired">Retired</option>
        </select>
        <button @click="refresh" :disabled="refreshing"
          class="px-3 py-2 rounded-lg border border-gray-300 dark:border-gray-600 bg-white dark:bg-gray-800 text-gray-600 dark:text-gray-300 hover:bg-gray-50 dark:hover:bg-gray-700 transition cursor-pointer disabled:opacity-40 flex items-center gap-1.5" title="Refresh">
          <svg class="w-4 h-4" :class="{ 'animate-spin': refreshing }" fill="none" viewBox="0 0 24 24" stroke="currentColor" stroke-width="2">
            <path stroke-linecap="round" stroke-linejoin="round" d="M4 4v5h.582m15.356 2A8.001 8.001 0 004.582 9m0 0H9m11 11v-5h-.581m0 0a8.003 8.003 0 01-15.357-2m15.357 2H15" />
          </svg>
        </button>
        <button @click="showMap = true"
          class="px-3 py-2 rounded-lg border border-indigo-300 dark:border-indigo-700 bg-indigo-50 dark:bg-indigo-900/30 text-indigo-600 dark:text-indigo-400 hover:bg-indigo-100 dark:hover:bg-indigo-900/50 transition cursor-pointer flex items-center gap-1.5">
          <svg class="w-4 h-4" fill="none" viewBox="0 0 24 24" stroke="currentColor" stroke-width="2">
            <path stroke-linecap="round" stroke-linejoin="round" d="M9 20l-5.447-2.724A1 1 0 013 16.382V5.618a1 1 0 011.447-.894L9 7m0 13l6-3m-6 3V7m6 10l4.553 2.276A1 1 0 0021 18.382V7.618a1 1 0 00-.553-.894L15 4m0 13V4m0 0L9 7" />
          </svg>
          Map view
        </button>
        <Can permission="device.create">
          <button @click="openCreate"
            class="px-4 py-2 bg-blue-600 hover:bg-blue-700 text-white text-sm font-medium rounded-lg transition cursor-pointer flex items-center gap-2">
            <svg class="w-4 h-4" fill="none" viewBox="0 0 24 24" stroke="currentColor" stroke-width="2">
              <path stroke-linecap="round" stroke-linejoin="round" d="M12 4v16m8-8H4" />
            </svg>
            Add Device
          </button>
        </Can>
      </div>
    </div>

    <!-- ── Stats cards ── -->
    <div class="grid grid-cols-2 lg:grid-cols-5 gap-4 mb-6">
      <div class="bg-white dark:bg-gray-900 rounded-xl shadow-sm border border-gray-100 dark:border-gray-800 p-4">
        <p class="text-xs font-medium text-gray-400 dark:text-gray-500">Total Devices</p>
        <p class="text-2xl font-bold text-gray-800 dark:text-gray-100 mt-1">{{ stats.total }}</p>
      </div>
      <div class="bg-white dark:bg-gray-900 rounded-xl shadow-sm border border-gray-100 dark:border-gray-800 p-4">
        <p class="text-xs font-medium text-gray-400 dark:text-gray-500">In Stock</p>
        <p class="text-2xl font-bold text-gray-500 dark:text-gray-400 mt-1">{{ stats.inStock }}</p>
      </div>
      <div class="bg-white dark:bg-gray-900 rounded-xl shadow-sm border border-gray-100 dark:border-gray-800 p-4">
        <p class="text-xs font-medium text-gray-400 dark:text-gray-500">Installed</p>
        <p class="text-2xl font-bold text-green-600 dark:text-green-400 mt-1">{{ stats.installed }}</p>
      </div>
      <div class="bg-white dark:bg-gray-900 rounded-xl shadow-sm border border-gray-100 dark:border-gray-800 p-4">
        <p class="text-xs font-medium text-gray-400 dark:text-gray-500">Maintenance</p>
        <p class="text-2xl font-bold text-yellow-600 dark:text-yellow-400 mt-1">{{ stats.maintenance }}</p>
      </div>
      <div class="bg-white dark:bg-gray-900 rounded-xl shadow-sm border border-gray-100 dark:border-gray-800 p-4">
        <p class="text-xs font-medium text-gray-400 dark:text-gray-500">Retired</p>
        <p class="text-2xl font-bold text-red-600 dark:text-red-400 mt-1">{{ stats.retired }}</p>
      </div>
    </div>

    <!-- ── Loading ── -->
    <div v-if="loading && devices.length === 0" class="flex justify-center py-20">
      <div class="w-8 h-8 border-4 border-blue-500 border-t-transparent rounded-full animate-spin"></div>
    </div>

    <!-- ── Error ── -->
    <div v-else-if="error && devices.length === 0" class="text-center py-20">
      <div class="bg-red-50 dark:bg-red-900/30 border border-red-200 dark:border-red-800 rounded-xl p-6 max-w-md mx-auto">
        <p class="text-red-600 dark:text-red-400 font-medium">{{ error }}</p>
        <button @click="fetchDevices" class="mt-3 px-4 py-2 bg-red-600 hover:bg-red-700 text-white text-sm rounded-lg transition cursor-pointer">Retry</button>
      </div>
    </div>

    <!-- ── Table ── -->
    <div v-else class="bg-white dark:bg-gray-900 rounded-xl shadow-sm border border-gray-100 dark:border-gray-800 overflow-hidden">
      <div class="overflow-x-auto">
        <table class="w-full text-sm">
          <thead>
            <tr class="border-b border-gray-100 dark:border-gray-800 bg-gray-50 dark:bg-gray-800/50">
              <th @click="toggleSort('devicecode')" class="px-4 py-3 text-left font-semibold text-gray-600 dark:text-gray-400 cursor-pointer hover:text-blue-600 dark:hover:text-blue-400 transition whitespace-nowrap">Code <span class="text-xs ml-1">{{ sortIcon('devicecode') }}</span></th>
              <th @click="toggleSort('type')" class="px-4 py-3 text-left font-semibold text-gray-600 dark:text-gray-400 cursor-pointer hover:text-blue-600 dark:hover:text-blue-400 transition whitespace-nowrap">Type <span class="text-xs ml-1">{{ sortIcon('type') }}</span></th>
              <th class="px-4 py-3 text-left font-semibold text-gray-600 dark:text-gray-400 whitespace-nowrap hidden md:table-cell">Model / Serial</th>
              <th @click="toggleSort('status')" class="px-4 py-3 text-left font-semibold text-gray-600 dark:text-gray-400 cursor-pointer hover:text-blue-600 dark:hover:text-blue-400 transition whitespace-nowrap">Status <span class="text-xs ml-1">{{ sortIcon('status') }}</span></th>
              <th class="px-4 py-3 text-left font-semibold text-gray-600 dark:text-gray-400 whitespace-nowrap hidden xl:table-cell">Cost</th>
              <th class="px-4 py-3 text-right font-semibold text-gray-600 dark:text-gray-400 whitespace-nowrap">Actions</th>
            </tr>
          </thead>
          <tbody>
            <tr v-for="d in devices" :key="d.id"
              class="border-b border-gray-50 dark:border-gray-800/50 hover:bg-gray-50 dark:hover:bg-gray-800/30 transition">
              <td class="px-4 py-3">
                <p class="font-medium text-gray-800 dark:text-gray-200 font-mono">{{ d.deviceCode }}</p>
                <p class="text-xs text-gray-400 dark:text-gray-500">{{ d.serialNumber || '—' }}</p>
              </td>
              <td class="px-4 py-3">
                <span class="inline-flex items-center gap-1.5">
                  <span class="w-2.5 h-2.5 rounded-full inline-block" :style="{ background: deviceTypeColor(d.type) }"></span>
                  <span class="font-medium text-gray-700 dark:text-gray-300">{{ d.type }}</span>
                </span>
              </td>
              <td class="px-4 py-3 text-gray-600 dark:text-gray-400 hidden md:table-cell">{{ d.model || '—' }}</td>
              <td class="px-4 py-3">
                <span :class="statusBadge(d.status)" class="px-2 py-0.5 rounded-full text-xs font-medium">{{ DEVICE_STATUS_LABELS[d.status] ?? d.status }}</span>
              </td>
              <td class="px-4 py-3 text-gray-600 dark:text-gray-400 hidden xl:table-cell">{{ d.costCents != null ? formatPrice(d.costCents) : '—' }}</td>
              <td class="px-4 py-3">
                <div class="flex items-center justify-end gap-1.5">
                  <button @click="openDetail(d)"
                    class="px-2.5 py-1 text-xs font-medium text-blue-600 dark:text-blue-400 bg-blue-50 dark:bg-blue-900/20 hover:bg-blue-100 dark:hover:bg-blue-900/40 rounded-lg transition cursor-pointer">View</button>
                  <Can permission="device.update">
                    <button @click="openEdit(d)"
                      class="px-2.5 py-1 text-xs font-medium text-indigo-600 dark:text-indigo-400 bg-indigo-50 dark:bg-indigo-900/20 hover:bg-indigo-100 dark:hover:bg-indigo-900/40 rounded-lg transition cursor-pointer">Edit</button>
                  </Can>
                  <Can permission="device.delete">
                    <button @click="openDelete(d)"
                      class="px-2.5 py-1 text-xs font-medium text-red-600 dark:text-red-400 bg-red-50 dark:bg-red-900/20 hover:bg-red-100 dark:hover:bg-red-900/40 rounded-lg transition cursor-pointer">Delete</button>
                  </Can>
                </div>
              </td>
            </tr>
          </tbody>
        </table>
      </div>

      <div v-if="devices.length === 0 && !loading" class="text-center py-16">
        <p class="text-gray-400 dark:text-gray-500">No devices match your filters</p>
        <button @click="clearFilters" class="mt-2 text-xs text-blue-600 dark:text-blue-400 hover:underline cursor-pointer">Clear filters</button>
      </div>

      <div v-if="totalPages > 1" class="flex items-center justify-between px-4 py-3 border-t border-gray-100 dark:border-gray-800 bg-gray-50 dark:bg-gray-800/50">
        <p class="text-xs text-gray-400 dark:text-gray-500">Showing {{ ((page - 1) * pageSize) + 1 }}–{{ Math.min(page * pageSize, totalCount) }} of {{ totalCount }}</p>
        <div class="flex items-center gap-1">
          <button @click="goToPage(page - 1)" :disabled="page === 1" class="px-3 py-1.5 text-xs rounded-lg transition disabled:opacity-30 cursor-pointer bg-gray-100 dark:bg-gray-800 text-gray-600 dark:text-gray-300">←</button>
          <button v-for="p in pageNumbers" :key="p" @click="goToPage(p)" class="w-8 h-7 text-xs rounded-lg transition cursor-pointer"
            :class="p === page ? 'bg-blue-600 text-white' : 'bg-gray-100 dark:bg-gray-800 text-gray-600 dark:text-gray-300 hover:bg-gray-200 dark:hover:bg-gray-700'">{{ p }}</button>
          <button @click="goToPage(page + 1)" :disabled="page === totalPages" class="px-3 py-1.5 text-xs rounded-lg transition disabled:opacity-30 cursor-pointer bg-gray-100 dark:bg-gray-800 text-gray-600 dark:text-gray-300">→</button>
        </div>
      </div>
    </div>

    <!-- ── Create/Edit Modal ── -->
    <Teleport to="body">
      <div v-if="showForm" class="fixed inset-0 z-50 flex items-center justify-center p-4" @click.self="closeForm">
        <div class="absolute inset-0 bg-black/50 backdrop-blur-sm" @click="closeForm"></div>
        <div class="relative bg-white dark:bg-gray-900 rounded-2xl shadow-2xl w-full max-w-2xl max-h-[90vh] overflow-y-auto animate-modal-in p-6">
          <div class="flex items-center justify-between mb-5">
            <h2 class="text-lg font-bold text-gray-800 dark:text-gray-100">{{ formMode === 'create' ? 'Add Device' : 'Edit Device' }}</h2>
            <button @click="closeForm" :disabled="formSaving" class="w-7 h-7 rounded-full bg-gray-100 dark:bg-gray-800 flex items-center justify-center text-gray-400 hover:bg-gray-200 dark:hover:bg-gray-700 cursor-pointer text-sm disabled:opacity-40">✕</button>
          </div>

          <div class="grid grid-cols-2 gap-4">
            <div>
              <div class="flex items-center gap-1.5 mb-1">
                <label class="text-xs font-medium text-gray-500 dark:text-gray-400">Device Code *</label>
                <FieldTip text="A short unique code for this device, e.g. FAT-001 or AP-014." />
              </div>
              <input v-model="form.deviceCode" type="text" placeholder="FAT-001"
                class="w-full px-3 py-2 rounded-lg border text-sm focus:ring-2 focus:ring-blue-500 outline-none transition border-gray-300 dark:border-gray-600 bg-white dark:bg-gray-800 text-gray-900 dark:text-gray-100" />
              <p v-if="formValidation.deviceCode" class="text-xs text-red-500 mt-1">{{ formValidation.deviceCode }}</p>
            </div>
            <div>
              <div class="flex items-center gap-1.5 mb-1">
                <label class="text-xs font-medium text-gray-500 dark:text-gray-400">Type *</label>
                <FieldTip text="Kind of device — FAT, ATB, AP, Router, Switch, OLT… or pick Custom to type your own." />
              </div>
              <select v-model="form.type"
                class="w-full px-3 py-2 rounded-lg border text-sm focus:ring-2 focus:ring-blue-500 outline-none transition cursor-pointer border-gray-300 dark:border-gray-600 bg-white dark:bg-gray-800 text-gray-900 dark:text-gray-100">
                <option v-for="t in DEVICE_TYPES" :key="t" :value="t">{{ t }}</option>
                <option :value="CUSTOM_TYPE">Custom…</option>
              </select>
              <div v-if="isCustomType" class="mt-2">
                <input v-model="customTypeName" type="text" placeholder="Custom type name"
                  class="w-full px-3 py-2 rounded-lg border text-sm focus:ring-2 focus:ring-blue-500 outline-none transition border-gray-300 dark:border-gray-600 bg-white dark:bg-gray-800 text-gray-900 dark:text-gray-100" />
              </div>
              <p v-if="formValidation.type" class="text-xs text-red-500 mt-1">{{ formValidation.type }}</p>
            </div>
            <div>
              <div class="flex items-center gap-1.5 mb-1">
                <label class="text-xs font-medium text-gray-500 dark:text-gray-400">Model</label>
                <FieldTip text="Hardware model / manufacturer reference, e.g. Ubiquiti Rocket M5." />
              </div>
              <input v-model="form.model" type="text" placeholder="Model"
                class="w-full px-3 py-2 rounded-lg border text-sm focus:ring-2 focus:ring-blue-500 outline-none transition border-gray-300 dark:border-gray-600 bg-white dark:bg-gray-800 text-gray-900 dark:text-gray-100" />
            </div>
            <div>
              <div class="flex items-center gap-1.5 mb-1">
                <label class="text-xs font-medium text-gray-500 dark:text-gray-400">Serial Number</label>
                <FieldTip text="Device serial number from the manufacturer label, for inventory tracking." />
              </div>
              <input v-model="form.serialNumber" type="text" placeholder="SN"
                class="w-full px-3 py-2 rounded-lg border text-sm focus:ring-2 focus:ring-blue-500 outline-none transition border-gray-300 dark:border-gray-600 bg-white dark:bg-gray-800 text-gray-900 dark:text-gray-100" />
            </div>
            <div>
              <div class="flex items-center gap-1.5 mb-1">
                <label class="text-xs font-medium text-gray-500 dark:text-gray-400">Status</label>
                <FieldTip text="New devices start In stock. Move to Installed once serving a connection, Maintenance for servicing, Retired when decommissioned." />
              </div>
              <select v-model="form.status"
                class="w-full px-3 py-2 rounded-lg border text-sm focus:ring-2 focus:ring-blue-500 outline-none transition cursor-pointer border-gray-300 dark:border-gray-600 bg-white dark:bg-gray-800 text-gray-900 dark:text-gray-100">
                <option value="in_stock">In stock</option>
                <option value="installed">Installed</option>
                <option value="maintenance">Maintenance</option>
                <option value="retired">Retired</option>
              </select>
            </div>
            <div>
              <div class="flex items-center gap-1.5 mb-1">
                <label class="text-xs font-medium text-gray-500 dark:text-gray-400">Cost (optional)</label>
                <FieldTip text="Purchase cost in your currency. Used for network investment reporting." />
              </div>
              <input v-model.number="form.costCents" type="number" min="0" step="0.01" placeholder="0.00"
                class="w-full px-3 py-2 rounded-lg border text-sm focus:ring-2 focus:ring-blue-500 outline-none transition border-gray-300 dark:border-gray-600 bg-white dark:bg-gray-800 text-gray-900 dark:text-gray-100" />
            </div>
            <div>
              <div class="flex items-center gap-1.5 mb-1">
                <label class="text-xs font-medium text-gray-500 dark:text-gray-400">Installed At</label>
                <FieldTip text="Defaults to today. Change it if the device was installed on another date." />
              </div>
              <input v-model="form.installedAt" type="date"
                class="w-full px-3 py-2 rounded-lg border text-sm focus:ring-2 focus:ring-blue-500 outline-none transition border-gray-300 dark:border-gray-600 bg-white dark:bg-gray-800 text-gray-900 dark:text-gray-100" />
            </div>
            <div class="col-span-2">
              <label class="text-xs font-medium text-gray-500 dark:text-gray-400 mb-1 block">Description <FieldTip text="Free text for later reference — e.g. where it's mounted, notes for the next technician." /></label>
              <textarea v-model="form.description" rows="2" placeholder="Any notes..."
                class="w-full px-3 py-2 rounded-lg border text-sm focus:ring-2 focus:ring-blue-500 outline-none transition border-gray-300 dark:border-gray-600 bg-white dark:bg-gray-800 text-gray-900 dark:text-gray-100" />
            </div>
          </div>

          <!-- Map location picker -->
          <div class="mt-4">
            <label class="text-xs font-medium text-gray-500 dark:text-gray-400 mb-1 block">Location <FieldTip text="Click on the map to pinpoint the device's exact location." /></label>
            <MapView
              :lat="form.gpsLat" :lng="form.gpsLng"
              :markers="form.gpsLat != null && form.gpsLng != null ? [{ lat: form.gpsLat, lng: form.gpsLng, label: form.deviceCode || 'Device', color: deviceTypeColor(form.type) }] : []"
              interactive searchable fullscreenable confirm-update
              height="240px"
              @select="onMapSelect"
            />
          </div>

          <p v-if="formError" class="mt-4 text-sm text-red-600 dark:text-red-400 bg-red-50 dark:bg-red-900/20 rounded-lg px-3 py-2">{{ formError }}</p>

          <div class="flex gap-3 mt-6">
            <button type="button" @click="closeForm" :disabled="formSaving"
              class="flex-1 px-4 py-2.5 text-sm font-medium text-gray-600 dark:text-gray-300 bg-gray-100 dark:bg-gray-800 hover:bg-gray-200 dark:hover:bg-gray-700 rounded-lg transition cursor-pointer disabled:opacity-40">Cancel</button>
            <button type="button" @click="submitForm" :disabled="formSaving"
              class="flex-1 px-4 py-2.5 text-sm font-medium text-white bg-blue-600 hover:bg-blue-700 rounded-lg transition flex items-center justify-center gap-2 cursor-pointer disabled:opacity-50">
              <span v-if="formSaving" class="w-4 h-4 border-2 border-white border-t-transparent rounded-full animate-spin"></span>
              {{ formMode === 'create' ? 'Create Device' : 'Save Changes' }}
            </button>
          </div>
        </div>
      </div>
    </Teleport>

    <!-- ── Detail Modal ── -->
    <Teleport to="body">
      <div v-if="showDetail" class="fixed inset-0 z-50 flex items-center justify-center p-4" @click.self="closeDetail">
        <div class="absolute inset-0 bg-black/50 backdrop-blur-sm" @click="closeDetail"></div>
        <div class="relative bg-white dark:bg-gray-900 rounded-2xl shadow-2xl w-full max-w-2xl max-h-[90vh] overflow-y-auto animate-modal-in p-6">
          <div class="flex items-start justify-between mb-5">
            <div>
              <div class="flex items-center gap-2">
                <h2 class="text-lg font-bold text-gray-800 dark:text-gray-100 font-mono">{{ selectedDevice?.deviceCode }}</h2>
                <span :class="statusBadge(selectedDevice?.status || '')" class="px-2 py-0.5 rounded-full text-xs font-medium">{{ DEVICE_STATUS_LABELS[selectedDevice?.status || ''] ?? selectedDevice?.status }}</span>
              </div>
              <p class="text-xs text-gray-400 dark:text-gray-500 mt-1">{{ selectedDevice?.type }} · {{ selectedDevice?.model || '—' }}</p>
            </div>
            <button @click="closeDetail" class="w-7 h-7 rounded-full bg-gray-100 dark:bg-gray-800 flex items-center justify-center text-gray-400 hover:bg-gray-200 dark:hover:bg-gray-700 cursor-pointer text-sm">✕</button>
          </div>

          <div v-if="selectedDevice">
            <div class="flex items-center gap-1 mb-4 bg-gray-100 dark:bg-gray-800 rounded-lg p-1 w-fit">
              <button @click="switchDetailTab('info')" :class="detailTab === 'info' ? 'bg-white dark:bg-gray-700 text-gray-900 dark:text-gray-100 shadow-sm' : 'text-gray-500 dark:text-gray-400'" class="px-3 py-1.5 text-xs font-medium rounded-md transition cursor-pointer">Details</button>
              <button @click="switchDetailTab('work')" :class="detailTab === 'work' ? 'bg-white dark:bg-gray-700 text-gray-900 dark:text-gray-100 shadow-sm' : 'text-gray-500 dark:text-gray-400'" class="px-3 py-1.5 text-xs font-medium rounded-md transition cursor-pointer">Work history</button>
            </div>
            <div v-if="detailTab === 'info'" class="space-y-4">
            <div class="grid grid-cols-2 sm:grid-cols-3 gap-3">
              <div class="bg-gray-50 dark:bg-gray-800 rounded-lg p-3">
                <p class="text-xs text-gray-400 dark:text-gray-500 mb-1">Serial Number</p>
                <p class="font-medium text-gray-800 dark:text-gray-100 text-sm">{{ selectedDevice.serialNumber || '—' }}</p>
              </div>
              <div class="bg-gray-50 dark:bg-gray-800 rounded-lg p-3">
                <p class="text-xs text-gray-400 dark:text-gray-500 mb-1">Cost</p>
                <p class="font-medium text-gray-800 dark:text-gray-100 text-sm">{{ selectedDevice.costCents != null ? formatPrice(selectedDevice.costCents) : '—' }}</p>
              </div>
              <div class="bg-gray-50 dark:bg-gray-800 rounded-lg p-3">
                <p class="text-xs text-gray-400 dark:text-gray-500 mb-1">Installed At</p>
                <p class="font-medium text-gray-800 dark:text-gray-100 text-sm">{{ formatDateTime(selectedDevice.installedAt) }}</p>
              </div>
              <div class="bg-gray-50 dark:bg-gray-800 rounded-lg p-3 col-span-2">
                <p class="text-xs text-gray-400 dark:text-gray-500 mb-1">Description</p>
                <p class="font-medium text-gray-800 dark:text-gray-100 text-sm">{{ selectedDevice.description || '—' }}</p>
              </div>
            </div>

            <div v-if="selectedDevice.gpsLat != null && selectedDevice.gpsLng != null">
              <p class="text-xs text-gray-400 dark:text-gray-500 mb-1">Location</p>
              <MapView
                :lat="selectedDevice.gpsLat" :lng="selectedDevice.gpsLng"
                :markers="[{ lat: selectedDevice.gpsLat, lng: selectedDevice.gpsLng, label: selectedDevice.deviceCode, color: deviceTypeColor(selectedDevice.type) }]"
                height="200px"
              />
            </div>
            </div>

            <!-- Work history -->
            <div v-else class="space-y-4">
              <div v-if="maintenanceLoading" class="flex justify-center py-8">
                <div class="w-6 h-6 border-2 border-blue-500 border-t-transparent rounded-full animate-spin"></div>
              </div>
              <div v-else>
                <p v-if="maintenanceError" class="text-sm text-red-600 dark:text-red-400 bg-red-50 dark:bg-red-900/20 rounded-lg px-3 py-2">{{ maintenanceError }}</p>
                <div v-if="maintenanceLogs.length === 0" class="text-center py-8">
                  <p class="text-gray-400 dark:text-gray-500 text-sm">No work recorded for this device yet.</p>
                </div>
                <div v-else class="space-y-2">
                  <div v-for="l in maintenanceLogs" :key="l.id" class="bg-gray-50 dark:bg-gray-800 rounded-lg p-3 flex items-start gap-3">
                    <span class="px-2 py-0.5 rounded-full text-xs font-medium capitalize bg-blue-100 text-blue-700 dark:bg-blue-900/30 dark:text-blue-300">{{ l.action }}</span>
                    <div class="flex-1 min-w-0">
                      <p class="text-sm text-gray-700 dark:text-gray-300">{{ l.notes || 'No notes' }}</p>
                      <p class="text-xs text-gray-400 dark:text-gray-500 mt-1">{{ l.performedByFullName }} · {{ formatDateTime(l.workedAt) }}</p>
                    </div>
                    <Can permission="maintenance.delete">
                      <button @click="removeMaintenance(l.id)" class="text-xs text-red-500 hover:underline cursor-pointer">Remove</button>
                    </Can>
                  </div>
                </div>
              </div>
              <Can permission="maintenance.create">
                <div class="bg-gray-50 dark:bg-gray-800 rounded-lg p-3">
                  <p class="text-xs font-semibold text-gray-400 dark:text-gray-500 mb-2">Record work</p>
                  <div class="flex flex-wrap items-end gap-2">
                    <div>
                      <p class="text-xs text-gray-400 dark:text-gray-500 mb-1">Action</p>
                      <select v-model="maintenanceForm.action" class="px-3 py-2 rounded-lg border border-gray-300 dark:border-gray-600 bg-white dark:bg-gray-800 text-gray-900 dark:text-gray-100 text-sm cursor-pointer">
                        <option value="installed">Installed</option>
                        <option value="maintained">Maintained</option>
                        <option value="repaired">Repaired</option>
                        <option value="inspected">Inspected</option>
                      </select>
                    </div>
                    <div class="flex-1 min-w-[160px]">
                      <p class="text-xs text-gray-400 dark:text-gray-500 mb-1">Notes</p>
                      <input v-model="maintenanceForm.notes" type="text" placeholder="Takeaways for the next person…" class="w-full px-3 py-2 rounded-lg border border-gray-300 dark:border-gray-600 bg-white dark:bg-gray-800 text-gray-900 dark:text-gray-100 text-sm" />
                    </div>
                    <button @click="addMaintenance" :disabled="maintenanceSaving" class="px-4 py-2 text-sm font-medium text-white bg-blue-600 hover:bg-blue-700 rounded-lg transition cursor-pointer disabled:opacity-50">{{ maintenanceSaving ? 'Saving…' : 'Add' }}</button>
                  </div>
                </div>
              </Can>
            </div>

            <div class="flex gap-3 pt-2">
              <Can permission="device.update">
                <button @click="editFromDetail" class="flex-1 px-4 py-2.5 text-sm font-medium text-white bg-blue-600 hover:bg-blue-700 rounded-lg transition cursor-pointer">Edit</button>
              </Can>
              <button @click="closeDetail" class="flex-1 px-4 py-2.5 text-sm font-medium text-gray-600 dark:text-gray-300 bg-gray-100 dark:bg-gray-800 hover:bg-gray-200 dark:hover:bg-gray-700 rounded-lg transition cursor-pointer">Close</button>
            </div>
          </div>
        </div>
      </div>
    </Teleport>

    <!-- ── Map View Modal ── -->
    <Teleport to="body">
      <div v-if="showMap" class="fixed inset-0 z-50 flex items-center justify-center p-4" @click.self="showMap = false">
        <div class="absolute inset-0 bg-black/50 backdrop-blur-sm" @click="showMap = false"></div>
        <div class="relative bg-white dark:bg-gray-900 rounded-2xl shadow-2xl w-full max-w-4xl max-h-[90vh] flex flex-col animate-modal-in p-6">
          <div class="flex items-center justify-between mb-4">
            <div>
              <h2 class="text-lg font-bold text-gray-800 dark:text-gray-100">Devices Map</h2>
              <p class="text-xs text-gray-400 dark:text-gray-500 mt-1">Colour-coded by status · distinct pin per type</p>
            </div>
            <div class="flex flex-wrap items-center gap-x-4 gap-y-1 text-[11px] text-gray-500 dark:text-gray-400">
              <span class="flex items-center gap-1"><span class="w-2.5 h-2.5 rounded-full" style="background:#6b7280"></span>In stock</span>
              <span class="flex items-center gap-1"><span class="w-2.5 h-2.5 rounded-full" style="background:#22c55e"></span>Installed</span>
              <span class="flex items-center gap-1"><span class="w-2.5 h-2.5 rounded-full" style="background:#f59e0b"></span>Maintenance</span>
              <span class="flex items-center gap-1"><span class="w-2.5 h-2.5 rounded-full" style="background:#ef4444"></span>Retired</span>
              <button @click="showMap = false" class="w-7 h-7 rounded-full bg-gray-100 dark:bg-gray-800 flex items-center justify-center text-gray-400 hover:bg-gray-200 dark:hover:bg-gray-700 cursor-pointer text-sm ml-2">✕</button>
            </div>
          </div>
          <div class="flex-1 min-h-[400px]">
            <MapView
              :markers="mapMarkers"
              :polylines="[]"
              fit-to-markers fullscreenable
              height="100%"
            />
          </div>
        </div>
      </div>
    </Teleport>

    <!-- ── Delete Confirm Modal ── -->
    <Teleport to="body">
      <div v-if="showDelete" class="fixed inset-0 z-50 flex items-center justify-center p-4" @click.self="cancelDelete">
        <div class="absolute inset-0 bg-black/50 backdrop-blur-sm" @click="cancelDelete"></div>
        <div class="relative bg-white dark:bg-gray-900 rounded-2xl shadow-2xl w-full max-w-md animate-modal-in p-6">
          <div class="flex items-start gap-4">
            <div class="w-10 h-10 rounded-full bg-red-100 dark:bg-red-900/30 flex items-center justify-center flex-shrink-0">
              <svg class="w-5 h-5 text-red-600 dark:text-red-400" fill="none" viewBox="0 0 24 24" stroke="currentColor" stroke-width="2">
                <path stroke-linecap="round" stroke-linejoin="round" d="M19 7l-.867 12.142A2 2 0 0116.138 21H7.862a2 2 0 01-1.995-1.858L5 7m5 4v6m4-6v6m1-10V4a1 1 0 00-1-1h-4a1 1 0 00-1 1v3M4 7h16" />
              </svg>
            </div>
            <div>
              <h2 class="text-lg font-bold text-gray-800 dark:text-gray-100">Delete Device</h2>
              <p class="text-sm text-gray-500 dark:text-gray-400 mt-1">Delete device <span class="font-semibold text-gray-700 dark:text-gray-200">{{ deleteTarget?.deviceCode }}</span>? This cannot be undone.</p>
            </div>
          </div>
          <p v-if="deleteError" class="mt-4 text-sm text-red-600 dark:text-red-400 bg-red-50 dark:bg-red-900/20 rounded-lg px-3 py-2">{{ deleteError }}</p>
          <div class="flex gap-3 mt-6">
            <button @click="cancelDelete" :disabled="deleteLoading" class="flex-1 px-4 py-2.5 text-sm font-medium text-gray-600 dark:text-gray-300 bg-gray-100 dark:bg-gray-800 hover:bg-gray-200 dark:hover:bg-gray-700 rounded-lg transition cursor-pointer disabled:opacity-40">Cancel</button>
            <button @click="confirmDelete" :disabled="deleteLoading" class="flex-1 px-4 py-2.5 text-sm font-medium text-white bg-red-600 hover:bg-red-700 rounded-lg transition flex items-center justify-center gap-2 cursor-pointer disabled:opacity-50">
              <span v-if="deleteLoading" class="w-4 h-4 border-2 border-white border-t-transparent rounded-full animate-spin"></span>
              Delete
            </button>
          </div>
        </div>
      </div>
    </Teleport>
  </div>
</template>
