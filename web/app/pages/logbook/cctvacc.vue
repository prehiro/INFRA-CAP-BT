<script setup lang="ts">
import { apiListRecords, apiCreateRecord, apiUpdateRecord, apiDeleteRecord, apiGetEntity, apiListEntities } from '~/composables/useApi'
import { exportLogbookToExcel } from '~/composables/useExcelExport'

/**
 * CCTV Access Log Book — dedicated page that mirrors the paper form
 * "CCTV Access Request Log" (renamed from "RECORDABLE MEDIA LOG BOOK" on 2026-10-02,
 * and set to title case the same day - the all-caps version read as shouting).
 * The "request" wording is deliberate: the sheet carries TWO signatures - the requester's and
 * ISD's - so it records an approved request to access footage, not a passive access log.
 *
 * Route is /logbook/cctvacc (renamed from /logbook/cctv on 2026-10-02 when the Log Book
 * menu group was introduced alongside Handover).
 *
 * Data lives in the generic metadata-driven engine (entity slug cctv_log_book), so
 * storage, validation and audit are the same code path as every other entity. Only the
 * presentation differs: the paper form is a 12-column landscape sheet, which does not
 * fit the generic table, so this page renders the columns in the printed order and
 * adds a print stylesheet that reproduces the sheet on A4 landscape.
 *
 * No route middleware: the other pages of this app have none either. Authorisation is
 * enforced by the API (JWT on every /api route), so a page that skips the middleware is
 * no less protected than data/[slug] or users.
 */
const CCTV_SLUG = 'cctv_log_book'

interface FieldMetaLite { id: number; name: string; label: string; type: string; sortOrder: number }
interface Row { id: number; values: Record<string, any>; createdBy: string; createdAt: string }

const entity = ref<{ id: number; name: string } | null>(null)
const fields = ref<FieldMetaLite[]>([])
const rows = shallowRef<Row[]>([])
const total = ref(0)
const loading = ref(true)
const saving = ref(false)
/** Nuxt UI's own toast, the same one User Management uses, so notifications look identical app-wide. */
const toast = useToast()
const search = ref('')
const showForm = ref(false)
const editing = ref<Row | null>(null)

/** Imported GID list has employee_no and name, but NO Section column. Requestor identity
 * comes from GID; Section suggestions instead come from the PC Ledger `lokasi` column. */
const gidCandidates = ref<Record<string, any>[]>([])
const gidCandidatesLoaded = ref(false)
const requestorHints = reactive({ no_pegawai: '', nama_pemohon: '' })
const sectionSuggestions = ref<{ value: string; label: string; meta: string; hint: string }[]>([])

/** Read the actual PC Ledger, not the CCTV rows. Location is stored as `lokasi`, and the
 * API caps each records page at 500; fetch every page so later locations are not omitted. */
async function loadPcLocations() {
  try {
    const all = await apiListEntities(true)
    const ledger = all.find((e: any) => e.slug === 'pc_ledger')
    if (!ledger) { sectionSuggestions.value = []; return }
    const counts = new Map<string, number>()
    for (let pageNo = 1; ; pageNo++) {
      const page = await apiListRecords(ledger.id, { page: pageNo, pageSize: 500 })
      for (const record of page.items ?? []) {
        const value = String((record as any).values?.lokasi ?? '').trim()
        if (value) counts.set(value, (counts.get(value) ?? 0) + 1)
      }
      if (pageNo * 500 >= page.total || !(page.items ?? []).length) break
    }
    sectionSuggestions.value = [...counts.entries()]
      .sort((a, b) => b[1] - a[1] || a[0].localeCompare(b[0]))
      .map(([value, count]) => ({
        value, label: value,
        meta: count === 1 ? 'used once' : `used ${count} times`,
        hint: 'Auto-filled from PC Ledger'
      }))
  } catch (e) {
    // An unavailable ledger never blocks manual Section entry.
    sectionSuggestions.value = []
    console.error('[cctv-access] pc ledger', e)
  }
}

async function ensureGidCandidates() {
  if (gidCandidatesLoaded.value) return
  try {
    const all = await apiListEntities(true)
    const gidEntity = all.find((e: any) => e.slug === 'gid_list')
    if (!gidEntity) return
    const page = await apiListRecords(gidEntity.id, { page: 1, pageSize: 500 })
    gidCandidates.value = (page.items ?? []).map((r: any) => r.values ?? {})
    gidCandidatesLoaded.value = true
  } catch (e) {
    // The form must remain usable when the optional import is absent or unavailable.
    console.error('[cctv-access] gid list', e)
  }
}

function requestorSuggestions(key: 'no_pegawai' | 'nama_pemohon') {
  const own = key === 'no_pegawai' ? 'employee_no' : 'name'
  return gidCandidates.value.map((r) => ({
    value: String(r[own] ?? '').trim(),
    label: String(r.name ?? '').trim() || String(r.employee_no ?? '').trim(),
    meta: [r.employee_no, r.email, r.gid].filter(Boolean).map(String).join('   |   '),
    keys: [r.employee_no, r.name, r.email, r.gid].map((v) => String(v ?? '')),
    fill: r,
    hint: 'Auto-filled from the GID List'
  })).filter((s) => s.value)
}

function applyRequestorSuggestion(s: { fill?: Record<string, any> }) {
  const row = s.fill
  if (!row) return
  for (const [field, source] of [
    ['no_pegawai', 'employee_no'], ['nama_pemohon', 'name']
  ] as const) {
    const value = String(row[source] ?? '').trim()
    if (value) {
      form[field] = value
      requestorHints[field] = 'Auto-filled from the GID List'
    }
  }
}

/** Column order and width of the printed sheet. */
const COLUMNS: Array<{ key: string; label: string; w: string; sign?: boolean }> = [
  { key: 'tanggal', label: 'Date', w: 'w-[8%]' },
  { key: 'departemen', label: 'Section', w: 'w-[9%]' },
  { key: 'no_pegawai', label: 'Employee No', w: 'w-[9%]' },
  { key: 'nama_pemohon', label: 'PIC Name', w: 'w-[13%]' },
  { key: 'tujuan', label: 'Purpose / Details', w: 'w-[18%]' },
  { key: 'tanda_pemohon', label: 'PIC Sign', w: 'w-[11%]', sign: true },
  { key: 'pic_mulai', label: 'Start Time', w: 'w-[9%]' },
  { key: 'pic_selesai', label: 'End Time', w: 'w-[9%]' },
  // "PIC by ISD" moved here on 2026-10-02 at HIRO's request so it sits directly before
  // the ISD signature it belongs to.
  { key: 'pic_isd', label: 'PIC by ISD', w: 'w-[8%]' },
  { key: 'tanda_isd', label: 'ISD Sign', w: 'w-[11%]', sign: true }
] as const

/**
 * "Time Request" was dropped from this table AND from the entry form on 2026-10-02 at
 * HIRO's request. The DynamicField row for `waktu_diminta` still exists in the database
 * on purpose: removing it would drop cctv_log_book from 12 to 11 fields and break
 * test-logbook.ps1's "12 field terpasang" assertion. Keeping the field means the data
 * model is untouched and the column can come back later, while the UI stays consistent
 * (nothing is collected that is never displayed).
 */
const HIDDEN_FIELDS = ['waktu_diminta', 'nomor'] as const

const SIGN_FIELDS = ['tanda_pemohon', 'tanda_isd'] as const

/** The signed-in user, used to prefill "PIC by ISD" so nobody has to type their own name. */
const { user: me , canWrite} = useAuth()

/** yyyy-mm-dd for today, in LOCAL time. */
function todayIso(): string {
  const d = new Date()
  const p = (n: number) => String(n).padStart(2, '0')
  return `${d.getFullYear()}-${p(d.getMonth() + 1)}-${p(d.getDate())}`
}

/** dd/MM/yy for today - the paper form's date shape. */
function todayDisplay(): string {
  const d = new Date()
  const p = (n: number) => String(n).padStart(2, '0')
  return `${p(d.getDate())}/${p(d.getMonth() + 1)}/${String(d.getFullYear()).slice(-2)}`
}

/** The display name of whoever is signed in, falling back to the username. */
function currentUserName(): string {
  const u = me.value as any
  return String(u?.fullName || u?.username || '')
}

/**
 * Build the stored Start/End value: the date is ALWAYS today, so only the time comes from
 * the picker. Stored as "dd/MM/yy HH:mm", matching the paper sheet. A blank picker yields
 * '' rather than a bare date, so an untouched field stays genuinely empty.
 */
function composeDateTime(time: unknown): string {
  const t = String(time ?? '').trim()
  if (!t) return ''
  return `${todayDisplay()} ${t}`
}

/**
 * MANDATORY FIELDS (HIRO, 2026-10-04): every field on the sheet is required - only the
 * hidden NO is optional, because the server generates it. The warning lists fields in
 * New/Edit visual order: Requestor, Access Time, Signature.
 *
 * `required` on <UFormField> is used purely for the red asterisk - it renders
 * `after:content-['*']` on the label. It deliberately does NOT drive validation: UForm's
 * built-in submit validation is switched off below (`:validate-on="[]"`) so that this page
 * owns the whole flow and can show one English warning naming every missing field at once,
 * with the empty inputs outlined in red. Letting UForm validate would short-circuit the
 * submit handler and show its own per-field errors instead.
 */
const REQUIRED = [
  { key: 'no_pegawai', label: 'Employee No' },
  { key: 'nama_pemohon', label: 'PIC Name' },
  { key: 'departemen', label: 'Section' },
  { key: 'tujuan', label: 'Purpose / Details' },
  { key: 'pic_isd', label: 'PIC by ISD' },
  { key: 'tanggal', label: 'Date' },
  { key: 'pic_mulai', label: 'Start Time' },
  { key: 'pic_selesai', label: 'End Time' },
  { key: 'tanda_pemohon', label: 'PIC Sign' },
  { key: 'tanda_isd', label: 'ISD Sign' }
] as const

/** Only turn the red outline on after a failed save attempt, never while first typing. */
const showErrors = ref(false)

function isBlank(v: unknown): boolean {
  return v === '' || v === null || v === undefined
}

/** True when this field is mandatory, still empty, and the user has already tried to save. */
function fieldInvalid(key: string): boolean {
  return showErrors.value && REQUIRED.some((f) => f.key === key) && isBlank(form[key])
}

/* ---------------------------------------------------------------------------------------
   FILTERING
   Applied in the browser over the loaded rows, so it is instant and the table, the row
   counter and the Excel export can never disagree - they all read the same computed value.
   --------------------------------------------------------------------------------------- */
// "Unsigned only" was removed on 2026-10-04: both signatures are MANDATORY on the entry
// form, so a row without them can only be a row still being filled in - and those should not
// be searchable in the register at all.
const filters = ref({ from: '', to: '', section: '', pic: '' })
const EMPTY_FILTERS = { from: '', to: '', section: '', pic: '' }

function clearFilters() { filters.value = { ...EMPTY_FILTERS } }

/** Distinct values for the dropdowns, taken from the data itself so the lists are never stale. */
const sectionOptions = computed(() =>
  [...new Set(rows.value.map((r) => String(r.values.departemen ?? '').trim()).filter(Boolean))].sort()
)
const picOptions = computed(() =>
  [...new Set(rows.value.map((r) => String(r.values.nama_pemohon ?? '').trim()).filter(Boolean))].sort()
)

/** The date a row falls on, as yyyy-mm-dd, compared in LOCAL time to match the date pickers. */
function rowDate(v: any): string {
  if (!v) return ''
  const d = new Date(v)
  if (Number.isNaN(d.getTime())) return String(v).slice(0, 10)
  const p = (n: number) => String(n).padStart(2, '0')
  return `${d.getFullYear()}-${p(d.getMonth() + 1)}-${p(d.getDate())}`
}

/**
 * Fields that are NOT part of a text search.
 *
 * THE SIGNATURE COLUMNS MUST STAY OUT. Each stored signature is a base64 PNG data-URL of
 * roughly 2000 characters, and the previous search matched with
 * `JSON.stringify(r.values).includes(q)` - i.e. it searched the base64 itself. Any short
 * term turns up inside random base64, so searching "sya" returned 4 rows instead of 1,
 * "06" returned 10 instead of 2, and "zzz" returned 2 rows when it should return none at
 * all. That is what made the search feel arbitrary.
 */
const NON_SEARCHABLE = new Set(['tanda_pemohon', 'tanda_isd'])

/** One lower-cased string per row, built from real field values only. */
function searchHaystack(values: Record<string, any>): string {
  let out = ''
  for (const k in values) {
    if (NON_SEARCHABLE.has(k)) continue
    const v = values[k]
    if (v === null || v === undefined) continue
    out += ' ' + String(v)
  }
  return out.toLowerCase()
}

/**
 * Rows actually shown: the text search, then the filters.
 *
 * Search and filtering both run in the browser over the already-loaded rows, on purpose.
 * Searching used to ALSO re-query the API on a 300ms debounce while this computed
 * re-filtered the same rows, so every keystroke downloaded the whole register again - up to
 * 500 rows, each carrying about 4KB of base64 signatures - and two requests racing could
 * land out of order and leave stale rows on screen. One mechanism, one source of truth, no
 * round trip, no race.
 */
const rowSearchIndex = computed(() => new Map(rows.value.map(row => [row.id, searchHaystack(row.values)])))
const rowDateIndex = computed(() => new Map(rows.value.map(row => [row.id, rowDate(row.values.tanggal)])))
const visibleRows = computed(() => {
  const f = filters.value
  const q = search.value.trim().toLowerCase()
  return rows.value.filter((r) => {
    if (q && !rowSearchIndex.value.get(r.id)?.includes(q)) return false
    const d = rowDateIndex.value.get(r.id) ?? ''
    if (f.from && (!d || d < f.from)) return false
    if (f.to && (!d || d > f.to)) return false
    if (f.section && String(r.values.departemen ?? '') !== f.section) return false
    if (f.pic && String(r.values.nama_pemohon ?? '') !== f.pic) return false
    return true
  })
})

const { tableEl, renderedRows, windowStart, spacerTop, spacerBottom, onScroll, enterRow, cancelRow } = useRegisterTable(visibleRows)


/** One removable chip per active filter, so the current view is never ambiguous. */
const activeChips = computed(() => {
  const f = filters.value
  const out: { key: string; label: string; text: string }[] = []
  if (f.from || f.to) {
    const label = f.from && f.to ? 'Date' : (f.from ? 'From' : 'To')
    const text = f.from && f.to ? `${f.from} → ${f.to}` : (f.from || f.to)
    out.push({ key: 'date', label, text: String(text) })
  }
  if (f.section) out.push({ key: 'section', label: 'Section', text: f.section })
  if (f.pic) out.push({ key: 'pic', label: 'PIC Name', text: f.pic })
  return out
})

function removeChip(key: string) {
  const f = { ...filters.value }
  if (key === 'date') { f.from = ''; f.to = '' }
  if (key === 'section') f.section = ''
  if (key === 'pic') f.pic = ''
  filters.value = f
}

/** Draft of the row currently being entered. */
const form = reactive<Record<string, any>>({})

/**
 * Thin wrapper over Nuxt UI's toast so the ~10 call sites below stay unchanged while the
 * rendering moves to the shared <UToaster> that UApp already provides. User Management
 * calls toast.add directly; keeping the wrapper here means one place to change if the
 * notification style ever moves again.
 */
function notify(msg: string, kind: 'success' | 'error' = 'success') {
  toast.add({ title: msg, color: kind === 'success' ? 'primary' : kind })
}

function resetForm() {
  for (const c of COLUMNS) form[c.key] = c.sign ? null : ''
  for (const k of HIDDEN_FIELDS) form[k] = ''
  requestorHints.no_pegawai = ''
  requestorHints.nama_pemohon = ''
  editing.value = null
  showErrors.value = false
}

async function loadEntity() {
  // The entity is seeded, but resolve it by slug rather than hard-coding an id so a
  // fresh database (or a renamed slug) still lands on the right target.
  const all = await apiListEntities(true)
  const meta = all.find((e: any) => e.slug === CCTV_SLUG)
  if (!meta) {
    loading.value = false
    notify('CCTV Log Book entity not found in the database.', 'error')
    return false
  }
  const full = await apiGetEntity(meta.id)
  entity.value = { id: full.id, name: full.name }
  fields.value = [...(full.fields as FieldMetaLite[])].sort((a, b) => a.sortOrder - b.sortOrder)
  return true
}

async function loadRows() {
  if (!entity.value) return
  // No `search` term here any more - search is a client-side computed over these rows, so
  // the register is fetched ONCE instead of on every keystroke.
  // pageSize 500 is the API's hard ceiling (DynamicRecordService clamps to 1..500), so the
  // previous request for 1000 was silently clamped to 500 and the comment claiming 1000 was
  // misleading. The search and the filters both run over this set in the browser, so a larger
  // register WOULD be silently truncated - raise the API clamp first if the rows ever
  // outgrow 500.
  const page = await apiListRecords(entity.value.id, { page: 1, pageSize: 500 })
  rows.value = page.items as unknown as Row[]
  total.value = page.total
}

/**
 * NEW form only: land the caret in Employee No the moment the dialog opens, so New Record is
 * keyboard-ready (HIRO request 2026-12-21). Edit opens on the row's own values and is left
 * alone. Retried once on the next frame because UModal teleports its content into <body>
 * during the open transition. Employee No and PIC Name share one placeholder, and Employee
 * No comes first in the Requestor grid, so the FIRST match is the right field.
 */
watch(showForm, (open) => {
  if (!open || editing.value) return
  // These logbook dialogs mount their content during the open transition, and the dialog's own
  // focus management can land after an early focus attempt and steal it back - so poll for the
  // field on animation frames, focus as soon as it exists, then re-check once after the dialog
  // has settled and take the focus back if it was stolen.
  const field = () => document.querySelector<HTMLInputElement>(
    '.cctv-record-modal[data-state="open"] input[placeholder="Type to search the GID list"]')
  let tries = 0
  const step = () => {
    const el = field()
    if (el) el.focus()
    else if (++tries < 30) requestAnimationFrame(step)
  }
  requestAnimationFrame(step)
  window.setTimeout(() => { const el = field(); if (el && document.activeElement !== el) el.focus() }, 350)
})

async function openCreate() {
  resetForm()
  // Date is fixed to today and the time fields are pre-seeded with the current clock, so the
  // common case (logging an access that is happening right now) needs no typing at all.
  // Everything stays editable - auto-filled is not the same as locked.
  form.tanggal = todayIso()
  const now = new Date()
  const hh = String(now.getHours()).padStart(2, '0')
  const mm = String(Math.floor(now.getMinutes() / 5) * 5).padStart(2, '0')
  form.pic_mulai = `${hh}:${mm}`
  form.pic_selesai = `${hh}:${mm}`
  form.pic_isd = currentUserName()
  showForm.value = true
  void ensureGidCandidates()
  void loadPcLocations()
}

function openEdit(row: Row) {
  resetForm()
  editing.value = row
  for (const c of COLUMNS) form[c.key] = row.values[c.key] ?? (c.sign ? null : '')
  // Nothing to load for hidden fields: they are not part of the form at all.

  // The API hands back dates as full ISO timestamps ("2026-10-03T00:00:00"), but
  // <input type="date"> only accepts a bare "yyyy-mm-dd" and silently renders EMPTY for
  // anything else. Because Date is required, that empty box then failed UForm validation and
  // blocked the submit entirely - so Edit appeared to do nothing at all, with no error shown.
  // Trimming to the date part is what makes Edit work; openCreate already did this by hand.
  form.tanggal = String(form.tanggal ?? '').slice(0, 10)

  // The pickers own the TIME only; the stored value carries the date too, so strip it off
  // before handing it to TimePicker, otherwise it would show the whole "03/10/26 09:00".
  for (const k of ['pic_mulai', 'pic_selesai']) {
    const m = String(form[k] ?? '').match(/(\d{1,2}):(\d{2})/)
    form[k] = m ? `${m[1]!.padStart(2, '0')}:${m[2]}` : ''
  }

  showForm.value = true
  void ensureGidCandidates()
  void loadPcLocations()
}

async function save() {
  if (!entity.value) return

  // One English warning naming every missing mandatory field, plus red outlines on each
  // empty input. Checked before anything else so a half-filled row never reaches the API.
  const missing = REQUIRED.filter((f) => isBlank(form[f.key]))
  showErrors.value = true
  if (missing.length) {
    notify(
      missing.length === 1
        ? `${missing[0]!.label} is required. Please complete the highlighted field.`
        : `These fields are required: ${missing.map((f) => f.label).join(', ')}. Please complete all highlighted fields.`,
      'error'
    )
    return
  }

  saving.value = true
  try {
    const values: Record<string, any> = {}
    for (const c of COLUMNS) {
      const v = form[c.key]
      // Start/End are stored with today's date glued onto the picked time.
      if (c.key === 'pic_mulai' || c.key === 'pic_selesai') values[c.key] = composeDateTime(v) || null
      else values[c.key] = c.sign ? (v || null) : (v === '' ? null : v)
    }
    // Hidden-but-stored fields are not shown in the form.
    //  - 'nomor' is filled by the backend on create (DynamicRecordService.FillAutoNumberAsync),
    //    so sending null here is what triggers the auto-number.
    //  - On EDIT we must OMIT the hidden fields entirely. The API's UpdateAsync is merge-only,
    //    so an absent key leaves the stored value untouched - but sending an explicit null
    //    OVERWRITES it, which trips the required+unique check on `nomor` and makes every edit
    //    fail with "Validation failed". This was the actual cause of Edit silently doing
    //    nothing while Create worked fine.
    if (editing.value) {
      for (const k of HIDDEN_FIELDS) delete values[k]
    } else {
      for (const k of HIDDEN_FIELDS) values[k] = null
    }
    if (editing.value) {
      await apiUpdateRecord(entity.value.id, editing.value.id, values)
      notify('Record updated')
    } else {
      await apiCreateRecord(entity.value.id, values)
      notify('Record created')
    }
    showForm.value = false
    resetForm()
    await loadRows()
  } catch (e: any) {
    notify(e?.data?.message || 'Could not save the record.', 'error')
  } finally {
    saving.value = false
  }
}

/**
 * Delete confirmation.
 *
 * This used to be a bare `confirm()` - the browser's own grey dialog, which cannot be styled,
 * shows no context about WHICH row is about to disappear, and looks like a 1995 popup in an
 * otherwise carefully themed app. Replaced with a real UModal.
 *
 * The row's identity is repeated in the dialog (NO, date, section, PIC) on purpose. A
 * destructive action on a register of numbered records has to make it obvious that the person
 * is confirming the row they MEANT, and the table row is no longer visible behind the
 * backdrop.
 */
const showDelete = ref(false)
const deleteTarget = ref<Row | null>(null)
const deleting = ref(false)
/**
 * Set only when a delete SUCCEEDS, consumed by the modal's `after:leave` handler.
 *
 * HIRO, 2026-10-06: "ada seperti popup muncul sepersekian detik sebelum modal tertutup"
 * — reported TWICE, and the first fix (deferring the toast) only solved half of it.
 *
 * The remaining flash was the DIALOG ITSELF collapsing, not a stray popup. `confirmDelete`
 * cleared `deleteTarget` immediately, and the dialog's identity block is `<dl v-if="deleteTarget">`
 * - so on the very next frame the dialog lost that 180px block and went from 376px tall to 176px,
 * dead centre of the viewport, for ~230ms while it was still fading out. Measured frame by frame:
 * open h=376 at t=0, closed h=176 at t=99ms, opacity 1 -> 0 over the next 183ms, gone at t=329ms.
 *
 * So `deleteTarget` is now cleared in `after:leave`, together with the toast. The dialog keeps its
 * full height for the whole exit transition instead of snapping shut halfway through it.
 */
const pendingDeleteToast = ref(false)

function askDelete(row: Row) {
  deleteTarget.value = row
  showDelete.value = true
}

/**
 * The identity shown in the delete dialog, in the order HIRO asked for on 2026-10-04:
 * Employee No, PIC, Purpose, Date, Section.
 *
 * Note what is NOT here any more: the hidden auto-generated `nomor`. HIRO replaced it with
 * Employee No, which is the field a person would actually recognise the row by - `nomor` is
 * a hidden sequential key they never see in the UI.
 *
 * All five entries are deliberately SHAPED THE SAME. A first attempt gave Purpose a
 * full-width row with the label above its value, so it was the one field that did not share
 * the label-in-the-left-column rhythm of the other four - HIRO's verdict was "purpose nya
 * jangan letak bawah". Purpose is still the longest value, but it now wraps INSIDE
 * the right-hand column like everything else, clamped to two lines with the full text on
 * `title`, so the layout stays uniform instead of special-casing one field.
 */
const deleteDetails = computed(() => {
  const r = deleteTarget.value
  if (!r) return [] as { label: string, value: any }[]
  return [
    { label: 'Employee No', value: r.values.no_pegawai },
    { label: 'PIC', value: r.values.nama_pemohon },
    { label: 'Purpose', value: r.values.tujuan },
    { label: 'Date', value: fmtDate(r.values.tanggal) },
    { label: 'Section', value: r.values.departemen }
  ]
})

async function confirmDelete() {
  if (!entity.value || !deleteTarget.value) return
  deleting.value = true
  try {
    await apiDeleteRecord(entity.value.id, deleteTarget.value.id)
    // Close the dialog FIRST and let the toast wait for its exit animation.
    //
    // HIRO, 2026-10-06: "ada seperti popup muncul sepersekian detik sebelum modal tertutup".
    // The toast was being raised while the modal was still on screen: measured with a
    // MutationObserver, dialog went data-state=open -> closed at t=16246ms and the toast
    // only appeared at t=16263ms, i.e. 17ms INTO the leave animation. To the eye that is a
    // stray popup flashing over the dialog that is still fading out.
    //
    // So the success toast is deferred to after:leave, which UModal emits when the exit
    // transition has actually finished. Deleting the record does NOT wait for that - the
    // refresh happens immediately, so the table is already correct behind the closing modal.
    //
    // `deleteTarget` is deliberately NOT cleared here even though that looks like a leak.
    // It is what renders the dialog's identity block, so nulling it mid-animation made the
    // dialog snap from 376px to 176px tall while still fading - the "popup" HIRO saw.
    // after:leave clears it, once the dialog can no longer be seen. See pendingDeleteToast.
    showDelete.value = false
    pendingDeleteToast.value = true
    await loadRows()
  } catch (e: any) {
    notify(e?.data?.message || 'Could not delete the record.', 'error')
  } finally {
    deleting.value = false
  }
}

const registerDateFormatter = new Intl.DateTimeFormat('id-ID', { day: '2-digit', month: 'short', year: 'numeric' })
function fmtDate(v: any): string {
  if (!v) return ''
  const d = new Date(v)
  if (Number.isNaN(d.getTime())) return String(v)
  return registerDateFormatter.format(d)
}

function signSrc(v: any): string | null {
  return typeof v === 'string' && v.startsWith('data:image/png;base64,') ? v : null
}

/**
 * Export to Excel. Exports exactly what is on screen - i.e. the current search/filter - so
 * what the user sees and what lands in the file cannot disagree.
 */
const exporting = ref(false)

async function exportExcel() {
  if (!visibleRows.value.length) { notify('Nothing to export.', 'error'); return }
  exporting.value = true
  try {
    // NO is included here even though it is hidden on screen: a spreadsheet is a register,
    // and a register without its sequence number is not one.
    const columns = [
      { key: 'nomor', label: 'NO' },
      ...COLUMNS.map((c) => ({ key: c.key as string, label: c.label as string, sign: !!c.sign }))
    ]
    const d = new Date()
    const p = (n: number) => String(n).padStart(2, '0')
    const stamp = `${d.getFullYear()}${p(d.getMonth() + 1)}${p(d.getDate())}-${p(d.getHours())}${p(d.getMinutes())}`
    await exportLogbookToExcel({
      rows: visibleRows.value,
      columns,
      sheetTitle: 'CCTV Access Request Log',
      fileName: `CCTV-Access-Log-${stamp}.xlsx`
    })
    notify(`Exported ${visibleRows.value.length} rows to Excel`)
  } catch (e: any) {
    notify(e?.message || 'Export failed.', 'error')
  } finally {
    exporting.value = false
  }
}

async function init() {
  loading.value = true
  try {
    if (await loadEntity()) await loadRows()
  } catch (e: any) {
    notify(e?.data?.message || 'Could not load the data.', 'error')
  } finally {
    loading.value = false
  }
}
onMounted(init)

// No watcher on `search`: the search is a client-side computed over the loaded rows, so it
// reacts instantly. Re-fetching here was both slow (the whole register plus ~4KB of base64
// per row, on every keystroke) and racy (out-of-order responses could leave stale rows).
</script>

<style scoped>
.register-window-spacer > td { padding: 0 !important; border: 0 !important; background: transparent !important; line-height: 0; font-size: 0; }
</style>

<template>
  <!-- The panel body is this page's own `flex-1 overflow-y-auto` scroll container, and it is
       what actually flickers when the filter changes the row count: once the table passes
       roughly nine records the panel content starts hovering around its own client height,
       its 15px scrollbar comes and goes, the body changes width and the whole page content
       slides sideways.

       BOTH parts are needed, and the distinction is the lesson from two earlier rounds:
       `scrollbar-gutter-stable` reserves the 15px so nothing MOVES but does not stop the
       scrollbar BLINKING; `overflow-y-scroll` (overriding the vendor's `overflow-y-auto`)
       renders the track permanently so it cannot appear and vanish.

       Scoped to THIS page on purpose. A global `dashboardPanel` theme override in
       app.config.ts was tried first and HIRO was right to reject it: it put a permanent
       scrollbar on the Dashboard, User Management and Handover pages too, changing pages
       that never had the bug. `:ui` is per-instance, so it cannot leak. -->
  <UDashboardPanel :ui="{ body: 'cctv-panel-body overflow-y-scroll scrollbar-gutter-stable' }">
    <template #header>
      <!-- PageHeader carries the sidebar collapse control in the navbar's #leading slot,
           exactly as the Nuxt dashboard template does on every page. -->
      <PageHeader title="CCTV Access" />
    </template>

    <template #body>
      <div class="anim-stagger space-y-4">
        <!-- Sheet header. "Name of System" and "Dept" were removed on 2026-10-02 at
             HIRO's request; the title and the actions are all that remain. -->
        <div class="rounded-lg border border-default bg-elevated p-4">
      <div class="flex flex-wrap items-center justify-between gap-3">
        <!-- Title plate with the register icon, same chrome as the PC Ledger sheet header:
             the accent-tinted rounded square, the RecordAddIcon halo and the travelling
             glyph inside it. The glyph is the CCTV camera, matching the sidebar entry. -->
        <div class="flex min-w-0 items-center gap-3">
          <span class="title-boot cctv-title-icon grid size-12 shrink-0 place-items-center rounded-xl bg-primary/10 text-primary ring-1 ring-inset ring-primary/20" aria-hidden="true">
            <RecordAddIcon size="lg" random-halo>
              <span class="pl-title-glyph">
                <CctvIcon class="pc-add-tilt size-7" />
              </span>
            </RecordAddIcon>
          </span>
          <div class="min-w-0">
            <h1 class="text-lg font-bold tracking-wide">CCTV Access Request Log</h1>
            <!-- The subtitle is what centres the title on the plate, exactly as the PC
                 Ledger sheet header does. -->
            <p class="text-xs text-muted">
              CCTV footage access request &amp; approval
            </p>
          </div>
        </div>
        <div class="flex gap-2">
          <UInput v-model="search" icon="i-lucide-search" placeholder="Search..." class="w-48" />
          <LogbookFilterPopover
            v-model="filters"
            animated-icon
            :sections="sectionOptions"
            :pics="picOptions"
            :match-count="visibleRows.length"
            :total-count="rows.length"
            @clear="clearFilters"
          />
          <!-- Excel BEFORE Add Record (HIRO). Neutral at rest like PC Ledger;
               only text/SVG lines turn green on hover, without a colored block.
               The Print button and its printSheet() helper were removed at
               HIRO's request - the register is filed digitally, not on paper.
               NOTE the @media print rules further down were KEPT: they are not dead code,
               they style the sheet for a browser-initiated Ctrl+P, and deleting them would
               make Ctrl+P emit an unboxed, clipped table. -->
          <UButton label="Excel" :color="'soft' as any" class="toolbar-line-hover toolbar-line-hover--excel"
                   :loading="exporting" @click="exportExcel">
            <template #leading><ToolbarStrokeIcon :name="exporting ? 'loading' : 'excel'" /></template>
          </UButton>
          <UButton v-if="canWrite('cctv_log')" label="Add Record" class="record-add-hover" @click="openCreate">
            <template #leading><ChannelAddIcon /></template>
          </UButton>
        </div>
      </div>
    </div>

    <!-- Notifications are NOT rendered here any more. This page used to hand-roll a
             teleported div (top-20, z-[60]) because an inline one could never paint above a
             UModal: #__nuxt carries `isolate`, so any descendant z-index is trapped in that
             stacking context while the modal teleports to a later sibling. The Teleport worked
             around that. UApp already renders <UToaster> for the whole app, so Nuxt UI's toast
             owns the positioning and z-order and this block is redundant. -->

        <!-- Active filters, as removable chips. These exist so the current view is never
             ambiguous: without them a user can forget a filter is on, print the wrong thing or
             export the wrong thing and not notice until afterwards. -->
        <!-- COLLAPSIBLE SLOT. The chips used to be `v-if`'d straight into the flow, so the moment
         a chip appeared the table below was shoved down by a whole line-height in one frame -
         a jump. Now the row is always present and only its HEIGHT animates (0fr -> 1fr), so
         the table is pushed down progressively and lands exactly where it belongs. The chips
         themselves still keep their own fade-up.
         `min-height: 0` on the clip is what makes the 0fr track actually collapse to nothing
         rather than to the content's intrinsic height. -->
    <div class="chips-slot" :class="activeChips.length ? 'is-open' : ''">
     <div class="chips-clip">
      <!-- v-if on the INNER row, not on the slot. The slot must always exist for the height
           to animate, but the "Filtered by" label and the Clear all button must NOT survive
           in the DOM at 0px height: a screen reader would still announce them and a keyboard
           user could tab onto an invisible button. The track still animates because the
           class and the content change in the same update. -->
      <div v-if="activeChips.length" class="flex flex-wrap items-center gap-1.5 px-0.5 pb-2 pt-1">
      <span class="mr-0.5 text-xs font-medium text-muted">Filtered by</span>
      <button
        v-for="c in activeChips" :key="c.key"
        type="button"
        class="group inline-flex items-center gap-1 rounded-full border border-primary/40 bg-primary/10 py-1 pl-2.5 pr-1.5 text-xs text-primary transition-colors hover:bg-primary/20"
        :title="`Remove filter: ${c.label || c.text}`"
        @click="removeChip(c.key)"
      >
        <span v-if="c.label" class="font-semibold">{{ c.label }}:</span>
        <span>{{ c.text }}</span>
        <UIcon name="i-lucide-x" class="size-3 opacity-60 transition-opacity group-hover:opacity-100" />
      </button>
      <UButton size="xs" variant="ghost" color="error" label="Clear all" class="ml-1" @click="clearFilters" />
      </div>
     </div>
    </div>

    <!-- Logbook table.
         Professional look without losing the printed sheet: the grid uses `border-default`
         so the @media print block can force it to solid black, the header is sticky for
         long scrolls, and zebra striping + hover give row tracking on screen. Type is
         slightly larger than the old text-xs, and numeric-ish columns are tabular-nums
         so digits line up down the column. -->
    <div class="overflow-hidden rounded-xl border border-default bg-elevated">
      <div class="logbook-scroll max-h-[70vh] overflow-y-scroll overflow-x-auto print:scroll-area" @scroll.passive="onScroll">
        <!-- min-w is sized so the whole logbook fits without horizontal scrolling on a
             typical 1280px screen (measured: 11 columns + Actions needed ~1180px).
             Horizontal scroll remains the graceful fallback on narrower screens rather
             than squashing the signature columns until they are unreadable. -->
        <table ref="tableEl" :aria-rowcount="visibleRows.length + 1" class="w-full min-w-[1180px] table-fixed border-collapse text-sm">
          <!-- Deterministic column widths. With the default (auto) layout the w-[n%] on each
               <th> is only a HINT and the browser hands out leftover space unevenly, which is
               why the two signature columns matched at a cramped 1280px viewport but drifted
               apart on the office 1920px screen (PIC SIGN 175px vs ISD SIGN 132px) even though
               both declared 11%. table-fixed + a colgroup makes the percentages authoritative;
               because the two signature columns declare the SAME percentage they are scaled by
               the same factor and therefore stay exactly equal at every viewport width.
               The values sum to more than 100% on purpose - the browser then scales them all
               proportionally, which preserves the 1:1 relationship between equal entries. -->
          <!-- Exactly 11 <col> for 11 columns, in the same order as COLUMNS + Actions.
               (An earlier version had 12, which silently gave Actions an 11% and stretched
               the time columns - they were equal by accident, not by design.) -->
          <colgroup>
            <col style="width: 8%" />   <!-- Date -->
            <col style="width: 9%" />   <!-- Section -->
            <col style="width: 9%" />   <!-- Employee No -->
            <col style="width: 13%" />  <!-- PIC Name -->
            <col style="width: 18%" />  <!-- Purpose / Details -->
            <col style="width: 11%" />  <!-- PIC Sign    <- same as ISD Sign -->
            <col style="width: 9%" />   <!-- Start Time -->
            <col style="width: 9%" />   <!-- End Time -->
            <col style="width: 8%" />   <!-- PIC by ISD -->
            <col style="width: 11%" />  <!-- ISD Sign    <- same as PIC Sign -->
            <col style="width: 6%" />   <!-- Actions -->
          </colgroup>
          <thead class="print:sticky-head sticky top-0 z-10">
            <tr class="bg-default/60 backdrop-blur-sm">
              <th v-for="c in COLUMNS" :key="c.key"
                  scope="col"
                  class="border-b border-default px-3 py-2.5 text-left align-middle text-xs font-semibold uppercase tracking-wide text-primary"
                  :class="c.w">
                {{ c.label }}
              </th>
              <th scope="col"
                  class="w-[5%] border-b border-default px-2 py-2.5 text-center align-middle text-xs font-semibold uppercase tracking-wide text-primary print:hidden">
                Actions
              </th>
            </tr>
          </thead>
          <!-- Loading and empty live in their OWN <tbody>, so the data rows can sit inside a
               <TransitionGroup tag="tbody">. A table allows several tbody elements, which is
               the clean way to get a keyed, animatable row list without a wrapper that would
               break the table layout. -->
          <tbody v-if="loading">
            <tr>
              <td :colspan="COLUMNS.length + 1" class="px-4 py-10 text-center text-muted">
                <RegisterLoading label="Loading..." class="text-sm" />
              </td>
            </tr>
          </tbody>
          <tbody v-else-if="!visibleRows.length">
            <tr>
              <td :colspan="COLUMNS.length + 1" class="px-4 py-12 text-center">
                <UIcon name="i-lucide-inbox" class="mx-auto mb-2 size-7 text-dimmed" />
                <p class="text-sm font-medium">
                  {{ activeChips.length || search ? 'No rows match your filter' : 'No rows yet' }}
                </p>
                <p class="mt-0.5 text-xs text-muted">
                  {{ activeChips.length || search
                    ? 'Adjust or clear the filters to see the rest.'
                    : 'Use “Add Row” to record the first entry.' }}
                </p>
              </td>
            </tr>
          </tbody>

          <!-- Row transitions. Rows that survive a filter change slide to their new position
               (FLIP move) instead of teleporting, and rows that newly match fade in from
               slightly above. Rows being filtered OUT are removed immediately - see the
               .row-* rules for why animating them in a table is more trouble than it is worth. -->
          <TransitionGroup
            v-else
            tag="tbody"
            :css="false"
            @enter="enterRow"
            @enter-cancelled="cancelRow"
          >
            <tr v-if="spacerTop" key="window-top" class="register-window-spacer" aria-hidden="true"><td :colspan="COLUMNS.length + 1" :style="{ height: `${spacerTop}px` }" /></tr>
            <tr v-for="(r, i) in renderedRows" :key="r.id" v-memo="[r, windowStart + i]" :data-id="r.id" :aria-rowindex="windowStart + i + 2"
                class="align-middle transition-colors hover:bg-primary/5"
                :class="(windowStart + i) % 2 ? 'bg-default/20' : ''">
              <td v-for="c in COLUMNS" :key="c.key"
                  class="border-b border-default/60 px-3 py-2.5 align-middle">
                <!-- The stored PNG is black ink on a TRANSPARENT background (the canvas CSS
                     background is never part of toDataURL), which vanished on the dark table.
                     Instead of the white chip HIRO rejected, the ink itself is flipped:
                     `dark:invert` turns black pixels white and leaves the ALPHA channel
                     alone, so the cell keeps the theme's own background and the signature
                     simply reads as white ink on dark. Nothing stored is modified.
                     The chip is a FIXED width, not min-w: percentage widths on <th> are
                     only hints, so a column whose row happens to hold a signature rendered
                     wider than its neighbour showing "—". A fixed-width container gives both
                     signature columns identical content width and therefore identical columns.

                     SIZE - MEASURED at the office 1920px viewport, not guessed. The two
                     signature columns are 164px wide, and `px-3` leaves 140px of content
                     box, so the old 108px chip wasted ~32px of the column and capped the ink
                     at 98x32. The stored PNG is 3.2:1 (422x130), so WIDTH constrains it, not
                     height: 132px + h-10 renders 122x40, about 27% larger linearly. The
                     <colgroup> is untouched on purpose - reallocating column percentages would
                     move every other column and risk the equal-signature-columns property
                     that <colgroup> exists to guarantee.

                     `max-w-full` IS safe here, and the reason is worth keeping: the fear is
                     that the chip follows its COLUMN, so the row holding a signature would
                         get a different width from the row showing "—". That mismatch came
                         from auto layout, where the w-[n%] on <th> is only a HINT and the
                         browser hands out leftover space unevenly per row. Under table-fixed +
                         <colgroup> the column width is deterministic and identical for every
                         row, so min(132px, cell) is the same number in all of them.

                     It is also REQUIRED, not optional. The table carries min-w-[1180px], so
                     at a 1280 or 1440 viewport the signature column is only 117px (93px of
                         content box) while the office screen gives it 164px. Measured overflow
                     without it: the 132px chip exceeded its own cell by 15px at 1280 and
                     1440 and pushed into Start Time. With it, the chip shrinks with the
                         column and nothing is clipped or displaced at any width. -->
                <div v-if="c.sign && signSrc(r.values[c.key])"
                     class="flex w-[132px] max-w-full items-center justify-center rounded-md border border-default/50 p-1">
                  <img :src="signSrc(r.values[c.key])!" alt="signature"
                       class="h-10 max-w-full object-contain dark:invert" />
                </div>
                <span v-else-if="c.sign" class="text-dimmed">—</span>
                <template v-else-if="c.key === 'tanggal'">
                  <span class="tabular-nums whitespace-nowrap">{{ fmtDate(r.values[c.key]) }}</span>
                </template>
                <template v-else>
                  <span class="block break-words">{{ r.values[c.key] ?? '—' }}</span>
                </template>
              </td>
              <td class="border-b border-default/60 px-1 py-2 text-center whitespace-nowrap print:hidden">
                <button type="button" data-slot="base" class="inline-flex items-center disabled:cursor-not-allowed aria-disabled:cursor-not-allowed disabled:opacity-75 aria-disabled:opacity-75 transition-colors font-medium rounded-md cursor-pointer text-xs gap-1 text-default hover:bg-elevated active:bg-elevated outline-inverted/25 focus-visible:outline-3 hover:disabled:bg-transparent dark:hover:disabled:bg-transparent hover:aria-disabled:bg-transparent dark:hover:aria-disabled:bg-transparent p-1 pencil-hover" aria-label="Edit" v-if="canWrite('cctv_log')" @click="openEdit(r)">
                      <PencilIcon class="size-4" data-slot="leadingIcon" />
                    </button>
                    <button type="button" data-slot="base" class="inline-flex items-center disabled:cursor-not-allowed aria-disabled:cursor-not-allowed disabled:opacity-75 aria-disabled:opacity-75 transition-colors font-medium rounded-md cursor-pointer text-xs gap-1 text-error hover:bg-error/10 active:bg-error/10 outline-error/25 focus-visible:outline-3 disabled:bg-transparent aria-disabled:bg-transparent dark:disabled:bg-transparent dark:aria-disabled:bg-transparent p-1 trash-bin-hover" aria-label="Delete" v-if="canWrite('cctv_log')" @click="askDelete(r)">
                      <TrashBinIcon class="size-4" data-slot="leadingIcon" />
                    </button>
                         </td>
                         </tr>
                         <tr v-if="spacerBottom" key="window-bottom" class="register-window-spacer" aria-hidden="true"><td :colspan="COLUMNS.length + 1" :style="{ height: `${spacerBottom}px` }" /></tr>
              </TransitionGroup>
                         </table>
      </div>

      <div class="flex items-center justify-between gap-3 border-t border-default bg-default/30 px-4 py-2.5 text-xs text-muted print:hidden">
        <!-- Left count follows the FILTERS, so it agrees with the "Showing X of Y" beside it.
             Previously it printed the raw DB total, which read "1 row / Showing 0 of 1" and
             looked like a bug. -->
        <span>{{ visibleRows.length }} {{ visibleRows.length === 1 ? 'row' : 'rows' }}</span>
        <span class="tabular-nums">Showing {{ visibleRows.length }} of {{ total }}</span>
      </div>
    </div>

    <!-- Entry form lives in a UModal (converted from an inline panel on 2026-10-02).
         UModal brings its own smooth enter/leave transition plus backdrop blur and an
         ESC-to-close, all of which the inline panel could not do.
         DO NOT move the Save/Cancel buttons into UModal's #footer slot: that slot swallows
         @click on a submit button in this codebase, which is exactly why this form was an
         inline panel to begin with. They stay inside the <UForm> in the #body slot so the
         native form submit path stays intact. -->
    <!-- THE HEADER IS LOCKED TO A FIXED HEIGHT, and that is the real reason the plate kept
             collapsing. This project has been bitten by the same vendor lock twice before -
             PageHeader's navbar is pinned to h-(--ui-header-height) = 4rem = 64px, which is why
             it is title-only with no subtitle prop. UModal's header carries the same
             `min-h-(--ui-header-height)`, so with the default `p-4 sm:px-6` the padding ate 32px
             of a 64px box and left a 32px content box for a 41px two-line text block. Measuring
             confirmed it exactly: the plate came out 40x29, i.e. 32px of content box minus the
             2px of my own vertical margin.

             `min-h-0` cancels the vendor's floor so the CONTENT defines the height - which is
             what lets the plate stretch to cover both title and subtitle. Two earlier attempts
             failed for reasons worth recording, because neither produced an error, only a
             wrong number:
               - `size-10` set a fixed `height`, and a fixed height and `align-self: stretch`
                 set the SAME property, so the utility won and the plate stayed 40px.
               - `grid` + `self-stretch` measured 40x29 the other way: `display: grid`
                 establishes its own alignment context, so align-self never reached the row's
                 cross axis and the element collapsed to its one-line content height.
             So the plate is `flex` + `self-stretch` with NO fixed height: width is fixed, height
             comes from the row. `items-center` centres the glyph inside the stretched plate so
             it does not ride the top edge once the plate is taller than one line. -->
    <UModal v-model:open="showForm"
            :ui="{
              content: 'sm:max-w-4xl cctv-record-modal',
              header: 'relative z-10 flex items-stretch gap-3.5 p-4 min-h-0 sm:px-6',
              body: 'relative z-10 p-4 sm:p-5'
            }"
            :title="editing ? 'Edit Row' : 'New Record'"
            :description="editing ? 'Update this CCTV access log entry.' : 'Record a new CCTV access request.'">
      <template #header="{ close }">
        <!-- `w-10` for width and `self-stretch` for height, and it must be a FLEX item, not a grid
             one. Two measurement rounds got here, and both are worth recording because the
             symptom in each case was "the plate is the wrong height" rather than an error:
               - `size-10` FAILED silently: a fixed `height` and `align-self: stretch` set the
                 SAME property, the utility won, and the plate stayed 40px inside a 66px header.
               - then `w-10` + `grid` + `self-stretch` FAILED the other way and measured
                 40x29: `display: grid` establishes its own alignment context, so align-self
                 stopped reaching the row's cross axis and the element collapsed to its
                 single-line content height.
             `flex` + `self-stretch` is the combination that actually resolves: the flex item is
             aligned to the container's cross axis, so it takes the height of the two-line text
             block. `items-center` centres the ICON inside that stretched plate, which is what
             keeps the glyph from riding the top edge once the plate is taller than one line. -->
        <span
          class="cctv-modal-icon flex w-10 shrink-0 items-center justify-center self-stretch
                 rounded-xl bg-primary/10 text-primary ring-1 ring-inset ring-primary/20 dark:bg-primary/15"
        >
          <RecordAddIcon :name="editing ? 'i-lucide-square-pen' : 'i-lucide-video'" />
        </span>

        <!-- Title and subtitle as ONE block, not two stacked lines with a gap between them.
             `leading-tight` on the title and a 0 gap before the description is what makes the
             pair read as a single two-line label: the subtitle is a continuation of the title,
             not a caption that happens to sit under it. `min-w-0` lets the text truncate on a
             narrow dialog instead of pushing the close button off-screen. -->
        <span class="min-w-0 flex-1">
          <span class="block text-base font-semibold leading-tight text-default">
            {{ editing ? 'Edit Row' : 'New Record' }}
          </span>
          <span class="mt-0.5 block text-sm leading-snug text-muted">
            {{ editing ? 'Update this CCTV access log entry.' : 'Record a new CCTV access request.' }}
          </span>
        </span>

        <!-- Match the PC Ledger View X while retaining DialogRoot's close() teardown. -->
        <button type="button" class="grid size-8 shrink-0 place-items-center rounded-lg text-muted transition-colors hover:bg-error/10 hover:text-error focus-visible:outline-2 focus-visible:outline-error disabled:cursor-not-allowed disabled:opacity-50" aria-label="Close" :disabled="saving" @click="close()">
          <svg class="size-4" viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="2" stroke-linecap="round" aria-hidden="true"><path d="M18 6 6 18M6 6l12 12"/></svg>
        </button>
      </template>
      <template #body>
      <!-- `:validate-on="[]"` switches OFF UForm's own validation. It is off on purpose:
           `required` on UFormField is kept only for the red asterisk, and this page does
           the checking itself so it can raise ONE English warning listing every missing
           field and outline them all in red. -->
      <UForm :state="form" :validate-on="[]" @submit="save">
        <!-- Redesigned 2026-10-05 (HIRO: "i want the cctv signature canvas also make it bigger,
             redesign the modal form make it professional look").

             THE SIGNATURE PADS - THE ACTUAL ASK. Both stay SIDE BY SIDE, because the two
             signatures are the whole point of this sheet: a requester and an ISD officer
             approving the same request. Splitting them onto separate rows would say they are
             unrelated, and stacking them full-width would make the dialog far too tall.

             Both were 124x64 for the same compound reason found on the Handover dialog: they sat in ONE column of a 3-column grid, AND SignaturePad's
             wrapper was `inline-block` so the canvas shrink-wrapped to the width of its own
             "Sign here" placeholder. `full-width` (opt-in, added for the Handover page) plus
             a NESTED 2-column grid gives each pad half of the dialog - 424px wide at
             sm:max-w-4xl - and 130px tall instead of 64. That is about 7x the drawing area,
             and because the wrapper now has real width to grow into, it actually fills it.

             130 rather than something taller is deliberate: this dialog must not start
             scrolling on a normal laptop (the same lesson as the Add-user dialog fix), and
             the section headings below add height of their own.

             THE THREE SECTIONS. A flat ten-field grid reads as a form to fill in; grouping it
             as Request / Access window / Authorisation reads as a record being authorised,
             which is what it is. The headings are small, uppercase and dimmed - they label
             the group without competing with the field labels underneath them.

             The dialog width is deliberately NOT increased. A CCTV request form is entered
             at a desk, and 896px already holds all ten fields comfortably; widening it would
             have bought line length nobody needs while making the dialog harder to keep on
             screen at 768px. -->
        <div class="cctv-record-grid space-y-4">
          <!-- ============ REQUEST ============ -->
          <!-- New and Edit: Employee No, PIC Name, Section. Identity suggestions use GID;
               Section uses distinct PC Ledger locations, never a nonexistent GID division
               field. Existing Edit values stay untouched until an explicit selection. -->
          <section>
            <p class="mb-2 flex items-center gap-1.5 text-[11px] font-semibold uppercase tracking-wide text-dimmed">
              <UIcon name="i-lucide-file-text" class="size-3.5" />
              Requestor
            </p>
            <div class="grid grid-cols-1 gap-3 sm:grid-cols-2 lg:grid-cols-3">
                <UFormField label="Employee No" name="no_pegawai" required>
                  <SuggestInput v-model="form.no_pegawai" v-model:source-hint="requestorHints.no_pegawai"
                                :suggestions="requestorSuggestions('no_pegawai')"
                                :context="[String(form.nama_pemohon ?? '')]"
                                :invalid="fieldInvalid('no_pegawai')"
                                placeholder="Type to search the GID list"
                                header="Smart Suggestion - Click or Enter↵" @fill="applyRequestorSuggestion" />
                </UFormField>
                <UFormField label="PIC Name" name="nama_pemohon" required>
                  <SuggestInput v-model="form.nama_pemohon" v-model:source-hint="requestorHints.nama_pemohon"
                                :suggestions="requestorSuggestions('nama_pemohon')"
                                :context="[String(form.no_pegawai ?? '')]"
                                :invalid="fieldInvalid('nama_pemohon')"
                                placeholder="Type to search the GID list"
                                header="Smart Suggestion - Click or Enter↵" @fill="applyRequestorSuggestion" />
                </UFormField>
                <UFormField label="Section" name="departemen" required>
                  <SuggestInput v-model="form.departemen" :suggestions="sectionSuggestions"
                                :invalid="fieldInvalid('departemen')"
                                placeholder="Type or pick a location"
                                header="Locations from PC Ledger" />
                </UFormField>

              <!-- Purpose FIRST at two columns, then PIC by ISD in the third (HIRO, 2026-10-05: "swap
                   position of PIC by ISD and Purpose, keep purpose use 2 grid"). Purpose is the
                   long free-text value so it keeps the two columns; PIC by ISD is a name
                   prefilled from the session and needs only one. The row is still 3 + 3, so
                   nothing else in the grid moved - only which of the two is on the left. -->
              <UFormField label="Purpose" name="tujuan" required class="sm:col-span-2">
                <UTextarea v-model="form.tujuan" name="tujuan" :rows="1" class="w-full"
                          placeholder="What is the footage for?"
                          :ui="fieldInvalid('tujuan') ? { base: 'ring-2 ring-error' } : undefined" />
              </UFormField>
              <!-- PIC by ISD is prefilled from the session. -->
              <UFormField label="PIC by ISD" name="pic_isd" required>
                <UInput v-model="form.pic_isd" name="pic_isd" class="w-full"
                         :ui="fieldInvalid('pic_isd') ? { base: 'ring-2 ring-error' } : undefined" />
              </UFormField>
            </div>
          </section>

          <!-- ============ ACCESS WINDOW ============ -->
          <!-- HIRO asked for Date to sit ON THIS LINE, in the order Date, Start Time, End
               Time (2026-10-05). It reads correctly: the date qualifies the whole window, so
               the three values belong together rather than with the requester's details - and
               it also means the window can be read at a glance as one span of time instead of
               a date you have to remember from the row above.

               Date is prefilled with today and stays editable. Same themed picker as the
               filter, not the native control: the OS date input cannot be styled to match the
               app and renders the US mm/dd/yyyy order on this machine, while the sheet is
               written dd/mm/yyyy. v-model is a bare yyyy-mm-dd, which is exactly the form's
               shape, and :name keeps it inside UForm's state.

               The time pickers take the TIME only; today's date is glued on at save time, so
               nobody types a date. Three columns, because there are exactly three values here
               and a fourth empty cell would read as a missing field. -->
          <section>
            <p class="mb-2 flex items-center gap-1.5 text-[11px] font-semibold uppercase tracking-wide text-dimmed">
              <UIcon name="i-lucide-clock" class="size-3.5" />
              Access Time
            </p>
            <div class="grid grid-cols-1 gap-3 sm:grid-cols-3">
              <UFormField label="Date" name="tanggal" required>
                <DatePicker v-model="form.tanggal" name="tanggal" placeholder="Pick a date"
                            :invalid="fieldInvalid('tanggal')" />
              </UFormField>
              <UFormField label="Start Time" name="pic_mulai" required>
                <TimePicker v-model="form.pic_mulai" name="pic_mulai" :invalid="fieldInvalid('pic_mulai')" />
              </UFormField>
              <UFormField label="End Time" name="pic_selesai" required>
                <TimePicker v-model="form.pic_selesai" name="pic_selesai" :invalid="fieldInvalid('pic_selesai')" />
              </UFormField>
            </div>
          </section>

          <!-- ============ SIGNATURE ============ -->
          <!-- Titled "Signature", not "Authorisation" (HIRO, 2026-10-05). The section holds
               nothing but the two pads now that PIC by ISD moved up into the Request section,
               so a broader heading would be claiming more than the section contains. -->
          <section>
            <p class="mb-2 flex items-center gap-1.5 text-[11px] font-semibold uppercase tracking-wide text-dimmed">
              <UIcon name="i-lucide-pen-line" class="size-3.5" />
              Signature
            </p>

            <!-- The two pads, side by side, each half the dialog. `full-width` is the opt-in
                 prop added to SignaturePad for the Handover page: without it the wrapper is
                 `inline-block` and the canvas shrink-wraps to about 124px no matter how much
                 room this cell actually has. Side by side is deliberate - the two signatures
                 ARE the point of this sheet, one requester and one ISD officer approving the
                 same request. -->
            <div class="grid grid-cols-1 gap-3 sm:grid-cols-2">
              <UFormField label="PIC Sign" name="tanda_pemohon" required>
                <SignaturePad v-model="form.tanda_pemohon" :height="130" full-width
                              :invalid="fieldInvalid('tanda_pemohon')" />
              </UFormField>
              <UFormField label="ISD Sign" name="tanda_isd" required>
                <SignaturePad v-model="form.tanda_isd" :height="130" full-width
                              :invalid="fieldInvalid('tanda_isd')" />
              </UFormField>
            </div>
          </section>
        </div>

        <div class="mt-4 flex items-center justify-between gap-2 border-t border-default pt-4">
          <!-- Footnote on the LEFT, action buttons on the right: the legend for the red
               asterisks, which is where a reader looks first when a save is rejected. -->
          <p class="text-xs text-muted">
            <span class="font-semibold text-error">*</span> Mandatory — all fields must be completed.
          </p>
          <div class="flex items-center gap-2">
          <UButton :color="'red' as any" variant="ghost" icon="basil:cancel-outline" label="Cancel" class="cancel-hover" @click="showForm = false" />
          <!-- `record-save-hover` on BOTH modes: the sheen/icon motion is the approved save idiom
                 (fact: the Edit button has had it since 2026-10-15); the New form's Save Row gets the
                 same motion, with the check glyph bobbing through the shared leadingIcon slot. -->
              <UButton type="submit" class="record-save-hover" :loading="saving"
                   :label="editing ? 'Save Changes' : 'Save Row'">
            <template #leading>
              <SaveIcon v-if="editing" />
              <svg v-else class="save-icon" xmlns="http://www.w3.org/2000/svg" width="1em" height="1em" viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="2" stroke-linecap="round" stroke-linejoin="round" aria-hidden="true"><path d="M20 6 9 17l-5-5" /></svg>
            </template>
          </UButton>
          </div>
        </div>
      </UForm>
      </template>
    </UModal>
      </div>
    </template>
  </UDashboardPanel>

    <!-- DELETE CONFIRMATION - see remove/askDelete above for why this is not a native confirm(). -->
    <UModal
      v-model:open="showDelete"
      @after:leave="pendingDeleteToast && (notify('Record deleted'), deleteTarget = null, pendingDeleteToast = false)"
      :ui="{
        content: 'sm:max-w-md',
        body: 'p-0',
        footer: 'p-0 border-t border-default/70'
      }"
    >
      <template #content>
        <!-- Staggered reveal: the icon lands first, then the title, then the row identity.
             `verify-dom` is set on the content wrapper so the transition actually animates on
             the outer dialog too, not only on our inner block. -->
        <div class="overflow-hidden rounded-xl">
          <div class="relative overflow-hidden px-6 pb-5 pt-6">
            <!-- Soft danger wash bleeding in from the top, clipped by this panel's own
                 overflow-hidden. The same trick as the dashboard welcome banner's accent orb,
                 but sized for a dialog and keyed to `error` so it follows the theme. -->
            <div
              aria-hidden="true"
              class="infra-del-wash pointer-events-none absolute -right-16 -top-24 size-48 rounded-full bg-error/20 blur-3xl"
            />

            <div class="relative flex items-start gap-4">
              <span
                class="infra-del-icon grid size-11 shrink-0 place-items-center rounded-full
                       bg-error/10 ring-1 ring-inset ring-error/25 dark:bg-error/15"
              >
                <UIcon
                  name="i-lucide-trash-2"
                  class="size-5 text-error"
                />
              </span>

              <div class="min-w-0 flex-1">
                <h2 class="infra-del-rise-1 text-base font-semibold text-default">
                  Delete this record?
                </h2>
                <p class="infra-del-rise-2 mt-1 text-sm text-muted">
                  This permanently removes the entry from the logbook. This action cannot be undone.
                </p>
              </div>
            </div>

            <!-- Which row? Field set and order per HIRO: Employee No, PIC, Purpose, Date, Section. -->
            <dl
              v-if="deleteTarget"
              class="infra-del-rise-3 relative mt-5 grid grid-cols-[7.5rem_1fr] items-baseline
                     gap-x-5 gap-y-3 rounded-xl bg-elevated/60 px-5 py-4 ring-1 ring-inset
                     ring-default"
            >
              <template v-for="d in deleteDetails" :key="d.label">
                <dt class="text-xs font-medium uppercase tracking-wide text-dimmed">
                  {{ d.label }}
                </dt>
                <!-- line-clamp-2 rather than truncate: Purpose is free text and can run to a
                     sentence or two. It wraps WITHIN this column - the label stays put in the
                     left one - so the row keeps the same shape as the other four. The full
                     value stays on `title` for anything past two lines. -->
                <dd
                  :title="d.value || undefined"
                  class="line-clamp-2 break-words text-sm font-medium text-default"
                >{{ d.value || '-' }}</dd>
              </template>
            </dl>
          </div>

          <div class="flex items-center justify-end gap-2 bg-elevated/40 px-6 py-4">
            <UButton
              label="Cancel"
              color="neutral"
              variant="ghost"
              :disabled="deleting"
              @click="showDelete = false"
            />
            <UButton
              label="Delete record" class="record-delete-hover trash-bin-hover"
              color="error"
              :loading="deleting"
              @click="confirmDelete"
            >
              <template #leading>
                <TrashBinIcon class="size-5" data-slot="leadingIcon" />
              </template>
            </UButton>
          </div>
        </div>
      </template>
    </UModal>
</template>

<style>
/* ---------------------------------------------------------------------------------------
   Collapsible filter-chip slot.

   Animating `grid-template-rows` from 0fr to 1fr is the only way to transition to an
   unknown content height in pure CSS: the track interpolates, and the table underneath is
   pushed down progressively instead of being shoved a whole line in one frame. A plain
   `v-if` gave an instant jump; a max-height would need a hard-coded number that breaks the
   moment a second chip wraps to a new line. */
.chips-slot {
  display: grid;
  grid-template-rows: 0fr;
  transition: grid-template-rows 220ms cubic-bezier(0.22, 1, 0.36, 1);
}
.chips-slot.is-open {
  grid-template-rows: 1fr;
}
/* min-height:0 is required, otherwise the 0fr track still reserves the content's
   intrinsic height and the row never collapses. */
.chips-clip {
  overflow: hidden;
  min-height: 0;
}

@media print, (prefers-reduced-motion: reduce) {
  .chips-slot {
    transition: none !important;
  }
}

/* ---------------------------------------------------------------------------------------
   Row transitions for the logbook (filter / search changes).

   Design notes:
   - `transform` only, never a property that triggers layout. Animating width/height/table
     cells re-rasterises and is exactly what caused the sidebar "ghost text" bug, so the same
     rule applies here.
   - NO leave transition. A <tr> that animates out still occupies its slot until the
     transition ends, and taking it out of flow (position:absolute) on a table row drops the
     borders and column alignment for the whole table mid-animation. Removing it instantly
     while the surviving rows slide to their new positions reads cleanly and is far cheaper.
   - 220ms with an ease-out curve: long enough to see the motion, short enough that the table
     never feels like it is lagging behind the click.
   --------------------------------------------------------------------------------------- */


/* FLIP: Vue measures the row before and after, so only the transform needs animating. */



/* Printing must never capture a half-finished animation. */


/* The dark-mode signature preview works by flipping the black ink to white with
   `filter: invert(1)`. On paper the background is white, so white ink would be INVISIBLE -
   and a blank signature column on a signed register is exactly the failure this register
   exists to prevent. Print must therefore always use the original black ink. */
@media print {
  tbody img[alt="signature"] {
    filter: none !important;
  }
}

/* Respect the OS "reduce motion" setting outright, matching the rule already used by the
   .anim-* utilities in main.css. */


/* A4 landscape sheet: the form is 11 columns wide, portrait would be unreadable. */
@media print {
  @page { size: A4 landscape; margin: 8mm; }
  body { background: #fff !important; }
  .print\:hidden { display: none !important; }

  /* The screen table lives inside a max-h scroll container with a sticky header; on
     paper both must go, or the sheet is clipped to one viewport-height and repeats the
     header on every page. */
  .print\:scroll-area { max-height: none !important; overflow: visible !important; }
  .print\:sticky-head { position: static !important; }

  /* On screen the grid is bottom-rules only (border-b) for a cleaner look; the printed
     sheet needs a full grid so every cell is a distinct box. */
  table { min-width: 0 !important; width: 100% !important; }
  table, td, th { border-color: #000 !important; }
  th, td { border: 1px solid #000 !important; }
  tr { page-break-inside: avoid; }
}

/* ============================================================================================
   Smooth reveal for the New/Edit Record dialog (2026-10-04).

   This lives inside the page's existing NON-scoped <style>, which is required rather than
   stylistic: UModal teleports to <body>, so a scoped style could never reach the modal's own
   content element. Both blocks are addressed through marker classes passed in via :ui /
   class, so they cannot leak onto other dialogs.

   MEASURED FIRST, because the obvious implementation is wrong here. The vendor centres this
   dialog with `left-1/2 top-1/2 -translate-x-1/2 -translate-y-1/2`, and Tailwind v4 emits
   those as the STANDALONE `translate` property - the computed style is `translate: -50% -50%`
   together with `transform: none`. Animating `transform` therefore COMPOSES with `translate`
   instead of overwriting it, so the dialog stays centred on every frame. Had the centring
   been the older transform-based form, these keyframes would have flung the dialog into the
   top-left corner mid-animation.

   TRANSLATE + OPACITY ONLY, never scale. A scale re-rasterises text mid-animation, which is
   the mechanism behind the sidebar ghost-text bug; a translate moves already-rasterised
   pixels. The bounce comes from the overshooting easing curve, exactly as on the Add/Edit
   User panel, so both dialogs feel like one family.

   The vendor transition is `scale-in` at 200ms. This is a longer, softer reveal, and the
   selector deliberately carries THREE components (specificity 0,3,0) so it beats the vendor
   utility `data-[state=open]:animate-[scale-in...]` at (0,2,0) without having to disable the
   vendor transition, which would also cost its focus-trap timing.
   ============================================================================================ */

/* ---- the reveal itself, split into POSITION and FADE as two independent animations ----
   They used to share one keyframe set and one curve, and measuring that is what showed why
   it did not feel smooth:
     - opacity reached 1.00 at t=284ms while the dialog was still drifting until t=468ms,
       so for 184ms the content slid with no fade accompanying it;
     - the position curve cubic-bezier(0.34, 1.36, 0.52, 1) has y1 > 1, so it overshot to
       -0.52px and then took a further 134ms to wobble back to zero. Lingering past the
       target is what reads as "not settled";
     - its velocity was non-monotonic (-2.26, -2.07, -3.40, -1.34 px/frame): a visible
       acceleration spike in the middle of the move.
   Position and fade now run as two animations with different curves AND different durations,
   so the fade completes while the slide is still decelerating.
   Both curves keep every y control point at or below 1, which guarantees the motion is
   monotonic - it settles instead of wobbling - and cubic-bezier(0.3, 0, 0.2, 1) starts and
   ends at zero velocity, so there is no jerk at either end. */
@keyframes cctv-modal-reveal-pos {
  from { transform: translateY(14px); }
  to   { transform: translateY(0); }
}

@keyframes cctv-modal-reveal-fade {
  from { opacity: 0; }
  to   { opacity: 1; }
}

/* Exiting ACCELERATES away rather than easing: cubic-bezier(0.4, 0, 1, 1) has a rising
   slope, so the dialog leaves decisively instead of lingering on screen. */
@keyframes cctv-modal-dismiss-pos {
  from { transform: translateY(0); }
  to   { transform: translateY(8px); }
}

@keyframes cctv-modal-dismiss-fade {
  from { opacity: 1; }
  to   { opacity: 0; }
}

.cctv-record-modal[data-slot='content'][data-state='open'] {
  animation:
    cctv-modal-reveal-pos 440ms cubic-bezier(0.3, 0, 0.2, 1) both,
    cctv-modal-reveal-fade 240ms cubic-bezier(0.4, 0, 0.2, 1) both;
}

.cctv-record-modal[data-slot='content'][data-state='closed'] {
  animation:
    cctv-modal-dismiss-pos 200ms cubic-bezier(0.4, 0, 1, 1) both,
    cctv-modal-dismiss-fade 160ms cubic-bezier(0.4, 0, 1, 1) both;
}

/* ------------------------------------------------------------------------------------------
   Accent glow bleeding in from the top-right corner, matching the Add/Edit user dialog
   (users.vue `.users-record-modal::after`). HIRO: "cctv acces modal add glowing like add
   users modal".

   Measured against the reference in the WelcomeBanner glow: this is NOT a CSS gradient, it is a
   plain circle of the accent colour with an enormous blur, so the "gradient" is nothing but the
   blur falloff. `var(--ui-primary)` is a semantic token, so the glow follows whichever accent the
   user picked in the sidebar - switching to violet retints it with no extra code, and a hard-coded
   colour here would have gone stale the moment the accent changed.

   Same three decisions as the users dialog:
     - `::after` rather than a real element, because the #content slot is documented in this very
       file as having broken the form's submit path, and the content element is already
       `overflow: hidden` - which is exactly the clipping needed for the orb to read as light
       coming in from the corner instead of a blob floating over the form.
     - `pointer-events: none`, because the circle sits over the header and would otherwise
       swallow clicks on the close button.
     - z-0, with `header: 'relative z-10'` and `body: 'relative z-10'` in the :ui prop, so the
       title and the fields paint above it.

   Scaled slightly up from the users dialog (300px / blur 70px / 0.13 rather than 250 / 60 /
   0.14) purely because this dialog is much larger - sm:max-w-4xl - and the users-sized orb
   disappeared into its top-right corner. It is the same visual weight, not a stronger one.
   ------------------------------------------------------------------------------------------ */
/* SuggestInput teleports its list as a direct child of this dialog so Reka treats clicks as
   inside it. Nuxt UI's divide-y then gives the body (no longer the last child) a 1px bottom
   border. That extra pixel enlarges the centred modal and shifts every field up. Preserve the
   body's original zero border; the header divider and the overlay remain unchanged. */
.cctv-record-modal[data-slot='content'] > [data-slot='body'] {
  border-bottom-width: 0;
}

.cctv-record-modal[data-slot='content']::after {
  content: '';
  position: absolute;
  top: -130px;
  right: -110px;
  width: 300px;
  height: 300px;
  border-radius: 9999px;
  background-color: var(--ui-primary);
  opacity: 0.13;
  filter: blur(70px);
  pointer-events: none;
  z-index: 0;
}

/* Light mode needs a lighter touch: the same value that is barely perceptible on the dark navy
   surface turns into a visible stain on a near-white one. */
:root:not(.dark) .cctv-record-modal[data-slot='content']::after {
  opacity: 0.09;
}

/* The icon disc in the dialog title settles a beat AFTER the dialog starts moving.
   Without a delay it popped into place at full opacity on frame 1 while the dialog was still
   sliding in, which read as a separate, later event rather than part of the same arrival. 40ms
   is enough to read as "with" the title and not enough to feel like a second animation.

   Opacity + a small translate only - never scale. The app-wide rule about scale is about TEXT
   (a scaled glyph rasterises at the intermediate size and reads soft), and here the icon is
   the one element where a scale would be defensible, but at 36px a scale is also invisible
   enough to be pointless. The curve is monotonic so the disc lands exactly where it belongs. */
@keyframes cctv-title-icon-in {
  from { opacity: 0; transform: translateY(-6px); }
  to   { opacity: 1; transform: translateY(0); }
}

.cctv-modal-icon {
  animation: cctv-title-icon-in 320ms cubic-bezier(0.22, 1, 0.36, 1) 40ms both;
}

@media (prefers-reduced-motion: reduce) {
  .cctv-modal-icon {
    animation: none !important;
    opacity: 1 !important;
    transform: none !important;
  }
}

/* Staggered reveal of the form fields, so they arrive in reading order instead of the whole
   form arriving as one slab. `both` keeps each field at its from-state while it waits its turn,
   which is what makes the stagger read as a sequence rather than a flash.
   The per-field curve was cubic-bezier(0.22, 1, 0.36, 1), whose initial slope is 1/0.22 =
   4.5 - so a field that woke up snapped 0.23 of its opacity in a SINGLE frame. Measured.
   y1 is now 0.35 (slope ~1.2), which starts gently, and the delays are tighter so the whole
   sequence finishes sooner than it used to. */
@keyframes cctv-row-reveal-pos {
  from { transform: translateY(8px); }
  to   { transform: translateY(0); }
}

@keyframes cctv-row-reveal-fade {
  from { opacity: 0; }
  to   { opacity: 1; }
}

/* The stagger now targets the SECTIONS, not the individual fields.
   This selector used to be `.cctv-record-grid > *` back when the grid's direct children WERE
   the fields. The 2026-10-05 redesign wrapped them in three <section> elements, so `> *` would
   have matched only the three sections - the stagger would still have "worked" (no console
   error, animation still visible) while every field inside arrived as one slab, which is
   exactly the thing the stagger exists to prevent. A silent partial failure like that is the
   reason this comment is here.

   Matching the sections AND the fields via the descendant selector keeps the reading-order
   arrival: the three sections have their own delays, and every field inside one starts
   together, so the form fills top to bottom as three groups. */
.cctv-record-grid > *,
.cctv-record-grid > section > div > * {
  animation:
    cctv-row-reveal-pos 320ms cubic-bezier(0.3, 0, 0.2, 1) both,
    cctv-row-reveal-fade 210ms cubic-bezier(0.4, 0, 0.35, 1) both;
}

/* One delay per SECTION, so the groups arrive in reading order. */
.cctv-record-grid > *:nth-child(1),
.cctv-record-grid > *:nth-child(1) > div > * { animation-delay: 0ms; }
.cctv-record-grid > *:nth-child(2),
.cctv-record-grid > *:nth-child(2) > div > * { animation-delay: 70ms; }
.cctv-record-grid > *:nth-child(3),
.cctv-record-grid > *:nth-child(3) > div > * { animation-delay: 140ms; }
/* The signature pair is the last thing to arrive - it is the point of the form. */
.cctv-record-grid > *:nth-child(3) > div:last-child > * { animation-delay: 210ms; }

/* No half-built animation may ever be captured, on paper or under the OS reduce-motion
   setting. This mirrors the rule already used by the .anim-* utilities in main.css. */
@media (prefers-reduced-motion: reduce) {
  .cctv-record-modal[data-slot='content'][data-state],
  .cctv-record-grid > *,
  .cctv-record-grid > section > div > * {
    animation: none !important;
    opacity: 1 !important;
    transform: none !important;
  }
}

@media print {
  .cctv-record-modal[data-slot='content'][data-state],
  .cctv-record-grid > *,
  .cctv-record-grid > section > div > * {
    animation: none !important;
  }
}

/* ============================================================================================
   Kill the scrollbar flicker when a filter changes the row count.

   MEASURED, not assumed. Recording the container across a "Today" click:
       t=0ms     inner scrollbar = 15px   PIC SIGN column x = 1079
       t=281ms   inner scrollbar =  0px   PIC SIGN column x = 1086   <- everything jumped 7px
   The table lives in `max-h-[70vh] overflow-auto`. Whenever filtering shrinks the rows below
   that height the inner scrollbar disappears, the container becomes 15px WIDER, and because
   the columns are `table-fixed` with percentage widths they redistribute - so the whole grid
   slides sideways in a single frame. That is the flicker, and it also shows on the right edge
   of the screen as a scrollbar blinking out of existence.

   `scrollbar-gutter: stable` reserves the gutter permanently, so the content width no longer
   depends on whether the scrollbar happens to be showing. The scrollbar still appears and
   disappears as needed - it just no longer moves anything.
   ============================================================================================ */
.logbook-scroll {
  scrollbar-gutter: stable;
}

/* THE SCROLLBAR ITSELF MUST NOT BLINK.
   `scrollbar-gutter: stable` alone fixed the layout shift but NOT the visible blink: the
   gutter stayed reserved while the scrollbar thumb still appeared and vanished as the row
   count crossed the 70vh threshold, and that flicker on the right-hand edge of the table is
   exactly what HIRO reported. So the track is now ALWAYS rendered via `overflow-y: scroll`
   (applied as the Tailwind `overflow-y-scroll` utility on the element, rather than an
   `overflow-y` declaration here, because a class selector would tie with Tailwind's
   `.overflow-auto` utility on specificity and lose on source order - the utility in the class
   attribute is unambiguous).

   The cost is a permanent 15px strip down the right of the table. It is made unobtrusive
   below by keeping it narrow and letting the thumb sit flush when there is nothing to
   scroll, which reads as an empty track rather than a blinking control. */
/* The thumb must stay VISIBLE, not just present. The first pass used a 3px transparent
   border inside a 10px track, which left only a 4px sliver - measured as effectively
   invisible in a 2x crop of the table's right edge, which trades a blink for the user not
   knowing the table scrolls at all. 12px track with a 2px border gives an 8px thumb: quiet,
   but unmistakably a scrollbar. */
.logbook-scroll::-webkit-scrollbar {
  width: 12px;
  height: 12px;
}

/* THE BUG THIS FIXES, found by reading the computed values rather than guessing.
   The thumb was declared `var(--ui-border-strong)`, and that token DOES NOT EXIST in Nuxt UI
   v4 - the real names are --ui-border-muted and --ui-border-accented. An unresolvable var()
   makes the whole declaration invalid, so the thumb fell back to no colour at all. The rule
   still compiled, which is why nothing looked broken in dev-tools; it simply painted nothing.
   Compounding it, the Firefox fallback used --ui-border, which in dark mode resolves to
   oklch(27.9% 0.041 260.031) - the EXACT same value as --ui-bg-elevated, the surface the
   scrollbar sits on. A thumb painted the same colour as its own background is invisible by
   construction, in either theme. That is the real reason the scrollbar was "kurang terlihat
   jelas" on the dark CCTV table.
   --ui-text-dimmed is oklch(55.4%) in dark, a clear step above the 27.9% surface. */
.logbook-scroll::-webkit-scrollbar-track {
  background-color: color-mix(in oklab, var(--ui-text-dimmed) 10%, transparent);
}

/* background-COLOR, not the `background` shorthand: the shorthand would reset
   background-clip back to its initial value and undo the rounded-pill thumb below. */
.logbook-scroll::-webkit-scrollbar-thumb {
  background-color: var(--ui-text-dimmed);
  border-radius: 9999px;
  border: 2px solid transparent;
  background-clip: content-box;
}

.logbook-scroll::-webkit-scrollbar-thumb:hover {
  background-color: var(--ui-text-muted);
  background-clip: content-box;
}

/* Dark mode needs a firmer thumb and a slightly brighter rail than light mode does, so the
   two are set separately instead of hoping one token works on both surfaces. */
.dark .logbook-scroll::-webkit-scrollbar-track {
  background-color: color-mix(in oklab, var(--ui-text-dimmed) 14%, transparent);
}

.dark .logbook-scroll::-webkit-scrollbar-thumb {
  background-color: var(--ui-text-dimmed);
}

.dark .logbook-scroll::-webkit-scrollbar-thumb:hover {
  background-color: var(--ui-text-highlighted);
}

/* Firefox honours the standard properties and ignores the ::-webkit rules entirely, so it
   needs the same dark/light split or it would stay invisible there. */
.logbook-scroll {
  scrollbar-width: thin;
  scrollbar-color: var(--ui-text-dimmed) transparent;
}

.dark .logbook-scroll {
  scrollbar-color: var(--ui-text-muted) transparent;
}

/* -------------------------------------------------------------------------------------------
   HIDE the page scrollbar on the CCTV panel body - keep the scrolling.

   HIRO asked to hide it, NOT remove it. So `overflow-y-scroll` stays exactly as it is: the
   panel body remains a real, scrollable region and the mouse wheel, the keyboard and
   trackpad all keep working. Only the scrollbar's APPEARANCE is suppressed, by giving it
   zero width.

   That also strengthens the flicker fix rather than weakening it. A zero-width scrollbar
   occupies no layout space, so `scrollbar-gutter: stable` now reserves nothing and the
   content width can never change at all - which is strictly more stable than reserving a
   15px gutter.

   Scoped to .cctv-panel-body, which exists only on this page's own UDashboardPanel. The
   standard properties cover Firefox; the ::-webkit rules cover Chrome/Edge. Both are needed,
   because a browser that supports neither would otherwise still paint a scrollbar.
   ------------------------------------------------------------------------------------------- */
.cctv-panel-body {
  scrollbar-width: none;
  -ms-overflow-style: none;
}

.cctv-panel-body::-webkit-scrollbar {
  width: 0;
  height: 0;
}

.cctv-panel-body::-webkit-scrollbar-track {
  background: transparent;
}

.cctv-panel-body::-webkit-scrollbar-thumb {
  background: transparent;
}


/* ------------------------------------------------------------------------------------------
   DELETE-CONFIRMATION MOTION

   Written as plain CSS keyframe animations rather than <Transition> wrappers, because the
   elements are always present once UModal mounts its content - a Vue transition needs a
   v-if/appear to fire, and adding v-ifs purely for timing would put the row details on a
   separate render path from the rest of the dialog.

   Every curve is MONOTONIC (no overshoot, no back/forth). The app-wide rule about avoiding
   scale is about TEXT: a scaled glyph rasterises at the intermediate size and reads soft,
   and a non-monotonic curve can drag the final frame away from the settled state. Neither
   applies to the 44px icon disc, so that one does scale - and it still uses a monotonic
   curve so it lands exactly where it belongs.

   transform here is safe even though the dialog is centred: Tailwind v4 emits the centring
   as the standalone `translate` property, not as `transform`, so animating `transform` on a
   child cannot compose with - or fight - the parent's centring.
   ------------------------------------------------------------------------------------------ */
@keyframes infra-del-icon-in {
  from { opacity: 0; transform: scale(0.86); }
  to   { opacity: 1; transform: scale(1); }
}

@keyframes infra-del-rise {
  from { opacity: 0; transform: translateY(9px); }
  to   { opacity: 1; transform: translateY(0); }
}

/* Slow breath on the danger wash so the dialog reads as "destructive" before a word is read. */
@keyframes infra-del-wash-breathe {
  0%, 100% { opacity: 0.75; transform: scale(1); }
  50%      { opacity: 1;    transform: scale(1.08); }
}

.infra-del-icon {
  animation: infra-del-icon-in 300ms cubic-bezier(0.22, 1, 0.36, 1) both;
}

.infra-del-rise-1 { animation: infra-del-rise 360ms cubic-bezier(0.22, 1, 0.36, 1) 60ms both; }
.infra-del-rise-2 { animation: infra-del-rise 360ms cubic-bezier(0.22, 1, 0.36, 1) 110ms both; }
.infra-del-rise-3 { animation: infra-del-rise 420ms cubic-bezier(0.22, 1, 0.36, 1) 160ms both; }

.infra-del-wash {
  animation: infra-del-wash-breathe 5.5s cubic-bezier(0.4, 0, 0.6, 1) 420ms both;
}

@media (prefers-reduced-motion: reduce) {
  .infra-del-icon,
  .infra-del-rise-1,
  .infra-del-rise-2,
  .infra-del-rise-3,
  .infra-del-wash {
    animation: none !important;
  }
}
</style>
