<script setup lang="ts">
import type { AuditDto, AuditRecordDto, AuditFieldDto } from '~/types'

/**
 * Log Audit - every action a user performed, read-only.
 *
 * WHY A DEDICATED PAGE rather than a column on the logbooks: the trail spans BOTH logbooks
 * plus authentication and user management, so it has no single parent register to live under.
 * It sits below User Management because both are admin-only surfaces, not because the events
 * are related - the nav group is "administration", not "logbook".
 *
 * The page owns no writes. There is no delete-audit-row affordance anywhere here, and the API
 * has no matching endpoint: an audit trail an admin can silently edit is not a trail.
 */

const toast = useToast()
const { isAdmin } = useAuth()

const rows = ref<AuditDto[]>([])
const stats = ref<{ total: number, logins: number, failed: number, deletes: number, actors: { username: string, count: number }[] } | null>(null)
// Displayed figures tween toward the real ones whenever the filtered set changes, so
// counts roll instead of snapping. Widths stay locked (min-w ch), so the tween itself
// can never move layout; reduced-motion users get the final numbers instantly.
const displayStats = ref({ total: 0, logins: 0, deletes: 0, failed: 0 })
const tzLabel = computed(() => {
  const off = -new Date().getTimezoneOffset()
  const sign = off >= 0 ? '+' : '-'
  const abs = Math.abs(off)
  return `UTC${sign}${String(Math.floor(abs / 60)).padStart(2, '0')}:${String(abs % 60).padStart(2, '0')}`
})
let statsTween: number | undefined
watch(() => stats.value, (s) => {
  if (!s) return
  const to = { total: s.total, logins: s.logins, deletes: s.deletes, failed: s.failed }
  if (statsTween) cancelAnimationFrame(statsTween)
  if (window.matchMedia('(prefers-reduced-motion: reduce)').matches) {
    displayStats.value = to
    return
  }
  const from = { ...displayStats.value }
  const start = performance.now()
  const tick = (now: number) => {
    const t = Math.min(1, (now - start) / 450)
    const e = 1 - Math.pow(1 - t, 3)
    displayStats.value = {
      total: Math.round(from.total + (to.total - from.total) * e),
      logins: Math.round(from.logins + (to.logins - from.logins) * e),
      deletes: Math.round(from.deletes + (to.deletes - from.deletes) * e),
      failed: Math.round(from.failed + (to.failed - from.failed) * e)
    }
    if (t < 1) statsTween = requestAnimationFrame(tick)
  }
  statsTween = requestAnimationFrame(tick)
}, { deep: true })
const loading = ref(false)
// Row entrance animation plays on the very first load only; replaying it on every
// filter change makes the whole table visibly move under the cursor.
const firstLoadDone = ref(false)
const page = ref(1)
const pageSize = ref(25)
const total = ref(0)

const search = ref('')
const actionFilter = ref<string | undefined>(undefined)
const actorFilter = ref<string | undefined>(undefined)
const rangeFilter = ref('all')

/**
 * Action catalogue. Rendered as chips rather than a select because the whole point of the
 * filter row is to show at a glance which categories exist; the counts come from the server's
 * aggregate so a chip showing 0 is visibly a dead end rather than a silent empty result.
 *
 * `tone` drives the icon colour only. Colour alone must not carry the meaning - each chip
 * keeps its text label, and each row keeps its action word in the table.
 */
const ACTIONS = [
  { value: 'login', group: 'Auth', label: 'Sign in', icon: 'i-lucide-log-in', tone: 'text-primary' },
  { value: 'login_failed', group: 'Auth', label: 'Failed sign-in', icon: 'i-lucide-shield-alert', tone: 'text-error' },
  { value: 'record_create', group: 'Records', label: 'Record created', icon: 'i-lucide-file-plus-2', tone: 'text-success' },
  { value: 'record_update', group: 'Records', label: 'Record updated', icon: 'i-lucide-file-pen-line', tone: 'text-info' },
  { value: 'record_delete', group: 'Records', label: 'Record deleted', icon: 'i-lucide-file-minus-2', tone: 'text-error' },
  // A transfer is its own event class, not a variant of delete: the row is archived and a new
  // one is born in the target logbook, so neither the red of a delete nor the green of a create
  // would be honest. Amber is the "moved" colour.
  { value: 'record_transfer', group: 'Records', label: 'Record transferred', icon: 'i-lucide-arrow-right-left', tone: 'text-warning' },
  // The UPS register is its own table, so its three events read as one family: same glyph, the
  // usual create/update/delete tones.
  { value: 'ups_create', group: 'UPS', label: 'UPS added', icon: 'i-lucide-battery-charging', tone: 'text-primary' },
  { value: 'ups_update', group: 'UPS', label: 'UPS updated', icon: 'i-lucide-battery-charging', tone: 'text-info' },
  { value: 'ups_delete', group: 'UPS', label: 'UPS removed', icon: 'i-lucide-battery-charging', tone: 'text-error' },
  // The SATO printer register is its own table too - same family treatment as UPS.
  { value: 'sato_printer_create', group: 'Printers', label: 'Printer added', icon: 'i-lucide-printer', tone: 'text-primary' },
  { value: 'sato_printer_update', group: 'Printers', label: 'Printer updated', icon: 'i-lucide-printer', tone: 'text-info' },
  { value: 'sato_printer_delete', group: 'Printers', label: 'Printer removed', icon: 'i-lucide-printer', tone: 'text-error' },
  // Floor plans and their markers. A delete is reversible, so the pair reads as remove/restore.
  { value: 'ap_floor_create', group: 'Floor plans', label: 'Floor plan added', icon: 'i-lucide-map', tone: 'text-primary' },
  { value: 'ap_floor_update', group: 'Floor plans', label: 'Floor plan updated', icon: 'i-lucide-map', tone: 'text-info' },
  { value: 'ap_floor_delete', group: 'Floor plans', label: 'Floor plan deleted', icon: 'i-lucide-trash-2', tone: 'text-error' },
  { value: 'ap_floor_restore', group: 'Floor plans', label: 'Floor plan restored', icon: 'i-lucide-archive-restore', tone: 'text-primary' },
  { value: 'ap_floor_purge', group: 'Floor plans', label: 'Floor plan purged', icon: 'i-lucide-trash-2', tone: 'text-error' },
  { value: 'ap_point_add', group: 'Access points', label: 'Access point added', icon: 'i-lucide-wifi', tone: 'text-primary' },
  { value: 'ap_point_update', group: 'Access points', label: 'Access point updated', icon: 'i-lucide-wifi', tone: 'text-info' },
  { value: 'ap_point_delete', group: 'Access points', label: 'Access point removed', icon: 'i-lucide-wifi', tone: 'text-error' },
  { value: 'ap_point_restore', group: 'Access points', label: 'Access point restored', icon: 'i-lucide-archive-restore', tone: 'text-primary' },
  { value: 'user_create', group: 'Users', label: 'User created', icon: 'i-lucide-user-plus', tone: 'text-success' },
  { value: 'user_update', group: 'Users', label: 'User updated', icon: 'i-lucide-user-cog', tone: 'text-info' },
  { value: 'user_delete', group: 'Users', label: 'User deleted', icon: 'i-lucide-user-minus', tone: 'text-error' }
] as const

// The summary card for deletions reuses the ACTION colour of a delete row, not a separate
// amber of its own. Two hues for one event class reads as a mistake: the card said "warning"
// while the row it counts said "error". One colour per meaning, everywhere.

function actionMeta(value: string) {
  return ACTIONS.find(a => a.value === value) ?? { value, label: value.replace(/_/g, ' '), icon: 'i-lucide-dot', tone: 'text-muted' }
}

/**
 * The Detail column's View button.
 *
 * The trail deliberately stores STRUCTURE, not values - which fields were touched, which roles were
 * granted, which records a transfer moved - so the dialog is a spec sheet of that structure rather
 * than a second copy of the record. DetailsJson is whatever the call site put there, so it is
 * flattened instead of assumed: nested objects become an indented group, arrays become chips,
 * booleans become Yes/No.
 */
const showDetail = ref(false)
const detailTarget = ref<AuditDto | null>(null)

function openDetail(row: AuditDto) {
  detailTarget.value = row
  showDetail.value = true
  loadRecord(row)
}

/**
 * Create / update / delete entries carry no values in DetailsJson - the trail records field NAMES,
 * not their contents - so the record itself is read when the admin opens the entry. Reset on every
 * open: a stale card from the previous row would be worse than an empty one.
 */
const RECORD_ACTIONS = ['record_create', 'record_update', 'record_delete']
/**
 * A transfer also has a record worth reading - the archived source row, which is the only place the
 * device's model and serial survive - but it is shown as a route, not as a field list, so it is
 * loaded without being a RECORD_ACTION.
 */
const RECORD_READ_ACTIONS = [...RECORD_ACTIONS, 'record_transfer']

const record = ref<AuditRecordDto | null>(null)
const recordLoading = ref(false)

const isRecordAction = computed(() => RECORD_ACTIONS.includes(detailTarget.value?.action ?? ''))

async function loadRecord(row: AuditDto) {
  record.value = null
  recordLoading.value = false
  if (!RECORD_READ_ACTIONS.includes(row.action)) return
  recordLoading.value = true
  try {
    record.value = await apiGetAuditRecord(row.id)
  } catch {
    record.value = null
  } finally {
    recordLoading.value = false
  }
}

/**
 * One card, three verbs. The badge, the tile colour and the timestamp line all come from the
 * action, so a create reads as a birth and a delete as a removal without three copies of the markup.
 */
const cardMeta = computed(() => {
  switch (detailTarget.value?.action) {
    case 'record_create':
      return { icon: 'i-lucide-file-plus-2', tile: 'bg-primary/10 text-primary ring-primary/25', badge: 'Created', badgeCls: 'bg-primary/10 text-primary ring-primary/20', verb: 'Created' }
    case 'record_update':
      return { icon: 'i-lucide-file-pen-line', tile: 'bg-info/10 text-info ring-info/25', badge: 'Updated', badgeCls: 'bg-info/10 text-info ring-info/20', verb: 'Updated' }
    default:
      return { icon: 'i-lucide-trash-2', tile: 'bg-error/10 text-error ring-error/20', badge: 'Deleted', badgeCls: 'bg-error/10 text-error ring-error/20', verb: 'Deleted' }
  }
})

/**
 * The line under the entity: when the action happened and who did it.
 *
 * The AUDIT entry's own timestamp, not the record's UpdatedAt - a record edited three times since
 * would otherwise show the latest edit (or its deletion) as if it were this change.
 */
const cardStamp = computed(() => {
  const e = detailTarget.value
  if (!e) return ''
  return `${cardMeta.value.verb} ${dateTime(e.createdAt)} · ${e.username}`
})

/**
 * A transfer entry's route: which logbook the record left, which one it entered, and the status it
 * carries there. Ids alone would be unreadable - the dialog has no entity lookup - so the API sends
 * the names with the ids and this only has to fall back gracefully for older entries.
 */
const transferRoute = computed(() => {
  const raw = detailTarget.value?.detailsJson
  if (!raw) return null
  try {
    const d = JSON.parse(raw)
    if (!d?.sourceRecordId || !d?.targetRecordId) return null
    const name = (v: unknown, fallback: string) => (typeof v === 'string' && v.trim() ? v : fallback)
    return {
      from: name(d.sourceEntity, `Entity #${d.sourceEntityId ?? '?'}`),
      fromId: d.sourceRecordId as number,
      to: name(d.targetEntity, `Entity #${d.targetEntityId ?? '?'}`),
      toId: d.targetRecordId as number,
      status: typeof d.destinationStatus === 'string' && d.destinationStatus.trim() ? d.destinationStatus.trim() : ''
    }
  } catch {
    return null
  }
})

/**
 * A status change touches one field, which on its own says nothing - "Status: Standby" could be any
 * of 465 PCs. The serial is the identifier that answers "which machine", so an update card states it
 * even though the update did not touch it.
 */
const recordSerial = computed(() => {
  if (detailTarget.value?.action !== 'record_update') return ''
  const f = (record.value?.fields ?? []).find(x => (x.name === 'computer_sn' || x.name === 'sn') && x.value)
  return f?.value ?? ''
})

/**
 * The device a transfer moved: model and serial, read from the archived source row. The serial is
 * the one thing that identifies the machine across both logbooks, so the card states it rather than
 * making the reader open the record to find out which PC this was.
 */
const transferDevice = computed(() => {
  const fields = record.value?.fields ?? []
  const pick = (...names: string[]) => {
    for (const n of names) {
      const f = fields.find(x => x.name === n)
      if (f && f.value) return f.value
    }
    return ''
  }
  return { model: pick('computer_model', 'model'), sn: pick('computer_sn', 'sn') }
})

/**
 * A UPS entry's unit card. The register is a standalone table with a hard delete, so the identity
 * lives in the entry itself - for a removal there is no row left to read - and the card is built
 * from that rather than from a record lookup.
 */
const UPS_ACTIONS = ['ups_create', 'ups_update', 'ups_delete']
const isUpsAction = computed(() => UPS_ACTIONS.includes(detailTarget.value?.action ?? ''))

const upsMeta = computed(() => {
  switch (detailTarget.value?.action) {
    case 'ups_create':
      return { icon: 'i-lucide-battery-charging', tile: 'bg-primary/10 text-primary ring-primary/25', badge: 'Added', badgeCls: 'bg-primary/10 text-primary ring-primary/20' }
    case 'ups_update':
      return { icon: 'i-lucide-battery-charging', tile: 'bg-info/10 text-info ring-info/25', badge: 'Updated', badgeCls: 'bg-info/10 text-info ring-info/20' }
    default:
      return { icon: 'i-lucide-battery-charging', tile: 'bg-error/10 text-error ring-error/20', badge: 'Removed', badgeCls: 'bg-error/10 text-error ring-error/20' }
  }
})

type UpsRow = { label: string, value: string, changed: boolean }

const upsUnit = computed(() => {
  const raw = detailTarget.value?.detailsJson
  if (!raw) return null
  try {
    const d = JSON.parse(raw)
    if (!d || typeof d !== 'object') return null
    const str = (v: unknown) => (typeof v === 'string' && v.trim() ? v.trim() : '')
    const changed = Array.isArray(d.changed) ? d.changed.map((c: unknown) => String(c)) : []
    const rows: UpsRow[] = [
      { label: 'Location', value: str(d.location), changed: changed.includes('location') },
      { label: 'Asset type', value: str(d.assetType), changed: changed.includes('assetType') }
    ]
    return {
      brand: str(d.brand),
      model: str(d.model),
      serialNumber: str(d.serialNumber),
      rows: rows.filter(r => r.value || r.changed)
    }
  } catch {
    return null
  }
})

/**
 * A SATO printer entry's card, same pattern as UPS: the register is standalone with a hard
 * delete, so model/serial/PIC/location live in the entry. Maintenance is part of that identity
 * since the checklist flow landed on the update endpoint - an entry whose maintenance keys moved
 * is a maintenance recording, and the card says so instead of reading like a plain edit.
 * Entries written before maintenance was tracked simply lack those keys and fall back to the
 * identity rows.
 */
const SATO_PRINTER_ACTIONS = ['sato_printer_create', 'sato_printer_update', 'sato_printer_delete']
const isSatoPrinterAction = computed(() => SATO_PRINTER_ACTIONS.includes(detailTarget.value?.action ?? ''))

const satoUnit = computed(() => {
  const raw = detailTarget.value?.detailsJson
  if (!raw) return null
  try {
    const d = JSON.parse(raw)
    if (!d || typeof d !== 'object') return null
    const str = (v: unknown) => (typeof v === 'string' && v.trim() ? v.trim() : '')
    const changed = Array.isArray(d.changed) ? d.changed.map((c: unknown) => String(c)) : []
    const maintKeys = ['lastMaintenanceDate', 'nextMaintenanceDate', 'maintenanceChecklistJson']
    const maintenanceChanged = changed.some(k => maintKeys.includes(k))
    let tasksDone: number | null = null
    if (typeof d.maintenanceTasksDone === 'number') tasksDone = d.maintenanceTasksDone
    else if (typeof d.maintenanceChecklistJson === 'string' && d.maintenanceChecklistJson.trim()) {
      try {
        const ids = JSON.parse(d.maintenanceChecklistJson)
        if (Array.isArray(ids)) tasksDone = ids.filter(v => typeof v === 'number').length
      } catch { tasksDone = null }
    }
    const stamp = (v: unknown) => { const s = str(v); return s ? dateTime(s) : '' }
    const rows: UpsRow[] = [
      { label: 'Model', value: str(d.model), changed: changed.includes('model') },
      { label: 'Serial number', value: str(d.serialNumber), changed: changed.includes('serialNumber') },
      { label: 'Location', value: str(d.location), changed: changed.includes('location') },
      { label: 'PIC', value: str(d.pic), changed: changed.includes('pic') },
      { label: 'Last maintenance', value: stamp(d.lastMaintenanceDate), changed: changed.includes('lastMaintenanceDate') },
      { label: 'Next maintenance', value: stamp(d.nextMaintenanceDate), changed: changed.includes('nextMaintenanceDate') },
      {
        label: 'Checklist tasks',
        value: tasksDone !== null ? `${tasksDone} of 6 tasks done` : '',
        changed: changed.includes('maintenanceChecklistJson')
      }
    ]
    return {
      model: str(d.model),
      serialNumber: str(d.serialNumber),
      rows: rows.filter(r => r.value || r.changed),
      maintenanceChanged,
      maintenanceCleared: tasksDone === 0 && (changed.includes('maintenanceChecklistJson') || changed.includes('lastMaintenanceDate'))
    }
  } catch {
    return null
  }
})

const satoMeta = computed(() => {
  switch (detailTarget.value?.action) {
    case 'sato_printer_create':
      return { icon: 'i-lucide-printer', tile: 'bg-primary/10 text-primary ring-primary/25', badge: 'Added', badgeCls: 'bg-primary/10 text-primary ring-primary/20' }
    case 'sato_printer_update':
      // A maintenance recording is the event the reader is actually looking for in this trail,
      // so it badges as maintenance rather than as a generic update.
      return satoUnit.value?.maintenanceChanged
        ? { icon: 'i-lucide-printer', tile: 'bg-primary/10 text-primary ring-primary/25', badge: satoUnit.value.maintenanceCleared ? 'Maintenance cleared' : 'Maintenance recorded', badgeCls: 'bg-primary/10 text-primary ring-primary/20' }
        : { icon: 'i-lucide-printer', tile: 'bg-info/10 text-info ring-info/25', badge: 'Updated', badgeCls: 'bg-info/10 text-info ring-info/20' }
    default:
      return { icon: 'i-lucide-printer', tile: 'bg-error/10 text-error ring-error/20', badge: 'Removed', badgeCls: 'bg-error/10 text-error ring-error/20' }
  }
})

/** Dates come back ISO from the API; the table shows relative time, the dialog shows real time. */
function dateTime(iso: string | null): string {
  if (!iso) return '—'
  const d = new Date(iso)
  return Number.isNaN(d.getTime()) ? iso : d.toLocaleString('en-GB', { day: '2-digit', month: 'short', year: 'numeric', hour: '2-digit', minute: '2-digit', second: '2-digit' })
}

/**
 * The card answers one question - "which PC was this?" - so it shows five fields, not the whole
 * record. Entities that own none of these (a UPS, a rack) fall back to the full field list rather
 * than opening onto an empty card.
 */
const KEY_FIELDS = ['staff_name', 'computer_model', 'computer_sn', 'lokasi', 'remark2']

/**
 * An update lists ONLY the fields that changed - that is the whole question an update entry asks,
 * and padding it with untouched fields buries the answer. Create and delete keep the shortlist,
 * because there is no change to narrow down to.
 */
const recordFields = computed<AuditFieldDto[]>(() => {
  const all = record.value?.fields ?? []
  if (detailTarget.value?.action === 'record_update') {
    // An empty list means the save changed nothing - show that, not the whole record.
    if (!changedFieldNames.value.length) return []
    const touched = all.filter(f => changedFieldNames.value.includes(f.name))
    if (touched.length) return touched
  }
  const picked = KEY_FIELDS
    .map(name => all.find(f => f.name === name))
    .filter((f): f is DeletedFieldDto => Boolean(f))
  return picked.length ? picked : all
})

/**
 * Which fields an update touched, taken from the entry's own DetailsJson (`{ fields: [...] }`).
 * The trail stores the NAMES, so this is a fact about the change rather than a guess - and it is
 * what separates an update card from a create card, which otherwise looks identical.
 */
const changedFieldNames = computed<string[]>(() => {
  if (detailTarget.value?.action !== 'record_update') return []
  const raw = detailTarget.value.detailsJson
  if (!raw) return []
  try {
    const parsed = JSON.parse(raw)
    return Array.isArray(parsed?.fields) ? parsed.fields.map((f: unknown) => String(f)) : []
  } catch {
    return []
  }
})

/** FieldType 4 = Date, 5 = Boolean - the two that are not already display strings. */
function fieldValue(f: { type: number, value: string | null }): string {
  if (f.value === null || f.value === '') return '—'
  if (f.type === 4) return dateTime(f.value)
  if (f.type === 5) return f.value === 'true' ? 'Yes' : 'No'
  // Signature fields are stored as data URLs. Dumping one into the card fills the dialog with
  // base64 and pushes the real fields out of sight, so it is named instead of printed.
  if (/^data:[^;]+;base64,/i.test(f.value)) return 'Embedded image'
  return f.value.length > 200 ? `${f.value.slice(0, 197)}…` : f.value
}

/**
 * camelCase / snake_case API key -> a label a person reads ("sourceEntityId" -> "Source entity id",
 * "staff_name" -> "Staff name"). Acronyms the registers use are upper-cased so "gid" does not come
 * back as "Gid" and "os_arch" not as "Os arch".
 */
const ACRONYMS = new Set(['gid', 'os', 'sn', 'ip', 'id', 'url', 'ap', 'ups', 'cctv', 'noa', 'pc', 'uuid', 'api', 'json', 'sn', 'mac', 'vlan'])

function humanizeKey(key: string): string {
  const spaced = key.replace(/([a-z0-9])([A-Z])/g, '$1 $2').replace(/[_-]+/g, ' ').trim()
  if (!spaced) return key
  const words = spaced.toLowerCase().split(/\s+/)
  return words
    .map((w, i) => (ACRONYMS.has(w) ? w.toUpperCase() : i === 0 ? w.charAt(0).toUpperCase() + w.slice(1) : w))
    .join(' ')
}

type DetailRow = { key: string, depth: number, kind: 'text' | 'chips' | 'bool' | 'group', values: string[], parent?: string }

function flattenDetails(raw: string | null): DetailRow[] {
  if (!raw) return []
  let parsed: any
  try {
    parsed = JSON.parse(raw)
  } catch {
    return [{ key: 'Raw', depth: 0, kind: 'text', values: [raw] }]
  }
  if (parsed === null || typeof parsed !== 'object') return [{ key: 'Value', depth: 0, kind: 'text', values: [String(parsed)] }]
  if (Array.isArray(parsed)) parsed = { items: parsed }

  const out: DetailRow[] = []
  const walk = (obj: Record<string, any>, depth: number, parentKey?: string) => {
    for (const [k, v] of Object.entries(obj)) {
      const key = humanizeKey(k)
      // The parent's label, so a child can read "Changed" instead of a bare "Yes".
      const parent = parentKey
      if (v === null || v === undefined) out.push({ key, depth, kind: 'text', values: ['—'], parent })
      // A list of field names reads as the raw keys it is - "staff_name gid os_arch" - so each entry
      // goes through the same humaniser as the keys do.
      else if (Array.isArray(v)) out.push({ key, depth, kind: v.length ? 'chips' : 'text', values: v.map(x => (x !== null && typeof x === 'object' ? JSON.stringify(x) : humanizeKey(String(x)))), parent })
      else if (typeof v === 'object') {
        // A group's own line says how many keys are inside it, so the shape of the payload is
        // readable before the reader gets to the children.
        const childCount = Object.keys(v as Record<string, any>).length
        out.push({ key, depth, kind: 'group', values: [`${childCount} ${childCount === 1 ? 'key' : 'keys'}`], parent })
        walk(v as Record<string, any>, depth + 1, key)
      } else if (typeof v === 'boolean') out.push({ key, depth, kind: 'bool', values: [v ? 'Yes' : 'No'], parent })
      else out.push({ key, depth, kind: 'text', values: [String(v)], parent })
    }
  }
  walk(parsed, 0)
  return out
}

const detailRows = computed(() => flattenDetails(detailTarget.value?.detailsJson ?? null))

/** Full local timestamp with seconds - the table only ever shows a relative time. */
function fullStamp(iso: string): string {
  const d = new Date(iso)
  if (Number.isNaN(d.getTime())) return String(iso)
  return d.toLocaleString('en-GB', { day: '2-digit', month: 'short', year: 'numeric', hour: '2-digit', minute: '2-digit', second: '2-digit' })
}

async function copyDetailJson() {
  // On a delete entry the useful payload is the record that was on screen, not the empty
  // DetailsJson - copying nothing there would make the button a lie.
  const raw = record.value
    ? JSON.stringify({ record: record.value.entity, id: record.value.id, action: detailTarget.value?.action, fields: Object.fromEntries(record.value.fields.map(f => [f.name, f.value])) }, null, 2)
    : detailTarget.value?.detailsJson
  if (!raw) return
  let copied = false
  try {
    await navigator.clipboard.writeText(raw)
    copied = true
  } catch {
    // The office server is plain http, where the async clipboard is unavailable - the textarea
    // trick still works there, and its return value says whether it really copied.
    const area = document.createElement('textarea')
    area.value = raw
    area.style.position = 'fixed'
    area.style.opacity = '0'
    document.body.appendChild(area)
    area.select()
    copied = document.execCommand('copy')
    area.remove()
  }
  // Only claim it worked when it did - a "copied" toast over an empty clipboard is worse than
  // saying so and letting the admin select the text by hand.
  toast.add(copied
    ? { title: 'Event details copied as JSON', color: 'primary' }
    : { title: 'Could not copy - select the details by hand', color: 'error' })
}

/**
 * Relative time for the recency column, absolute date on hover.
 *
 * Audit reading is overwhelmingly "what happened just now / just before lunch", so the
 * primary label is relative and the exact timestamp stays available rather than being the
 * only thing shown. `title` carries the full local date-time.
 */
function relTime(iso: string): string {
  const then = new Date(iso).getTime()
  if (Number.isNaN(then)) return String(iso)
  const secs = Math.round((Date.now() - then) / 1000)
  if (secs < 10) return 'just now'
  if (secs < 60) return `${secs}s ago`
  const mins = Math.round(secs / 60)
  if (mins < 60) return `${mins}m ago`
  const hours = Math.round(mins / 60)
  if (hours < 24) return `${hours}h ago`
  const days = Math.round(hours / 24)
  return days < 7 ? `${days}d ago` : new Date(iso).toLocaleDateString('en-GB', { day: '2-digit', month: 'short', year: 'numeric' })
}

function fullTime(iso: string): string {
  const d = new Date(iso)
  if (Number.isNaN(d.getTime())) return String(iso)
  return d.toLocaleString('en-GB', { day: '2-digit', month: 'short', year: 'numeric', hour: '2-digit', minute: '2-digit', second: '2-digit' })
}

function clockTime(iso: string): string {
  const d = new Date(iso)
  if (Number.isNaN(d.getTime())) return ''
  return d.toLocaleTimeString('en-GB', { hour: '2-digit', minute: '2-digit', second: '2-digit' })
}

/**
 * Calendar date for the DATE column, separate from the clock in the TIME column.
 *
 * HIRO asked for a date column: the previous single Time column showed only a relative
 * label plus HH:MM:SS, so an event from last month read "3d ago" with no date on it and a
 * row could only be placed in time by hovering. Splitting the two makes the date sortable
 * by eye and keeps the relative label as the fast "what just happened" read.
 *
 * Uses LOCAL formatting, because the operator's question is "which day was that", and the
 * server stores UTC. A UTC-formatted date would show the wrong day for any event logged
 * in the evening in WIB.
 */
function dayLabel(iso: string): string {
  const d = new Date(iso)
  if (Number.isNaN(d.getTime())) return String(iso)
  return d.toLocaleDateString('en-GB', { day: '2-digit', month: 'short', year: 'numeric' })
}

function initialsOf(username: string): string {
  const parts = (username || '').trim().split(/[\s._-]+/).filter(Boolean)
  if (!parts.length) return '?'
  if (parts.length === 1) return parts[0].slice(0, 2).toUpperCase()
  return (parts[0][0] + parts[parts.length - 1][0]).toUpperCase()
}

/**
 * Date-range bounds for the server query.
 *
 * `to` is EXCLUSIVE and is built from the END of the chosen day, because the server treats
 * it as an upper bound (`CreatedAt < to`). Sending midnight-of-that-day would silently drop
 * every event logged during that day - the filter would look like it works while hiding the
 * rows the user most likely wants to see.
 *
 * Sent as local Date objects; the controller converts to UTC. Building them here rather than
 * in the API keeps "today" meaning the operator's today.
 */
const rangeBounds = computed(() => {
  const now = new Date()
  const startOfDay = (d: Date) => new Date(d.getFullYear(), d.getMonth(), d.getDate())
  switch (rangeFilter.value) {
    case 'today':
      return { from: startOfDay(now).toISOString(), to: undefined }
    case 'week': {
      const from = startOfDay(now)
      from.setDate(from.getDate() - 6)
      return { from: from.toISOString(), to: undefined }
    }
    case 'month': {
      const from = new Date(now.getFullYear(), now.getMonth(), 1)
      return { from: from.toISOString(), to: undefined }
    }
    default:
      return { from: undefined, to: undefined }
  }
})

const pageCount = computed(() => Math.max(1, Math.ceil(total.value / pageSize.value)))

const anyFilterActive = computed(() =>
  !!(search.value.trim() || actionFilter.value || actorFilter.value || rangeFilter.value !== 'all'))

/**
 * The action chips live in a popover anchored to the activity button in the toolbar row,
 * closed by default and overlaying (never reflowing) the table. The button itself states
 * the current activity filter (or "All activity"). Selecting a chip never closes the
 * popover - the reader is usually comparing neighbours.
 */
const showActionChips = ref(false)
function onChipsKeydown(e: KeyboardEvent) {
  if (e.key === 'Escape') showActionChips.value = false
  // "/" focuses the search box from anywhere on the page (unless already typing somewhere).
  const t = e.target as HTMLElement | null
  if (
    e.key === '/' && t
    && !(t instanceof HTMLInputElement)
    && !(t instanceof HTMLTextAreaElement)
    && !(t instanceof HTMLSelectElement)
    && !t.isContentEditable
  ) {
    e.preventDefault()
    document.getElementById('audit-search')?.focus()
  }
}
onMounted(() => document.addEventListener('keydown', onChipsKeydown))
onBeforeUnmount(() => { document.removeEventListener('keydown', onChipsKeydown); if (statsTween) cancelAnimationFrame(statsTween) })
const ACTION_GROUPS = [...new Set(ACTIONS.map(a => a.group))]
function actionsInGroup(g: string) {
  return ACTIONS.filter(a => a.group === g)
}

/** Server-side filtering: the trail grows without bound, so the client cannot hold it all. */
async function load() {
  if (!isAdmin.value) return
  loading.value = true
  try {
    const b = rangeBounds.value
    const res = await apiListAudit({
      page: page.value,
      pageSize: pageSize.value,
      search: search.value.trim() || undefined,
      action: actionFilter.value,
      username: actorFilter.value,
      from: b.from,
      to: b.to
    })
    rows.value = res.items
    total.value = res.total
    stats.value = res.stats
  } catch (e: any) {
    toast.add({ title: 'Could not load the audit trail', description: e?.data?.message || e?.message, color: 'error' })
  } finally {
    loading.value = false
    if (!firstLoadDone.value) setTimeout(() => { firstLoadDone.value = true }, 350)
  }
}

// Any filter change resets to page 1: staying on page 4 of a result set that now has one page
// is the classic way a filter looks like it silently returned nothing.
//
// `search` is NOT in this list on purpose - see onSearchInput below. It is owned by the
// debounced handler, and a watcher on it would fire per keystroke and defeat the debounce.
watch([actionFilter, actorFilter, rangeFilter, pageSize], () => { page.value = 1; load() })
watch(page, load)

/**
 * Search input handler.
 *
 * THE BUG THIS FIXES: the input was bound with `:value="search"` and read through this
 * handler, but the handler never WROTE `search.value` - it only fired the debounced reload.
 * So typing updated nothing: the bound value was re-applied on every re-render and the field
 * either stayed empty or reverted, and the query never carried the term. A one-way binding
 * with no writer is not a search box.
 *
 * `search` is therefore deliberately NOT in the watcher below. It used to be, which also
 * cancelled out the debounce: the watcher fires on every keystroke regardless, so the 280ms
 * timer just queued a second identical request. One path owns the term - this handler - and
 * the watcher owns only the selects.
 */
let searchTimer: ReturnType<typeof setTimeout> | undefined
onBeforeUnmount(() => clearTimeout(searchTimer))
function onSearchInput(e: Event) {
  search.value = (e.target as HTMLInputElement).value
  clearTimeout(searchTimer)
  searchTimer = setTimeout(() => { page.value = 1; load() }, 280)
}

/**
 * Clear every filter and reload.
 *
 * The explicit `load()` is required, not redundant. `search` is deliberately absent from the
 * filter watcher (it is debounced, see onSearchInput), so clearing it there fires no watcher
 * at all: measured, the button emptied the input and left the table showing the previous
 * zero-result search with "Showing 0 of 0 events". Resetting a ref is not the same thing as
 * asking for a reload.
 */
function clearFilters() {
  search.value = ''
  actionFilter.value = undefined
  actorFilter.value = undefined
  rangeFilter.value = 'all'
  page.value = 1
  load()
}

onMounted(() => {
  if (isAdmin.value) load()
})
</script>

<template>
  <!-- `flex min-h-0 flex-col` on the panel body and `flex min-h-0 flex-col` on the content
         wrapper are what let the table fill the leftover height. The vendor body is
         `flex flex-col gap-4 sm:gap-6 flex-1 overflow-y-auto`, so without `min-h-0` this
         chain cannot shrink below its content and the BODY keeps its own scrollbar - which
         is what produced the page-level scroll HIRO reported. -->
  <UDashboardPanel :ui="{ body: 'audit-panel-body flex min-h-0 flex-col [scrollbar-gutter:stable]' }">
    <template #header>
      <!-- PageHeader carries the sidebar collapse control in the navbar's #leading slot,
           exactly as the Nuxt dashboard template does on every page. -->
      <PageHeader title="Log Audit" />
    </template>

    <template #body>
      <div class="flex min-h-0 flex-1 flex-col gap-3">
        <!-- Non-Admins get the shared RestrictedAccess panel: what the page holds, the role that
             blocked them, and two ways forward. Was a bare warning UAlert. -->
        <RestrictedAccess
          v-if="!isAdmin"
          title="Log Audit"
          description="Only an Admin can view the activity trail. Ask an Admin to grant your account access."
          :features="[
            { icon: 'i-lucide-scroll-text', label: 'Every sign-in attempt, successful or not' },
            { icon: 'i-lucide-trash-2', label: 'Deletions with the record that was removed' },
            { icon: 'i-lucide-search', label: 'Filter by actor, action or date range' }
          ]"
        />

        <template v-else>
          <!-- The four aggregate figures used to sit in their own strip above the card. They now
               live INSIDE the toolbar row (after the selects), so the page has exactly one
               chrome row above the table. Values still come from the server's aggregate over
               the FILTERED set; the pager states that explicitly now. -->

          <!-- Register card. Same block shape as the other two logbooks: rounded-lg border
               bg-elevated p-4, so the three pages read as one application.
               `flex min-h-0 flex-1 flex-col` is the middle link of the height chain: the
               panel body flexes, this card takes the leftover, and the table inside takes
               what is left after the header and pager. Without `min-h-0` on each link the
               card refuses to shrink and pushes the whole page past the viewport. -->
          <div class="flex min-h-0 flex-1 flex-col rounded-lg border border-default bg-elevated px-4 py-3">
            <!-- One toolbar row carries the title and every everyday filter (search, range,
                 user, refresh), so the table starts at a fixed, predictable offset instead of
                 below a title row PLUS a separate filter row. The action chips - the legend
                 for the table icons - live in the popover anchored to the activity button in
                 this same row, and the aggregate figures sit inline here too. -->
            <div class="relative px-1 pt-3">
              <div>
                <div class="flex flex-wrap items-center justify-between gap-x-4 gap-y-1 text-[10px] font-semibold tracking-[0.24em] text-primary">
                  <span>SYS.LOG // ACTIVITY TRAIL</span>
                  <span class="text-dimmed">NEWEST FIRST · READ-ONLY · {{ tzLabel }}</span>
                </div>
                <div class="mt-2.5 border-t border-dashed border-[rgb(128,128,128,0.3)]"></div>
                <div class="mt-3.5 flex flex-wrap items-center gap-3.5">
                  <span class="text-[15px] font-bold text-primary" aria-hidden="true">&gt;</span>


              <div class="relative min-w-[200px] flex-1">
                <input
                  id="audit-search"
                  :value="search"
                  type="search"
                  placeholder="Search summary, target or user…"
                  class="h-9 w-full border-b border-[rgb(128,128,128,0.35)] bg-transparent pl-1 pr-8 text-[13px] text-default outline-none transition-colors placeholder:text-dimmed focus:border-primary"
                  @input="onSearchInput"
                >
                <kbd class="pointer-events-none absolute right-0 top-1/2 hidden -translate-y-1/2 items-center rounded border border-default bg-elevated px-1.5 py-0.5 text-[10px] font-semibold text-dimmed lg:flex">/</kbd>
              </div>

              <div class="flex w-[290px] shrink-0 overflow-hidden rounded-[4px] border border-[rgb(128,128,128,0.35)]" role="group" aria-label="Date range">
                <button
                  v-for="opt in [{ v: 'all', l: 'All time' }, { v: 'today', l: 'Today' }, { v: 'week', l: '7 days' }, { v: 'month', l: 'Month' }]"
                  :key="opt.v"
                  type="button"
                  :aria-pressed="rangeFilter === opt.v"
                  class="flex-1 whitespace-nowrap border-r border-[rgb(128,128,128,0.35)] px-3 py-[7px] text-[10.5px] font-semibold tracking-[0.12em] transition-colors last:border-r-0"
                  :class="rangeFilter === opt.v ? 'bg-primary font-bold text-[#04150c]' : 'text-dimmed hover:text-default'"
                  @click="rangeFilter = opt.v as 'all'"
                >{{ opt.l.toUpperCase() }}</button>
              </div>

              <select
                :value="actorFilter"
                class="h-[34px] w-40 shrink-0 rounded-[4px] border border-[rgb(128,128,128,0.35)] bg-transparent px-2.5 text-[11.5px] text-default outline-none transition-colors focus:border-primary"
                @change="actorFilter = ($event.target as HTMLSelectElement).value || undefined"
              >
                <option value="">All users</option>
                <option v-for="a in stats?.actors ?? []" :key="a.username" :value="a.username">
                  {{ a.username }} ({{ a.count }})
                </option>
              </select>

              <!-- Activity filter. The button states the current filter (or All activity) and
                   opens the grouped chips as an OVERLAY popover anchored to it: opening the
                   legend no longer pushes the table down, and the table keeps its height
                   whether the panel is open or shut. A transparent backdrop + Escape close it;
                   selecting a chip never closes it (comparing neighbours is the point). -->
              <div class="relative flex w-[252px] shrink-0 items-center">
                <div class="flex w-full items-center gap-1.5">
                  <button
                    type="button"
                    class="audit-chip audit-act-btn min-w-0 flex-1 justify-center"
                    :class="actionFilter && 'audit-act-on'"
                    :aria-expanded="showActionChips"
                    @click="showActionChips = !showActionChips"
                  >
                    <UIcon :name="actionFilter ? actionMeta(actionFilter).icon : 'i-lucide-filter'" class="size-3.5 shrink-0" />
                    <span class="min-w-0 truncate">{{ actionFilter ? actionMeta(actionFilter).label : 'All activity' }}</span>
                    <UIcon name="i-lucide-chevron-down" class="size-3.5 shrink-0 transition-transform duration-200" :class="showActionChips && 'rotate-180'" />
                  </button>
                  <button
                    type="button"
                    class="grid size-6 shrink-0 place-items-center rounded-full text-muted transition-colors hover:text-default"
                    :class="!actionFilter && 'invisible'"
                    :disabled="!actionFilter"
                    :aria-label="actionFilter ? `Clear the ${actionMeta(actionFilter).label} filter` : 'Clear activity filter'"
                    :title="actionFilter ? `Clear the ${actionMeta(actionFilter).label} filter` : 'Clear activity filter'"
                    @click="actionFilter = undefined"
                  >
                    <UIcon name="i-lucide-x" class="size-3.5" />
                  </button>
                </div>
              </div>
                <UButton
                  icon="i-lucide-refresh-cw"
                  color="neutral"
                  variant="ghost"
                  size="sm"
                  aria-label="Refresh"
                  title="Refresh"
                  :loading="loading"
                  class="shrink-0"
                  @click="load"
                />
              </div>

              <div v-if="showActionChips" class="fixed inset-0 z-20" aria-hidden="true" @click="showActionChips = false"></div>
              <div
                v-if="showActionChips"
                class="audit-chips-pop absolute left-0 right-0 top-full z-30 mt-2 max-h-[min(60vh,520px)] overflow-y-auto rounded-xl border border-default bg-elevated p-3 shadow-xl ring-1 ring-default"
                role="dialog"
                aria-label="Filter by action"
              >
                <div class="mb-2 flex items-center justify-between gap-3">
                  <p class="text-xs font-semibold text-default">Filter by action</p>
                  <button
                    type="button"
                    class="grid size-6 shrink-0 place-items-center rounded-full text-muted transition hover:bg-white/10 hover:text-default"
                    aria-label="Close action filter"
                    @click="showActionChips = false"
                  >
                    <UIcon name="i-lucide-x" class="size-3.5" />
                  </button>
                </div>
                <div class="space-y-3">
                      <button
                        type="button"
                        class="flex w-full items-center gap-2.5 rounded-lg border px-2.5 py-2 text-left transition-colors"
                        :class="!actionFilter ? 'border-primary/40 bg-primary/10 text-primary' : 'border-default bg-elevated text-muted hover:text-default'"
                        :aria-pressed="!actionFilter"
                        @click="actionFilter = undefined"
                      >
                        <span :class="['grid size-7 shrink-0 place-items-center rounded-md transition-colors duration-150', !actionFilter ? 'bg-primary text-white' : 'bg-primary/10 text-primary']">
                          <UIcon name="i-lucide-layout-grid" class="size-4" />
                        </span>
                        <span class="min-w-0 flex-1">
                          <span class="block truncate text-[12.5px] font-semibold">All activity</span>
                          <span class="block truncate text-[10.5px] font-normal opacity-80">Scope · every action across all registers</span>
                        </span>
                        <UIcon v-if="!actionFilter" name="i-lucide-check" class="size-4 shrink-0" />
                      </button>
                    <div class="grid grid-cols-1 gap-x-8 gap-y-3 sm:grid-cols-2">
                    <div v-for="g in ACTION_GROUPS" :key="g">
                      <span class="mb-1.5 block text-[10px] font-semibold uppercase tracking-wider text-dimmed">{{ g }}</span>
                      <div class="flex flex-wrap items-center gap-1.5">
                      <button
                        v-for="(a, ai) in actionsInGroup(g)"
                        :key="a.value"
                        type="button"
                        class="audit-chip audit-chip-in"
                        :style="{ animationDelay: `${ai * 10}ms` }"
                        :class="[actionFilter === a.value ? 'border-primary/40 bg-primary/10 text-primary' : 'border-default bg-default text-muted hover:text-default', actionFilter === a.value && 'audit-chip-on']"
                        @click="actionFilter = actionFilter === a.value ? undefined : a.value"
                      >
                        <UIcon :name="a.icon" class="size-3.5" />
                        {{ a.label }}
                      </button>
                      </div>
                    </div>
                  </div>
                  </div>
                  <p class="mt-3 border-t border-default pt-2 text-[10px] text-dimmed">
                    Click outside or press Esc to close · Selecting a chip keeps this open so neighbours stay comparable
                  </p>
                </div>

              <div class="mt-3.5 flex gap-2" title="Counts cover the filtered set">
                <div
                  v-for="card in [
                    { key: 'total', label: 'Events shown', value: displayStats.total, tone: 'text-primary', glow: 'bg-primary/10', anim: 'audit-stat-icon-enter' },
                    { key: 'logins', label: 'Sign-in attempts', value: displayStats.logins, tone: 'text-info', glow: 'bg-info/10', anim: 'audit-stat-icon-enter' },
                    { key: 'deletes', label: 'Deletions', value: displayStats.deletes, tone: 'text-error', glow: 'bg-error/10', anim: 'audit-stat-icon-delete' },
                    { key: 'failed', label: 'Failed attempts', value: displayStats.failed, tone: 'text-error', glow: 'bg-error/10', anim: 'audit-stat-icon-alert' }
                  ]"
                  :key="card.key"
                  class="audit-stat-cell flex min-w-0 flex-1 items-center gap-2.5 rounded-[6px] border border-[rgb(128,128,128,0.25)] bg-[rgb(128,128,128,0.04)] px-3 py-2"
                >
                  <span :class="['grid size-8 shrink-0 place-items-center rounded-lg', card.glow, card.tone]">
                    <span :class="['audit-stat-icon', card.anim]"><AuditStatIcon :kind="card.key" /></span>
                  </span>
                  <span class="min-w-0">
                    <p class="truncate text-[16px] font-bold leading-none tabular-nums" :class="card.tone">{{ card.value.toLocaleString() }}</p>
                    <p class="mt-1 truncate text-[9px] font-semibold uppercase tracking-[0.18em] text-dimmed">{{ card.label }}</p>
                  </span>
                </div>
              </div>

              <div class="mt-1.5 flex h-4 items-center justify-end">
                <!-- Always mounted (invisible when no filter is active) in a reserved-height
                     line, so appearing/disappearing never moves anything. -->
                <UButton
                  label="Clear filters"
                  icon="i-lucide-x"
                  color="neutral"
                  variant="ghost"
                  size="sm"
                  :class="!anyFilterActive && 'invisible'"
                  :disabled="!anyFilterActive"
                  @click="clearFilters"
                />
              </div>
              </div>
            </div>

            <!-- Table. `table-fixed` + <colgroup> rather than percentage widths on <th>: percentage
                 widths are only hints, so at the office's 1920px the columns drift apart from
                 what the declaration intended.

                 Column widths were REBALANCED after a screenshot review: TARGET was fixed at
                 150px and ellipsised to "Handover Log Bo..." while the DETAIL column held 991px
                 of mostly empty space. A truncated column sitting next to a void reads as a bug.
                 The last column now flexes and TARGET is wide enough for the longest real
                 target name ("Handover Log Book", "CCTV Access Request Log").

                 HEIGHT: the table fills the viewport instead of being capped at 62vh, which
                 left the page scrolling twice - the panel body AND this table. Measured at
                 1920x1080: content 1002px inside a 1016px panel body, i.e. 34px over, so
                 the body grew a scrollbar of its own. `flex-1 min-h-0` on this wrapper plus
                 the same pair on the register card and its body wrapper makes the table take
                 exactly the leftover height, so only the table scrolls. `min-h-0` is required:
                 a flex item defaults to min-height:auto and would refuse to shrink below its
                 content instead of yielding the space.

                 Per-instance `:ui` on this page's own UDashboardPanel, NOT a theme override:
                 the same trick was rejected earlier for putting a scrollbar on three pages
                 that never had the bug. -->
            <div class="logbook-scroll audit-table mt-3 min-h-0 flex-1 overflow-auto rounded-lg border border-default">
              <table class="w-full min-w-[1180px] table-fixed">
                <colgroup>
                  <col class="w-[118px]">
                  <col class="w-[104px]">
                  <col class="w-[164px]">
                  <col class="w-[182px]">
                  <col class="w-[236px]">
                  <col class="w-[84px]">
                  <col>
                </colgroup>
                <thead class="sticky top-0 z-10 bg-elevated/95 backdrop-blur">
                  <tr class="border-b border-default">
                    <th class="px-3 py-2.5 text-left text-xs font-semibold uppercase tracking-wide text-dimmed">Date</th>
                    <th class="px-3 py-2.5 text-left text-xs font-semibold uppercase tracking-wide text-dimmed">Time</th>
                    <th class="px-3 py-2.5 text-left text-xs font-semibold uppercase tracking-wide text-dimmed">User</th>
                    <th class="px-3 py-2.5 text-left text-xs font-semibold uppercase tracking-wide text-dimmed">Action</th>
                    <th class="px-3 py-2.5 text-left text-xs font-semibold uppercase tracking-wide text-dimmed">Target</th>
                    <th class="px-3 py-2.5 text-left text-xs font-semibold uppercase tracking-wide text-dimmed">Source</th>
                    <th class="px-3 py-2.5 text-left text-xs font-semibold uppercase tracking-wide text-dimmed">Detail</th>
                  </tr>
                </thead>

                <tbody>
                  <!-- `v-for` over a wrapper <tr> so the per-row enter animation lives on a
                       real element. Keyed by id: the trail is append-only and ordered by time,
                       so Vue can reuse rows across a refresh and the animation would otherwise
                       replay on rows that did not change. -->
                  <tr v-for="row in rows" :key="row.id" :class="['audit-row border-b border-default/60 last:border-0 hover:bg-elevated/50', !firstLoadDone && 'audit-row-in']">
                    <td class="px-3 py-2.5">
                      <!-- Local calendar date, independent of the clock column beside it. -->
                      <span class="block truncate text-sm tabular-nums text-default" :title="fullTime(row.createdAt)">
                        {{ dayLabel(row.createdAt) }}
                      </span>
                    </td>

                    <td class="px-3 py-2.5">
                      <span class="block text-sm font-medium tabular-nums text-default" :title="fullTime(row.createdAt)">
                        {{ relTime(row.createdAt) }}
                      </span>
                      <span class="block text-xs tabular-nums text-dimmed">{{ clockTime(row.createdAt) }}</span>
                    </td>

                    <td class="px-3 py-2.5">
                      <div class="flex items-center gap-2">
                        <span class="grid size-7 shrink-0 place-items-center rounded-full bg-elevated text-xs font-semibold text-muted ring-1 ring-inset ring-default">
                          {{ initialsOf(row.username) }}
                        </span>
                        <span class="truncate text-sm text-default" :title="row.username">{{ row.username }}</span>
                      </div>
                    </td>

                    <td class="px-3 py-2.5">
                      <!-- icon + word, never the icon alone: colour must not be the only
                           carrier of the meaning. A failed row keeps its OWN action's icon
                           and names the action, with the red state carried by the small
                           "Rejected" tag — previously it swapped the icon for a generic cross,
                           which lost WHICH action had been rejected. -->
                      <span :class="['audit-action inline-flex items-center gap-1.5 text-sm font-medium', actionMeta(row.action).tone, !row.success && 'text-error']"
                            :data-action="row.action" :style="{ '--audit-action-delay': `${-(row.id % 11) * 0.47}s` }">
                        <UIcon :name="actionMeta(row.action).icon" class="audit-action-icon size-4 shrink-0" />
                        <span class="truncate">{{ actionMeta(row.action).label }}</span>
                        <span v-if="!row.success" class="shrink-0 rounded bg-error/15 px-1 py-px text-[10px] font-semibold uppercase tracking-wide text-error">
                          Rejected
                        </span>
                      </span>
                    </td>

                    <td class="px-3 py-2.5">
                      <span class="block truncate text-sm text-default" :title="row.target">{{ row.target }}</span>
                      <span v-if="row.targetId" class="block truncate text-xs tabular-nums text-dimmed">#{{ row.targetId }}</span>
                    </td>

                    <!-- Source IP. Informative for an audit trail and, on this deployment,
                         always "::1"/"127.0.0.1" in dev because the API and the browser are on
                         the same machine - the column earns its place on the office server,
                         where it shows the requesting workstation. -->
                    <td class="px-3 py-2.5">
                      <span class="block truncate text-xs tabular-nums text-muted" :title="row.ipAddress || 'not recorded'">
                        {{ row.ipAddress || '—' }}
                      </span>
                    </td>

                    <td class="px-3 py-2.5">
                      <!-- The summary stays the at-a-glance line; View opens the structure behind it
                           (which fields, which roles, which records), because a truncated sentence
                           is not enough to answer "what exactly did this change". -->
                      <div class="flex items-center gap-2">
                        <span class="min-w-0 flex-1 truncate text-sm text-muted" :title="row.summary">{{ row.summary }}</span>
                        <button
                          type="button"
                          class="inline-flex shrink-0 items-center gap-1 rounded-md px-1.5 py-0.5 text-[11px] font-medium text-dimmed ring-1 ring-inset ring-default transition-colors hover:bg-primary/10 hover:text-primary hover:ring-primary/30 focus-visible:outline-2 focus-visible:outline-primary"
                          :aria-label="`View details of event ${row.id}`"
                          @click="openDetail(row)"
                        >
                          <UIcon name="i-lucide-eye" class="size-3.5" />
                          View
                        </button>
                      </div>
                    </td>
                  </tr>

                  <tr v-if="!loading && !rows.length">
                    <td colspan="7" class="px-3 py-14 text-center">
                      <UIcon name="i-lucide-inbox" class="mx-auto size-8 text-dimmed" />
                      <p class="mt-3 text-sm font-medium text-default">
                        {{ anyFilterActive ? 'No activity matches these filters' : 'No activity recorded yet' }}
                      </p>
                      <p class="mt-1 text-sm text-muted">
                        {{ anyFilterActive ? 'Try widening the date range or clearing the filters.' : 'Actions appear here as soon as users start working.' }}
                      </p>
                    </td>
                  </tr>
                </tbody>
              </table>

              <!-- Skeleton rows, so a slow query does not collapse the table to a single
                   "no rows" line and then pop back into shape. -->
              <div v-if="loading && !rows.length" class="space-y-2 p-3">
                <div v-for="i in 6" :key="i" class="h-9 animate-pulse rounded-md bg-elevated" />
              </div>
            </div>

            <!-- Pager. Count text is explicit about what it counts, because the header card
                 above it shows a DIFFERENT number (events in the filtered set, not on this
                 page) and conflating the two is an easy misread. `shrink-0` so it stays
                 pinned under the table instead of being squeezed by it. -->
            <div class="mt-3 flex shrink-0 flex-wrap items-center justify-between gap-3">
              <p class="text-xs text-muted">
                Showing <span class="tabular-nums">{{ rows.length }}</span> of
                <span class="tabular-nums">{{ total.toLocaleString() }}</span> events
                <span class="text-dimmed">· toolbar counts cover the filtered set</span>
                <template v-if="anyFilterActive">
                  · <button type="button" class="underline underline-offset-2 hover:text-default" @click="clearFilters">clear filters</button>
                </template>
              </p>

              <div class="flex items-center gap-2">
                <select
                  v-model.number="pageSize"
                  class="h-8 rounded-lg border border-default bg-default px-2 text-xs text-default outline-none focus:ring-2 focus:ring-primary"
                >
                  <option :value="25">25 / page</option>
                  <option :value="50">50 / page</option>
                  <option :value="100">100 / page</option>
                </select>

                <div class="flex items-center gap-1">
                  <UButton
                    icon="i-lucide-chevron-left"
                    color="neutral"
                    variant="ghost"
                    size="sm"
                    :disabled="page <= 1 || loading"
                    aria-label="Previous page"
                    @click="page--"
                  />
                  <span class="px-2 text-xs tabular-nums text-muted">{{ page }} / {{ pageCount }}</span>
                  <UButton
                    icon="i-lucide-chevron-right"
                    color="neutral"
                    variant="ghost"
                    size="sm"
                    :disabled="page >= pageCount || loading"
                    aria-label="Next page"
                    @click="page++"
                  />
                </div>
              </div>
            </div>
          </div>
        </template>
      </div>

      <!-- ---------------- event detail ---------------- -->
      <UModal v-model:open="showDetail" :ui="{ content: 'w-full max-w-lg network-modal-glow audit-modal-panel' }">
        <template #content>
          <div v-if="detailTarget" class="flex flex-col">
            <div class="flex items-start gap-3 border-b border-default px-5 py-4">
              <span class="audit-modal-tile grid size-10 shrink-0 place-items-center rounded-xl bg-elevated ring-1 ring-inset ring-default">
                <UIcon
                  :name="actionMeta(detailTarget.action).icon"
                  :class="['audit-modal-glyph size-5', actionMeta(detailTarget.action).tone, detailTarget.action === 'record_transfer' && 'audit-glyph-swap', (isSatoPrinterAction || detailTarget.action.startsWith('ap_')) && 'audit-glyph-print']"
                />
              </span>
              <div class="min-w-0 flex-1">
                <h2 class="text-sm font-semibold leading-tight">{{ actionMeta(detailTarget.action).label }}</h2>
                <p class="truncate text-xs text-muted">
                  {{ detailTarget.target }}<template v-if="detailTarget.targetId"> · #{{ detailTarget.targetId }}</template>
                </p>
              </div>
              <span v-if="!detailTarget.success" class="shrink-0 rounded bg-error/15 px-1.5 py-0.5 text-[10px] font-semibold uppercase tracking-wide text-error">
                Rejected
              </span>
              <button
                type="button"
                class="grid size-8 shrink-0 place-items-center rounded-lg text-muted transition-colors hover:bg-error/10 hover:text-error focus-visible:outline-2 focus-visible:outline-error"
                aria-label="Close event details"
                @click="showDetail = false"
              >
                <UIcon name="i-lucide-x" class="size-4" />
              </button>
            </div>
            <!-- A hairline that draws itself left-to-right: the dialog reads as "opening" rather
                 than merely appearing. -->
            <div class="audit-modal-sweep h-px shrink-0 bg-primary/50" />

            <dl class="grid grid-cols-[auto_1fr] gap-x-4 gap-y-2 border-b border-default px-5 py-4 text-xs">
              <dt class="text-muted">User</dt>
              <dd class="flex min-w-0 items-center gap-2">
                <span class="grid size-6 shrink-0 place-items-center rounded-full bg-elevated text-[10px] font-semibold text-muted ring-1 ring-inset ring-default">
                  {{ initialsOf(detailTarget.username) }}
                </span>
                <span class="truncate text-default">{{ detailTarget.username }}</span>
              </dd>
              <dt class="text-muted">When</dt>
              <dd class="tabular-nums text-default">{{ fullStamp(detailTarget.createdAt) }}</dd>
              <dt class="text-muted">Source</dt>
              <dd class="truncate font-mono text-default">{{ detailTarget.ipAddress || '—' }}</dd>
              <dt class="text-muted">Event</dt>
              <dd class="tabular-nums text-default">#{{ detailTarget.id }}</dd>
            </dl>

            <div class="px-5 py-4">
              <p class="mb-2 flex items-center gap-2 text-[11px] font-semibold uppercase tracking-wider text-muted">
                <UIcon name="i-lucide-list-tree" class="size-3.5" />
                What changed
              </p>
              <!-- Create / update / delete carry no values in DetailsJson by design, so the record
                   itself is read on open and shown here. For a delete this is the only place the
                   app shows a soft-deleted row. -->
              <template v-if="isRecordAction">
                <div v-if="recordLoading" class="space-y-2 rounded-lg p-3 ring-1 ring-inset ring-default">
                  <div class="h-3 w-24 animate-pulse rounded bg-elevated" />
                  <div class="h-3 w-full animate-pulse rounded bg-elevated" />
                  <div class="h-3 w-2/3 animate-pulse rounded bg-elevated" />
                </div>
                <div v-else-if="record" class="overflow-hidden rounded-lg ring-1 ring-inset ring-default">
                  <div class="flex items-start gap-3 border-b border-default bg-elevated/50 px-3 py-2.5">
                    <span class="audit-modal-tile mt-0.5 grid size-7 shrink-0 place-items-center rounded-md ring-1 ring-inset" :class="cardMeta.tile">
                      <UIcon :name="cardMeta.icon" class="audit-card-icon size-3.5" />
                    </span>
                    <div class="min-w-0 flex-1">
                      <p class="truncate text-xs font-semibold text-default">{{ record.entity }} · #{{ record.id }}</p>
                      <p class="truncate text-[11px] text-muted">{{ cardStamp }}</p>
                    </div>
                    <span class="shrink-0 rounded px-1.5 py-0.5 text-[10px] font-semibold uppercase tracking-wide ring-1 ring-inset" :class="cardMeta.badgeCls">
                      {{ cardMeta.badge }}
                    </span>
                  </div>
                  <div v-if="recordSerial" class="flex items-center gap-2 border-b border-default bg-elevated/30 px-3 py-1.5">
                    <span class="text-[11px] uppercase tracking-wider text-dimmed">Serial number</span>
                    <span class="ml-auto font-mono text-xs text-default">{{ recordSerial }}</span>
                  </div>
                  <p v-if="!recordFields.length" class="px-3 py-3 text-xs text-muted">
                    This update changed no field values.
                  </p>
                  <dl v-else class="max-h-56 divide-y divide-default/60 overflow-y-auto">
                    <div
                      v-for="(f, i) in recordFields"
                      :key="f.name"
                      class="audit-modal-row grid grid-cols-[minmax(0,8rem)_1fr] items-start gap-3 px-3 py-1.5 transition-colors hover:bg-elevated/30"
                      :style="{ '--i': i }"
                    >
                      <dt class="text-[11px] uppercase leading-5 tracking-wide text-dimmed">{{ f.label }}</dt>
                      <dd class="break-all font-mono text-xs leading-5" :class="f.value ? 'text-default' : 'text-dimmed'">{{ fieldValue(f) }}</dd>
                    </div>
                  </dl>
                </div>
                <p v-else class="rounded-lg bg-elevated/60 p-3 text-xs text-muted ring-1 ring-inset ring-default">
                  This record is no longer in the database, so there is nothing left to show.
                </p>
                <p class="mt-2 text-[11px] leading-relaxed text-dimmed">
                  <template v-if="detailTarget.action === 'record_update' && recordFields.length">
                    Only the fields this update touched are listed<template v-if="recordSerial">, with the serial number for reference</template>.
                  </template>
                  Read from the record itself - the trail stores which fields existed, never their values.
                </p>
              </template>
              <!-- A transfer is a route, not a field list: the useful question is "from where to
                   where", so the card is drawn as two ends with the move between them. -->
              <template v-else-if="detailTarget.action === 'record_transfer' && transferRoute">
                <div class="overflow-hidden rounded-lg ring-1 ring-inset ring-default">
                  <div class="flex items-stretch gap-2 bg-elevated/50 px-3 py-3">
                    <div class="audit-route-from min-w-0 flex-1 rounded-md bg-default/40 px-2.5 py-2 ring-1 ring-inset ring-default">
                      <p class="text-[10px] font-semibold uppercase tracking-wider text-dimmed">From</p>
                      <p class="truncate text-xs font-semibold text-default">{{ transferRoute.from }}</p>
                      <p class="text-[11px] text-muted">Record #{{ transferRoute.fromId }}</p>
                    </div>
                    <span class="audit-route-arrow grid shrink-0 place-items-center self-center text-warning">
                      <UIcon name="i-lucide-arrow-right" class="size-4" />
                    </span>
                    <div class="audit-route-to min-w-0 flex-1 rounded-md bg-default/40 px-2.5 py-2 ring-1 ring-inset ring-default">
                      <p class="text-[10px] font-semibold uppercase tracking-wider text-dimmed">To</p>
                      <p class="truncate text-xs font-semibold text-default">{{ transferRoute.to }}</p>
                      <p class="text-[11px] text-muted">Record #{{ transferRoute.toId }}</p>
                    </div>
                  </div>
                  <div v-if="transferDevice.model || transferDevice.sn" class="flex items-center gap-2 border-t border-default px-3 py-2">
                    <span class="text-[11px] uppercase tracking-wider text-dimmed">Device</span>
                    <span class="truncate text-xs text-default">{{ transferDevice.model || '—' }}</span>
                    <span class="ml-auto shrink-0 font-mono text-xs text-default">{{ transferDevice.sn || '—' }}</span>
                  </div>
                  <div v-if="transferRoute.status" class="flex items-center gap-2 border-t border-default px-3 py-2">
                    <span class="text-[11px] uppercase tracking-wider text-dimmed">Status in target</span>
                    <span class="rounded bg-warning/10 px-1.5 py-0.5 text-[10px] font-semibold uppercase tracking-wide text-warning ring-1 ring-inset ring-warning/25">
                      {{ transferRoute.status }}
                    </span>
                  </div>
                  <div class="border-t border-default px-3 py-2 text-[11px] leading-relaxed text-dimmed">
                    The source row is archived and a new row is created in the target logbook, so the serial-number
                    rule only ever sees one live device.
                  </div>
                </div>
              </template>
              <!-- The UPS register keeps its identity in the entry (its rows are hard-deleted), so the
                   card is the unit itself: brand and model as the title, serial as the key. -->
              <template v-else-if="isUpsAction && upsUnit">
                <div class="overflow-hidden rounded-lg ring-1 ring-inset ring-default">
                  <div class="flex items-start gap-3 border-b border-default bg-elevated/50 px-3 py-2.5">
                    <span class="audit-modal-tile mt-0.5 grid size-7 shrink-0 place-items-center rounded-md ring-1 ring-inset" :class="upsMeta.tile">
                      <UIcon :name="upsMeta.icon" class="audit-card-icon size-3.5" />
                    </span>
                    <div class="min-w-0 flex-1">
                      <p class="truncate text-xs font-semibold text-default">{{ [upsUnit.brand, upsUnit.model].filter(Boolean).join(' ') || 'UPS' }}</p>
                      <p class="truncate text-[11px] text-muted">S/N <span class="font-mono">{{ upsUnit.serialNumber || '—' }}</span></p>
                    </div>
                    <span class="shrink-0 rounded px-1.5 py-0.5 text-[10px] font-semibold uppercase tracking-wide ring-1 ring-inset" :class="upsMeta.badgeCls">
                      {{ upsMeta.badge }}
                    </span>
                  </div>
                  <dl v-if="upsUnit.rows.length" class="divide-y divide-default/60">
                    <div
                      v-for="(r, i) in upsUnit.rows"
                      :key="r.label"
                      class="audit-modal-row grid grid-cols-[minmax(0,8rem)_1fr] items-start gap-3 px-3 py-1.5 transition-colors hover:bg-elevated/30"
                      :style="{ '--i': i }"
                    >
                      <dt class="text-[11px] uppercase leading-5 tracking-wide text-dimmed">{{ r.label }}</dt>
                      <dd class="flex min-w-0 items-start gap-2">
                        <span class="min-w-0 flex-1 break-all font-mono text-xs leading-5 text-default">{{ r.value || '—' }}</span>
                        <span v-if="r.changed" class="mt-0.5 shrink-0 rounded bg-primary/10 px-1.5 py-0.5 text-[10px] font-semibold uppercase leading-none tracking-wide text-primary ring-1 ring-inset ring-primary/25">
                          Changed
                        </span>
                      </dd>
                    </div>
                  </dl>
                  <p class="border-t border-default px-3 py-2 text-[11px] leading-relaxed text-dimmed">
                    <template v-if="detailTarget.action === 'ups_delete'">The register row is deleted outright, so this entry is the only record left of the unit.</template>
                    <template v-else>Identity is kept in the entry, so the unit stays identifiable even after it leaves the register.</template>
                  </p>
                </div>
              </template>
              <!-- The SATO printer register keeps its identity in the entry too (hard delete), and
                   since the checklist flow shares the update endpoint, the card also carries the
                   maintenance state the save recorded - dates and ticks at that moment. -->
              <template v-else-if="isSatoPrinterAction && satoUnit">
                <div class="overflow-hidden rounded-lg ring-1 ring-inset ring-default">
                  <div class="flex items-start gap-3 border-b border-default bg-elevated/50 px-3 py-2.5">
                    <span class="audit-modal-tile mt-0.5 grid size-7 shrink-0 place-items-center rounded-md ring-1 ring-inset" :class="satoMeta.tile">
                      <UIcon :name="satoMeta.icon" class="audit-card-icon size-3.5" />
                    </span>
                    <div class="min-w-0 flex-1">
                      <p class="truncate text-xs font-semibold text-default">{{ satoUnit.model || 'SATO printer' }}</p>
                      <p class="truncate text-[11px] text-muted">S/N <span class="font-mono">{{ satoUnit.serialNumber || '—' }}</span></p>
                    </div>
                    <span class="shrink-0 rounded px-1.5 py-0.5 text-[10px] font-semibold uppercase tracking-wide ring-1 ring-inset" :class="satoMeta.badgeCls">
                      {{ satoMeta.badge }}
                    </span>
                  </div>
                  <dl v-if="satoUnit.rows.length" class="divide-y divide-default/60">
                    <div
                      v-for="(r, i) in satoUnit.rows"
                      :key="r.label"
                      class="audit-modal-row grid grid-cols-[minmax(0,8rem)_1fr] items-start gap-3 px-3 py-1.5 transition-colors hover:bg-elevated/30"
                      :style="{ '--i': i }"
                    >
                      <dt class="text-[11px] uppercase leading-5 tracking-wide text-dimmed">{{ r.label }}</dt>
                      <dd class="flex min-w-0 items-start gap-2">
                        <span class="min-w-0 flex-1 break-all font-mono text-xs leading-5 text-default">{{ r.value || '—' }}</span>
                        <span v-if="r.changed" class="mt-0.5 shrink-0 rounded bg-primary/10 px-1.5 py-0.5 text-[10px] font-semibold uppercase leading-none tracking-wide text-primary ring-1 ring-inset ring-primary/25">
                          Changed
                        </span>
                      </dd>
                    </div>
                  </dl>
                  <p class="border-t border-default px-3 py-2 text-[11px] leading-relaxed text-dimmed">
                    <template v-if="detailTarget.action === 'sato_printer_delete'">The register row is deleted outright, so this entry is the only record left of the printer.</template>
                    <template v-else-if="satoUnit.maintenanceCleared">The checklist was cleared with every task unticked, so the printer reads Not Maintained from this entry on.</template>
                    <template v-else-if="satoUnit.maintenanceChanged">Recorded from the maintenance checklist flow - dates and tick count are the state at the moment of saving.</template>
                    <template v-else>Identity is kept in the entry, so the printer stays identifiable even after it leaves the register.</template>
                  </p>
                </div>
              </template>
              <template v-else>
              <p v-if="!detailRows.length" class="rounded-lg bg-elevated/60 p-3 text-xs text-muted ring-1 ring-inset ring-default">
                No extra detail was recorded for this event.
              </p>
              <dl v-else class="divide-y divide-default/60 overflow-hidden rounded-lg ring-1 ring-inset ring-default">
                <div
                  v-for="(r, i) in detailRows"
                  :key="`${r.key}-${i}`"
                  class="flex items-start gap-3 px-3 py-2"
                  :class="r.kind === 'group' ? 'bg-elevated/40' : ''"
                >
                  <dt
                    class="w-32 shrink-0 text-[11px] uppercase leading-5 tracking-wide text-dimmed"
                    :class="r.kind === 'group' ? 'font-semibold text-muted' : ''"
                    :style="{ paddingLeft: `${r.depth * 12}px` }"
                  >
                    {{ r.key }}<span v-if="r.values.length > 1" class="ml-1 rounded bg-elevated px-1 text-[10px] font-semibold tabular-nums text-muted">{{ r.values.length }}</span>
                  </dt>
                  <dd class="min-w-0 flex-1 text-xs leading-5">
                    <template v-if="r.kind === 'chips'">
                      <span class="flex flex-wrap gap-1">
                        <span v-for="(v, j) in r.values" :key="j" class="rounded bg-primary/10 px-1.5 py-0.5 text-[11px] font-medium text-primary ring-1 ring-inset ring-primary/20">{{ v }}</span>
                      </span>
                    </template>
                    <!-- Under the "Changed" group a boolean answers a different question than a bare
                         Yes/No does, so it says so: "Changed" / "Unchanged". -->
                    <span v-else-if="r.kind === 'bool'" class="inline-flex items-center gap-1 rounded px-1.5 py-0.5 text-[11px] font-medium ring-1 ring-inset"
                      :class="r.values[0] === 'Yes' ? 'bg-success/10 text-success ring-success/25' : 'bg-elevated text-muted ring-default'">
                      <span class="size-1.5 rounded-full bg-current opacity-70" />
                      {{ r.parent === 'Changed' ? (r.values[0] === 'Yes' ? 'Changed' : 'Unchanged') : r.values[0] }}
                    </span>
                    <span v-else-if="r.kind === 'group'" class="text-[11px] uppercase tracking-wide text-dimmed">{{ r.values[0] }}</span>
                    <span v-else class="break-all font-mono text-default">{{ r.values[0] }}</span>
                  </dd>
                </div>
              </dl>
              <p class="mt-2 text-[11px] leading-relaxed text-dimmed">
                The trail records which fields and flags were touched, never their values.
              </p>
              </template>
            </div>

            <div class="flex items-center justify-end gap-2 border-t border-default px-5 py-3">
              <UButton color="neutral" variant="ghost" size="xs" icon="i-lucide-copy" label="Copy JSON" :disabled="!detailTarget.detailsJson && !record" @click="copyDetailJson" />
              <UButton color="neutral" variant="ghost" label="Close" @click="showDetail = false" />
            </div>
          </div>
        </template>
      </UModal>
    </template>
  </UDashboardPanel>
</template>

<style>
/* Filter chips and rows carry their own classes rather than long utility strings, so the
   active/inactive pair is one edit rather than four. */
.audit-chip {
  display: inline-flex;
  align-items: center;
  gap: 0.375rem;
  border-width: 1px;
  border-radius: 0.5rem;
  padding: 0.25rem 0.625rem;
  font-size: 0.75rem;
  font-weight: 500;
  line-height: 1rem;
  transition: background-color 150ms ease, color 150ms ease, border-color 150ms ease;
}

/* Action-chip popover: an overlay anchored to the toolbar button, so opening the legend
   never reflows the table. Entrance is a small settle from the anchor corner. */
.audit-chips-pop {
  animation: audit-chips-pop 180ms cubic-bezier(0.22, 1, 0.36, 1) both;
  transform-origin: top right;
}
@keyframes audit-chips-pop {
  from { opacity: 0; transform: translateY(-4px) scale(0.98); }
  to { opacity: 1; transform: none; }
}

/* Toolbar row: deliberately quiet. The register card already provides the surface,
   so this row adds no box, wash or shadow of its own - just alignment and rhythm.
   (v2 dressed it as a glowing tray; HIRO read that as busy. Calm wins.) */

/* Date range is a bordered segmented strip (Tailwind classes on the buttons): the
   active segment fills with the accent, everything else stays plain text. */

/* Counter cells: bordered readouts with tinted icon chips. The glyph loops reuse the
   table's audit-action keyframes (enter / delete-nudge / alert, 5.6s rests), the
   numbers count-tween via displayStats, and hover lifts the cell a hair - none of
   which changes layout size. */
.audit-stat-cell {
  transition: transform 160ms ease, border-color 160ms ease;
}
.audit-stat-cell:hover {
  transform: translateY(-1px);
  border-color: color-mix(in srgb, var(--ui-primary) 45%, transparent);
}
.audit-stat-icon {
  display: inline-flex;
  animation-duration: 5.6s;
  animation-timing-function: ease-in-out;
  animation-iteration-count: infinite;
}
.audit-stat-icon-enter { animation-name: audit-action-enter; }
.audit-stat-icon-delete { animation-name: audit-action-delete; }
.audit-stat-icon-alert { animation-name: audit-action-alert; }
/* Activity button in console dress: square corners, literal brackets around the
   label; while a filter is active it takes the accent tint instead of changing size. */
.audit-act-btn {
  height: 34px;
  padding: 0 12px;
  border-radius: 4px;
  border: 1px solid rgb(128 128 128 / 0.35);
  background: transparent;
  color: var(--ui-text-muted);
  font-size: 11px;
  font-weight: 600;
  letter-spacing: 0.1em;
  white-space: nowrap;
  transition: background-color 150ms ease, color 150ms ease, border-color 150ms ease;
}
.audit-act-btn::before { content: '[ '; }
.audit-act-btn::after { content: ' ]'; }
.audit-act-btn:hover { border-color: var(--ui-primary); color: var(--ui-primary); }
.audit-act-on {
  border-color: var(--ui-primary);
  background: color-mix(in srgb, var(--ui-primary) 14%, transparent);
  color: var(--ui-primary);
}
.audit-act-on:hover { background: color-mix(in srgb, var(--ui-primary) 20%, transparent); color: var(--ui-primary); }

/* Popover chips cascade in gently (fill backwards so hover transforms work after the
   entrance), and the active chip takes a soft accent tint. */
.audit-chip-in { animation: audit-chip-in 200ms cubic-bezier(0.22, 1, 0.36, 1) backwards; }
@keyframes audit-chip-in {
  from { opacity: 0; transform: translateY(2px); }
  to { opacity: 1; transform: none; }
}
.audit-chips-pop .audit-chip { transition: background-color 150ms ease, color 150ms ease, border-color 150ms ease; }
.audit-chip-on {
  background: color-mix(in srgb, var(--ui-primary) 16%, transparent) !important;
  border-color: color-mix(in srgb, var(--ui-primary) 45%, transparent) !important;
  color: var(--ui-primary) !important;
  font-weight: 600;
}

/* Thin themed scrollbar + a soft fade at the bottom edge so more chips below the fold
   read as scrollable, not clipped. */
.audit-chips-pop { scrollbar-width: thin; scrollbar-color: rgb(128 128 128 / 0.45) transparent; }
.audit-chips-pop::-webkit-scrollbar { width: 8px; }
.audit-chips-pop::-webkit-scrollbar-thumb { background: rgb(128 128 128 / 0.45); border-radius: 999px; }
.audit-chips-pop::-webkit-scrollbar-track { background: transparent; }
.audit-chips-pop::after {
  content: '';
  position: absolute;
  left: 0;
  right: 0;
  bottom: 0;
  height: 26px;
  border-radius: inherit;
  pointer-events: none;
  background: linear-gradient(180deg, transparent, color-mix(in srgb, var(--ui-bg-elevated) 85%, transparent));
}

/* Row entrance. Deliberately NOT keyed to `loading`: a mount-once reveal belongs on the row
   itself, and binding it to the fetch flag replays the animation under the cursor on every
   refresh, which reads as a flicker. The delay is a fixed 18ms, not a function of page state.
   Only opacity, no translate: rows must never move on a filter change, they only fade
   once on first load. */
@keyframes infra-audit-row {
  from { opacity: 0; }
  to   { opacity: 1; }
}

.audit-row-in {
  animation: infra-audit-row 280ms cubic-bezier(0.22, 1, 0.36, 1) both;
  animation-delay: 18ms;
}

/* Decorative motion only on Action-column glyphs. Text, state colors and row geometry stay still.
   Each five-second loop has a long rest; stable id-based phases avoid synchronized table flashing. */
.audit-action-icon {
  animation-duration: 5.6s;
  animation-timing-function: ease-in-out;
  animation-iteration-count: infinite;
  animation-delay: var(--audit-action-delay, 0s);
  transform-origin: center;
}
.audit-action[data-action='login'] .audit-action-icon { animation-name: audit-action-enter; }
.audit-action[data-action='login_failed'] .audit-action-icon { animation-name: audit-action-alert; }
.audit-action:is([data-action='record_create'], [data-action='user_create']) .audit-action-icon { animation-name: audit-action-create; }
.audit-action:is([data-action='record_update'], [data-action='user_update']) .audit-action-icon { animation-name: audit-action-update; }
.audit-action:is([data-action='record_delete'], [data-action='user_delete']) .audit-action-icon { animation-name: audit-action-delete; }
/* The UPS register shares the record tones: a unit added, changed, or pulled out. */
.audit-action[data-action='ups_create'] .audit-action-icon { animation-name: audit-action-create; }
.audit-action[data-action='ups_update'] .audit-action-icon { animation-name: audit-action-update; }
.audit-action[data-action='ups_delete'] .audit-action-icon { animation-name: audit-action-delete; }
/* The SATO printer register shares the same verb tones: added, changed, or removed. */
.audit-action[data-action='sato_printer_create'] .audit-action-icon { animation-name: audit-action-create; }
.audit-action[data-action='sato_printer_update'] .audit-action-icon { animation-name: audit-action-update; }
.audit-action[data-action='sato_printer_delete'] .audit-action-icon { animation-name: audit-action-delete; }
.audit-action:is([data-action='ap_floor_delete'], [data-action='ap_floor_purge'], [data-action='ap_point_delete']) .audit-action-icon { animation-name: audit-action-delete; }
.audit-action:is([data-action='ap_floor_restore'], [data-action='ap_point_restore'], [data-action='ap_floor_create']) .audit-action-icon { animation-name: audit-action-create; }
.audit-action:is([data-action='ap_point_add'], [data-action='ap_point_update'], [data-action='ap_floor_update']) .audit-action-icon { animation-name: audit-action-update; }
/* A transfer icon swaps: left, right, settle - the same move the route card's arrow makes. */
.audit-action[data-action='record_transfer'] .audit-action-icon { animation-name: audit-action-transfer; }
@keyframes audit-action-transfer {
  0%, 12%, 46%, 100% { transform: translateX(0); }
  20% { transform: translateX(-2.5px); }
  30% { transform: translateX(2.5px); }
  38% { transform: translateX(-1px); }
}

@keyframes audit-action-enter {
  0%, 8%, 36%, 100% { transform: translateX(0); }
  20% { transform: translateX(2px); }
  28% { transform: translateX(-1px); }
}
@keyframes audit-action-alert {
  0%, 8%, 36%, 100% { transform: rotate(0); }
  16% { transform: rotate(-9deg); }
  23% { transform: rotate(7deg); }
  29% { transform: rotate(-3deg); }
}
@keyframes audit-action-create {
  0%, 8%, 36%, 100% { transform: translateY(0); }
  20% { transform: translateY(-2px); }
  28% { transform: translateY(.5px); }
}
@keyframes audit-action-update {
  0%, 8%, 36%, 100% { transform: rotate(0); }
  19% { transform: rotate(-10deg); }
  28% { transform: rotate(5deg); }
}
@keyframes audit-action-delete {
  0%, 8%, 36%, 100% { transform: translateY(0); opacity: 1; }
  20% { transform: translateY(2px); opacity: .55; }
  28% { transform: translateY(-.5px); opacity: .85; }
}
@media (prefers-reduced-motion: reduce), print {
  .audit-action .audit-action-icon { animation: none !important; transform: none !important; opacity: 1 !important; }
}

@media (prefers-reduced-motion: reduce) {
  .audit-row,
  .audit-row-in,
  .audit-stat-icon {
    animation: none !important;
    opacity: 1 !important;
    transform: none !important;
  }
  .audit-chip { transition: none !important; }
  .audit-chips-panel { transition: none !important; }
}

/* -------------------------------------------------------------------------------------------
   HIDE the panel body's scrollbar - keep the scrolling.

   HIRO asked for no body scrollbar and a table that fits the screen, so the body should not
   be scrolling at all once the flex height chain is in place. `overflow-y: auto` stays
   exactly as the vendor has it: if a viewport is ever too short to fit the cards, the page
   degrades to a working scroll rather than clipping the pager. Only the scrollbar's
   APPEARANCE is suppressed, by giving it zero width.

   Scoped to `.audit-panel-body`, a class that exists only on this page's own
   UDashboardPanel via :ui. Same approach as `.cctv-panel-body` on the CCTV page and for the
   same reason: a theme override in app.config.ts was tried for the CCTV flicker and was
   rejected because it put a permanent scrollbar on three pages that never had the bug.

   The standard properties cover Firefox, ::-webkit covers Chrome/Edge; both are needed
   because a browser supporting neither would otherwise still paint a scrollbar.
   ------------------------------------------------------------------------------------------- */
.audit-panel-body {
  scrollbar-width: none;
  -ms-overflow-style: none;
}

.audit-panel-body::-webkit-scrollbar {
  width: 0;
  height: 0;
}

.audit-panel-body::-webkit-scrollbar-track {
  background: transparent;
}

.audit-panel-body::-webkit-scrollbar-thumb {
  background: transparent;
}

/* ------------------------------------------------------------------ audit detail dialog
   The trail's detail view is the one place the app opens a record up, so it gets an entrance
   that reads as unfolding: the panel settles with a small overshoot, a hairline draws itself
   under the header, the action tile lands with a tilt, and the field rows follow 18ms apart.

   Centring here is Tailwind v4's standalone `translate` property, not `transform`, so these
   transform keyframes COMPOSE with it instead of overwriting it - the dialog stays centred on
   every frame. Animating `transform` on a transform-centred element would fling it to a corner. */
.audit-modal-panel {
  animation: audit-modal-in 240ms cubic-bezier(0.34, 1.42, 0.64, 1) both;
}

.audit-modal-sweep {
  transform-origin: left center;
  animation: audit-sweep-in 320ms cubic-bezier(0.4, 0, 0.2, 1) 60ms both;
}

.audit-modal-row {
  animation: audit-row-in 220ms cubic-bezier(0.4, 0, 0.2, 1) both;
  animation-delay: calc(120ms + var(--i, 0) * 18ms);
}

/* The glyph inside the tile gets its own entrance, 120ms behind the tile: the tile lands and the
   icon "ignites" inside it rather than arriving already finished. A ring pulse follows once, so the
   header reads as powered rather than merely placed. */
.audit-modal-glyph {
  animation: audit-glyph-in 420ms cubic-bezier(0.34, 1.42, 0.64, 1) 120ms both;
}

.audit-modal-tile {
  animation:
    audit-tile-in 340ms cubic-bezier(0.34, 1.42, 0.64, 1) 40ms both,
    audit-tile-pulse 760ms ease-out 300ms both;
}

.audit-card-icon {
  animation: audit-card-icon-in 360ms cubic-bezier(0.34, 1.42, 0.64, 1) 180ms both;
}

@keyframes audit-modal-in {
  from { opacity: 0; transform: translateY(10px) scale(0.97); }
  to   { opacity: 1; transform: none; }
}

@keyframes audit-sweep-in {
  from { transform: scaleX(0); opacity: 0; }
  to   { transform: scaleX(1); opacity: 1; }
}

@keyframes audit-tile-in {
  from { opacity: 0; transform: rotate(-10deg) scale(0.82); }
  to   { opacity: 1; transform: none; }
}

@keyframes audit-glyph-in {
  from { opacity: 0; transform: rotate(-18deg) scale(0.6); }
  to   { opacity: 1; transform: none; }
}

@keyframes audit-tile-pulse {
  0%   { box-shadow: 0 0 0 0 color-mix(in oklab, var(--ui-primary) 45%, transparent); }
  70%  { box-shadow: 0 0 0 9px color-mix(in oklab, var(--ui-primary) 0%, transparent); }
  100% { box-shadow: 0 0 0 0 color-mix(in oklab, var(--ui-primary) 0%, transparent); }
}

@keyframes audit-card-icon-in {
  from { opacity: 0; transform: translateY(-5px) scale(0.7); }
  to   { opacity: 1; transform: none; }
}

@keyframes audit-route-from-in {
  from { opacity: 0; transform: translateX(-9px); }
  to   { opacity: 1; transform: none; }
}

@keyframes audit-route-to-in {
  from { opacity: 0; transform: translateX(9px); }
  to   { opacity: 1; transform: none; }
}

@keyframes audit-route-arrow-in {
  0%   { opacity: 0; transform: scaleX(0.2); }
  60%  { opacity: 1; transform: scaleX(1.15); }
  100% { opacity: 1; transform: none; }
}

.audit-route-from {
  animation: audit-route-from-in 340ms cubic-bezier(0.4, 0, 0.2, 1) 80ms both;
}

.audit-route-to {
  animation: audit-route-to-in 340ms cubic-bezier(0.4, 0, 0.2, 1) 200ms both;
}

/* A transfer is a swap, so its glyph keeps swapping: a slow sideways nudge, not a spin. */
.audit-glyph-swap {
  animation:
    audit-glyph-in 420ms cubic-bezier(0.34, 1.42, 0.64, 1) 120ms both,
    audit-glyph-swap 2.8s ease-in-out 700ms infinite;
}

@keyframes audit-glyph-swap {
  0%, 100% { transform: translateX(-1.5px); }
  50%      { transform: translateX(1.5px); }
}

/* A printer feeds paper: its glyph nudges down, holds a beat, then settles back - the same
   slow loop rhythm as the transfer swap, turned vertical. The access-point glyphs (ap_*)
   share the loop: a map/marker glyph settling reads the same way. */
.audit-glyph-print {
  animation:
    audit-glyph-in 420ms cubic-bezier(0.34, 1.42, 0.64, 1) 120ms both,
    audit-glyph-print 2.8s ease-in-out 700ms infinite;
}

@keyframes audit-glyph-print {
  0%, 100% { transform: translateY(0); }
  35%      { transform: translateY(1.5px); }
  55%      { transform: translateY(1.5px); }
  75%      { transform: translateY(-1px); }
}

/* The arrow lands between the two ends: it draws out of the left box, overshoots once, settles. */
.audit-route-arrow {
  animation: audit-route-arrow-in 460ms cubic-bezier(0.34, 1.42, 0.64, 1) 300ms both;
}

@keyframes audit-row-in {
  from { opacity: 0; transform: translateX(-7px); }
  to   { opacity: 1; transform: none; }
}

@media (prefers-reduced-motion: reduce) {
  .audit-modal-panel,
  .audit-modal-sweep,
  .audit-modal-tile,
  .audit-modal-glyph,
  .audit-card-icon,
  .audit-glyph-swap,
  .audit-glyph-print,
  .audit-route-from,
  .audit-route-to,
  .audit-route-arrow,
  .audit-chips-pop,
  .audit-chip-in,
  .audit-modal-row {
    animation: none;
  }
}
</style>