<script setup lang="ts">
import { ref, computed, onMounted, watch } from 'vue'
import { getMyInstallations, getInstallationById, updateInstallationStatus, updateInstallationAssets } from '@/services/installation.service'
import { getDevices } from '@/services/network.service'
import { getCables } from '@/services/network.service'
import { formatDate, formatDateTime } from '@/utils/format'
import { useToastStore } from '@/stores/toast.store'
import FieldTip from '@/components/FieldTip.vue'
import MapView, { type MapMarker, type MapPolyline } from '@/components/MapView.vue'
import type { Installation, InstallationStatus } from '@/types/installation.types'
import type { Device, Cable } from '@/types/network.types'

const toast = useToastStore()

const tasks = ref<Installation[]>([])
const loading = ref(true)
const refreshing = ref(false)
const error = ref<string | null>(null)

const search = ref('')
const statusFilter = ref<'all' | InstallationStatus>('all')

const STATUS_LABELS: Record<string, string> = {
  assigned: 'Assigned',
  in_progress: 'In progress',
  completed: 'Completed',
  cancelled: 'Cancelled',
}
const TYPE_LABELS: Record<string, string> = {
  customer: 'Customer',
  expansion: 'Network expansion',
}

// ── Detail modal ──
const showDetail = ref(false)
const detailLoading = ref(false)
const selected = ref<Installation | null>(null)
const statusSaving = ref(false)

// Asset attach state
const devices = ref<Device[]>([])
const cables = ref<Cable[]>([])
const assetSaving = ref(false)
const assetMode = ref<'device' | 'cable'>('device')
const attachDeviceId = ref<number | null>(null)
const attachCableId = ref<number | null>(null)

const openCount = computed(() => tasks.value.filter(t => t.status === 'assigned' || t.status === 'in_progress').length)
const doneCount = computed(() => tasks.value.filter(t => t.status === 'completed').length)

const detailMapPolylines = computed<MapPolyline[]>(() => {
  const i = selected.value
  if (i && i.gpsStartLat != null && i.gpsStartLng != null && i.gpsEndLat != null && i.gpsEndLng != null) {
    return [{ points: [{ lat: i.gpsStartLat, lng: i.gpsStartLng }, { lat: i.gpsEndLat, lng: i.gpsEndLng }], color: '#3b82f6', label: i.title }]
  }
  return []
})

function statusBadge(status: string): string {
  switch (status) {
    case 'assigned': return 'bg-gray-100 text-gray-600 dark:bg-gray-800 dark:text-gray-400'
    case 'in_progress': return 'bg-blue-100 text-blue-700 dark:bg-blue-900/30 dark:text-blue-300'
    case 'completed': return 'bg-green-100 text-green-700 dark:bg-green-900/30 dark:text-green-300'
    case 'cancelled': return 'bg-red-100 text-red-700 dark:bg-red-900/30 dark:text-red-300'
    default: return 'bg-gray-100 text-gray-600 dark:bg-gray-800 dark:text-gray-400'
  }
}

function typeBadge(type: string): string {
  return type === 'customer'
    ? 'bg-indigo-100 text-indigo-700 dark:bg-indigo-900/30 dark:text-indigo-300'
    : 'bg-purple-100 text-purple-700 dark:bg-purple-900/30 dark:text-purple-300'
}

async function fetchTasks() {
  loading.value = true
  error.value = null
  try {
    const result = await getMyInstallations({
      pageSize: 100,
      search: search.value || undefined,
      status: statusFilter.value === 'all' ? undefined : statusFilter.value,
    })
    tasks.value = result.items
  } catch (e: unknown) {
    error.value = errMsg(e, 'Failed to load your tasks')
  } finally {
    loading.value = false
    refreshing.value = false
  }
}

async function refresh() {
  if (refreshing.value) return
  refreshing.value = true
  await fetchTasks()
}

async function fetchAssets() {
  try { devices.value = (await getDevices({ page: 1, pageSize: 100 })).items } catch { devices.value = [] }
  try { cables.value = (await getCables({ page: 1, pageSize: 100 })).items } catch { cables.value = [] }
}

onMounted(() => {
  fetchTasks()
  fetchAssets()
})

let debounceTimer: ReturnType<typeof setTimeout> | null = null
watch(search, () => {
  if (debounceTimer) clearTimeout(debounceTimer)
  debounceTimer = setTimeout(() => fetchTasks(), 300)
})

function onFilterChange() { fetchTasks() }

function errMsg(e: unknown, fallback: string): string {
  if (e && typeof e === 'object') {
    const msg = (e as { message?: unknown }).message
    if (typeof msg === 'string' && msg) return msg
    const err = (e as { error?: unknown }).error
    if (typeof err === 'string' && err) return err
  }
  return fallback
}

// ── Detail ──
async function openTask(t: Installation) {
  selected.value = t
  showDetail.value = true
  detailLoading.value = true
  try {
    selected.value = await getInstallationById(t.id)
  } catch { /* keep row */ } finally {
    detailLoading.value = false
  }
}
function closeDetail() {
  showDetail.value = false
  selected.value = null
  attachDeviceId.value = null
  attachCableId.value = null
}

async function changeStatus(status: InstallationStatus) {
  if (!selected.value) return
  statusSaving.value = true
  try {
    const updated = await updateInstallationStatus(selected.value.id, status)
    selected.value = updated
    const idx = tasks.value.findIndex(x => x.id === updated.id)
    if (idx !== -1) tasks.value[idx] = updated
    toast.success(`Task marked ${STATUS_LABELS[status]}`)
  } catch (e: unknown) {
    toast.error(errMsg(e, 'Failed to update status'))
  } finally {
    statusSaving.value = false
  }
}

function attachableDevices(): Device[] {
  if (!selected.value) return []
  const attached = new Set(selected.value.devices.map(d => d.id))
  return devices.value.filter(d => d.status === 'in_stock' || d.status === 'installed' || attached.has(d.id))
}
function attachableCables(): Cable[] {
  if (!selected.value) return []
  const attached = new Set(selected.value.cables.map(c => c.id))
  return cables.value.filter(c => c.status === 'in_stock' || c.status === 'installed' || c.status === 'active' || attached.has(c.id))
}

async function attachAsset() {
  if (!selected.value) return
  assetSaving.value = true
  try {
    let deviceIds = selected.value.devices.map(d => d.id)
    let cableIds = selected.value.cables.map(c => c.id)
    if (assetMode.value === 'device' && attachDeviceId.value != null) {
      if (!deviceIds.includes(attachDeviceId.value)) deviceIds.push(attachDeviceId.value)
    }
    if (assetMode.value === 'cable' && attachCableId.value != null) {
      if (!cableIds.includes(attachCableId.value)) cableIds.push(attachCableId.value)
    }
    const updated = await updateInstallationAssets(selected.value.id, deviceIds, cableIds)
    selected.value = updated
    const idx = tasks.value.findIndex(x => x.id === updated.id)
    if (idx !== -1) tasks.value[idx] = updated
    attachDeviceId.value = null
    attachCableId.value = null
    toast.success('Asset recorded on this installation')
  } catch (e: unknown) {
    toast.error(errMsg(e, 'Failed to attach asset'))
  } finally {
    assetSaving.value = false
  }
}
</script>

<template>
  <div>
    <!-- ── Header ── -->
    <div class="flex items-center justify-between mb-6 flex-wrap gap-4">
      <div>
        <h1 class="text-2xl font-bold text-gray-800 dark:text-gray-100">My Tasks</h1>
        <p class="text-sm text-gray-500 dark:text-gray-400 mt-1">Installations assigned to you</p>
      </div>
      <div class="flex items-center gap-2 flex-wrap">
        <div class="relative">
          <svg class="absolute left-3 top-1/2 -translate-y-1/2 w-4 h-4 text-gray-400" fill="none" viewBox="0 0 24 24" stroke="currentColor" stroke-width="2">
            <path stroke-linecap="round" stroke-linejoin="round" d="M21 21l-6-6m2-5a7 7 0 11-14 0 7 7 0 0114 0z" />
          </svg>
          <input v-model="search" type="text" placeholder="Search your tasks..."
            class="pl-10 pr-4 py-2 rounded-lg border border-gray-300 dark:border-gray-600 bg-white dark:bg-gray-800 text-gray-900 dark:text-gray-100 text-sm focus:ring-2 focus:ring-blue-500 outline-none transition w-64" />
        </div>
        <select v-model="statusFilter" @change="onFilterChange"
          class="px-3 py-2 rounded-lg border border-gray-300 dark:border-gray-600 bg-white dark:bg-gray-800 text-gray-900 dark:text-gray-100 text-sm cursor-pointer">
          <option value="all">All statuses</option>
          <option value="assigned">Assigned</option>
          <option value="in_progress">In progress</option>
          <option value="completed">Completed</option>
          <option value="cancelled">Cancelled</option>
        </select>
        <button @click="refresh" :disabled="refreshing"
          class="px-3 py-2 rounded-lg border border-gray-300 dark:border-gray-600 bg-white dark:bg-gray-800 text-gray-600 dark:text-gray-300 hover:bg-gray-50 dark:hover:bg-gray-700 transition cursor-pointer disabled:opacity-40 flex items-center gap-1.5" title="Refresh">
          <svg class="w-4 h-4" :class="{ 'animate-spin': refreshing }" fill="none" viewBox="0 0 24 24" stroke="currentColor" stroke-width="2">
            <path stroke-linecap="round" stroke-linejoin="round" d="M4 4v5h.582m15.356 2A8.001 8.001 0 004.582 9m0 0H9m11 11v-5h-.581m0 0a8.003 8.003 0 01-15.357-2m15.357 2H15" />
          </svg>
        </button>
      </div>
    </div>

    <!-- ── Summary ── -->
    <div class="grid grid-cols-2 gap-4 mb-6">
      <div class="bg-white dark:bg-gray-900 rounded-xl shadow-sm border border-gray-100 dark:border-gray-800 p-4">
        <p class="text-xs font-medium text-gray-400 dark:text-gray-500">Open tasks</p>
        <p class="text-2xl font-bold text-blue-600 dark:text-blue-400 mt-1">{{ openCount }}</p>
      </div>
      <div class="bg-white dark:bg-gray-900 rounded-xl shadow-sm border border-gray-100 dark:border-gray-800 p-4">
        <p class="text-xs font-medium text-gray-400 dark:text-gray-500">Completed</p>
        <p class="text-2xl font-bold text-green-600 dark:text-green-400 mt-1">{{ doneCount }}</p>
      </div>
    </div>

    <!-- ── Loading / error / cards ── -->
    <div v-if="loading && tasks.length === 0" class="flex justify-center py-20">
      <div class="w-8 h-8 border-4 border-blue-500 border-t-transparent rounded-full animate-spin"></div>
    </div>

    <div v-else-if="error && tasks.length === 0" class="text-center py-16">
      <p class="text-red-500">{{ error }}</p>
      <button @click="fetchTasks" class="mt-3 px-4 py-2 bg-blue-600 hover:bg-blue-700 text-white text-sm rounded-lg transition cursor-pointer">Retry</button>
    </div>

    <div v-else-if="tasks.length === 0" class="text-center py-16">
      <p class="text-gray-400 dark:text-gray-500">No tasks assigned to you{{ statusFilter !== 'all' ? ' with this status' : '' }}.</p>
    </div>

    <div v-else class="grid grid-cols-1 md:grid-cols-2 xl:grid-cols-3 gap-4">
      <div v-for="t in tasks" :key="t.id"
        class="bg-white dark:bg-gray-900 rounded-xl shadow-sm border border-gray-100 dark:border-gray-800 p-5 flex flex-col transition hover:shadow-md">
        <div class="flex items-start justify-between gap-2">
          <div class="flex items-center gap-2 flex-wrap">
            <span :class="typeBadge(t.type)" class="px-2 py-0.5 rounded-full text-xs font-medium">{{ TYPE_LABELS[t.type] }}</span>
            <span :class="statusBadge(t.status)" class="px-2 py-0.5 rounded-full text-xs font-medium">{{ STATUS_LABELS[t.status] }}</span>
          </div>
          <span v-if="t.expectedBy" class="text-xs text-gray-400 dark:text-gray-500 whitespace-nowrap">Due {{ formatDate(t.expectedBy) }}</span>
        </div>
        <h3 class="mt-3 font-semibold text-gray-800 dark:text-gray-100">{{ t.title }}</h3>
        <p class="mt-1 text-sm text-gray-500 dark:text-gray-400 flex-1">{{ t.description || (t.customerFullName ? `For ${t.customerFullName}` : 'Network expansion') }}</p>
        <div class="mt-3 flex items-center gap-2 text-xs text-gray-400 dark:text-gray-500">
          <span v-if="t.customerFullName" class="inline-flex items-center gap-1"><span class="w-2 h-2 rounded-full bg-indigo-500"></span>{{ t.customerFullName }}</span>
          <span v-if="t.devices.length" class="inline-flex items-center gap-1"><span class="w-2 h-2 rounded-full bg-blue-500"></span>{{ t.devices.length }} dev</span>
          <span v-if="t.cables.length" class="inline-flex items-center gap-1"><span class="w-2 h-2 rounded-full bg-cyan-500"></span>{{ t.cables.length }} cab</span>
        </div>
        <div class="mt-4 pt-3 border-t border-gray-100 dark:border-gray-800 flex items-center justify-between">
          <span class="text-xs text-gray-400 dark:text-gray-500">Created {{ formatDateTime(t.createdAt) }}</span>
          <button @click="openTask(t)" class="px-3 py-1.5 text-sm font-medium text-white bg-blue-600 hover:bg-blue-700 rounded-lg transition cursor-pointer">Open</button>
        </div>
      </div>
    </div>

    <!-- ── Detail Modal ── -->
    <Teleport to="body">
      <div v-if="showDetail" class="fixed inset-0 z-50 flex items-center justify-center p-4" @click.self="closeDetail">
        <div class="absolute inset-0 bg-black/50 backdrop-blur-sm" @click="closeDetail"></div>
        <div class="relative bg-white dark:bg-gray-900 rounded-2xl shadow-2xl w-full max-w-2xl max-h-[90vh] overflow-y-auto animate-modal-in p-6">
          <div v-if="selected" class="space-y-4">
            <div class="flex items-start justify-between">
              <div>
                <div class="flex items-center gap-2 flex-wrap">
                  <h2 class="text-lg font-bold text-gray-800 dark:text-gray-100">{{ selected.title }}</h2>
                  <span :class="typeBadge(selected.type)" class="px-2 py-0.5 rounded-full text-xs font-medium">{{ TYPE_LABELS[selected.type] }}</span>
                  <span :class="statusBadge(selected.status)" class="px-2 py-0.5 rounded-full text-xs font-medium">{{ STATUS_LABELS[selected.status] }}</span>
                </div>
                <p class="text-xs text-gray-400 dark:text-gray-500 mt-1">Assigned {{ formatDateTime(selected.createdAt) }}</p>
              </div>
              <button @click="closeDetail" class="w-7 h-7 rounded-full bg-gray-100 dark:bg-gray-800 flex items-center justify-center text-gray-400 hover:bg-gray-200 dark:hover:bg-gray-700 cursor-pointer text-sm">✕</button>
            </div>

            <div v-if="selected.description" class="bg-gray-50 dark:bg-gray-800 rounded-lg p-3 text-sm text-gray-700 dark:text-gray-300">{{ selected.description }}</div>

            <div class="grid grid-cols-2 sm:grid-cols-4 gap-3">
              <div class="bg-gray-50 dark:bg-gray-800 rounded-lg p-3">
                <p class="text-xs text-gray-400 dark:text-gray-500 mb-1">Customer</p>
                <p class="font-medium text-gray-800 dark:text-gray-100 text-sm">{{ selected.customerFullName || '— (expansion)' }}</p>
              </div>
              <div class="bg-gray-50 dark:bg-gray-800 rounded-lg p-3">
                <p class="text-xs text-gray-400 dark:text-gray-500 mb-1">Expected By</p>
                <p class="font-medium text-gray-800 dark:text-gray-100 text-sm">{{ formatDate(selected.expectedBy) || '—' }}</p>
              </div>
              <div class="bg-gray-50 dark:bg-gray-800 rounded-lg p-3">
                <p class="text-xs text-gray-400 dark:text-gray-500 mb-1">Started</p>
                <p class="font-medium text-gray-800 dark:text-gray-100 text-sm">{{ formatDateTime(selected.startedAt) || '—' }}</p>
              </div>
              <div class="bg-gray-50 dark:bg-gray-800 rounded-lg p-3">
                <p class="text-xs text-gray-400 dark:text-gray-500 mb-1">Completed</p>
                <p class="font-medium text-gray-800 dark:text-gray-100 text-sm">{{ formatDateTime(selected.completedAt) || '—' }}</p>
              </div>
            </div>

            <!-- Attached assets -->
            <div>
              <p class="text-xs text-gray-400 dark:text-gray-500 mb-2">Devices / cables installed on this job</p>
              <div class="grid grid-cols-1 sm:grid-cols-2 gap-3">
                <div class="bg-gray-50 dark:bg-gray-800 rounded-lg p-3">
                  <p class="text-xs text-gray-400 dark:text-gray-500 mb-2">Devices</p>
                  <div v-for="d in selected.devices" :key="d.id" class="flex items-center justify-between py-1 text-sm">
                    <span class="font-mono text-gray-700 dark:text-gray-300">{{ d.deviceCode }}</span>
                    <span class="text-xs text-gray-400">{{ d.status }}</span>
                  </div>
                  <p v-if="selected.devices.length === 0" class="text-xs text-gray-400 py-1">None recorded yet.</p>
                </div>
                <div class="bg-gray-50 dark:bg-gray-800 rounded-lg p-3">
                  <p class="text-xs text-gray-400 dark:text-gray-500 mb-2">Cables</p>
                  <div v-for="c in selected.cables" :key="c.id" class="flex items-center justify-between py-1 text-sm">
                    <span class="font-mono text-gray-700 dark:text-gray-300">{{ c.cableCode }}</span>
                    <span class="text-xs text-gray-400">{{ c.status }}</span>
                  </div>
                  <p v-if="selected.cables.length === 0" class="text-xs text-gray-400 py-1">None recorded yet.</p>
                </div>
              </div>
            </div>

            <!-- Record an asset -->
            <div v-if="selected.status === 'assigned' || selected.status === 'in_progress'">
              <div class="flex items-center gap-1.5 mb-2">
                <label class="text-sm font-medium text-gray-700 dark:text-gray-300">Record a device / cable used</label>
                <FieldTip text="Pick a device or cable you installed on this job. It's tracked against this installation." />
              </div>
              <div class="flex items-end gap-2 flex-wrap">
                <div>
                  <p class="text-xs text-gray-400 dark:text-gray-500 mb-1">Type</p>
                  <select v-model="assetMode" class="px-3 py-2 rounded-lg border border-gray-300 dark:border-gray-600 bg-white dark:bg-gray-800 text-gray-900 dark:text-gray-100 text-sm cursor-pointer">
                    <option value="device">Device</option>
                    <option value="cable">Cable</option>
                  </select>
                </div>
                <div class="flex-1 min-w-[180px]">
                  <p class="text-xs text-gray-400 dark:text-gray-500 mb-1">Asset</p>
                  <select v-if="assetMode === 'device'" v-model="attachDeviceId" class="w-full px-3 py-2 rounded-lg border border-gray-300 dark:border-gray-600 bg-white dark:bg-gray-800 text-gray-900 dark:text-gray-100 text-sm cursor-pointer">
                    <option :value="null">— Select device —</option>
                    <option v-for="d in attachableDevices()" :key="d.id" :value="d.id">{{ d.deviceCode }} ({{ d.type }} · {{ d.status }})</option>
                  </select>
                  <select v-else v-model="attachCableId" class="w-full px-3 py-2 rounded-lg border border-gray-300 dark:border-gray-600 bg-white dark:bg-gray-800 text-gray-900 dark:text-gray-100 text-sm cursor-pointer">
                    <option :value="null">— Select cable —</option>
                    <option v-for="c in attachableCables()" :key="c.id" :value="c.id">{{ c.cableCode }} ({{ c.type }} · {{ c.status }})</option>
                  </select>
                </div>
                <button @click="attachAsset" :disabled="assetSaving || (assetMode === 'device' ? attachDeviceId == null : attachCableId == null)"
                  class="px-4 py-2 text-sm font-medium text-white bg-indigo-600 hover:bg-indigo-700 rounded-lg transition cursor-pointer disabled:opacity-40">
                  {{ assetSaving ? 'Saving…' : 'Add' }}
                </button>
              </div>
            </div>

            <div v-if="selected.gpsStartLat != null && selected.gpsEndLat != null">
              <p class="text-xs text-gray-400 dark:text-gray-500 mb-1">Route (A → B)</p>
              <MapView
                :markers="[
                  selected.gpsStartLat != null && selected.gpsStartLng != null ? { lat: selected.gpsStartLat, lng: selected.gpsStartLng, label: 'Start', color: '#3b82f6' } : null,
                  selected.gpsEndLat != null && selected.gpsEndLng != null ? { lat: selected.gpsEndLat, lng: selected.gpsEndLng, label: 'End', color: '#22c55e' } : null,
                ].filter((m): m is MapMarker => m !== null)"
                :polylines="detailMapPolylines"
                height="200px"
              />
            </div>

            <div class="flex flex-wrap items-center gap-2 pt-2">
              <button v-if="selected.status === 'assigned'" @click="changeStatus('in_progress')" :disabled="statusSaving"
                class="px-4 py-2 text-sm font-medium text-white bg-indigo-600 hover:bg-indigo-700 rounded-lg transition cursor-pointer disabled:opacity-50">Start work</button>
              <button v-if="selected.status === 'in_progress'" @click="changeStatus('completed')" :disabled="statusSaving"
                class="px-4 py-2 text-sm font-medium text-white bg-green-600 hover:bg-green-700 rounded-lg transition cursor-pointer disabled:opacity-50">Mark completed</button>
              <button v-if="selected.status === 'assigned' || selected.status === 'in_progress'" @click="changeStatus('cancelled')" :disabled="statusSaving"
                class="px-4 py-2 text-sm font-medium text-red-600 dark:text-red-400 bg-red-50 dark:bg-red-900/20 hover:bg-red-100 dark:hover:bg-red-900/40 rounded-lg transition cursor-pointer disabled:opacity-50">Cancel</button>
              <button @click="closeDetail" class="px-4 py-2 text-sm font-medium text-gray-600 dark:text-gray-300 bg-gray-100 dark:bg-gray-800 hover:bg-gray-200 dark:hover:bg-gray-700 rounded-lg transition cursor-pointer ml-auto">Close</button>
            </div>
          </div>
          <div v-else-if="detailLoading" class="flex justify-center py-20">
            <div class="w-8 h-8 border-4 border-blue-500 border-t-transparent rounded-full animate-spin"></div>
          </div>
        </div>
      </div>
    </Teleport>
  </div>
</template>
