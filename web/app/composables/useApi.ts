import type {
  AuditPage, EntityMeta, FieldMeta, LoginResponse, MetricsSnapshot, RecordPage, RecordRow, User,
  FloorMapSummary, FloorMapDetail, AccessPoint, AccessPointInput,
  NetworkRackSummary, NetworkRackDetail, NetworkRackInput, NetworkSwitch, NetworkSwitchInput,
  UpsUnit, UpsInput, SatoPrinter, SatoPrinterInput, AuditRecordDto
} from '~/types'

/**
 * Single API surface. In dev the Vite proxy forwards /api to the ASP.NET Core
 * server; in production the same-origin /INFRA-CAP-api/api path reaches the sibling IIS application.
 * Both cases are same-origin, so no CORS preflight is involved.
 */
export class ApiError extends Error {
  status: number
  errors: Record<string, string>
  constructor(status: number, message: string, errors: Record<string, string> = {}) {
    super(message)
    this.status = status
    this.errors = errors
  }
}

const TOKEN_KEY = 'infra-cap.token'

export const useToken = () => useState<string | null>('auth-token', () => null)
export const useUser = () => useState<User | null>('auth-user', () => null)

export function readStoredToken(): string | null {
  if (import.meta.server) return null
  return localStorage.getItem(TOKEN_KEY)
}

export function writeStoredToken(token: string | null) {
  if (import.meta.server) return
  if (token) localStorage.setItem(TOKEN_KEY, token)
  else localStorage.removeItem(TOKEN_KEY)
}

function authHeaders(): Record<string, string> {
  const token = useToken().value ?? readStoredToken()
  return token ? { Authorization: `Bearer ${token}` } : {}
}

async function request<T>(path: string, opts: { method?: string; body?: any } = {}): Promise<T> {
  const config = useRuntimeConfig()
  // An explicit baseURL prevents Nuxt's app base (/INFRA-CAP/) being prepended to the API URL.
  const res = await $fetch.raw<T>(path, {
    baseURL: config.public.apiBase,
    method: (opts.method || 'GET') as any,
    body: opts.body,
    headers: authHeaders()
  })
  return res._data as T
}

// ---- auth ----
export const apiLogin = (username: string, password: string) =>
  request<LoginResponse>('/auth/login', { method: 'POST', body: { username, password } })

export const apiMe = () => request<User>('/auth/me')

// Each network page owns its plans: 'ap' and 'rack' lists are separate.
export type FloorScope = 'ap' | 'rack'
export const apiListNetworkFloors = (scope?: FloorScope) =>
  request<FloorMapSummary[]>(`/network/floor-maps${scope ? `?scope=${scope}` : ''}`)
export const apiGetNetworkFloor = (id: number) => request<FloorMapDetail>(`/network/floor-maps/${id}`)
export const apiGetNetworkFloorImage = (id: number) => $fetch<Blob>(`/network/floor-maps/${id}/image`, {
  baseURL: useRuntimeConfig().public.apiBase,
  responseType: 'blob', headers: authHeaders()
})
export const apiCreateNetworkFloor = (name: string, image: File, scope?: FloorScope) => {
  const body = new FormData()
  body.set('name', name)
  body.set('image', image)
  if (scope) body.set('scope', scope)
  return request<FloorMapSummary>('/network/floor-maps', { method: 'POST', body })
}
export const apiUpdateNetworkFloor = (id: number, name: string | null, image: File | null) => {
  const body = new FormData()
  if (name !== null) body.set('name', name)
  if (image) body.set('image', image)
  return request<FloorMapSummary>(`/network/floor-maps/${id}`, { method: 'PUT', body })
}
export type DeletedFloorSummary = {
  id: number
  name: string
  deletedAt: string | null
  scope: string
  /** True when the plan still exists but belongs to the other page (a shared plan, detached). */
  detached?: boolean
  accessPointCount: number
  rackCount?: number
}

/** Plans taken off the page, kept so a delete can be undone. */
export const apiListDeletedFloors = (scope?: FloorScope) =>
  request<DeletedFloorSummary[]>(`/network/floor-maps/deleted${scope ? `?scope=${scope}` : ''}`)

/** Puts a deleted plan - and the markers that went with it - back on its page. */
export const apiRestoreNetworkFloor = (id: number, scope: FloorScope) =>
  request<{ restored: boolean, accessPoints?: number }>(`/network/floor-maps/${id}/restore?scope=${scope}`, { method: 'POST' })

/** Removes a plan for good - no restore afterwards. Refused (409) while the plan still holds racks. */
export const apiPermanentDeleteNetworkFloor = (id: number) =>
  request<void>(`/network/floor-maps/${id}/permanent`, { method: 'DELETE' })

export const apiDeleteNetworkFloor = (id: number) =>
  request<void>(`/network/floor-maps/${id}`, { method: 'DELETE' })
export type AccessPointValue = { value: string, count: number }

/** Every Brand/Model already in the register, most used first - the add dialog's suggestion pool. */
export const apiAccessPointValues = () =>
  request<AccessPointValue[]>('/network/floor-maps/access-points/values')

/** Every Brand/Model already used by a switch in any rack, most used first. */
export const apiSwitchValues = () =>
  request<AccessPointValue[]>('/network/floor-maps/switch-values')

export const apiCreateAccessPoint = (floorId: number, point: AccessPointInput) =>
  request<AccessPoint>(`/network/floor-maps/${floorId}/access-points`, { method: 'POST', body: point })
export const apiUpdateAccessPoint = (floorId: number, id: number, point: AccessPointInput) =>
  request<AccessPoint>(`/network/floor-maps/${floorId}/access-points/${id}`, { method: 'PUT', body: point })
export const apiMoveAccessPoint = (floorId: number, id: number, x: number, y: number) =>
  request<AccessPoint>(`/network/floor-maps/${floorId}/access-points/${id}/position`, { method: 'PATCH', body: { x, y } })
export const apiDeleteAccessPoint = (floorId: number, id: number) =>
  request<void>(`/network/floor-maps/${floorId}/access-points/${id}`, { method: 'DELETE' })

// ---- network racks & switches ----
export const apiListNetworkRacks = (floorId: number) =>
  request<NetworkRackSummary[]>(`/network/floor-maps/${floorId}/racks`)
export const apiGetNetworkRack = (floorId: number, id: number) =>
  request<NetworkRackDetail>(`/network/floor-maps/${floorId}/racks/${id}`)
export const apiCreateNetworkRack = (floorId: number, rack: NetworkRackInput) =>
  request<NetworkRackSummary>(`/network/floor-maps/${floorId}/racks`, { method: 'POST', body: rack })
export const apiUpdateNetworkRack = (floorId: number, id: number, rack: NetworkRackInput) =>
  request<NetworkRackSummary>(`/network/floor-maps/${floorId}/racks/${id}`, { method: 'PUT', body: rack })
export const apiMoveNetworkRack = (floorId: number, id: number, x: number, y: number) =>
  request<NetworkRackSummary>(`/network/floor-maps/${floorId}/racks/${id}/position`, { method: 'PATCH', body: { x, y } })
export const apiDeleteNetworkRack = (floorId: number, id: number) =>
  request<void>(`/network/floor-maps/${floorId}/racks/${id}`, { method: 'DELETE' })

export const apiSaveRackHudSettings = (floorId: number, rackId: number, settings: string) =>
  request<void>(`/network/floor-maps/${floorId}/racks/${rackId}/hud-settings`, { method: 'PUT', body: { settings } })

export const apiAddNetworkSwitch = (floorId: number, rackId: number, sw: NetworkSwitchInput) =>
  request<NetworkSwitch>(`/network/floor-maps/${floorId}/racks/${rackId}/switches`, { method: 'POST', body: sw })
export const apiUpdateNetworkSwitch = (floorId: number, rackId: number, switchId: number, sw: NetworkSwitchInput) =>
  request<NetworkSwitch>(`/network/floor-maps/${floorId}/racks/${rackId}/switches/${switchId}`, { method: 'PUT', body: sw })
export const apiDeleteNetworkSwitch = (floorId: number, rackId: number, switchId: number) =>
  request<void>(`/network/floor-maps/${floorId}/racks/${rackId}/switches/${switchId}`, { method: 'DELETE' })

// ---- host metrics (Dashboard System Metrics panel) ----

export const apiGetMetrics = () => request<MetricsSnapshot>('/metrics')

// ---- entities / records ----
export const apiListEntities = (all = false) =>
  request<EntityMeta[]>(`/entities${all ? '?all=true' : ''}`)

export const apiGetEntity = (id: number) => request<EntityMeta>(`/entities/${id}`)

export const apiListRecords = (entityId: number, params: Record<string, any> = {}) => {
  const qs = new URLSearchParams(
    Object.entries(params)
      .filter(([, v]) => v !== undefined && v !== null && v !== '')
      .map(([k, v]) => [k, String(v)])
  ).toString()
  return request<RecordPage>(`/records/${entityId}${qs ? `?${qs}` : ''}`)
}

export const apiCreateRecord = (entityId: number, values: Record<string, any>) =>
  request<RecordRow>(`/records/${entityId}`, { method: 'POST', body: { values } })

export const apiUpdateRecord = (entityId: number, recordId: number, values: Record<string, any>) =>
  request<RecordRow>(`/records/${entityId}/${recordId}`, { method: 'PUT', body: { values } })

export const apiConvertFactoryRecord = (entityId: number, recordId: number, values: Record<string, any>) =>
  request<RecordRow>(`/records/${entityId}/${recordId}/convert-factory`, { method: 'POST', body: { values } })

export const apiConvertLedgerRecord = (entityId: number, recordId: number, values: Record<string, any>) =>
  request<RecordRow>(`/records/${entityId}/${recordId}/convert-ledger`, { method: 'POST', body: { values } })

export const apiDeleteRecord = (entityId: number, recordId: number) =>
  request<void>(`/records/${entityId}/${recordId}`, { method: 'DELETE' })

// ---- users (admin) ----
export const apiListUsers = () => request<User[]>('/users')
export const apiListRoles = () => request<{ id: number; name: string; description: string }[]>('/users/roles')
export const apiCreateUser = (body: any) => request<User>('/users', { method: 'POST', body })
export const apiUpdateUser = (id: number, body: any) => request<User>(`/users/${id}`, { method: 'PUT', body })
export const apiDeleteUser = (id: number) => request<void>(`/users/${id}`, { method: 'DELETE' })
// Iteration 5: replace a user's page-permission set (row existence = view, canWrite = write).
export const apiUpdateUserPermissions = (id: number, body: { key: string; canWrite: boolean }[]) =>
  request<{ ok: boolean }>(`/users/${id}/permissions`, { method: 'PUT', body })

// ---- audit (admin; read-only by design - there is no write endpoint) ----
export const apiListAudit = (params: Record<string, any> = {}) => {
  const qs = new URLSearchParams(
    Object.entries(params)
      .filter(([, v]) => v !== undefined && v !== null && v !== '')
      .map(([k, v]) => [k, String(v)])
  ).toString()
  return request<AuditPage>(`/audit${qs ? `?${qs}` : ''}`)
}

/// <summary>
/// The record behind a create / update / delete entry. Read on demand: the trail keeps field
/// names, not values, so this is a view over the row itself rather than a copy of it.
/// </summary>
export const apiGetAuditRecord = (auditId: number) =>
  request<AuditRecordDto | null>(`/audit/${auditId}/record`)

// ---- UPS register ----
export const apiListUps = () => request<UpsUnit[]>('/ups')
export const apiCreateUps = (unit: UpsInput) => request<UpsUnit>('/ups', { method: 'POST', body: unit })
export const apiUpdateUps = (id: number, unit: UpsInput) => request<UpsUnit>(`/ups/${id}`, { method: 'PUT', body: unit })
export const apiDeleteUps = (id: number) => request<void>(`/ups/${id}`, { method: 'DELETE' })

export const apiListSatoPrinters = () => request<SatoPrinter[]>('/sato-printers')
export const apiCreateSatoPrinter = (printer: SatoPrinterInput) => request<SatoPrinter>('/sato-printers', { method: 'POST', body: printer })
export const apiUpdateSatoPrinter = (id: number, printer: SatoPrinterInput) => request<SatoPrinter>(`/sato-printers/${id}`, { method: 'PUT', body: printer })
export const apiDeleteSatoPrinter = (id: number) => request<void>(`/sato-printers/${id}`, { method: 'DELETE' })
