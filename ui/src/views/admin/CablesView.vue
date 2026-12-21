<script setup lang="ts">
import { ref, computed, onMounted, watch } from 'vue'
import { getCables, getCableStats, createCable, updateCable, deleteCable } from '@/services/network.service'
import { getMaintenanceLogs, createMaintenanceLog, deleteMaintenanceLog } from '@/services/installation.service'
import { formatPrice } from '@/types/plan.types'
import { formatDateTime } from '@/utils/format'
import { cableStatusColor, CABLE_STATUS_LABELS, CABLE_TYPES } from '@/utils/network'
import { useToastStore } from '@/stores/toast.store'
import Can from '@/components/Can.vue'
import FieldTip from '@/components/FieldTip.vue'
import MapView, { type MapMarker, type MapPolyline } from '@/components/MapView.vue'
import type { Cable, CableStatus } from '@/types/network.types'
import type { CreateCablePayload, UpdateCablePayload } from '@/types/network.types'
import type { MaintenanceLog, MaintenanceAction } from '@/types/installation.types'

const toast = useToastStore()

const cables = ref<Cable[]>([])
const loading = ref(true)
const refreshing = ref(false)
const error = ref<string | null>(null)

const page = ref(1)
const pageSize = ref(10)
const totalCount = ref(0)
const totalPages = ref(0)
const search = ref('')
const typeFilter = ref('all')
const statusFilter = ref<'all' | CableStatus>('all')
const sortField = ref<string>('code')
const sortDir = ref<'asc' | 'desc'>('desc')

const stats = ref({ total: 0, inStock: 0, installed: 0, active: 0, retired: 0 })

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
  cableCode: '',
  type: 'DSS',
  lengthMeters: 0,
  fromLabel: '',
  toLabel: '',
  description: '',
  status: 'in_stock' as CableStatus,
  installedAt: '',
  costCents: null as number | null,
})

// ── Detail modal ──
const showDetail = ref(false)
const selectedCable = ref<Cable | null>(null)

// ── Map view modal ──
const showMap = ref(false)

// ── Delete modal ──
const showDelete = ref(false)
const deleteTarget = ref<Cable | null>(null)
const deleteLoading = ref(false)
const deleteError = ref('')

const pageNumbers = computed(() => {
  const pages: number[] = []
  for (let i = 1; i <= totalPages.value; i++) pages.push(i)
  return pages
})

const selectedCablePath = computed<MapPolyline[]>(() => {
  const c = selectedCable.value
  if (!c) return []
  if (c.points && c.points.length >= 2) {
    return [{ points: c.points.map(p => ({ lat: p.lat, lng: p.lng })), color: cableStatusColor(c.status), label: c.cableCode }]
  }
  if (c.fromLat != null && c.fromLng != null && c.toLat != null && c.toLng != null) {
    return [{ points: [{ lat: c.fromLat, lng: c.fromLng }, { lat: c.toLat, lng: c.toLng }], color: cableStatusColor(c.status), label: c.cableCode }]
  }
  return []
})

const selectedCableMarkers = computed<MapMarker[]>(() => {
  const c = selectedCable.value
  if (!c) return []
  if (c.points && c.points.length > 0) {
    return c.points.map((p, i) => ({
      lat: p.lat,
      lng: p.lng,
      label: p.label || `Post ${i + 1}`,
      color: i === 0 ? '#3b82f6' : i === c.points.length - 1 ? '#22c55e' : '#f59e0b',
    }))
  }
  const markers: MapMarker[] = []
  if (c.fromLat != null && c.fromLng != null) markers.push({ lat: c.fromLat, lng: c.fromLng, label: c.fromLabel || 'A', color: '#3b82f6' })
  if (c.toLat != null && c.toLng != null) markers.push({ lat: c.toLat, lng: c.toLng, label: c.toLabel || 'B', color: '#22c55e' })
  return markers
})

const mapPolylines = computed<MapPolyline[]>(() =>
  cables.value
    .map(c => {
      // Prefer the recorded post-to-post path; fall back to a straight A→B line.
      if (c.points && c.points.length >= 2) {
        return {
          points: c.points.map(p => ({ lat: p.lat, lng: p.lng })),
          color: cableStatusColor(c.status),
          label: c.cableCode,
        } as MapPolyline
      }
      if (c.fromLat == null || c.fromLng == null || c.toLat == null || c.toLng == null) return null
      return {
        points: [
          { lat: c.fromLat, lng: c.fromLng },
          { lat: c.toLat, lng: c.toLng },
        ],
        color: cableStatusColor(c.status),
        label: c.cableCode,
      } as MapPolyline
    })
    .filter((p): p is MapPolyline => p !== null),
)

async function fetchCables() {
  loading.value = true
  error.value = null
  try {
    const result = await getCables({
      page: page.value,
      pageSize: pageSize.value,
      search: search.value || undefined,
      type: typeFilter.value === 'all' ? undefined : typeFilter.value,
      status: statusFilter.value === 'all' ? undefined : statusFilter.value,
      sortBy: sortField.value,
      sortDesc: sortDir.value === 'desc',
    })
    cables.value = result.items
    totalCount.value = result.totalCount
    totalPages.value = result.totalPages
  } catch (e: unknown) {
    error.value = errMsg(e, 'Failed to load cables')
  } finally {
    loading.value = false
    refreshing.value = false
  }
}

async function fetchStats() {
  try {
    stats.value = await getCableStats()
  } catch {
    // non-critical
  }
}

async function refresh() {
  if (refreshing.value) return
  refreshing.value = true
  await Promise.all([fetchCables(), fetchStats()])
}

onMounted(() => {
  fetchCables()
  fetchStats()
})

let debounceTimer: ReturnType<typeof setTimeout> | null = null
watch(search, () => {
  if (debounceTimer) clearTimeout(debounceTimer)
  debounceTimer = setTimeout(() => {
    page.value = 1
    fetchCables()
  }, 300)
})

function onFilterChange() {
  page.value = 1
  fetchCables()
}

function toggleSort(field: string) {
  if (sortField.value === field) sortDir.value = sortDir.value === 'asc' ? 'desc' : 'asc'
  else { sortField.value = field; sortDir.value = 'asc' }
  page.value = 1
  fetchCables()
}
function sortIcon(field: string) {
  if (sortField.value !== field) return '↕'
  return sortDir.value === 'asc' ? '↑' : '↓'
}

function goToPage(p: number) {
  page.value = p
  fetchCables()
}
function clearFilters() {
  search.value = ''
  typeFilter.value = 'all'
  statusFilter.value = 'all'
  page.value = 1
  fetchCables()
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
    case 'installed': return 'bg-blue-100 text-blue-700 dark:bg-blue-900/30 dark:text-blue-300'
    case 'active': return 'bg-green-100 text-green-700 dark:bg-green-900/30 dark:text-green-300'
    case 'retired': return 'bg-red-100 text-red-700 dark:bg-red-900/30 dark:text-red-300'
    default: return 'bg-gray-100 text-gray-600 dark:bg-gray-800 dark:text-gray-400'
  }
}

function fmtLength(m: number): string {
  return m >= 1000 ? `${(m / 1000).toFixed(2)} km` : `${m} m`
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
    cableCode: '', type: 'DSS', lengthMeters: 0, fromLabel: '', toLabel: '',
    description: '', status: 'in_stock', installedAt: todayStr(), costCents: null,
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

function openEdit(c: Cable) {
  formMode.value = 'edit'
  editingId.value = c.id
  const known = CABLE_TYPES.some(t => t.toLowerCase() === c.type.toLowerCase())
  form.value = {
    cableCode: c.cableCode,
    type: known ? c.type : CUSTOM_TYPE,
    lengthMeters: c.lengthMeters,
    fromLabel: c.fromLabel,
    toLabel: c.toLabel,
    description: c.description ?? '',
    status: c.status,
    installedAt: c.installedAt ? c.installedAt.slice(0, 10) : todayStr(),
    costCents: c.costCents,
  }
  customTypeName.value = known ? '' : c.type
  formError.value = ''
  formValidation.value = {}
  showForm.value = true
}

function closeForm() {
  if (formSaving.value) return
  showForm.value = false
}

function effectiveType(): string {
  return form.value.type === CUSTOM_TYPE ? customTypeName.value.trim() : form.value.type.trim()
}

function validateForm(): boolean {
  const v: Record<string, string> = {}
  if (!form.value.cableCode.trim()) v.cableCode = 'Cable code is required'
  if (!effectiveType()) v.type = 'Cable type is required'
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
      const payload: CreateCablePayload = {
        cableCode: form.value.cableCode.trim(),
        type: effectiveType(),
        lengthMeters: form.value.lengthMeters || 0,
        fromLabel: form.value.fromLabel.trim(),
        toLabel: form.value.toLabel.trim(),
        fromLat: null,
        fromLng: null,
        toLat: null,
        toLng: null,
        description: form.value.description || null,
        status: form.value.status,
        installedAt,
        costCents,
      }
      const created = await createCable(payload)
      cables.value.unshift(created)
      totalCount.value++
      toast.success(`Cable ${created.cableCode} created`)
    } else if (editingId.value != null) {
      const payload: UpdateCablePayload = {
        cableCode: form.value.cableCode.trim(),
        type: effectiveType(),
        lengthMeters: form.value.lengthMeters || 0,
        fromLabel: form.value.fromLabel.trim(),
        toLabel: form.value.toLabel.trim(),
        description: form.value.description || null,
        status: form.value.status,
        installedAt,
        costCents,
      }
      const updated = await updateCable(editingId.value, payload)
      const idx = cables.value.findIndex(x => x.id === updated.id)
      if (idx !== -1) cables.value[idx] = updated
      toast.success(`Cable ${updated.cableCode} updated`)
    }
    showForm.value = false
    fetchStats()
    fetchCables()
  } catch (e: unknown) {
    formError.value = errMsg(e, 'Failed to save cable')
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

function openDetail(c: Cable) {
  selectedCable.value = c
  detailTab.value = 'info'
  showDetail.value = true
}
function closeDetail() {
  showDetail.value = false
  selectedCable.value = null
  maintenanceLogs.value = []
}
function editFromDetail() {
  if (selectedCable.value) openEdit(selectedCable.value)
  closeDetail()
}

async function switchDetailTab(tab: 'info' | 'work') {
  detailTab.value = tab
  if (tab === 'work') await loadMaintenance()
}

async function loadMaintenance() {
  if (!selectedCable.value) return
  maintenanceLoading.value = true
  maintenanceError.value = ''
  try {
    maintenanceLogs.value = await getMaintenanceLogs('cable', selectedCable.value.id)
  } catch (e: unknown) {
    maintenanceError.value = errMsg(e, 'Failed to load work history')
  } finally {
    maintenanceLoading.value = false
  }
}

async function addMaintenance() {
  if (!selectedCable.value) return
  maintenanceSaving.value = true
  maintenanceError.value = ''
  try {
    await createMaintenanceLog({
      entityType: 'cable',
      entityId: selectedCable.value.id,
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
function openDelete(c: Cable) {
  deleteTarget.value = c
  deleteError.value = ''
  showDelete.value = true
}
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
    await deleteCable(deleteTarget.value.id)
    cables.value = cables.value.filter(x => x.id !== deleteTarget.value!.id)
    totalCount.value = Math.max(0, totalCount.value - 1)
    toast.success(`Cable ${deleteTarget.value.cableCode} deleted`)
    cancelDelete()
    fetchStats()
  } catch (e: unknown) {
    deleteError.value = errMsg(e, 'Failed to delete cable')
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
        <h1 class="text-2xl font-bold text-gray-800 dark:text-gray-100">Cables</h1>
        <p class="text-sm text-gray-500 dark:text-gray-400 mt-1">{{ totalCount }} total cables</p>
      </div>
      <div class="flex items-center gap-2 flex-wrap">
        <div class="relative">
          <svg class="absolute left-3 top-1/2 -translate-y-1/2 w-4 h-4 text-gray-400" fill="none" viewBox="0 0 24 24" stroke="currentColor" stroke-width="2">
            <path stroke-linecap="round" stroke-linejoin="round" d="M21 21l-6-6m2-5a7 7 0 11-14 0 7 7 0 0114 0z" />
          </svg>
          <input v-model="search" type="text" placeholder="Search code, type, from, to..."
            class="pl-10 pr-4 py-2 rounded-lg border border-gray-300 dark:border-gray-600 bg-white dark:bg-gray-800 text-gray-900 dark:text-gray-100 text-sm focus:ring-2 focus:ring-blue-500 outline-none transition w-64" />
        </div>
        <select v-model="typeFilter" @change="onFilterChange"
          class="px-3 py-2 rounded-lg border border-gray-300 dark:border-gray-600 bg-white dark:bg-gray-800 text-gray-900 dark:text-gray-100 text-sm cursor-pointer">
          <option value="all">All types</option>
          <option v-for="t in CABLE_TYPES" :key="t" :value="t">{{ t }}</option>
        </select>
        <select v-model="statusFilter" @change="onFilterChange"
          class="px-3 py-2 rounded-lg border border-gray-300 dark:border-gray-600 bg-white dark:bg-gray-800 text-gray-900 dark:text-gray-100 text-sm cursor-pointer">
          <option value="all">All statuses</option>
          <option value="in_stock">In stock</option>
          <option value="installed">Installed</option>
          <option value="active">Active</option>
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
        <Can permission="cable.create">
          <button @click="openCreate"
            class="px-4 py-2 bg-blue-600 hover:bg-blue-700 text-white text-sm font-medium rounded-lg transition cursor-pointer flex items-center gap-2">
            <svg class="w-4 h-4" fill="none" viewBox="0 0 24 24" stroke="currentColor" stroke-width="2">
              <path stroke-linecap="round" stroke-linejoin="round" d="M12 4v16m8-8H4" />
            </svg>
            Add Cable
          </button>
        </Can>
      </div>
    </div>

    <!-- ── Stats cards ── -->
    <div class="grid grid-cols-2 lg:grid-cols-5 gap-4 mb-6">
      <div class="bg-white dark:bg-gray-900 rounded-xl shadow-sm border border-gray-100 dark:border-gray-800 p-4">
        <p class="text-xs font-medium text-gray-400 dark:text-gray-500">Total Cables</p>
        <p class="text-2xl font-bold text-gray-800 dark:text-gray-100 mt-1">{{ stats.total }}</p>
      </div>
      <div class="bg-white dark:bg-gray-900 rounded-xl shadow-sm border border-gray-100 dark:border-gray-800 p-4">
        <p class="text-xs font-medium text-gray-400 dark:text-gray-500">In Stock</p>
        <p class="text-2xl font-bold text-gray-500 dark:text-gray-400 mt-1">{{ stats.inStock }}</p>
      </div>
      <div class="bg-white dark:bg-gray-900 rounded-xl shadow-sm border border-gray-100 dark:border-gray-800 p-4">
        <p class="text-xs font-medium text-gray-400 dark:text-gray-500">Installed</p>
        <p class="text-2xl font-bold text-blue-600 dark:text-blue-400 mt-1">{{ stats.installed }}</p>
      </div>
      <div class="bg-white dark:bg-gray-900 rounded-xl shadow-sm border border-gray-100 dark:border-gray-800 p-4">
        <p class="text-xs font-medium text-gray-400 dark:text-gray-500">Active</p>
        <p class="text-2xl font-bold text-green-600 dark:text-green-400 mt-1">{{ stats.active }}</p>
      </div>
      <div class="bg-white dark:bg-gray-900 rounded-xl shadow-sm border border-gray-100 dark:border-gray-800 p-4">
        <p class="text-xs font-medium text-gray-400 dark:text-gray-500">Retired</p>
        <p class="text-2xl font-bold text-red-600 dark:text-red-400 mt-1">{{ stats.retired }}</p>
      </div>
    </div>

    <!-- ── Loading ── -->
    <div v-if="loading && cables.length === 0" class="flex justify-center py-20">
      <div class="w-8 h-8 border-4 border-blue-500 border-t-transparent rounded-full animate-spin"></div>
    </div>

    <!-- ── Error ── -->
    <div v-else-if="error && cables.length === 0" class="text-center py-20">
      <div class="bg-red-50 dark:bg-red-900/30 border border-red-200 dark:border-red-800 rounded-xl p-6 max-w-md mx-auto">
        <p class="text-red-600 dark:text-red-400 font-medium">{{ error }}</p>
        <button @click="fetchCables" class="mt-3 px-4 py-2 bg-red-600 hover:bg-red-700 text-white text-sm rounded-lg transition cursor-pointer">Retry</button>
      </div>
    </div>

    <!-- ── Table ── -->
    <div v-else class="bg-white dark:bg-gray-900 rounded-xl shadow-sm border border-gray-100 dark:border-gray-800 overflow-hidden">
      <div class="overflow-x-auto">
        <table class="w-full text-sm">
          <thead>
            <tr class="border-b border-gray-100 dark:border-gray-800 bg-gray-50 dark:bg-gray-800/50">
              <th @click="toggleSort('cablecode')" class="px-4 py-3 text-left font-semibold text-gray-600 dark:text-gray-400 cursor-pointer hover:text-blue-600 dark:hover:text-blue-400 transition whitespace-nowrap">Code <span class="text-xs ml-1">{{ sortIcon('cablecode') }}</span></th>
              <th @click="toggleSort('type')" class="px-4 py-3 text-left font-semibold text-gray-600 dark:text-gray-400 cursor-pointer hover:text-blue-600 dark:hover:text-blue-400 transition whitespace-nowrap">Type <span class="text-xs ml-1">{{ sortIcon('type') }}</span></th>
              <th @click="toggleSort('length')" class="px-4 py-3 text-left font-semibold text-gray-600 dark:text-gray-400 cursor-pointer hover:text-blue-600 dark:hover:text-blue-400 transition whitespace-nowrap">Length <span class="text-xs ml-1">{{ sortIcon('length') }}</span></th>
              <th class="px-4 py-3 text-left font-semibold text-gray-600 dark:text-gray-400 whitespace-nowrap">Run</th>
              <th @click="toggleSort('status')" class="px-4 py-3 text-left font-semibold text-gray-600 dark:text-gray-400 cursor-pointer hover:text-blue-600 dark:hover:text-blue-400 transition whitespace-nowrap">Status <span class="text-xs ml-1">{{ sortIcon('status') }}</span></th>
              <th class="px-4 py-3 text-left font-semibold text-gray-600 dark:text-gray-400 whitespace-nowrap hidden xl:table-cell">Cost</th>
              <th class="px-4 py-3 text-right font-semibold text-gray-600 dark:text-gray-400 whitespace-nowrap">Actions</th>
            </tr>
          </thead>
          <tbody>
            <tr v-for="c in cables" :key="c.id"
              class="border-b border-gray-50 dark:border-gray-800/50 hover:bg-gray-50 dark:hover:bg-gray-800/30 transition">
              <td class="px-4 py-3"><p class="font-medium text-gray-800 dark:text-gray-200 font-mono">{{ c.cableCode }}</p></td>
              <td class="px-4 py-3"><span class="font-medium text-gray-700 dark:text-gray-300">{{ c.type }}</span></td>
              <td class="px-4 py-3 text-gray-600 dark:text-gray-400 whitespace-nowrap">{{ fmtLength(c.lengthMeters) }}</td>
              <td class="px-4 py-3 text-gray-600 dark:text-gray-400">
                <p class="text-xs">{{ c.fromLabel || '—' }} → {{ c.toLabel || '—' }}</p>
              </td>
              <td class="px-4 py-3">
                <span :class="statusBadge(c.status)" class="px-2 py-0.5 rounded-full text-xs font-medium">{{ CABLE_STATUS_LABELS[c.status] ?? c.status }}</span>
              </td>
              <td class="px-4 py-3 text-gray-600 dark:text-gray-400 hidden xl:table-cell">{{ c.costCents != null ? formatPrice(c.costCents) : '—' }}</td>
              <td class="px-4 py-3">
                <div class="flex items-center justify-end gap-1.5">
                  <button @click="openDetail(c)" class="px-2.5 py-1 text-xs font-medium text-blue-600 dark:text-blue-400 bg-blue-50 dark:bg-blue-900/20 hover:bg-blue-100 dark:hover:bg-blue-900/40 rounded-lg transition cursor-pointer">View</button>
                  <Can permission="cable.update">
                    <button @click="openEdit(c)" class="px-2.5 py-1 text-xs font-medium text-indigo-600 dark:text-indigo-400 bg-indigo-50 dark:bg-indigo-900/20 hover:bg-indigo-100 dark:hover:bg-indigo-900/40 rounded-lg transition cursor-pointer">Edit</button>
                  </Can>
                  <Can permission="cable.delete">
                    <button @click="openDelete(c)" class="px-2.5 py-1 text-xs font-medium text-red-600 dark:text-red-400 bg-red-50 dark:bg-red-900/20 hover:bg-red-100 dark:hover:bg-red-900/40 rounded-lg transition cursor-pointer">Delete</button>
                  </Can>
                </div>
              </td>
            </tr>
          </tbody>
        </table>
      </div>

      <div v-if="cables.length === 0 && !loading" class="text-center py-16">
        <p class="text-gray-400 dark:text-gray-500">No cables match your filters</p>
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
        <div class="relative bg-white dark:bg-gray-900 rounded-2xl shadow-2xl w-full max-w-3xl max-h-[90vh] overflow-y-auto animate-modal-in p-6">
          <div class="flex items-center justify-between mb-5">
            <h2 class="text-lg font-bold text-gray-800 dark:text-gray-100">{{ formMode === 'create' ? 'Add Cable' : 'Edit Cable' }}</h2>
            <button @click="closeForm" :disabled="formSaving" class="w-7 h-7 rounded-full bg-gray-100 dark:bg-gray-800 flex items-center justify-center text-gray-400 hover:bg-gray-200 dark:hover:bg-gray-700 cursor-pointer text-sm disabled:opacity-40">✕</button>
          </div>

          <div class="grid grid-cols-2 sm:grid-cols-3 gap-4">
            <div>
              <div class="flex items-center gap-1.5 mb-1">
                <label class="text-xs font-medium text-gray-500 dark:text-gray-400">Cable Code *</label>
                <FieldTip text="A short unique code for this cable run, e.g. DSS-001 or FBR-003." />
              </div>
              <input v-model="form.cableCode" type="text" placeholder="DSS-001"
                class="w-full px-3 py-2 rounded-lg border text-sm focus:ring-2 focus:ring-blue-500 outline-none transition border-gray-300 dark:border-gray-600 bg-white dark:bg-gray-800 text-gray-900 dark:text-gray-100" />
              <p v-if="formValidation.cableCode" class="text-xs text-red-500 mt-1">{{ formValidation.cableCode }}</p>
            </div>
            <div>
              <div class="flex items-center gap-1.5 mb-1">
                <label class="text-xs font-medium text-gray-500 dark:text-gray-400">Type *</label>
                <FieldTip text="Cable kind — DSS, Fiber, Copper… or pick Custom to type your own." />
              </div>
              <select v-model="form.type"
                class="w-full px-3 py-2 rounded-lg border text-sm focus:ring-2 focus:ring-blue-500 outline-none transition cursor-pointer border-gray-300 dark:border-gray-600 bg-white dark:bg-gray-800 text-gray-900 dark:text-gray-100">
                <option v-for="t in CABLE_TYPES" :key="t" :value="t">{{ t }}</option>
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
                <label class="text-xs font-medium text-gray-500 dark:text-gray-400">Length (meters)</label>
                <FieldTip text="Run length in meters — optional, starts at 0. Leave it if you don't know yet." />
              </div>
              <input v-model.number="form.lengthMeters" type="number" min="0" placeholder="0"
                class="w-full px-3 py-2 rounded-lg border text-sm focus:ring-2 focus:ring-blue-500 outline-none transition border-gray-300 dark:border-gray-600 bg-white dark:bg-gray-800 text-gray-900 dark:text-gray-100" />
            </div>
            <div>
              <div class="flex items-center gap-1.5 mb-1">
                <label class="text-xs font-medium text-gray-500 dark:text-gray-400">From Label</label>
                <FieldTip text="Where the cable starts, e.g. Office or a device code." />
              </div>
              <input v-model="form.fromLabel" type="text" placeholder="Office"
                class="w-full px-3 py-2 rounded-lg border text-sm focus:ring-2 focus:ring-blue-500 outline-none transition border-gray-300 dark:border-gray-600 bg-white dark:bg-gray-800 text-gray-900 dark:text-gray-100" />
            </div>
            <div>
              <div class="flex items-center gap-1.5 mb-1">
                <label class="text-xs font-medium text-gray-500 dark:text-gray-400">To Label</label>
                <FieldTip text="Where the cable ends, e.g. a device code or customer site." />
              </div>
              <input v-model="form.toLabel" type="text" placeholder="FAT-001"
                class="w-full px-3 py-2 rounded-lg border text-sm focus:ring-2 focus:ring-blue-500 outline-none transition border-gray-300 dark:border-gray-600 bg-white dark:bg-gray-800 text-gray-900 dark:text-gray-100" />
            </div>
            <div>
              <div class="flex items-center gap-1.5 mb-1">
                <label class="text-xs font-medium text-gray-500 dark:text-gray-400">Status</label>
                <FieldTip text="New cables start In stock. Move to Installed when laid, Active once carrying traffic, Retired when removed." />
              </div>
              <select v-model="form.status"
                class="w-full px-3 py-2 rounded-lg border text-sm focus:ring-2 focus:ring-blue-500 outline-none transition cursor-pointer border-gray-300 dark:border-gray-600 bg-white dark:bg-gray-800 text-gray-900 dark:text-gray-100">
                <option value="in_stock">In stock</option>
                <option value="installed">Installed</option>
                <option value="active">Active</option>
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
            <div class="col-span-2 sm:col-span-3">
              <label class="text-xs font-medium text-gray-500 dark:text-gray-400 mb-1 block">Description <FieldTip text="Free text — cable type details, termination notes, etc." /></label>
              <textarea v-model="form.description" rows="2" placeholder="Any notes..."
                class="w-full px-3 py-2 rounded-lg border text-sm focus:ring-2 focus:ring-blue-500 outline-none transition border-gray-300 dark:border-gray-600 bg-white dark:bg-gray-800 text-gray-900 dark:text-gray-100" />
            </div>
          </div>

          <p v-if="formError" class="mt-4 text-sm text-red-600 dark:text-red-400 bg-red-50 dark:bg-red-900/20 rounded-lg px-3 py-2">{{ formError }}</p>

          <div class="flex gap-3 mt-6">
            <button type="button" @click="closeForm" :disabled="formSaving"
              class="flex-1 px-4 py-2.5 text-sm font-medium text-gray-600 dark:text-gray-300 bg-gray-100 dark:bg-gray-800 hover:bg-gray-200 dark:hover:bg-gray-700 rounded-lg transition cursor-pointer disabled:opacity-40">Cancel</button>
            <button type="button" @click="submitForm" :disabled="formSaving"
              class="flex-1 px-4 py-2.5 text-sm font-medium text-white bg-blue-600 hover:bg-blue-700 rounded-lg transition flex items-center justify-center gap-2 cursor-pointer disabled:opacity-50">
              <span v-if="formSaving" class="w-4 h-4 border-2 border-white border-t-transparent rounded-full animate-spin"></span>
              {{ formMode === 'create' ? 'Create Cable' : 'Save Changes' }}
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
                <h2 class="text-lg font-bold text-gray-800 dark:text-gray-100 font-mono">{{ selectedCable?.cableCode }}</h2>
                <span :class="statusBadge(selectedCable?.status || '')" class="px-2 py-0.5 rounded-full text-xs font-medium">{{ CABLE_STATUS_LABELS[selectedCable?.status || ''] ?? selectedCable?.status }}</span>
              </div>
              <p class="text-xs text-gray-400 dark:text-gray-500 mt-1">{{ selectedCable?.type }} · {{ selectedCable ? fmtLength(selectedCable.lengthMeters) : '' }}</p>
            </div>
            <button @click="closeDetail" class="w-7 h-7 rounded-full bg-gray-100 dark:bg-gray-800 flex items-center justify-center text-gray-400 hover:bg-gray-200 dark:hover:bg-gray-700 cursor-pointer text-sm">✕</button>
          </div>

          <div v-if="selectedCable">
            <div class="flex items-center gap-1 mb-4 bg-gray-100 dark:bg-gray-800 rounded-lg p-1 w-fit">
              <button @click="switchDetailTab('info')" :class="detailTab === 'info' ? 'bg-white dark:bg-gray-700 text-gray-900 dark:text-gray-100 shadow-sm' : 'text-gray-500 dark:text-gray-400'" class="px-3 py-1.5 text-xs font-medium rounded-md transition cursor-pointer">Details</button>
              <button @click="switchDetailTab('work')" :class="detailTab === 'work' ? 'bg-white dark:bg-gray-700 text-gray-900 dark:text-gray-100 shadow-sm' : 'text-gray-500 dark:text-gray-400'" class="px-3 py-1.5 text-xs font-medium rounded-md transition cursor-pointer">Work history</button>
            </div>
            <div v-if="detailTab === 'info'" class="space-y-4">
            <div class="grid grid-cols-2 sm:grid-cols-3 gap-3">
              <div class="bg-gray-50 dark:bg-gray-800 rounded-lg p-3">
                <p class="text-xs text-gray-400 dark:text-gray-500 mb-1">Run</p>
                <p class="font-medium text-gray-800 dark:text-gray-100 text-sm">{{ selectedCable.fromLabel || 'A' }} → {{ selectedCable.toLabel || 'B' }}</p>
              </div>
              <div class="bg-gray-50 dark:bg-gray-800 rounded-lg p-3">
                <p class="text-xs text-gray-400 dark:text-gray-500 mb-1">Cost</p>
                <p class="font-medium text-gray-800 dark:text-gray-100 text-sm">{{ selectedCable.costCents != null ? formatPrice(selectedCable.costCents) : '—' }}</p>
              </div>
              <div class="bg-gray-50 dark:bg-gray-800 rounded-lg p-3 col-span-2">
                <p class="text-xs text-gray-400 dark:text-gray-500 mb-1">Description</p>
                <p class="font-medium text-gray-800 dark:text-gray-100 text-sm">{{ selectedCable.description || '—' }}</p>
              </div>
            </div>

            <div v-if="selectedCable.points?.length || selectedCable.fromLat != null">
              <p class="text-xs text-gray-400 dark:text-gray-500 mb-1">
                Route {{ selectedCable.points?.length ? `· ${selectedCable.points.length} post${selectedCable.points.length === 1 ? '' : 's'}` : '(A → B)' }}
              </p>
              <MapView
                :markers="selectedCableMarkers"
                :polylines="selectedCablePath"
                fit-to-markers
                height="200px"
              />
            </div>

            <div v-if="selectedCable.points?.length">
              <p class="text-xs text-gray-400 dark:text-gray-500 mb-2">Post-to-post path</p>
              <div class="rounded-lg border border-gray-200 dark:border-gray-700 divide-y divide-gray-100 dark:divide-gray-800 max-h-44 overflow-y-auto">
                <div v-for="(p, i) in selectedCable.points" :key="p.id" class="flex items-center justify-between px-3 py-1.5 text-xs">
                  <span class="text-gray-700 dark:text-gray-300">{{ p.label || `Post ${i + 1}` }}</span>
                  <span class="font-mono text-gray-400 dark:text-gray-500">{{ p.lat.toFixed(5) }}, {{ p.lng.toFixed(5) }}</span>
                </div>
              </div>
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
                  <p class="text-gray-400 dark:text-gray-500 text-sm">No work recorded for this cable yet.</p>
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
              <Can permission="cable.update">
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
              <h2 class="text-lg font-bold text-gray-800 dark:text-gray-100">Cables Map</h2>
              <p class="text-xs text-gray-400 dark:text-gray-500 mt-1">Each line is a cable run (A → B), coloured by status</p>
            </div>
            <button @click="showMap = false" class="w-7 h-7 rounded-full bg-gray-100 dark:bg-gray-800 flex items-center justify-center text-gray-400 hover:bg-gray-200 dark:hover:bg-gray-700 cursor-pointer text-sm">✕</button>
          </div>
          <div class="flex-1 min-h-[400px]">
            <MapView :markers="[]" :polylines="mapPolylines" fit-to-markers fullscreenable height="100%" />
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
              <h2 class="text-lg font-bold text-gray-800 dark:text-gray-100">Delete Cable</h2>
              <p class="text-sm text-gray-500 dark:text-gray-400 mt-1">Delete cable <span class="font-semibold text-gray-700 dark:text-gray-200">{{ deleteTarget?.cableCode }}</span>? This cannot be undone.</p>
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
