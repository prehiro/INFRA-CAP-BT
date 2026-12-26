export type AccessPointType = 'primary' | 'bcp'
export interface AccessPoint {
  id: number
  /** Brand/Model exactly as typed, e.g. "Aruba AP-515". Offered as a suggestion on the next add. */
  brandModel: string
  hostname: string
  ipAddress: string
  position: string
  apType: AccessPointType
  x: number
  y: number
}
export type AccessPointInput = Omit<AccessPoint, 'id'>
export interface FloorMapSummary {
  id: number
  name: string
  createdAt: string
  accessPointCount: number
  rackCount: number
  // 'ap' | 'rack' for plans created on one page, 'both' for plans that predate the split.
  scope?: 'ap' | 'rack' | 'both'
}
export interface FloorMapDetail extends Omit<FloorMapSummary, 'accessPointCount' | 'rackCount'> {
  accessPoints: AccessPoint[]
}

export type NetworkRackType = 'standard' | 'server' | 'wall'
export interface NetworkRack {
  id: number
  name: string
  description: string
  x: number
  y: number
  sizeU: number
  createdAt: string
  switchCount: number
  switches: NetworkSwitch[]
  /** Opaque JSON the 3D panel owns: UPS model + S/N, door, side panels, traffic, orbit. */
  hudSettings?: string
}
// The detail payload IS the rack with its switches; it has no switchCount (only the list endpoint
// does), so it is spelled out instead of being left as an unresolved import name.
export type NetworkRackDetail = NetworkRack
export interface NetworkRackSummary {
  id: number
  name: string
  description: string
  x: number
  y: number
  sizeU: number
  createdAt: string
  switchCount: number
}
// The Add/Edit rack form has no description field, so the payload deliberately does not carry one:
// whatever the API still stores for older racks is simply not part of this form.
export type NetworkRackInput = Omit<NetworkRackSummary, 'id' | 'createdAt' | 'switchCount' | 'description'>
export interface NetworkSwitch {
  id: number
  ipAddress: string
  hostname: string
  position: string
  /** Brand/Model as the register holds it (e.g. "Catalyst 9300-48P"). Required by the API. */
  model: string
  /** Serial number of the unit. Optional - empty when the site has not recorded one. */
  serialNumber: string
  createdAt: string
}
export type NetworkSwitchInput = Omit<NetworkSwitch, 'id' | 'createdAt'>

export interface Role {
  id: number
  name: string
  description: string
}

/** One page-permission grant: the pair's existence means VIEW, canWrite adds WRITE. */
export interface Permission {
  key: string
  canWrite: boolean
}

export interface User {
  id: number
  username: string
  email: string
  fullName: string
  isActive: boolean
  createdAt: string
  createdBy: string
  roles: Role[]
  /** Page permissions; the API expands Admin-role users to the FULL catalogue, write everywhere. */
  permissions?: Permission[]
}

export interface LoginResponse {
  token: string
  expiresAt: string
  user: User
}

export interface FieldMeta {
  id: number
  name: string
  label: string
  type: string
  isRequired: boolean
  isUnique: boolean
  isSearchable: boolean
  isVisible: boolean
  sortOrder: number
  maxLength: number | null
  defaultValue: string | null
  optionsJson: string | null
  lookupEntityId: number | null
  lookupDisplayField: string | null
}

export interface EntityMeta {
  id: number
  name: string
  slug: string
  description: string
  kind: string
  displayField: string | null
  isSystem: boolean
  isActive: boolean
  sortOrder: number
  recordCount: number
  fields: FieldMeta[]
}

export interface RecordRow {
  id: number
  entityId: number
  entitySlug: string
  createdAt: string
  createdBy: string
  updatedAt: string | null
  updatedBy: string | null
  values: Record<string, any>
  display: string
}

export interface RecordPage {
  page: number
  pageSize: number
  total: number
  items: RecordRow[]
}

export interface AuditActor {
  username: string
  count: number
}

export interface AuditDto {
  id: number
  createdAt: string
  username: string
  userId: number | null
  action: string
  target: string
  targetId: string | null
  summary: string
  success: boolean
  ipAddress: string | null
  /** Structured context as stored (field names, flags, ids) - never field values. */
  detailsJson: string | null
}

/**
 * The record behind a create / update / delete entry, read from the row on demand.
 * The trail keeps field names only, so this is a view over data that still exists - not a copy.
 */
export interface AuditFieldDto {
  name: string
  label: string
  /** FieldType as an int (0 text, 2 number, 4 date, 5 boolean, 6 lookup). */
  type: number
  /** Display string; dates are ISO and localised by the client. */
  value: string | null
}

export interface AuditRecordDto {
  id: number
  entity: string
  entitySlug: string
  isDeleted: boolean
  createdAt: string
  createdBy: string
  updatedAt: string | null
  updatedBy: string | null
  display: string | null
  fields: AuditFieldDto[]
}

/** Aggregates over the FILTERED set, so the cards describe what is on screen. */
export interface AuditStats {
  total: number
  logins: number
  failed: number
  deletes: number
  actors: AuditActor[]
}

export interface AuditPage {
  page: number
  pageSize: number
  total: number
  items: AuditDto[]
  stats: AuditStats
}

/** Host load reading behind the Dashboard's System Metrics panel. */
export interface MetricsSnapshot {
  cpu: number
  ram: number
  disk: number
  cores: number
  host: string
  os: string
  uptimeSeconds: number
  ramUsedBytes: number
  ramTotalBytes: number
  diskUsedBytes: number
  diskTotalBytes: number
  diskDrive: string
}

/** A UPS in the register. The sheet's "UPS Condition" columns are intentionally not modelled. */
export interface UpsUnit {
  id: number
  brand: string
  model: string
  serialNumber: string
  location: string
  /** 'Fixed Asset' | 'Non Fixed Asset' - how the unit is carried in the asset register. */
  assetType: string
  createdAt: string
}

export type UpsInput = Omit<UpsUnit, 'id' | 'createdAt'>

export interface SatoPrinter {
  id: number
  model: string
  serialNumber: string
  location: string
  pic: string
  remarks: string
  lastMaintenanceDate: string | null
  nextMaintenanceDate: string | null
  maintenanceChecklistJson: string | null
  createdAt: string
}

export type SatoPrinterInput = Omit<SatoPrinter, 'id' | 'createdAt' | 'lastMaintenanceDate' | 'nextMaintenanceDate' | 'maintenanceChecklistJson'> & {
  lastMaintenanceDate?: string | null
  nextMaintenanceDate?: string | null
  maintenanceChecklistJson?: string | null
}
