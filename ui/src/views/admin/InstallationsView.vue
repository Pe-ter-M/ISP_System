<script setup lang="ts">
import { ref, computed, onMounted, watch } from 'vue'
import {
  getInstallations, getInstallationById, createInstallation, updateInstallation,
  updateInstallationStatus, deleteInstallation, getTechnicians,
} from '@/services/installation.service'
import { getDevices } from '@/services/network.service'
import { getCables } from '@/services/network.service'
import { getCustomers } from '@/services/customer.service'
import { formatDate, formatDateTime } from '@/utils/format'
import { useToastStore } from '@/stores/toast.store'
import Can from '@/components/Can.vue'
import FieldTip from '@/components/FieldTip.vue'
import MapView, { type MapMarker, type MapPolyline } from '@/components/MapView.vue'
import type { Installation, InstallationStatus, InstallationType, Technician } from '@/types/installation.types'
import type { Device, Cable } from '@/types/network.types'
import type { CustomerSummary } from '@/types/customer.types'

const toast = useToastStore()

const installations = ref<Installation[]>([])
const loading = ref(true)
const refreshing = ref(false)
const error = ref<string | null>(null)

const page = ref(1)
const pageSize = ref(10)
const totalCount = ref(0)
const totalPages = ref(0)
const search = ref('')
const statusFilter = ref('all')
const typeFilter = ref('all')
const sortField = ref<string>('created')
const sortDir = ref<'asc' | 'desc'>('desc')

// Lookup data for the create/edit modal
const technicians = ref<Technician[]>([])
const customers = ref<CustomerSummary[]>([])
const devices = ref<Device[]>([])
const cables = ref<Cable[]>([])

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

// ── Form modal ──
const showForm = ref(false)
const formMode = ref<'create' | 'edit'>('create')
const editingId = ref<number | null>(null)
const formSaving = ref(false)
const formError = ref('')
const formValidation = ref<Record<string, string>>({})
const form = ref({
  title: '',
  type: 'customer' as InstallationType,
  description: '',
  status: 'assigned' as InstallationStatus,
  assignedToUserId: null as number | null,
  customerId: null as number | null,
  gpsStartLat: null as number | null,
  gpsStartLng: null as number | null,
  gpsEndLat: null as number | null,
  gpsEndLng: null as number | null,
  expectedBy: '',
  deviceIds: [] as number[],
  cableIds: [] as number[],
})

// ── Detail modal ──
const showDetail = ref(false)
const detailLoading = ref(false)
const selectedInstallation = ref<Installation | null>(null)
const statusSaving = ref(false)

// ── Delete modal ──
const showDelete = ref(false)
const deleteTarget = ref<Installation | null>(null)
const deleteLoading = ref(false)
const deleteError = ref('')

const pageNumbers = computed(() => {
  const pages: number[] = []
  for (let i = 1; i <= totalPages.value; i++) pages.push(i)
  return pages
})

const openCount = computed(() => installations.value.filter(i => i.status === 'assigned' || i.status === 'in_progress').length)
const completedCount = computed(() => installations.value.filter(i => i.status === 'completed').length)

const detailMapPolylines = computed<MapPolyline[]>(() => {
  const i = selectedInstallation.value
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

async function fetchInstallations() {
  loading.value = true
  error.value = null
  try {
    const result = await getInstallations({
      page: page.value,
      pageSize: pageSize.value,
      search: search.value || undefined,
      status: statusFilter.value === 'all' ? undefined : statusFilter.value,
      type: typeFilter.value === 'all' ? undefined : typeFilter.value,
      sortBy: sortField.value,
      sortDesc: sortDir.value === 'desc',
    })
    installations.value = result.items
    totalCount.value = result.totalCount
    totalPages.value = result.totalPages
  } catch (e: unknown) {
    error.value = errMsg(e, 'Failed to load installations')
  } finally {
    loading.value = false
    refreshing.value = false
  }
}

async function refresh() {
  if (refreshing.value) return
  refreshing.value = true
  await fetchInstallations()
}

async function fetchLookups() {
  try { technicians.value = await getTechnicians() } catch { technicians.value = [] }
  try { customers.value = (await getCustomers(1, 100, undefined, 'fullName', false, 'all')).items } catch { customers.value = [] }
  try { devices.value = (await getDevices({ page: 1, pageSize: 100 })).items } catch { devices.value = [] }
  try { cables.value = (await getCables({ page: 1, pageSize: 100 })).items } catch { cables.value = [] }
}

onMounted(() => {
  fetchInstallations()
  fetchLookups()
})

let debounceTimer: ReturnType<typeof setTimeout> | null = null
watch(search, () => {
  if (debounceTimer) clearTimeout(debounceTimer)
  debounceTimer = setTimeout(() => { page.value = 1; fetchInstallations() }, 300)
})

function onFilterChange() { page.value = 1; fetchInstallations() }

function toggleSort(field: string) {
  if (sortField.value === field) sortDir.value = sortDir.value === 'asc' ? 'desc' : 'asc'
  else { sortField.value = field; sortDir.value = 'asc' }
  page.value = 1
  fetchInstallations()
}
function sortIcon(field: string) {
  if (sortField.value !== field) return '↕'
  return sortDir.value === 'asc' ? '↑' : '↓'
}

function goToPage(p: number) { page.value = p; fetchInstallations() }

function clearFilters() {
  search.value = ''
  statusFilter.value = 'all'
  typeFilter.value = 'all'
  page.value = 1
  fetchInstallations()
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

// ── Form ──
function resetForm() {
  form.value = {
    title: '', type: 'customer', description: '', status: 'assigned',
    assignedToUserId: null, customerId: null,
    gpsStartLat: null, gpsStartLng: null, gpsEndLat: null, gpsEndLng: null,
    expectedBy: '', deviceIds: [], cableIds: [],
  }
}

function openCreate() {
  formMode.value = 'create'
  editingId.value = null
  resetForm()
  formError.value = ''
  formValidation.value = {}
  showForm.value = true
}

function openEdit(i: Installation) {
  formMode.value = 'edit'
  editingId.value = i.id
  form.value = {
    title: i.title,
    type: i.type,
    description: i.description ?? '',
    status: i.status,
    assignedToUserId: i.assignedToUserId,
    customerId: i.customerId,
    gpsStartLat: i.gpsStartLat,
    gpsStartLng: i.gpsStartLng,
    gpsEndLat: i.gpsEndLat,
    gpsEndLng: i.gpsEndLng,
    expectedBy: i.expectedBy ? i.expectedBy.slice(0, 10) : '',
    deviceIds: i.devices.map(d => d.id),
    cableIds: i.cables.map(c => c.id),
  }
  formError.value = ''
  formValidation.value = {}
  showForm.value = true
}

function closeForm() {
  if (formSaving.value) return
  showForm.value = false
}

function onStartSelect(p: { lat: number; lng: number }) {
  form.value.gpsStartLat = Number(p.lat.toFixed(6))
  form.value.gpsStartLng = Number(p.lng.toFixed(6))
}
function onEndSelect(p: { lat: number; lng: number }) {
  form.value.gpsEndLat = Number(p.lat.toFixed(6))
  form.value.gpsEndLng = Number(p.lng.toFixed(6))
}

function toggleDevice(id: number) {
  const arr = form.value.deviceIds
  const idx = arr.indexOf(id)
  if (idx === -1) arr.push(id)
  else arr.splice(idx, 1)
}
function toggleCable(id: number) {
  const arr = form.value.cableIds
  const idx = arr.indexOf(id)
  if (idx === -1) arr.push(id)
  else arr.splice(idx, 1)
}

function validateForm(): boolean {
  const v: Record<string, string> = {}
  if (!form.value.title.trim()) v.title = 'Title is required'
  if (!form.value.assignedToUserId) v.assignedToUserId = 'Assign a technician'
  if (form.value.type === 'customer' && !form.value.customerId) v.customerId = 'Select a customer'
  formValidation.value = v
  return Object.keys(v).length === 0
}

async function submitForm() {
  if (!validateForm()) return
  formSaving.value = true
  formError.value = ''
  const expectedBy = form.value.expectedBy ? new Date(form.value.expectedBy + 'T12:00:00').toISOString() : null

  try {
    if (formMode.value === 'create') {
      const created = await createInstallation({
        title: form.value.title.trim(),
        type: form.value.type,
        description: form.value.description || null,
        status: form.value.status,
        assignedToUserId: form.value.assignedToUserId!,
        customerId: form.value.type === 'customer' ? form.value.customerId : null,
        gpsStartLat: form.value.gpsStartLat,
        gpsStartLng: form.value.gpsStartLng,
        gpsEndLat: form.value.gpsEndLat,
        gpsEndLng: form.value.gpsEndLng,
        expectedBy,
        deviceIds: form.value.deviceIds,
        cableIds: form.value.cableIds,
      })
      installations.value.unshift(created)
      totalCount.value++
      toast.success(`Installation '${created.title}' created`)
    } else if (editingId.value != null) {
      const updated = await updateInstallation(editingId.value, {
        title: form.value.title.trim(),
        type: form.value.type,
        description: form.value.description || null,
        status: form.value.status,
        assignedToUserId: form.value.assignedToUserId ?? undefined,
        customerId: form.value.type === 'customer' ? form.value.customerId : null,
        gpsStartLat: form.value.gpsStartLat,
        gpsStartLng: form.value.gpsStartLng,
        gpsEndLat: form.value.gpsEndLat,
        gpsEndLng: form.value.gpsEndLng,
        expectedBy,
        deviceIds: form.value.deviceIds,
        cableIds: form.value.cableIds,
      })
      const idx = installations.value.findIndex(x => x.id === updated.id)
      if (idx !== -1) installations.value[idx] = updated
      toast.success(`Installation '${updated.title}' updated`)
    }
    showForm.value = false
    fetchInstallations()
  } catch (e: unknown) {
    formError.value = errMsg(e, 'Failed to save installation')
    toast.error(formError.value)
  } finally {
    formSaving.value = false
  }
}

// ── Detail ──
async function openDetail(i: Installation) {
  selectedInstallation.value = i
  showDetail.value = true
  detailLoading.value = true
  try {
    selectedInstallation.value = await getInstallationById(i.id)
  } catch {
    // keep the list row as-is
  } finally {
    detailLoading.value = false
  }
}
function closeDetail() {
  showDetail.value = false
  selectedInstallation.value = null
}
function editFromDetail() {
  if (selectedInstallation.value) openEdit(selectedInstallation.value)
  closeDetail()
}

async function changeStatus(status: InstallationStatus) {
  if (!selectedInstallation.value) return
  statusSaving.value = true
  try {
    const updated = await updateInstallationStatus(selectedInstallation.value.id, status)
    selectedInstallation.value = updated
    const idx = installations.value.findIndex(x => x.id === updated.id)
    if (idx !== -1) installations.value[idx] = updated
    toast.success(`Installation marked ${STATUS_LABELS[status]}`)
  } catch (e: unknown) {
    toast.error(errMsg(e, 'Failed to update status'))
  } finally {
    statusSaving.value = false
  }
}

// ── Delete ──
function openDelete(i: Installation) {
  deleteTarget.value = i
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
    await deleteInstallation(deleteTarget.value.id)
    installations.value = installations.value.filter(x => x.id !== deleteTarget.value!.id)
    totalCount.value = Math.max(0, totalCount.value - 1)
    toast.success(`Installation '${deleteTarget.value.title}' deleted`)
    cancelDelete()
  } catch (e: unknown) {
    deleteError.value = errMsg(e, 'Failed to delete installation')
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
        <h1 class="text-2xl font-bold text-gray-800 dark:text-gray-100">Installations</h1>
        <p class="text-sm text-gray-500 dark:text-gray-400 mt-1">{{ totalCount }} total installations</p>
      </div>
      <div class="flex items-center gap-2 flex-wrap">
        <div class="relative">
          <svg class="absolute left-3 top-1/2 -translate-y-1/2 w-4 h-4 text-gray-400" fill="none" viewBox="0 0 24 24" stroke="currentColor" stroke-width="2">
            <path stroke-linecap="round" stroke-linejoin="round" d="M21 21l-6-6m2-5a7 7 0 11-14 0 7 7 0 0114 0z" />
          </svg>
          <input v-model="search" type="text" placeholder="Search title, description..."
            class="pl-10 pr-4 py-2 rounded-lg border border-gray-300 dark:border-gray-600 bg-white dark:bg-gray-800 text-gray-900 dark:text-gray-100 text-sm focus:ring-2 focus:ring-blue-500 outline-none transition w-64" />
        </div>
        <select v-model="typeFilter" @change="onFilterChange"
          class="px-3 py-2 rounded-lg border border-gray-300 dark:border-gray-600 bg-white dark:bg-gray-800 text-gray-900 dark:text-gray-100 text-sm cursor-pointer">
          <option value="all">All types</option>
          <option value="customer">Customer</option>
          <option value="expansion">Network expansion</option>
        </select>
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
        <Can permission="installation.create">
          <button @click="openCreate"
            class="px-4 py-2 bg-blue-600 hover:bg-blue-700 text-white text-sm font-medium rounded-lg transition cursor-pointer flex items-center gap-2">
            <svg class="w-4 h-4" fill="none" viewBox="0 0 24 24" stroke="currentColor" stroke-width="2">
              <path stroke-linecap="round" stroke-linejoin="round" d="M12 4v16m8-8H4" />
            </svg>
            New Installation
          </button>
        </Can>
      </div>
    </div>

    <!-- ── Stats cards ── -->
    <div class="grid grid-cols-3 gap-4 mb-6">
      <div class="bg-white dark:bg-gray-900 rounded-xl shadow-sm border border-gray-100 dark:border-gray-800 p-4">
        <p class="text-xs font-medium text-gray-400 dark:text-gray-500">Total</p>
        <p class="text-2xl font-bold text-gray-800 dark:text-gray-100 mt-1">{{ totalCount }}</p>
      </div>
      <div class="bg-white dark:bg-gray-900 rounded-xl shadow-sm border border-gray-100 dark:border-gray-800 p-4">
        <p class="text-xs font-medium text-gray-400 dark:text-gray-500">Open (this page)</p>
        <p class="text-2xl font-bold text-blue-600 dark:text-blue-400 mt-1">{{ openCount }}</p>
      </div>
      <div class="bg-white dark:bg-gray-900 rounded-xl shadow-sm border border-gray-100 dark:border-gray-800 p-4">
        <p class="text-xs font-medium text-gray-400 dark:text-gray-500">Completed (this page)</p>
        <p class="text-2xl font-bold text-green-600 dark:text-green-400 mt-1">{{ completedCount }}</p>
      </div>
    </div>

    <!-- ── Loading / error / table ── -->
    <div v-if="loading && installations.length === 0" class="flex justify-center py-20">
      <div class="w-8 h-8 border-4 border-blue-500 border-t-transparent rounded-full animate-spin"></div>
    </div>

    <div v-else-if="error && installations.length === 0" class="text-center py-16">
      <p class="text-red-500">{{ error }}</p>
      <button @click="fetchInstallations" class="mt-3 px-4 py-2 bg-blue-600 hover:bg-blue-700 text-white text-sm rounded-lg transition cursor-pointer">Retry</button>
    </div>

    <div v-else class="bg-white dark:bg-gray-900 rounded-xl shadow-sm border border-gray-100 dark:border-gray-800 overflow-hidden">
      <div class="overflow-x-auto">
        <table class="w-full text-sm">
          <thead>
            <tr class="border-b border-gray-100 dark:border-gray-800 bg-gray-50 dark:bg-gray-800/50">
              <th @click="toggleSort('title')" class="px-4 py-3 text-left font-semibold text-gray-600 dark:text-gray-400 cursor-pointer hover:text-blue-600 dark:hover:text-blue-400 transition whitespace-nowrap">Title <span class="text-xs ml-1">{{ sortIcon('title') }}</span></th>
              <th @click="toggleSort('type')" class="px-4 py-3 text-left font-semibold text-gray-600 dark:text-gray-400 cursor-pointer hover:text-blue-600 dark:hover:text-blue-400 transition whitespace-nowrap hidden md:table-cell">Type <span class="text-xs ml-1">{{ sortIcon('type') }}</span></th>
              <th @click="toggleSort('status')" class="px-4 py-3 text-left font-semibold text-gray-600 dark:text-gray-400 cursor-pointer hover:text-blue-600 dark:hover:text-blue-400 transition whitespace-nowrap">Status <span class="text-xs ml-1">{{ sortIcon('status') }}</span></th>
              <th class="px-4 py-3 text-left font-semibold text-gray-600 dark:text-gray-400 whitespace-nowrap">Assigned To</th>
              <th class="px-4 py-3 text-left font-semibold text-gray-600 dark:text-gray-400 whitespace-nowrap hidden lg:table-cell">Customer</th>
              <th @click="toggleSort('expected')" class="px-4 py-3 text-left font-semibold text-gray-600 dark:text-gray-400 cursor-pointer hover:text-blue-600 dark:hover:text-blue-400 transition whitespace-nowrap hidden xl:table-cell">Expected By <span class="text-xs ml-1">{{ sortIcon('expected') }}</span></th>
              <th class="px-4 py-3 text-left font-semibold text-gray-600 dark:text-gray-400 whitespace-nowrap">Assets</th>
              <th class="px-4 py-3 text-right font-semibold text-gray-600 dark:text-gray-400 whitespace-nowrap">Actions</th>
            </tr>
          </thead>
          <tbody>
            <tr v-for="i in installations" :key="i.id"
              class="border-b border-gray-50 dark:border-gray-800/50 hover:bg-gray-50 dark:hover:bg-gray-800/30 transition">
              <td class="px-4 py-3">
                <p class="font-medium text-gray-800 dark:text-gray-200">{{ i.title }}</p>
                <p class="text-xs text-gray-400 dark:text-gray-500">{{ i.description || '—' }}</p>
              </td>
              <td class="px-4 py-3 hidden md:table-cell">
                <span :class="typeBadge(i.type)" class="px-2 py-0.5 rounded-full text-xs font-medium">{{ TYPE_LABELS[i.type] ?? i.type }}</span>
              </td>
              <td class="px-4 py-3">
                <span :class="statusBadge(i.status)" class="px-2 py-0.5 rounded-full text-xs font-medium">{{ STATUS_LABELS[i.status] ?? i.status }}</span>
              </td>
              <td class="px-4 py-3 text-gray-600 dark:text-gray-400">{{ i.assignedToFullName }}</td>
              <td class="px-4 py-3 text-gray-600 dark:text-gray-400 hidden lg:table-cell">{{ i.customerFullName || '—' }}</td>
              <td class="px-4 py-3 text-gray-600 dark:text-gray-400 hidden xl:table-cell">{{ formatDate(i.expectedBy) || '—' }}</td>
              <td class="px-4 py-3 text-gray-600 dark:text-gray-400 text-xs">
                <span v-if="i.devices.length" class="inline-flex items-center gap-1 mr-2"><span class="w-2 h-2 rounded-full bg-blue-500"></span>{{ i.devices.length }} dev</span>
                <span v-if="i.cables.length" class="inline-flex items-center gap-1"><span class="w-2 h-2 rounded-full bg-cyan-500"></span>{{ i.cables.length }} cab</span>
                <span v-if="!i.devices.length && !i.cables.length" class="text-gray-300 dark:text-gray-600">—</span>
              </td>
              <td class="px-4 py-3">
                <div class="flex items-center justify-end gap-1.5">
                  <button @click="openDetail(i)"
                    class="px-2.5 py-1 text-xs font-medium text-blue-600 dark:text-blue-400 bg-blue-50 dark:bg-blue-900/20 hover:bg-blue-100 dark:hover:bg-blue-900/40 rounded-lg transition cursor-pointer">View</button>
                  <Can permission="installation.update">
                    <button @click="openEdit(i)"
                      class="px-2.5 py-1 text-xs font-medium text-indigo-600 dark:text-indigo-400 bg-indigo-50 dark:bg-indigo-900/20 hover:bg-indigo-100 dark:hover:bg-indigo-900/40 rounded-lg transition cursor-pointer">Edit</button>
                  </Can>
                  <Can permission="installation.delete">
                    <button @click="openDelete(i)"
                      class="px-2.5 py-1 text-xs font-medium text-red-600 dark:text-red-400 bg-red-50 dark:bg-red-900/20 hover:bg-red-100 dark:hover:bg-red-900/40 rounded-lg transition cursor-pointer">Delete</button>
                  </Can>
                </div>
              </td>
            </tr>
          </tbody>
        </table>
      </div>

      <div v-if="installations.length === 0 && !loading" class="text-center py-16">
        <p class="text-gray-400 dark:text-gray-500">No installations match your filters</p>
        <button @click="clearFilters" class="mt-2 text-xs text-blue-600 dark:text-blue-400 hover:underline cursor-pointer">Clear filters</button>
      </div>

      <div v-if="totalPages > 1" class="flex items-center justify-between px-4 py-3 border-t border-gray-100 dark:border-gray-800">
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
            <h2 class="text-lg font-bold text-gray-800 dark:text-gray-100">{{ formMode === 'create' ? 'New Installation' : 'Edit Installation' }}</h2>
            <button @click="closeForm" :disabled="formSaving" class="w-7 h-7 rounded-full bg-gray-100 dark:bg-gray-800 flex items-center justify-center text-gray-400 hover:bg-gray-200 dark:hover:bg-gray-700 cursor-pointer text-sm disabled:opacity-40">✕</button>
          </div>

          <div class="grid grid-cols-1 sm:grid-cols-2 gap-4">
            <div class="sm:col-span-2">
              <div class="flex items-center gap-1.5 mb-1">
                <label class="text-sm font-medium text-gray-700 dark:text-gray-300">Title *</label>
                <FieldTip text="Short name for the job, e.g. 'Install FAT-003 for Shantel' or 'Extend backbone to Ngong Rd'." />
              </div>
              <input v-model="form.title" type="text" placeholder="Install FAT-003 for Shantel"
                class="w-full px-3 py-2 rounded-lg border text-sm focus:ring-2 focus:ring-blue-500 outline-none transition"
                :class="formValidation.title ? 'border-red-400' : 'border-gray-300 dark:border-gray-600 bg-white dark:bg-gray-800 text-gray-900 dark:text-gray-100'" />
              <p v-if="formValidation.title" class="text-xs text-red-500 mt-1">{{ formValidation.title }}</p>
            </div>

            <div>
              <div class="flex items-center gap-1.5 mb-1">
                <label class="text-sm font-medium text-gray-700 dark:text-gray-300">Type *</label>
                <FieldTip text="Customer = a new/existing customer connection. Network expansion = extending the network (no customer)." />
              </div>
              <select v-model="form.type"
                class="w-full px-3 py-2 rounded-lg border text-sm focus:ring-2 focus:ring-blue-500 outline-none transition cursor-pointer border-gray-300 dark:border-gray-600 bg-white dark:bg-gray-800 text-gray-900 dark:text-gray-100">
                <option value="customer">Customer installation</option>
                <option value="expansion">Network expansion</option>
              </select>
            </div>

            <div v-if="form.type === 'customer'">
              <div class="flex items-center gap-1.5 mb-1">
                <label class="text-sm font-medium text-gray-700 dark:text-gray-300">Customer *</label>
                <FieldTip text="The customer this installation is for. Customer tracking happens here." />
              </div>
              <select v-model="form.customerId"
                class="w-full px-3 py-2 rounded-lg border text-sm focus:ring-2 focus:ring-blue-500 outline-none transition cursor-pointer"
                :class="formValidation.customerId ? 'border-red-400' : 'border-gray-300 dark:border-gray-600 bg-white dark:bg-gray-800 text-gray-900 dark:text-gray-100'">
                <option :value="null">— Select customer —</option>
                <option v-for="c in customers" :key="c.id" :value="c.id">{{ c.fullName }} ({{ c.customerCode }})</option>
              </select>
              <p v-if="formValidation.customerId" class="text-xs text-red-500 mt-1">{{ formValidation.customerId }}</p>
            </div>

            <div v-if="form.type === 'expansion'" class="flex items-center">
              <p class="text-xs text-gray-400 dark:text-gray-500">Network expansion — no customer attached.</p>
            </div>

            <div>
              <div class="flex items-center gap-1.5 mb-1">
                <label class="text-sm font-medium text-gray-700 dark:text-gray-300">Assign To *</label>
                <FieldTip text="Technician who handles this job. Shows their current open workload." />
              </div>
              <select v-model="form.assignedToUserId"
                class="w-full px-3 py-2 rounded-lg border text-sm focus:ring-2 focus:ring-blue-500 outline-none transition cursor-pointer"
                :class="formValidation.assignedToUserId ? 'border-red-400' : 'border-gray-300 dark:border-gray-600 bg-white dark:bg-gray-800 text-gray-900 dark:text-gray-100'">
                <option :value="null">— Select technician —</option>
                <option v-for="t in technicians" :key="t.userId" :value="t.userId">{{ t.fullName }} ({{ t.roleName }}{{ t.openTasks ? ` · ${t.openTasks} open` : '' }})</option>
              </select>
              <p v-if="formValidation.assignedToUserId" class="text-xs text-red-500 mt-1">{{ formValidation.assignedToUserId }}</p>
            </div>

            <div>
              <div class="flex items-center gap-1.5 mb-1">
                <label class="text-sm font-medium text-gray-700 dark:text-gray-300">Expected By (optional)</label>
                <FieldTip text="Target completion date. Optional — leave blank if not set." />
              </div>
              <input v-model="form.expectedBy" type="date"
                class="w-full px-3 py-2 rounded-lg border text-sm focus:ring-2 focus:ring-blue-500 outline-none transition border-gray-300 dark:border-gray-600 bg-white dark:bg-gray-800 text-gray-900 dark:text-gray-100" />
            </div>

            <div class="sm:col-span-2">
              <div class="flex items-center gap-1.5 mb-1">
                <label class="text-sm font-medium text-gray-700 dark:text-gray-300">Description</label>
                <FieldTip text="Anything the technician should know — site notes, access, materials needed." />
              </div>
              <textarea v-model="form.description" rows="2" placeholder="Any notes..."
                class="w-full px-3 py-2 rounded-lg border text-sm focus:ring-2 focus:ring-blue-500 outline-none transition border-gray-300 dark:border-gray-600 bg-white dark:bg-gray-800 text-gray-900 dark:text-gray-100" />
            </div>
          </div>

          <!-- A → B map pickers -->
          <div class="mt-4 grid grid-cols-1 sm:grid-cols-2 gap-4">
            <div>
              <label class="text-xs font-medium text-gray-500 dark:text-gray-400 mb-1 block">Start Point (A) <FieldTip text="Where the job starts (e.g. office or the network feed)." /></label>
              <MapView
                :lat="form.gpsStartLat" :lng="form.gpsStartLng"
                :markers="form.gpsStartLat != null && form.gpsStartLng != null ? [{ lat: form.gpsStartLat, lng: form.gpsStartLng, label: 'Start', color: '#3b82f6' }] : []"
                interactive searchable height="200px"
                @select="onStartSelect"
              />
            </div>
            <div>
              <label class="text-xs font-medium text-gray-500 dark:text-gray-400 mb-1 block">End Point (B) <FieldTip text="Where the job ends (customer site or the expansion target)." /></label>
              <MapView
                :lat="form.gpsEndLat" :lng="form.gpsEndLng"
                :markers="form.gpsEndLat != null && form.gpsEndLng != null ? [{ lat: form.gpsEndLat, lng: form.gpsEndLng, label: 'End', color: '#22c55e' }] : []"
                interactive searchable height="200px"
                @select="onEndSelect"
              />
            </div>
          </div>

          <!-- Assets added along the way -->
          <div class="mt-4">
            <div class="flex items-center gap-1.5 mb-2">
              <label class="text-sm font-medium text-gray-700 dark:text-gray-300">Devices &amp; cables added along the way</label>
              <FieldTip text="Select the devices and cables used for this installation. These are tracked against the customer / expansion here." />
            </div>
            <div class="grid grid-cols-1 sm:grid-cols-2 gap-4">
              <div class="border border-gray-200 dark:border-gray-700 rounded-lg p-3 max-h-40 overflow-y-auto">
                <p class="text-xs font-semibold text-gray-400 dark:text-gray-500 mb-2">Devices</p>
                <label v-for="d in devices" :key="d.id" class="flex items-center gap-2 py-1 text-sm text-gray-700 dark:text-gray-300 cursor-pointer">
                  <input type="checkbox" :checked="form.deviceIds.includes(d.id)" @change="toggleDevice(d.id)" class="rounded border-gray-300 dark:border-gray-600 text-blue-600 focus:ring-blue-500 cursor-pointer" />
                  {{ d.deviceCode }} <span class="text-xs text-gray-400">({{ d.type }} · {{ d.status }})</span>
                </label>
                <p v-if="devices.length === 0" class="text-xs text-gray-400 py-2">No devices yet.</p>
              </div>
              <div class="border border-gray-200 dark:border-gray-700 rounded-lg p-3 max-h-40 overflow-y-auto">
                <p class="text-xs font-semibold text-gray-400 dark:text-gray-500 mb-2">Cables</p>
                <label v-for="c in cables" :key="c.id" class="flex items-center gap-2 py-1 text-sm text-gray-700 dark:text-gray-300 cursor-pointer">
                  <input type="checkbox" :checked="form.cableIds.includes(c.id)" @change="toggleCable(c.id)" class="rounded border-gray-300 dark:border-gray-600 text-cyan-600 focus:ring-cyan-500 cursor-pointer" />
                  {{ c.cableCode }} <span class="text-xs text-gray-400">({{ c.type }} · {{ c.status }})</span>
                </label>
                <p v-if="cables.length === 0" class="text-xs text-gray-400 py-2">No cables yet.</p>
              </div>
            </div>
          </div>

          <p v-if="formError" class="mt-4 text-sm text-red-600 dark:text-red-400 bg-red-50 dark:bg-red-900/20 rounded-lg px-3 py-2">{{ formError }}</p>

          <div class="flex gap-3 mt-6">
            <button type="button" @click="closeForm" :disabled="formSaving"
              class="flex-1 px-4 py-2.5 text-sm font-medium text-gray-600 dark:text-gray-300 bg-gray-100 dark:bg-gray-800 hover:bg-gray-200 dark:hover:bg-gray-700 rounded-lg transition cursor-pointer disabled:opacity-40">Cancel</button>
            <button type="button" @click="submitForm" :disabled="formSaving"
              class="flex-1 px-4 py-2.5 text-sm font-medium text-white bg-blue-600 hover:bg-blue-700 rounded-lg transition flex items-center justify-center gap-2 cursor-pointer disabled:opacity-50">
              <span v-if="formSaving" class="w-4 h-4 border-2 border-white border-t-transparent rounded-full animate-spin"></span>
              {{ formMode === 'create' ? 'Create Installation' : 'Save Changes' }}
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
          <div v-if="selectedInstallation" class="space-y-4">
            <div class="flex items-start justify-between">
              <div>
                <div class="flex items-center gap-2 flex-wrap">
                  <h2 class="text-lg font-bold text-gray-800 dark:text-gray-100">{{ selectedInstallation.title }}</h2>
                  <span :class="typeBadge(selectedInstallation.type)" class="px-2 py-0.5 rounded-full text-xs font-medium">{{ TYPE_LABELS[selectedInstallation.type] }}</span>
                  <span :class="statusBadge(selectedInstallation.status)" class="px-2 py-0.5 rounded-full text-xs font-medium">{{ STATUS_LABELS[selectedInstallation.status] }}</span>
                </div>
                <p class="text-xs text-gray-400 dark:text-gray-500 mt-1">Created {{ formatDateTime(selectedInstallation.createdAt) }}</p>
              </div>
              <button @click="closeDetail" class="w-7 h-7 rounded-full bg-gray-100 dark:bg-gray-800 flex items-center justify-center text-gray-400 hover:bg-gray-200 dark:hover:bg-gray-700 cursor-pointer text-sm">✕</button>
            </div>

            <div v-if="selectedInstallation.description" class="bg-gray-50 dark:bg-gray-800 rounded-lg p-3 text-sm text-gray-700 dark:text-gray-300">{{ selectedInstallation.description }}</div>

            <div class="grid grid-cols-2 sm:grid-cols-3 gap-3">
              <div class="bg-gray-50 dark:bg-gray-800 rounded-lg p-3">
                <p class="text-xs text-gray-400 dark:text-gray-500 mb-1">Assigned To</p>
                <p class="font-medium text-gray-800 dark:text-gray-100 text-sm">{{ selectedInstallation.assignedToFullName }}</p>
              </div>
              <div class="bg-gray-50 dark:bg-gray-800 rounded-lg p-3">
                <p class="text-xs text-gray-400 dark:text-gray-500 mb-1">Customer</p>
                <p class="font-medium text-gray-800 dark:text-gray-100 text-sm">{{ selectedInstallation.customerFullName || '— (network expansion)' }}</p>
              </div>
              <div class="bg-gray-50 dark:bg-gray-800 rounded-lg p-3">
                <p class="text-xs text-gray-400 dark:text-gray-500 mb-1">Expected By</p>
                <p class="font-medium text-gray-800 dark:text-gray-100 text-sm">{{ formatDate(selectedInstallation.expectedBy) || '—' }}</p>
              </div>
              <div class="bg-gray-50 dark:bg-gray-800 rounded-lg p-3">
                <p class="text-xs text-gray-400 dark:text-gray-500 mb-1">Started</p>
                <p class="font-medium text-gray-800 dark:text-gray-100 text-sm">{{ formatDateTime(selectedInstallation.startedAt) || '—' }}</p>
              </div>
              <div class="bg-gray-50 dark:bg-gray-800 rounded-lg p-3">
                <p class="text-xs text-gray-400 dark:text-gray-500 mb-1">Completed</p>
                <p class="font-medium text-gray-800 dark:text-gray-100 text-sm">{{ formatDateTime(selectedInstallation.completedAt) || '—' }}</p>
              </div>
              <div class="bg-gray-50 dark:bg-gray-800 rounded-lg p-3">
                <p class="text-xs text-gray-400 dark:text-gray-500 mb-1">Assets Added</p>
                <p class="font-medium text-gray-800 dark:text-gray-100 text-sm">{{ selectedInstallation.devices.length }} device{{ selectedInstallation.devices.length === 1 ? '' : 's' }}, {{ selectedInstallation.cables.length }} cable{{ selectedInstallation.cables.length === 1 ? '' : 's' }}</p>
              </div>
            </div>

            <div v-if="selectedInstallation.devices.length || selectedInstallation.cables.length">
              <div class="grid grid-cols-1 sm:grid-cols-2 gap-3">
                <div v-if="selectedInstallation.devices.length" class="bg-gray-50 dark:bg-gray-800 rounded-lg p-3">
                  <p class="text-xs text-gray-400 dark:text-gray-500 mb-2">Devices added</p>
                  <div v-for="d in selectedInstallation.devices" :key="d.id" class="flex items-center justify-between py-1 text-sm">
                    <span class="font-mono text-gray-700 dark:text-gray-300">{{ d.deviceCode }}</span>
                    <span class="text-xs text-gray-400">{{ d.type }} · {{ d.status }}</span>
                  </div>
                </div>
                <div v-if="selectedInstallation.cables.length" class="bg-gray-50 dark:bg-gray-800 rounded-lg p-3">
                  <p class="text-xs text-gray-400 dark:text-gray-500 mb-2">Cables added</p>
                  <div v-for="c in selectedInstallation.cables" :key="c.id" class="flex items-center justify-between py-1 text-sm">
                    <span class="font-mono text-gray-700 dark:text-gray-300">{{ c.cableCode }}</span>
                    <span class="text-xs text-gray-400">{{ c.type }} · {{ c.status }}</span>
                  </div>
                </div>
              </div>
            </div>

            <div v-if="selectedInstallation.gpsStartLat != null && selectedInstallation.gpsEndLat != null">
              <p class="text-xs text-gray-400 dark:text-gray-500 mb-1">Route (A → B)</p>
              <MapView
                :markers="[
                  selectedInstallation.gpsStartLat != null && selectedInstallation.gpsStartLng != null ? { lat: selectedInstallation.gpsStartLat, lng: selectedInstallation.gpsStartLng, label: 'Start', color: '#3b82f6' } : null,
                  selectedInstallation.gpsEndLat != null && selectedInstallation.gpsEndLng != null ? { lat: selectedInstallation.gpsEndLat, lng: selectedInstallation.gpsEndLng, label: 'End', color: '#22c55e' } : null,
                ].filter((m): m is MapMarker => m !== null)"
                :polylines="detailMapPolylines"
                height="200px"
              />
            </div>

            <div class="flex flex-wrap items-center gap-2 pt-2">
              <Can permission="installation.update">
                <button @click="editFromDetail" class="px-4 py-2 text-sm font-medium text-white bg-blue-600 hover:bg-blue-700 rounded-lg transition cursor-pointer">Edit</button>
              </Can>
              <button v-if="selectedInstallation.status === 'assigned'" @click="changeStatus('in_progress')" :disabled="statusSaving"
                class="px-4 py-2 text-sm font-medium text-white bg-indigo-600 hover:bg-indigo-700 rounded-lg transition cursor-pointer disabled:opacity-50">Start work</button>
              <button v-if="selectedInstallation.status === 'in_progress'" @click="changeStatus('completed')" :disabled="statusSaving"
                class="px-4 py-2 text-sm font-medium text-white bg-green-600 hover:bg-green-700 rounded-lg transition cursor-pointer disabled:opacity-50">Mark completed</button>
              <button v-if="selectedInstallation.status === 'assigned' || selectedInstallation.status === 'in_progress'" @click="changeStatus('cancelled')" :disabled="statusSaving"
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

    <!-- ── Delete Confirm Modal ── -->
    <Teleport to="body">
      <div v-if="showDelete" class="fixed inset-0 z-50 flex items-center justify-center p-4" @click.self="cancelDelete">
        <div class="absolute inset-0 bg-black/50 backdrop-blur-sm" @click="cancelDelete"></div>
        <div class="relative bg-white dark:bg-gray-900 rounded-2xl shadow-2xl w-full max-w-md animate-modal-in p-6">
          <h2 class="text-lg font-bold text-gray-800 dark:text-gray-100">Delete Installation</h2>
          <p class="text-sm text-gray-500 dark:text-gray-400 mt-1">Delete <span class="font-semibold text-gray-700 dark:text-gray-200">{{ deleteTarget?.title }}</span>? This cannot be undone.</p>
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
