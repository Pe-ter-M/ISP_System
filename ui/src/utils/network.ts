/**
 * Network asset display helpers — status colour-coding and per-type marker colours
 * so the map distinguishes devices by status (colour) and by type (different pins).
 */

export const DEVICE_STATUS_COLORS: Record<string, string> = {
  in_stock: '#6b7280',     // gray
  installed: '#22c55e',    // green
  maintenance: '#f59e0b',  // amber
  retired: '#ef4444',      // red
}

export const DEVICE_STATUS_LABELS: Record<string, string> = {
  in_stock: 'In stock',
  installed: 'Installed',
  maintenance: 'Maintenance',
  retired: 'Retired',
}

/** Distinct pin colour per device type (FAT/ATB/AP/…). */
export const DEVICE_TYPE_COLORS: Record<string, string> = {
  fat: '#3b82f6',      // blue
  atb: '#8b5cf6',      // purple
  ap: '#06b6d4',       // cyan
  router: '#f97316',   // orange
  switch: '#14b8a6',   // teal
  olt: '#ec4899',      // pink
  other: '#6b7280',    // gray
}

export function deviceTypeColor(type: string): string {
  return DEVICE_TYPE_COLORS[type.toLowerCase()] ?? DEVICE_TYPE_COLORS.other!
}

export function deviceStatusColor(status: string): string {
  return DEVICE_STATUS_COLORS[status.toLowerCase()] ?? DEVICE_STATUS_COLORS.in_stock!
}

export const CABLE_STATUS_COLORS: Record<string, string> = {
  in_stock: '#6b7280',    // gray
  installed: '#3b82f6',   // blue
  active: '#22c55e',      // green
  retired: '#ef4444',     // red
}

export const CABLE_STATUS_LABELS: Record<string, string> = {
  in_stock: 'In stock',
  installed: 'Installed',
  active: 'Active',
  retired: 'Retired',
}

export function cableStatusColor(status: string): string {
  return CABLE_STATUS_COLORS[status.toLowerCase()] ?? CABLE_STATUS_COLORS.in_stock!
}

export const DEVICE_TYPES = ['FAT', 'ATB', 'AP', 'Router', 'Switch', 'OLT', 'Other']
export const CABLE_TYPES = ['DSS', 'Fiber', 'Copper', 'Other']
