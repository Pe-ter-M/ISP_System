<script setup lang="ts">
import { ref, computed, onMounted } from 'vue'
import MapView, { type MapMarker, type MapPolyline } from '@/components/MapView.vue'
import { getNetworkMap } from '@/services/network.service'
import { useCompanyInfo } from '@/composables/useCompanyInfo'
import { deviceTypeColor, DEVICE_STATUS_LABELS, cableStatusColor } from '@/utils/network'

const { officeLocation, address } = useCompanyInfo()

const data = ref<{ customers: never[]; devices: never[]; cables: never[] } | null>(null)
const loading = ref(true)
const error = ref<string | null>(null)

const showCustomers = ref(true)
const showDevices = ref(true)
const showCables = ref(true)

const OFFICE_COLOR = '#f97316'

const markers = computed<MapMarker[]>(() => {
  const list: MapMarker[] = []
  if (officeLocation.value) {
    list.push({
      lat: officeLocation.value.lat,
      lng: officeLocation.value.lng,
      label: 'Office',
      sublabel: address.value,
      color: OFFICE_COLOR,
    })
  }
  if (showCustomers.value && data.value) {
    for (const c of (data.value as unknown as { customers: { id: number; fullName: string; customerCode: string; gpsLat: number | null; gpsLng: number | null }[] }).customers) {
      if (c.gpsLat == null || c.gpsLng == null) continue
      list.push({
        lat: c.gpsLat,
        lng: c.gpsLng,
        label: c.fullName,
        sublabel: c.customerCode,
        color: '#8b5cf6', // customer = purple
      })
    }
  }
  if (showDevices.value && data.value) {
    for (const d of (data.value as unknown as { devices: { id: number; deviceCode: string; type: string; status: string; gpsLat: number | null; gpsLng: number | null }[] }).devices) {
      if (d.gpsLat == null || d.gpsLng == null) continue
      list.push({
        lat: d.gpsLat,
        lng: d.gpsLng,
        label: d.deviceCode,
        sublabel: `${d.type} · ${DEVICE_STATUS_LABELS[d.status] ?? d.status}`,
        color: deviceTypeColor(d.type),
      })
    }
  }
  return list
})

const polylines = computed<MapPolyline[]>(() => {
  if (!showCables.value || !data.value) return []
  const out: MapPolyline[] = []
  for (const c of (data.value as unknown as { cables: { id: number; cableCode: string; type: string; status: string; fromLat: number | null; fromLng: number | null; toLat: number | null; toLng: number | null }[] }).cables) {
    if (c.fromLat == null || c.fromLng == null || c.toLat == null || c.toLng == null) continue
    out.push({
      points: [
        { lat: c.fromLat, lng: c.fromLng },
        { lat: c.toLat, lng: c.toLng },
      ],
      color: cableStatusColor(c.status),
      label: c.cableCode,
    })
  }
  return out
})

async function fetchMap() {
  loading.value = true
  error.value = null
  try {
    data.value = await getNetworkMap()
  } catch (e: unknown) {
    error.value = e && typeof e === 'object' && (e as { message?: string }).message
      ? String((e as { message: string }).message)
      : 'Failed to load network map'
  } finally {
    loading.value = false
  }
}

onMounted(fetchMap)

function toggle(name: 'customers' | 'devices' | 'cables') {
  if (name === 'customers') showCustomers.value = !showCustomers.value
  if (name === 'devices') showDevices.value = !showDevices.value
  if (name === 'cables') showCables.value = !showCables.value
}
</script>

<template>
  <div>
    <!-- ── Header ── -->
    <div class="flex items-center justify-between mb-6 flex-wrap gap-4">
      <div>
        <h1 class="text-2xl font-bold text-gray-800 dark:text-gray-100">Network Map</h1>
        <p class="text-sm text-gray-500 dark:text-gray-400 mt-1">Office, customers, devices and cable runs</p>
      </div>
      <div class="flex items-center gap-2 flex-wrap">
        <button @click="fetchMap"
          class="px-3 py-2 rounded-lg border border-gray-300 dark:border-gray-600 bg-white dark:bg-gray-800 text-gray-600 dark:text-gray-300 hover:bg-gray-50 dark:hover:bg-gray-700 transition cursor-pointer flex items-center gap-1.5">
          <svg class="w-4 h-4" fill="none" viewBox="0 0 24 24" stroke="currentColor" stroke-width="2">
            <path stroke-linecap="round" stroke-linejoin="round" d="M4 4v5h.582m15.356 2A8.001 8.001 0 004.582 9m0 0H9m11 11v-5h-.581m0 0a8.003 8.003 0 01-15.357-2m15.357 2H15" />
          </svg>
          Refresh
        </button>
      </div>
    </div>

    <!-- ── Legend / toggles ── -->
    <div class="flex flex-wrap items-center gap-x-5 gap-y-2 mb-4 text-xs text-gray-600 dark:text-gray-400 bg-white dark:bg-gray-900 rounded-xl border border-gray-100 dark:border-gray-800 px-4 py-3 shadow-sm">
      <label class="flex items-center gap-2 cursor-pointer select-none">
        <input v-model="showCustomers" type="checkbox" class="rounded border-gray-300 dark:border-gray-600 text-purple-600 focus:ring-purple-500 cursor-pointer" @change="toggle('customers')" />
        <span class="w-2.5 h-2.5 rounded-full inline-block" style="background:#8b5cf6"></span> Customers
      </label>
      <label class="flex items-center gap-2 cursor-pointer select-none">
        <input v-model="showDevices" type="checkbox" class="rounded border-gray-300 dark:border-gray-600 text-blue-600 focus:ring-blue-500 cursor-pointer" @change="toggle('devices')" />
        <span class="w-2.5 h-2.5 rounded-full inline-block" style="background:#3b82f6"></span> Devices
      </label>
      <label class="flex items-center gap-2 cursor-pointer select-none">
        <input v-model="showCables" type="checkbox" class="rounded border-gray-300 dark:border-gray-600 text-green-600 focus:ring-green-500 cursor-pointer" @change="toggle('cables')" />
        <span class="w-4 h-0.5 rounded inline-block" style="background:#22c55e"></span> Cables
      </label>
      <span class="flex items-center gap-1"><span class="w-2.5 h-2.5 rounded-full inline-block" style="background:#f97316"></span> Office</span>
      <span class="ml-auto hidden md:inline-flex items-center gap-1">Device pins are coloured by type (FAT/ATB/AP…) and cable lines by status.</span>
    </div>

    <!-- ── Loading ── -->
    <div v-if="loading" class="flex justify-center py-24">
      <div class="w-8 h-8 border-4 border-blue-500 border-t-transparent rounded-full animate-spin"></div>
    </div>

    <!-- ── Error ── -->
    <div v-else-if="error" class="text-center py-20">
      <div class="bg-red-50 dark:bg-red-900/30 border border-red-200 dark:border-red-800 rounded-xl p-6 max-w-md mx-auto">
        <p class="text-red-600 dark:text-red-400 font-medium">{{ error }}</p>
        <button @click="fetchMap" class="mt-3 px-4 py-2 bg-red-600 hover:bg-red-700 text-white text-sm rounded-lg transition cursor-pointer">Retry</button>
      </div>
    </div>

    <!-- ── Map ── -->
    <div v-else class="bg-white dark:bg-gray-900 rounded-xl shadow-sm border border-gray-100 dark:border-gray-800 overflow-hidden p-2">
      <MapView
        :markers="markers"
        :polylines="polylines"
        fit-to-markers
        fullscreenable
        :zoom="13"
        height="70vh"
      />
    </div>
  </div>
</template>
