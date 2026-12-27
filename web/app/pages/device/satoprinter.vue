<script setup lang="ts">
import type { SatoPrinterInput, SatoPrinter } from '~/types'

/**
 * SATO printer register: model, serial, where the printer stands and who is in charge of it.
 *
 * Transcribed from the sheet HIRO pointed at (reff/IMG_20261207_160417.jpg) - Model | SN |
 * Location | PIC, 16 units. Same register shape as the UPS page: a standalone table, admin-only
 * writes, duplicate serials refused by the API.
 */
const { canWrite } = useAuth()
// Write-granted non-admins must reach the editor too, so the action gates follow the
// sato write claim instead of the Admin role (network pages already do this with canWrite('network')).
const isAdmin = computed(() => canWrite('sato'))
const toast = useToast()

const printers = ref<SatoPrinter[]>([])
const loading = ref(true)
const busy = ref(false)
const exporting = ref(false)
const loadError = ref('')
const query = ref('')
// Header sort, same pattern as PC Ledger: default "No" asc = register order as loaded.
type SatoSortKey = 'no' | 'model' | 'serialNumber' | 'location' | 'pic' | 'remarks' | 'status'
const sortKey = ref<SatoSortKey>('no')
const sortDir = ref<'asc' | 'desc'>('asc')

const showEditor = ref(false)
const editingId = ref<number | null>(null)
const formError = ref('')
const draft = reactive<SatoPrinterInput>({ model: '', serialNumber: '', location: '', pic: '', remarks: '' })

const showDelete = ref(false)
const deleteTarget = ref<SatoPrinter | null>(null)

const showView = ref(false)
const viewTarget = ref<SatoPrinter | null>(null)


/**
 * Model, Location and PIC are typed by hand today, and the register already holds the usual
 * spellings - so all three get the same SuggestInput treatment the UPS form gives Brand/Model:
 * pick an existing spelling instead of retyping it.
 */
function valueSuggestions(values: string[]) {
  const counts = new Map<string, number>()
  for (const v of values) {
    const t = v.trim()
    if (t) counts.set(t, (counts.get(t) ?? 0) + 1)
  }
  return [...counts.entries()]
    .sort((a, b) => b[1] - a[1] || a[0].localeCompare(b[0]))
    .map(([value, n]) => ({
      value,
      label: value,
      meta: n === 1 ? 'used once' : `used ${n} times`,
      hint: 'Selected from existing records'
    }))
}

const modelSuggestions = computed(() => valueSuggestions(printers.value.map(p => p.model)))
const locationSuggestions = computed(() => valueSuggestions(printers.value.map(p => p.location)))
const picSuggestions = computed(() => valueSuggestions(printers.value.map(p => p.pic)))

const showMaintenanceChecklist = ref(false)
const maintenanceTarget = ref<SatoPrinter | null>(null)
const showMaintenanceDetails = ref(false)
const maintenanceChecklist = ref([
  { id: 1, description: 'Clean printer head', completed: false },
  { id: 2, description: 'Check label media', completed: false },
  { id: 3, description: 'Inspect cables and connections', completed: false },
  { id: 4, description: 'Test print functionality', completed: false },
  { id: 5, description: 'Update firmware if needed', completed: false },
  { id: 6, description: 'Check for error messages', completed: false },
])

function maintenanceDoneIds(printer: SatoPrinter): number[] {
  if (!printer.maintenanceChecklistJson) return []
  try {
    const parsed = JSON.parse(printer.maintenanceChecklistJson)
    return Array.isArray(parsed) ? parsed.filter((v): v is number => typeof v === 'number') : []
  } catch {
    return []
  }
}

/**
 * Maintained only when the saved checklist has at least one tick. Once a checklist has been
 * recorded it is authoritative (all unticked = Not Maintained, even if a date lingered);
 * rows from before checklist persistence fall back to the date alone.
 */
function isMaintained(printer: SatoPrinter): boolean {
  if (printer.maintenanceChecklistJson != null) return maintenanceDoneIds(printer).length > 0
  return !!printer.lastMaintenanceDate
}

function openMaintenanceChecklist(printer: SatoPrinter) {
  maintenanceTarget.value = printer
  // Restore the last saved ticks instead of resetting: the checklist state is persisted per
  // printer as a JSON array of completed task ids, so reopening shows exactly what was saved.
  const done = new Set(maintenanceDoneIds(printer))
  maintenanceChecklist.value.forEach(task => { task.completed = done.has(task.id) })
  showMaintenanceChecklist.value = true
}

function openMaintenanceDetails(printer: SatoPrinter) {
  maintenanceTarget.value = printer
  showMaintenanceDetails.value = true
}

/** Where the open printer sits inside its 6-month cycle - drives the details modal's progress
 *  bar and countdown. Null when no cycle is running (never maintained, or checklist cleared). */
const detailCycle = computed(() => {
  const t = maintenanceTarget.value
  if (!t?.lastMaintenanceDate || !t?.nextMaintenanceDate) return null
  const last = new Date(t.lastMaintenanceDate).getTime()
  const next = new Date(t.nextMaintenanceDate).getTime()
  const now = Date.now()
  const total = next - last
  const pct = total > 0 ? Math.min(100, Math.max(0, ((now - last) / total) * 100)) : 0
  const diffDays = Math.ceil((next - now) / 86_400_000)
  return { pct: Math.round(pct), overdue: diffDays < 0, days: Math.abs(diffDays), dueToday: diffDays === 0 }
})

/** From the read-only details straight into recording a new maintenance for the same printer. */
function openChecklistFromDetails() {
  if (!maintenanceTarget.value) return
  showMaintenanceDetails.value = false
  openMaintenanceChecklist(maintenanceTarget.value)
}

function formatDate(dateString: string | null): string {
  if (!dateString) return '-'
  const d = new Date(dateString)
  if (Number.isNaN(d.getTime())) return '-'
  return d.toLocaleDateString('en-GB', { day: '2-digit', month: 'short', year: 'numeric' })
}

async function saveMaintenanceChecklist() {
  if (!maintenanceTarget.value || !isAdmin.value) return
  
  const printerId = maintenanceTarget.value.id
  const today = new Date()
  const nextMaintenance = new Date(today)
  nextMaintenance.setMonth(today.getMonth() + 6) // 6 months from now
  
  const doneIds = maintenanceChecklist.value.filter(task => task.completed).map(task => task.id)

  // Update the printer with maintenance dates
  try {
    const updatedPrinter = await apiUpdateSatoPrinter(printerId, {
      model: maintenanceTarget.value.model,
      serialNumber: maintenanceTarget.value.serialNumber,
      location: maintenanceTarget.value.location,
      pic: maintenanceTarget.value.pic,
      remarks: maintenanceTarget.value.remarks,
      lastMaintenanceDate: today.toISOString(),
      nextMaintenanceDate: nextMaintenance.toISOString(),
      maintenanceChecklistJson: JSON.stringify(doneIds)
    })
    
    // Update the local array
    const index = printers.value.findIndex(p => p.id === printerId)
    if (index >= 0) {
      printers.value[index] = updatedPrinter
    }
    maintenanceTarget.value = updatedPrinter
    
    toast.add({ title: doneIds.length ? 'Maintenance completed' : 'Maintenance checklist cleared', color: 'primary' })
    showMaintenanceChecklist.value = false
  } catch (e) {
    toast.add({ title: 'Failed to save maintenance', description: message(e), color: 'error' })
  }
}

/** "08 Dec 2026, 15:00" - the register's registration stamp, read-only in the details dialog. */
function formatStamp(value: string): string {
  const d = new Date(value)
  if (Number.isNaN(d.getTime())) return '-'
  return d.toLocaleString('en-GB', { day: '2-digit', month: 'short', year: 'numeric', hour: '2-digit', minute: '2-digit' })
}

function toggleSort(key: SatoSortKey) {
  if (sortKey.value === key) sortDir.value = sortDir.value === 'asc' ? 'desc' : 'asc'
  else { sortKey.value = key; sortDir.value = 'asc' }
}

const visible = computed(() => {
  const q = query.value.trim().toLowerCase()
  const list = !q
    ? [...printers.value]
    : printers.value.filter((p) =>
        [p.model, p.serialNumber, p.location, p.pic, p.remarks].some((v) => (v || '').toLowerCase().includes(q))
      )
  const key = sortKey.value
  const dir = sortDir.value === 'asc' ? 1 : -1
  const order = new Map(printers.value.map((p, i) => [p.id, i]))
  const text = (a: SatoPrinter, b: SatoPrinter, k: 'model' | 'serialNumber' | 'location' | 'pic' | 'remarks') =>
    String(a[k] ?? '').localeCompare(String(b[k] ?? ''), undefined, { sensitivity: 'base', numeric: true }) * dir
  return list.sort((a, b) => {
    if (key === 'no') return ((order.get(a.id) ?? 0) - (order.get(b.id) ?? 0)) * dir
    if (key === 'status') {
      // Maintained group first (asc), oldest last-maintenance first inside it - the stalest
      // maintained printer is the one worth seeing at the top. Desc reverses the whole order.
      const group = (isMaintained(a) ? 0 : 1) - (isMaintained(b) ? 0 : 1)
      if (group !== 0) return group * dir
      const ta = a.lastMaintenanceDate ? new Date(a.lastMaintenanceDate).getTime() : 0
      const tb = b.lastMaintenanceDate ? new Date(b.lastMaintenanceDate).getTime() : 0
      if (ta !== tb) return (ta - tb) * dir
      return text(a, b, 'serialNumber')
    }
    return text(a, b, key)
  })
})

function message(e: unknown): string {
  const m = (e as { data?: { message?: string } })?.data?.message
  return m || (e as Error)?.message || 'Something went wrong.'
}

async function load() {
  loading.value = true
  loadError.value = ''
  try {
    printers.value = await apiListSatoPrinters()
  } catch (e) {
    loadError.value = message(e)
  } finally {
    loading.value = false
  }
}

/**
 * NEW form only: land the caret in Model the moment the dialog opens, so Add printer is
 * keyboard-ready (HIRO request 2026-12-21). Edit opens on the printer's own values and is
 * left alone. Retried once on the next frame because UModal teleports its content into
 * <body> during the open transition.
 */
watch(showEditor, (open) => {
  if (!open || editingId.value !== null) return
  nextTick(() => {
    const focus = () => document.querySelector<HTMLInputElement>(
      '.network-modal-glow[data-state="open"] input[placeholder="e.g. CL4NX 305dpi"]')?.focus()
    if (!focus()) requestAnimationFrame(focus)
  })
})

function openAdd() {
  if (!isAdmin.value) return
  editingId.value = null
  Object.assign(draft, { model: '', serialNumber: '', location: '', pic: '', remarks: '' })
  formError.value = ''
  showEditor.value = true
}

function openEdit(printer: SatoPrinter) {
  if (!isAdmin.value) return
  editingId.value = printer.id
  Object.assign(draft, {
    model: printer.model,
    serialNumber: printer.serialNumber,
    location: printer.location,
    pic: printer.pic,
    remarks: printer.remarks ?? ''
  })
  formError.value = ''
  showEditor.value = true
}

async function save() {
  if (!isAdmin.value || busy.value) return
  if (!draft.model.trim()) { formError.value = 'Model is required.'; return }
  if (!draft.serialNumber.trim()) { formError.value = 'Serial number is required.'; return }
  if (!draft.location.trim()) { formError.value = 'Location is required.'; return }
  if (!draft.pic.trim()) { formError.value = 'PIC is required.'; return }

  busy.value = true
  formError.value = ''
  try {
    const payload: SatoPrinterInput = {
      model: draft.model.trim(),
      serialNumber: draft.serialNumber.trim(),
      location: draft.location.trim(),
      pic: draft.pic.trim(),
      remarks: draft.remarks.trim()
    }
    if (editingId.value === null) {
      const saved = await apiCreateSatoPrinter(payload)
      printers.value.push(saved)
      toast.add({ title: 'Printer added', color: 'primary' })
    } else {
      const saved = await apiUpdateSatoPrinter(editingId.value, payload)
      const idx = printers.value.findIndex((p) => p.id === editingId.value)
      if (idx >= 0) printers.value[idx] = saved
      toast.add({ title: 'Printer updated', color: 'primary' })
    }
    showEditor.value = false
  } catch (e) {
    // The API refuses a duplicate serial; show its sentence instead of inventing one.
    formError.value = message(e)
  } finally {
    busy.value = false
  }
}

function openView(printer: SatoPrinter) {
  viewTarget.value = printer
  showView.value = true
}

function askDelete(printer: SatoPrinter) {
  if (!isAdmin.value) return
  deleteTarget.value = printer
  showDelete.value = true
}

async function confirmDelete() {
  const printer = deleteTarget.value
  if (!printer || busy.value) return
  busy.value = true
  try {
    await apiDeleteSatoPrinter(printer.id)
    printers.value = printers.value.filter((p) => p.id !== printer.id)
    showDelete.value = false
    deleteTarget.value = null
    toast.add({ title: 'Printer deleted', color: 'primary' })
  } catch (e) {
    toast.add({ title: 'Could not delete printer', description: message(e), color: 'error' })
  } finally {
    busy.value = false
  }
}

/**
 * Export the register AS SEEN (search filter applied) as a print-ready sheet: dark title band,
 * a summary strip that counts maintained / not maintained / overdue at a glance, frozen +
 * filterable header, banded rows, status cells tinted like the on-screen pill, real Excel
 * dates, and the completed checklist spelled out per printer. "Overdue" (next maintenance
 * already passed) is the one fact the table only shows implicitly, so its Next Maintenance
 * cell gets an amber mark. ExcelJS loads on click only, same as the other registers.
 */
async function exportExcel() {
  const data = visible.value
  if (!data.length) {
    toast.add({
      title: 'Nothing to export',
      description: query.value.trim() ? `No printers match "${query.value.trim()}".` : 'The register is empty.',
      icon: 'i-lucide-info',
      color: 'warning'
    })
    return
  }
  exporting.value = true
  try {
    const ExcelJS = (await import('exceljs')).default ?? (await import('exceljs'))
    const wb = new (ExcelJS as any).Workbook()
    wb.creator = 'INFRA-CAP'
    wb.created = new Date()

    const today = new Date()
    const isOverdue = (p: SatoPrinter) => isMaintained(p) && !!p.nextMaintenanceDate && new Date(p.nextMaintenanceDate) < today
    const maintainedCount = data.filter(isMaintained).length
    const overdueCount = data.filter(isOverdue).length

    const ws = wb.addWorksheet('Sato Printers', { views: [{ state: 'frozen', ySplit: 4 }] })
    ws.pageSetup = { orientation: 'landscape', paperSize: 9, fitToPage: true, fitToWidth: 1, fitToHeight: 0 }
    ws.pageMargins = { left: 0.25, right: 0.25, top: 0.4, bottom: 0.4, header: 0.2, footer: 0.2 }
    ws.oddFooter = { center: { text: 'INFRA-CAP · Sato Printer Register · Page &P of &N', size: 9 } }
    ws.printTitlesRow = '1:4'
    const WIDTHS = [6, 18, 16, 22, 20, 34, 17, 12, 15, 15, 46]
    WIDTHS.forEach((w: number, i: number) => { ws.getColumn(i + 1).width = w })

    const line = { style: 'thin', color: { argb: 'FFD0D7DE' } }
    const border = { top: line, left: line, bottom: line, right: line }
    const darkFill = { type: 'pattern', pattern: 'solid', fgColor: { argb: 'FF233D4D' } }
    const lightFill = { type: 'pattern', pattern: 'solid', fgColor: { argb: 'FFEFF3F6' } }
    const bandFill = { type: 'pattern', pattern: 'solid', fgColor: { argb: 'FFF2F6F8' } }

    // --- title band + context lines ---
    ws.mergeCells(1, 1, 1, WIDTHS.length)
    const title = ws.getCell(1, 1)
    title.value = 'SATO PRINTER REGISTER'
    title.font = { bold: true, size: 15, color: { argb: 'FFFFFFFF' } }
    title.fill = darkFill
    title.alignment = { vertical: 'middle', indent: 1 }
    ws.getRow(1).height = 28

    ws.mergeCells(2, 1, 2, WIDTHS.length)
    const sub = ws.getCell(2, 1)
    const day = today.toLocaleDateString('en-GB', { day: '2-digit', month: 'short', year: 'numeric' })
    sub.value = `INFRA-CAP · Exported ${day} · ${data.length} printer${data.length === 1 ? '' : 's'}${query.value.trim() ? ` · Filtered by "${query.value.trim()}"` : ''}`
    sub.font = { size: 10, italic: true, color: { argb: 'FF5B6B7A' } }
    sub.fill = lightFill
    sub.alignment = { vertical: 'middle', indent: 1 }
    ws.getRow(2).height = 19

    ws.mergeCells(3, 1, 3, WIDTHS.length)
    const sum = ws.getCell(3, 1)
    sum.value = {
      richText: [
        { font: { bold: true, color: { argb: 'FF0B7A43' } }, text: `Maintained: ${maintainedCount}    ` },
        { font: { bold: true, color: { argb: 'FFB42318' } }, text: `Not maintained: ${data.length - maintainedCount}    ` },
        { font: { bold: true, color: { argb: 'FFB54708' } }, text: `Overdue: ${overdueCount}` }
      ]
    }
    sum.fill = lightFill
    sum.alignment = { vertical: 'middle', indent: 1 }
    ws.getRow(3).height = 19

    // --- header (row 4) ---
    const headers = ['No', 'Model', 'Serial Number', 'Location', 'PIC', 'Remarks', 'Maintenance Status', 'Tasks Done', 'Last Maintenance', 'Next Maintenance', 'Completed Tasks']
    headers.forEach((h, i) => {
      const c = ws.getCell(4, i + 1)
      c.value = h.toUpperCase()
      c.font = { bold: true, size: 11, color: { argb: 'FFFFFFFF' } }
      c.fill = darkFill
      c.alignment = { horizontal: 'center', vertical: 'middle', wrapText: true }
      c.border = border
    })
    ws.getRow(4).height = 32
    ws.autoFilter = { from: { row: 4, column: 1 }, to: { row: 4, column: headers.length } }

    // --- data (row 5+) ---
    data.forEach((p, i) => {
      const r = 5 + i
      ws.getRow(r).height = 30
      const doneIds = maintenanceDoneIds(p)
      const doneTasks = maintenanceChecklist.value.filter(t => doneIds.includes(t.id))
      const maintained = isMaintained(p)
      const band = i % 2 === 1 ? bandFill : undefined
      const set = (col: number, value: unknown) => {
        const c = ws.getCell(r, col)
        c.value = value as any
        c.border = border
        c.font = { size: 11 }
        if (band) c.fill = band
        return c
      }

      set(1, i + 1).alignment = { horizontal: 'center', vertical: 'middle' }
      set(2, p.model).font = { size: 11, bold: true }
      set(3, p.serialNumber)
      set(4, p.location).alignment = { vertical: 'middle', wrapText: true }
      set(5, p.pic).alignment = { vertical: 'middle', wrapText: true }
      set(6, p.remarks || '—').alignment = { vertical: 'middle', wrapText: true }

      const status = set(7, maintained ? 'Maintained' : 'Not Maintained')
      status.alignment = { horizontal: 'center', vertical: 'middle', wrapText: true }
      status.font = { size: 11, bold: true, color: { argb: maintained ? 'FF0B7A43' : 'FFB42318' } }
      status.fill = { type: 'pattern', pattern: 'solid', fgColor: { argb: maintained ? 'FFD9F2E3' : 'FFFDE3E3' } }

      set(8, p.maintenanceChecklistJson != null ? `${doneIds.length}/6` : '—').alignment = { horizontal: 'center', vertical: 'middle' }

      const dateCell = (col: number, iso: string | null) => {
        const c = set(col, iso ? new Date(iso) : '—')
        if (iso) c.numFmt = 'dd-mmm-yyyy'
        else c.font = { size: 11, color: { argb: 'FF5B6B7A' } }
        c.alignment = { horizontal: 'center', vertical: 'middle' }
        return c
      }
      dateCell(9, p.lastMaintenanceDate)
      const next = dateCell(10, p.nextMaintenanceDate)
      if (isOverdue(p)) {
        next.fill = { type: 'pattern', pattern: 'solid', fgColor: { argb: 'FFFFE8C2' } }
        next.font = { size: 11, bold: true, color: { argb: 'FFB54708' } }
      }

      const tasks = set(11, p.maintenanceChecklistJson == null
        ? 'Not recorded'
        : doneTasks.length
          ? doneTasks.map(t => t.description).join('; ')
          : 'None — checklist cleared')
      tasks.alignment = { vertical: 'middle', wrapText: true }
    })

    // --- footer totals ---
    const footRow = 5 + data.length
    ws.mergeCells(footRow, 1, footRow, WIDTHS.length)
    const foot = ws.getCell(footRow, 1)
    foot.value = `Total: ${data.length} printer${data.length === 1 ? '' : 's'} · Maintained ${maintainedCount} · Not maintained ${data.length - maintainedCount} · Overdue ${overdueCount}`
    foot.font = { bold: true, size: 11, color: { argb: 'FF233D4D' } }
    foot.fill = lightFill
    foot.alignment = { vertical: 'middle', indent: 1 }
    foot.border = border
    ws.getRow(footRow).height = 22

    const buf = await wb.xlsx.writeBuffer()
    const blob = new Blob([buf], { type: 'application/vnd.openxmlformats-officedocument.spreadsheetml.sheet' })
    const url = URL.createObjectURL(blob)
    const stamp = new Date().toISOString().slice(0, 10)
    const suffix = query.value.trim() ? '_filtered' : ''
    const a = document.createElement('a')
    a.href = url
    a.download = `sato-printer-register_${stamp}${suffix}.xlsx`
    document.body.appendChild(a)
    a.click()
    a.remove()
    setTimeout(() => URL.revokeObjectURL(url), 2000)
    toast.add({
      title: 'Export ready',
      description: `${data.length} printer${data.length === 1 ? '' : 's'} written to sato-printer-register_${stamp}${suffix}.xlsx`,
      icon: 'i-lucide-file-spreadsheet',
      color: 'primary'
    })
  } catch (e) {
    console.error('[sato-printer export]', e)
    toast.add({ title: 'Export failed', description: String((e as Error)?.message ?? e), icon: 'i-lucide-triangle-alert', color: 'error' })
  } finally {
    exporting.value = false
  }
}

onMounted(load)
</script>

<template>
  <UDashboardPanel :ui="{ body: 'p-6' }">
    <template #header><PageHeader title="SATO Printer" /></template>

    <template #body>
      <div class="space-y-6">
        <!-- Register header: same shape as the other Device Ledger sheets (title mark left, actions right). -->
        <div class="anim-fade-up rounded-lg border border-default bg-elevated p-4">
          <div class="flex flex-wrap items-center justify-between gap-3">
            <div class="flex min-w-0 items-center gap-3">
              <!-- title-boot: shared boot sequence (plate spring + ring ping + scanline) and the
                   .pl-title-glyph wrapper that carries the ignition, so the icon below keeps its own
                   3.6s pc-add-tilt sway. Defined once in assets/css/main.css. -->
              <span class="title-boot grid size-12 shrink-0 place-items-center rounded-xl bg-primary/10 text-primary ring-1 ring-inset ring-primary/20" aria-hidden="true">
                <RecordAddIcon size="lg" random-halo>
                  <span class="pl-title-glyph">
                    <SatoPrinterIcon class="pc-add-tilt size-8" />
                  </span>
                </RecordAddIcon>
              </span>
              <div class="min-w-0">
                <h1 class="text-lg font-bold tracking-wide">SATO Printer Register</h1>
                <p class="text-xs text-muted">
                  SATO label printers
                  <span v-if="!loading"> · {{ printers.length }} printer{{ printers.length === 1 ? '' : 's' }}</span>
                </p>
              </div>
            </div>

            <div class="flex flex-wrap items-center gap-2">
              <UInput v-model="query" icon="i-lucide-search" placeholder="Search model, S/N, location, PIC, remarks..." class="w-72" :ui="{ base: 'h-9' }">
                <template v-if="query" #trailing>
                  <UButton color="neutral" variant="link" icon="i-lucide-x" size="xs" aria-label="Clear search" @click="query = ''" />
                </template>
              </UInput>

              <UButton
                :color="'soft' as any"
                label="Excel"
                :loading="exporting"
                :disabled="loading || !printers.length"
                class="toolbar-line-hover toolbar-line-hover--excel"
                @click="exportExcel"
              >
                <template #leading><ToolbarStrokeIcon :name="exporting ? 'loading' : 'excel'" /></template>
              </UButton>

              <UButton
                v-if="canWrite('sato')"
                color="primary"
                label="Add printer" class="record-add-hover stable-hover-hitbox"
                @click="openAdd"
              >
                <template #leading><ChannelAddIcon /></template>
              </UButton>
            </div>
          </div>
        </div>

        <UAlert v-if="loadError" color="error" variant="soft" icon="i-lucide-triangle-alert" :title="loadError" />

        <div class="anim-fade-up overflow-hidden rounded-xl border border-default bg-elevated">
          <div class="max-h-[70vh] overflow-y-auto overflow-x-auto">
            <table class="w-full min-w-[880px] border-collapse text-sm">
              <thead class="sticky top-0 z-10 bg-elevated">
                <tr class="border-b border-default text-[11px] uppercase tracking-wider text-primary">
                  <th class="w-16 cursor-pointer select-none px-3 py-2.5 text-left font-semibold" :aria-sort="sortKey === 'no' ? (sortDir === 'asc' ? 'ascending' : 'descending') : undefined" @click="toggleSort('no')">
                    <span class="inline-flex min-w-0 items-center gap-1">No<UIcon v-if="sortKey === 'no'" :name="sortDir === 'asc' ? 'i-lucide-arrow-up' : 'i-lucide-arrow-down'" class="size-3" /></span>
                  </th>
                  <th class="cursor-pointer select-none px-3 py-2.5 text-left font-semibold" :aria-sort="sortKey === 'model' ? (sortDir === 'asc' ? 'ascending' : 'descending') : undefined" @click="toggleSort('model')">
                    <span class="inline-flex min-w-0 items-center gap-1">Model<UIcon v-if="sortKey === 'model'" :name="sortDir === 'asc' ? 'i-lucide-arrow-up' : 'i-lucide-arrow-down'" class="size-3" /></span>
                  </th>
                  <th class="cursor-pointer select-none px-3 py-2.5 text-left font-semibold" :aria-sort="sortKey === 'serialNumber' ? (sortDir === 'asc' ? 'ascending' : 'descending') : undefined" @click="toggleSort('serialNumber')">
                    <span class="inline-flex min-w-0 items-center gap-1">SN<UIcon v-if="sortKey === 'serialNumber'" :name="sortDir === 'asc' ? 'i-lucide-arrow-up' : 'i-lucide-arrow-down'" class="size-3" /></span>
                  </th>
                  <th class="cursor-pointer select-none px-3 py-2.5 text-left font-semibold" :aria-sort="sortKey === 'location' ? (sortDir === 'asc' ? 'ascending' : 'descending') : undefined" @click="toggleSort('location')">
                    <span class="inline-flex min-w-0 items-center gap-1">Location<UIcon v-if="sortKey === 'location'" :name="sortDir === 'asc' ? 'i-lucide-arrow-up' : 'i-lucide-arrow-down'" class="size-3" /></span>
                  </th>
                  <th class="cursor-pointer select-none px-3 py-2.5 text-left font-semibold" :aria-sort="sortKey === 'pic' ? (sortDir === 'asc' ? 'ascending' : 'descending') : undefined" @click="toggleSort('pic')">
                    <span class="inline-flex min-w-0 items-center gap-1">PIC<UIcon v-if="sortKey === 'pic'" :name="sortDir === 'asc' ? 'i-lucide-arrow-up' : 'i-lucide-arrow-down'" class="size-3" /></span>
                  </th>
                  <th class="cursor-pointer select-none px-3 py-2.5 text-left font-semibold" :aria-sort="sortKey === 'remarks' ? (sortDir === 'asc' ? 'ascending' : 'descending') : undefined" @click="toggleSort('remarks')">
                    <span class="inline-flex min-w-0 items-center gap-1">Remarks<UIcon v-if="sortKey === 'remarks'" :name="sortDir === 'asc' ? 'i-lucide-arrow-up' : 'i-lucide-arrow-down'" class="size-3" /></span>
                  </th>
                  <th class="cursor-pointer select-none px-3 py-2.5 text-left font-semibold" :aria-sort="sortKey === 'status' ? (sortDir === 'asc' ? 'ascending' : 'descending') : undefined" @click="toggleSort('status')">
                    <span class="inline-flex min-w-0 items-center gap-1">Maintenance Status<UIcon v-if="sortKey === 'status'" :name="sortDir === 'asc' ? 'i-lucide-arrow-up' : 'i-lucide-arrow-down'" class="size-3" /></span>
                  </th>
                  <th class="w-28 px-3 py-2.5 text-right font-semibold">Actions</th>
                </tr>
              </thead>
              <tbody>
                <tr
                  v-for="(printer, index) in visible"
                  :key="printer.id"
                  class="border-b border-default/60 transition-colors last:border-0 hover:bg-primary/5"
                >
                  <td class="px-3 py-2.5 tabular-nums text-muted">{{ index + 1 }}</td>
                  <td class="px-3 py-2.5 font-medium text-highlighted">{{ printer.model }}</td>
                  <td class="px-3 py-2.5 font-mono text-xs text-default">{{ printer.serialNumber }}</td>
                  <td class="px-3 py-2.5 text-default">{{ printer.location }}</td>
                  <td class="px-3 py-2.5 text-default">{{ printer.pic }}</td>
                  <td class="max-w-[220px] truncate px-3 py-2.5 text-sm text-muted" :title="printer.remarks || ''">{{ printer.remarks || '—' }}</td>
                  <td class="px-3 py-2.5 text-sm">
                    <div class="flex items-center gap-2">
                      <span
                        class="inline-flex items-center gap-1.5 rounded-full px-2 py-0.5 text-[11px] font-medium ring-1 ring-inset"
                        :class="isMaintained(printer)
                          ? 'bg-primary/10 text-primary ring-primary/25'
                          : 'bg-error/10 text-error ring-error/25'"
                      >
                        <span
                          class="size-1.5 rounded-full"
                          :class="isMaintained(printer) ? 'bg-primary' : 'bg-error'"
                        />
                        {{ isMaintained(printer) ? 'Maintained' : 'Not Maintained' }}
                      </span>
                      <span
                        v-if="printer.maintenanceChecklistJson != null"
                        class="text-[11px] tabular-nums text-muted"
                        :title="`${maintenanceDoneIds(printer).length} of ${maintenanceChecklist.length} maintenance tasks done`"
                      >
                        {{ maintenanceDoneIds(printer).length }}/{{ maintenanceChecklist.length }}
                      </span>
                      <button
                        v-if="printer.lastMaintenanceDate"
                        type="button"
                        data-slot="base"
                        class="sato-cal-btn inline-flex items-center rounded-md p-1 text-xs font-medium text-muted outline-primary/30 transition-colors hover:bg-primary/10 hover:text-primary active:bg-primary/10 focus-visible:outline-3"
                        :aria-label="`Maintenance details for printer ${printer.serialNumber}`"
                        :title="`Last maintenance: ${formatDate(printer.lastMaintenanceDate)}`"
                        @click="openMaintenanceDetails(printer)"
                      >
                        <svg class="size-3.5" viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="1.8" stroke-linecap="round" stroke-linejoin="round" aria-hidden="true">
                          <path d="M8 2v4" />
                          <path d="M16 2v4" />
                          <rect x="3" y="4" width="18" height="18" rx="2" />
                          <path d="M3 10h18" />
                        </svg>
                      </button>
                    </div>
                  </td>
                  <td class="px-3 py-1.5">
                    <div class="flex justify-end gap-1">
                      <!-- Native xs ghost buttons, the same construction (and icon animations) as the UPS
                           row actions: three reactive vendor buttons per row is wasted work. -->
                      <button
                        type="button"
                        data-slot="base"
                        class="inline-flex items-center rounded-md p-1 text-xs font-medium text-primary outline-primary/30 transition-colors hover:bg-primary/10 active:bg-primary/10 focus-visible:outline-3 sato-eye-hover"
                        :aria-label="`View details for printer ${printer.serialNumber}`"
                        title="View details"
                        @click="openView(printer)"
                      >
                        <span class="sato-eye">
                          <svg class="size-4" viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="1.8" stroke-linecap="round" stroke-linejoin="round" aria-hidden="true">
                            <path class="sato-eye-outline" d="M2 12s3.5-6 10-6 10 6 10 6-3.5 6-10 6S2 12 2 12Z" />
                            <circle class="sato-eye-iris" cx="12" cy="12" r="2.5" />
                          </svg>
                        </span>
                      </button>
                      <button
                        type="button"
                        data-slot="base"
                        class="inline-flex items-center rounded-md p-1 text-xs font-medium text-default transition-colors hover:bg-elevated active:bg-elevated outline-inverted/25 focus-visible:outline-3 disabled:cursor-not-allowed disabled:opacity-75 pencil-hover"
                        :aria-label="`Edit printer ${printer.serialNumber}`"
                        title="Edit"
                        :disabled="busy"
                        v-if="canWrite('sato')" @click="openEdit(printer)"
                      >
                        <PencilIcon class="size-4" data-slot="leadingIcon" />
                      </button>
                      <button
                        type="button"
                        data-slot="base"
                        class="inline-flex items-center rounded-md p-1 text-xs font-medium text-error transition-colors hover:bg-error/10 active:bg-error/10 outline-error/25 focus-visible:outline-3 disabled:cursor-not-allowed disabled:opacity-75 trash-bin-hover"
                        :aria-label="`Delete printer ${printer.serialNumber}`"
                        title="Delete"
                        :disabled="busy"
                        v-if="canWrite('sato')" @click="askDelete(printer)"
                      >
                        <TrashBinIcon class="size-4" data-slot="leadingIcon" />
                      </button>
                      <button
                        type="button"
                        data-slot="base"
                        class="inline-flex items-center rounded-md p-1 text-xs font-medium text-primary transition-colors hover:bg-primary/10 active:bg-primary/10 focus-visible:outline-3 maintenance-check-hover"
                        :aria-label="`Maintenance checklist for ${printer.serialNumber}`"
                        title="Maintenance Checklist"
                        @click="openMaintenanceChecklist(printer)"
                      >
                        <svg class="size-4" viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="1.8" stroke-linecap="round" stroke-linejoin="round" aria-hidden="true">
                          <path d="M14 2H6a2 2 0 0 0-2 2v16a2 2 0 0 0 2 2h12a2 2 0 0 0 2-2V4a2 2 0 0 0-2-2z" />
                          <path d="M14 2v6h6" />
                          <path d="M16 13H8" />
                          <path d="M16 17H8" />
                          <path d="M10 9H9" />
                        </svg>
                      </button>
                    </div>
                  </td>
                </tr>

                <tr v-if="loading">
                  <td :colspan="6" class="px-3 py-12 text-center text-sm text-muted">Loading SATO printer register…</td>
                </tr>
                <tr v-else-if="!visible.length">
                  <td :colspan="6" class="px-3 py-12 text-center text-sm text-muted">
                    {{ query ? `No printer matches "${query}".` : 'No printers registered yet.' }}
                  </td>
                </tr>
              </tbody>
            </table>
          </div>

          <div v-if="!loading && visible.length" class="flex items-center justify-between gap-3 border-t border-default bg-default/30 px-4 py-2.5 text-xs text-muted">
            <span>{{ visible.length }} {{ visible.length === 1 ? 'printer' : 'printers' }}</span>
            <span class="tabular-nums">Showing {{ visible.length }} of {{ printers.length }}</span>
          </div>
        </div>
      </div>

      <!-- ---------------- add / edit ---------------- -->
      <UModal v-if="isAdmin" v-model:open="showEditor" :dismissible="!busy" :close="!busy" :ui="{ content: 'w-full max-w-2xl network-modal-glow' }">
        <template #content>
          <div class="flex flex-col">
            <div class="flex items-center gap-3 border-b border-default px-5 py-4">
              <span class="grid size-9 shrink-0 place-items-center rounded-lg bg-primary/10 text-primary ring-1 ring-inset ring-primary/20">
                <RecordAddIcon :name="editingId !== null ? 'i-lucide-pencil' : 'channel-add'" />
              </span>
              <div class="min-w-0 flex-1">
                <h2 class="text-sm font-semibold leading-tight">{{ editingId !== null ? 'Edit printer' : 'New printer' }}</h2>
                <p class="text-xs text-muted">
                  {{ editingId !== null ? 'Changes are written to the register immediately.' : 'Add a SATO printer to the register.' }}
                </p>
              </div>
              <button
                type="button"
                class="grid size-8 shrink-0 place-items-center rounded-lg text-muted transition-colors hover:bg-error/10 hover:text-error focus-visible:outline-2 focus-visible:outline-error disabled:cursor-not-allowed disabled:opacity-50"
                aria-label="Close printer form"
                :disabled="busy"
                @click="showEditor = false"
              >
                <svg class="size-4" viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="2" stroke-linecap="round" aria-hidden="true"><path d="M18 6 6 18M6 6l12 12" /></svg>
              </button>
            </div>

            <form @submit.prevent="save">
              <div class="space-y-5 px-5 pb-4 pt-4">
                <p class="flex items-center gap-2 text-[11px] font-semibold uppercase tracking-wider text-muted">
                  <UIcon name="i-lucide-printer" class="size-3.5" />
                  Printer details
                </p>
                <!-- 2x2 rather than one full-width row each: Model, S/N, Location and PIC are short
                     values, so pairing them keeps the dialog two rows of inputs instead of four.
                     Model, Location and PIC are pickers from the register's own spellings. -->
                <div class="grid gap-3 sm:grid-cols-2">
                  <div>
                    <label class="mb-1.5 block text-sm font-medium text-highlighted">Model</label>
                    <SuggestInput
                      v-model="draft.model"
                      :suggestions="modelSuggestions"
                      placeholder="e.g. CL4NX 305dpi"
                      header="Model already in the register"
                      header-bottom-gap
                    />
                  </div>
                  <!-- h-9 to match SuggestInput's own height: the two rows of the grid have to line up,
                       and a 4px difference between them reads as sloppy rather than as a style. -->
                  <fieldset :disabled="busy">
                    <legend class="mb-1.5 text-sm font-medium text-highlighted">S/N</legend>
                    <UInput v-model="draft.serialNumber" class="w-full" maxlength="60" placeholder="e.g. CH101611" :ui="{ base: 'h-9' }" :disabled="busy" />
                  </fieldset>
                  <div>
                    <label class="mb-1.5 block text-sm font-medium text-highlighted">Location</label>
                    <SuggestInput
                      v-model="draft.location"
                      :suggestions="locationSuggestions"
                      placeholder="e.g. Packing Line 1 PC 3"
                      header="Location already in the register"
                      header-bottom-gap
                    />
                  </div>
                  <div>
                    <label class="mb-1.5 block text-sm font-medium text-highlighted">PIC</label>
                    <SuggestInput
                      v-model="draft.pic"
                      :suggestions="picSuggestions"
                      placeholder="PIC Name"
                      header="PIC already in the register"
                      header-bottom-gap
                    />
                  </div>
                  <div class="sm:col-span-2">
                    <label class="mb-1.5 block text-sm font-medium text-highlighted">Remarks</label>
                    <UTextarea
                      v-model="draft.remarks"
                      class="w-full"
                      :rows="2"
                      maxlength="500"
                      placeholder="Optional notes about this printer"
                      :disabled="busy"
                    />
                  </div>
                </div>

                <!-- Reserved, so a validation message never makes the dialog grow. -->
                <p role="alert" class="min-h-5 text-xs text-error">{{ formError }}</p>
              </div>

              <div class="flex items-center justify-end gap-2 border-t border-default px-5 py-3">
                <UButton :color="'red' as any" variant="ghost" icon="basil:cancel-outline" label="Cancel" class="cancel-hover" :disabled="busy" @click="showEditor = false" />
                <UButton
                  color="primary"
                  :class="editingId !== null ? 'record-save-hover' : 'channel-add-hover'"
                  :label="editingId !== null ? 'Save changes' : 'Add printer'"
                  :loading="busy"
                  @click="save"
                >
                  <template #leading>
                    <SaveIcon v-if="editingId !== null" />
                    <ChannelAddIcon v-else />
                  </template>
                </UButton>
              </div>
            </form>
          </div>
        </template>
      </UModal>

      <!-- ---------------- maintenance checklist ---------------- -->
      <UModal v-model:open="showMaintenanceChecklist" :ui="{ content: 'w-full max-w-lg network-modal-glow' }">
        <template #content>
          <div v-if="maintenanceTarget" class="sato-maint-modal-in flex flex-col">
            <div class="flex items-center gap-3 border-b border-default px-5 py-4">
              <span class="sato-maint-glyph grid size-9 shrink-0 place-items-center rounded-lg bg-primary/10 text-primary ring-1 ring-inset ring-primary/20">
                <svg class="size-5" viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="1.8" stroke-linecap="round" stroke-linejoin="round" aria-hidden="true">
                  <path d="M14 2H6a2 2 0 0 0-2 2v16a2 2 0 0 0 2 2h12a2 2 0 0 0 2-2V4a2 2 0 0 0-2-2z" />
                  <path d="M14 2v6h6" />
                  <path d="M16 13H8" />
                  <path d="M16 17H8" />
                  <path d="M10 9H9" />
                </svg>
              </span>
              <div class="min-w-0 flex-1">
                <h2 class="text-sm font-semibold leading-tight">Maintenance Checklist</h2>
                <p class="text-xs text-muted">{{ maintenanceTarget.model }} · {{ maintenanceTarget.serialNumber }}</p>
              </div>
              <button
                type="button"
                class="sato-close-btn grid size-8 shrink-0 place-items-center rounded-lg text-muted transition-colors hover:bg-error/10 hover:text-error focus-visible:outline-2 focus-visible:outline-error"
                aria-label="Close maintenance checklist"
                @click="showMaintenanceChecklist = false"
              >
                <svg class="size-4" viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="2" stroke-linecap="round" aria-hidden="true"><path d="M18 6 6 18M6 6l12 12" /></svg>
              </button>
            </div>

            <div class="px-5 pb-4 pt-4">
              <div class="mb-4 flex items-center justify-between">
                <h3 class="text-sm font-medium">Maintenance Tasks</h3>
                <span class="text-xs text-muted">{{ maintenanceChecklist.length }} tasks</span>
              </div>

              <div class="space-y-3">
                <div
                  v-for="(task, taskIndex) in maintenanceChecklist"
                  :key="task.id"
                  class="sato-maint-row flex items-center gap-3"
                  :style="{ animationDelay: `${taskIndex * 45}ms` }"
                >
                  <UCheckbox v-model="task.completed" :disabled="!isAdmin" />
                  <span
                    class="select-none transition-colors duration-200"
                    :class="[task.completed ? 'text-muted line-through' : 'text-default', isAdmin ? 'cursor-pointer' : 'cursor-default', isAdmin && !task.completed && 'hover:text-primary']"
                    @click="isAdmin && (task.completed = !task.completed)"
                  >{{ task.description }}</span>
                </div>
              </div>

              <div class="mt-6 flex items-center justify-between">
                <div class="text-xs text-muted">
                  <span v-if="maintenanceTarget.lastMaintenanceDate">Last maintenance: {{ formatDate(maintenanceTarget.lastMaintenanceDate) }}</span>
                  <span v-else class="text-red-500">No maintenance recorded yet</span>
                </div>
                <UButton
                  color="primary"
                  variant="solid"
                  class="record-save-hover"
                  :label="maintenanceTarget.lastMaintenanceDate ? 'Update Maintenance' : 'Complete Maintenance'"
                  :disabled="!isAdmin"
                  @click="saveMaintenanceChecklist"
                >
                  <template #leading>
                    <SaveIcon />
                  </template>
                </UButton>
              </div>
            </div>
          </div>
        </template>
      </UModal>

      <!-- ---------------- maintenance details ---------------- -->
      <UModal v-model:open="showMaintenanceDetails" :ui="{ content: 'w-full max-w-md network-modal-glow' }">
        <template #content>
          <div v-if="maintenanceTarget" class="sato-maint-modal-in flex flex-col">
            <div class="flex items-center gap-3 border-b border-default px-5 py-4">
              <span class="sato-maint-glyph grid size-9 shrink-0 place-items-center rounded-lg bg-primary/10 text-primary ring-1 ring-inset ring-primary/20">
                <svg class="size-5" viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="1.8" stroke-linecap="round" stroke-linejoin="round" aria-hidden="true">
                  <path d="M14 2H6a2 2 0 0 0-2 2v16a2 2 0 0 0 2 2h12a2 2 0 0 0 2-2V4a2 2 0 0 0-2-2z" />
                  <path d="M14 2v6h6" />
                  <path d="M16 13H8" />
                  <path d="M16 17H8" />
                  <path d="M10 9H9" />
                </svg>
              </span>
              <div class="min-w-0 flex-1">
                <h2 class="text-sm font-semibold leading-tight">Maintenance Details</h2>
                <p class="text-xs text-muted">{{ maintenanceTarget.model }} · {{ maintenanceTarget.serialNumber }}</p>
              </div>
              <button
                type="button"
                class="sato-close-btn grid size-8 shrink-0 place-items-center rounded-lg text-muted transition-colors hover:bg-error/10 hover:text-error focus-visible:outline-2 focus-visible:outline-error"
                aria-label="Close maintenance details"
                @click="showMaintenanceDetails = false"
              >
                <svg class="size-4" viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="2" stroke-linecap="round" aria-hidden="true"><path d="M18 6 6 18M6 6l12 12" /></svg>
              </button>
            </div>

            <div class="space-y-4 px-5 pb-5 pt-4">
              <!-- status row: pill + countdown, always rendered so the dialog never shifts -->
              <div class="flex items-center justify-between gap-3">
                <span
                  class="inline-flex items-center gap-1.5 rounded-full px-2 py-0.5 text-[11px] font-medium ring-1 ring-inset"
                  :class="isMaintained(maintenanceTarget) ? 'bg-primary/10 text-primary ring-primary/25' : 'bg-error/10 text-error ring-error/25'"
                >
                  <span class="size-1.5 rounded-full" :class="isMaintained(maintenanceTarget) ? 'bg-primary' : 'bg-error'" />
                  {{ isMaintained(maintenanceTarget) ? 'Maintained' : 'Not Maintained' }}
                  <span v-if="maintenanceTarget.maintenanceChecklistJson != null" class="tabular-nums text-[10px] opacity-75">{{ maintenanceDoneIds(maintenanceTarget).length }}/6</span>
                </span>
                <span v-if="detailCycle" class="text-xs font-medium" :class="detailCycle.overdue ? 'text-error' : 'text-muted'">
                  {{ detailCycle.overdue ? `Overdue by ${detailCycle.days} day${detailCycle.days === 1 ? '' : 's'}` : detailCycle.dueToday ? 'Due today' : `Due in ${detailCycle.days} day${detailCycle.days === 1 ? '' : 's'}` }}
                </span>
                <span v-else class="text-xs text-muted">No active cycle</span>
              </div>

              <!-- identity + maintenance dates, with the 6-month cycle progress -->
              <dl class="divide-y divide-default/60 rounded-lg bg-elevated/60 text-xs ring-1 ring-inset ring-default">
                <div class="flex items-baseline justify-between gap-4 px-3 py-2">
                  <dt class="shrink-0 text-muted">Location</dt>
                  <dd class="truncate text-right font-medium">{{ maintenanceTarget.location || '—' }}</dd>
                </div>
                <div class="flex items-baseline justify-between gap-4 px-3 py-2">
                  <dt class="shrink-0 text-muted">PIC</dt>
                  <dd class="truncate text-right font-medium">{{ maintenanceTarget.pic || '—' }}</dd>
                </div>
                <div class="flex items-baseline justify-between gap-4 px-3 py-2">
                  <dt class="shrink-0 text-muted">Last Maintenance</dt>
                  <dd class="truncate text-right tabular-nums">{{ maintenanceTarget.lastMaintenanceDate ? formatDate(maintenanceTarget.lastMaintenanceDate) : 'Not recorded yet' }}</dd>
                </div>
                <div class="flex items-baseline justify-between gap-4 px-3 py-2">
                  <dt class="shrink-0 text-muted">Next Maintenance</dt>
                  <dd class="truncate text-right tabular-nums">{{ maintenanceTarget.nextMaintenanceDate ? formatDate(maintenanceTarget.nextMaintenanceDate) : 'Not scheduled' }}</dd>
                </div>
                <div class="px-3 py-2.5">
                  <div class="mb-1.5 flex items-center justify-between">
                    <span class="text-muted">6-month cycle</span>
                    <span v-if="detailCycle" class="tabular-nums text-muted">{{ detailCycle.pct }}%</span>
                  </div>
                  <div
                    v-if="detailCycle"
                    class="h-1.5 overflow-hidden rounded-full bg-default/70"
                    role="progressbar"
                    :aria-valuenow="detailCycle.pct"
                    aria-valuemin="0"
                    aria-valuemax="100"
                    aria-label="Maintenance cycle progress"
                  >
                    <div
                      class="sato-cycle-bar h-full rounded-full"
                      :class="detailCycle.overdue ? 'bg-error' : detailCycle.pct >= 80 ? 'bg-amber-500' : 'bg-primary'"
                      :style="{ width: `${detailCycle.pct}%`, '--sato-cycle-w': `${detailCycle.pct}%` }"
                    />
                  </div>
                  <p v-else class="text-[11px] leading-relaxed text-dimmed">
                    {{ maintenanceTarget.maintenanceChecklistJson != null ? 'Checklist cleared — no active cycle. Record a maintenance to restart it.' : 'No maintenance recorded yet. Record the first checklist to start the 6-month cycle.' }}
                  </p>
                </div>
              </dl>

              <!-- the checklist as last recorded, read-only -->
              <div>
                <div class="mb-2 flex items-center justify-between">
                  <h3 class="text-xs font-semibold uppercase tracking-wider text-muted">Last recorded checklist</h3>
                  <span v-if="maintenanceTarget.maintenanceChecklistJson != null" class="text-[11px] tabular-nums text-muted">{{ maintenanceDoneIds(maintenanceTarget).length }} of 6 done</span>
                </div>
                <ul v-if="maintenanceTarget.maintenanceChecklistJson != null" class="space-y-1.5">
                  <li
                    v-for="(task, taskIndex) in maintenanceChecklist"
                    :key="task.id"
                    class="sato-maint-row flex items-center gap-2.5 text-xs"
                    :style="{ animationDelay: `${taskIndex * 45}ms` }"
                  >
                    <span
                      class="grid size-5 shrink-0 place-items-center rounded-full ring-1 ring-inset"
                      :class="maintenanceDoneIds(maintenanceTarget).includes(task.id) ? 'bg-primary/10 text-primary ring-primary/25' : 'bg-default/60 text-dimmed ring-default'"
                    >
                      <svg v-if="maintenanceDoneIds(maintenanceTarget).includes(task.id)" class="size-3" viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="2.5" stroke-linecap="round" stroke-linejoin="round" aria-hidden="true"><path d="M20 6 9 17l-5-5" /></svg>
                      <svg v-else class="size-3" viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="2.5" stroke-linecap="round" aria-hidden="true"><path d="M5 12h14" /></svg>
                    </span>
                    <span :class="maintenanceDoneIds(maintenanceTarget).includes(task.id) ? 'text-default' : 'text-muted'">{{ task.description }}</span>
                  </li>
                </ul>
                <p v-else class="rounded-lg bg-elevated/60 px-3 py-2.5 text-xs text-muted ring-1 ring-inset ring-default">Not recorded yet.</p>
              </div>
            </div>

            <div class="flex items-center justify-end gap-2 border-t border-default px-5 py-3">
              <UButton color="neutral" variant="ghost" label="Close" @click="showMaintenanceDetails = false" />
              <UButton v-if="canWrite('sato')" color="primary" label="Record maintenance" class="maintenance-check-hover" @click="openChecklistFromDetails">
                <template #leading>
                  <svg class="size-4" viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="1.8" stroke-linecap="round" stroke-linejoin="round" aria-hidden="true"><path d="M16 4h2a2 2 0 0 1 2 2v14a2 2 0 0 1-2 2H6a2 2 0 0 1-2-2V6a2 2 0 0 1 2-2h2" /><rect x="8" y="2" width="8" height="4" rx="1" /><path d="m9 14 2 2 4-4" /></svg>
                </template>
              </UButton>
            </div>
          </div>
        </template>
      </UModal>

      <!-- ---------------- read-only details ---------------- -->
      <UModal v-model:open="showView" :ui="{ content: 'w-full max-w-lg network-modal-glow' }">
        <template #content>
          <div v-if="viewTarget" class="flex flex-col">
            <div class="flex items-center gap-3 border-b border-default px-5 py-4">
              <span class="grid size-9 shrink-0 place-items-center rounded-lg bg-primary/10 text-primary ring-1 ring-inset ring-primary/20">
                <SatoPrinterIcon class="size-5" />
              </span>
              <div class="min-w-0 flex-1">
                <h2 class="text-sm font-semibold leading-tight">{{ viewTarget.model }}</h2>
                <p class="text-xs text-muted">S/N {{ viewTarget.serialNumber }} · Printer details</p>
              </div>
              <button
                type="button"
                class="grid size-8 shrink-0 place-items-center rounded-lg text-muted transition-colors hover:bg-error/10 hover:text-error focus-visible:outline-2 focus-visible:outline-error"
                aria-label="Close printer details"
                @click="showView = false"
              >
                <svg class="size-4" viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="2" stroke-linecap="round" aria-hidden="true"><path d="M18 6 6 18M6 6l12 12" /></svg>
              </button>
            </div>

            <div class="px-5 pb-5 pt-4">
              <p class="mb-3 flex items-center gap-2 text-[11px] font-semibold uppercase tracking-wider text-muted">
                <UIcon name="i-lucide-printer" class="size-3.5" />
                Printer details
              </p>
              <dl class="grid grid-cols-[auto_1fr] gap-x-4 gap-y-2 rounded-lg bg-elevated/60 p-3 text-xs ring-1 ring-inset ring-default">
                <dt class="text-muted">Model</dt>
                <dd class="truncate font-medium">{{ viewTarget.model }}</dd>
                <dt class="text-muted">S/N</dt>
                <dd class="truncate font-mono tabular-nums">{{ viewTarget.serialNumber }}</dd>
                <dt class="text-muted">Location</dt>
                <dd class="truncate">{{ viewTarget.location }}</dd>
                <dt class="text-muted">PIC</dt>
                <dd class="truncate">{{ viewTarget.pic }}</dd>
                <dt class="text-muted">Remarks</dt>
                <dd class="whitespace-pre-wrap break-words">{{ viewTarget.remarks || '—' }}</dd>
                <dt class="text-muted">Registered</dt>
                <dd class="truncate tabular-nums">{{ formatStamp(viewTarget.createdAt) }}</dd>
              </dl>
            </div>

            <div class="flex items-center justify-end gap-2 border-t border-default px-5 py-3">
              <UButton color="neutral" variant="ghost" label="Close" @click="showView = false" />
            </div>
          </div>
        </template>
      </UModal>

      <!-- ---------------- delete ---------------- -->
      <UModal v-if="isAdmin" v-model:open="showDelete" :dismissible="!busy" :close="!busy" :ui="{ content: 'max-w-md' }">
        <template #content>
          <!-- Same construction as the other Device Ledger delete dialogs: a clipping wrapper, a danger
               wash bleeding in from the corner, the row identity on a raised box above it, footer band. -->
          <div class="overflow-hidden rounded-xl">
            <div class="relative overflow-hidden px-5 pb-5 pt-5">
              <div aria-hidden="true" class="pointer-events-none absolute -right-16 -top-24 size-48 rounded-full bg-error/20 blur-3xl" />
              <div class="relative flex items-start gap-3">
                <span class="grid size-11 shrink-0 place-items-center rounded-full bg-error/10 text-error ring-1 ring-inset ring-error/25">
                  <UIcon name="i-lucide-trash-2" class="size-5" />
                </span>
                <div class="min-w-0">
                  <h2 class="text-sm font-semibold">Delete this printer?</h2>
                  <p class="mt-1 text-xs text-muted">
                    The printer disappears from the register. This cannot be undone from the UI.
                  </p>
                </div>
              </div>

              <dl v-if="deleteTarget" class="relative mt-4 grid grid-cols-[auto_1fr] gap-x-4 gap-y-1.5 rounded-lg bg-elevated/60 p-3 text-xs ring-1 ring-inset ring-default">
                <dt class="text-muted">Model</dt>
                <dd class="truncate font-medium">{{ deleteTarget.model }}</dd>
                <dt class="text-muted">S/N</dt>
                <dd class="truncate font-mono tabular-nums">{{ deleteTarget.serialNumber }}</dd>
                <dt class="text-muted">Location</dt>
                <dd class="truncate">{{ deleteTarget.location }}</dd>
                <dt class="text-muted">PIC</dt>
                <dd class="truncate">{{ deleteTarget.pic }}</dd>
              </dl>
            </div>

            <div class="flex items-center justify-end gap-2 bg-elevated/40 px-5 py-4">
              <UButton color="neutral" variant="ghost" label="Cancel" :disabled="busy" @click="showDelete = false" />
              <UButton color="error" class="record-delete-hover trash-bin-hover" label="Delete printer" :loading="busy" @click="confirmDelete">
                <template #leading>
                  <TrashBinIcon class="size-5" data-slot="leadingIcon" />
                </template>
              </UButton>
            </div>
          </div>
        </template>
      </UModal>
    </template>
  </UDashboardPanel>
</template>

<style scoped>
/* The eye glances sideways on hover — the same family as the UPS register's view action, kept on the
   iris only so the button itself stays flat (HIRO rejects hover motion on the button chrome). */
.sato-eye { display: inline-flex; }
.sato-eye-iris {
  transform-box: fill-box;
  transform-origin: center;
}
@media (hover: hover) and (pointer: fine) {
  .sato-eye-hover:not(:disabled):hover .sato-eye-iris {
    animation: sato-eye-glance 820ms cubic-bezier(0.33, 1, 0.68, 1);
  }
}
@keyframes sato-eye-glance {
  0%, 100% { transform: translateX(0); }
  38% { transform: translateX(1.7px); }
  72% { transform: translateX(-1.7px); }
}
@media (prefers-reduced-motion: reduce) {
  .sato-eye-hover .sato-eye-iris { animation: none !important; }

}

/* Maintenance modal + buttons (page-local; the save button reuses the app-wide
   record-save-hover sheen, everything here is scoped to this page's maintenance UI). */
.sato-maint-modal-in {
  animation: sato-maint-in 340ms cubic-bezier(0.22, 1, 0.36, 1) both;
}
@keyframes sato-maint-in {
  from { opacity: 0; transform: translateY(10px) scale(0.98); }
  to { opacity: 1; transform: translateY(0) scale(1); }
}
.sato-maint-glyph {
  animation: sato-maint-glyph-pop 460ms 70ms cubic-bezier(0.34, 1.56, 0.64, 1) both;
}
@keyframes sato-maint-glyph-pop {
  0% { transform: scale(0.8); }
  60% { transform: scale(1.08); }
  100% { transform: scale(1); }
}
.sato-maint-row {
  animation: sato-maint-row-in 320ms cubic-bezier(0.22, 1, 0.36, 1) both;
}
@keyframes sato-maint-row-in {
  from { opacity: 0; transform: translateY(6px); }
  to { opacity: 1; transform: translateY(0); }
}
/* Maintenance cycle progress (details modal): the fill grows from 0 to the elapsed share of
   the 6-month cycle once the modal opens. the inline width stays as the no-animation fallback. */
.sato-cycle-bar {
  animation: sato-cycle-grow 700ms 180ms cubic-bezier(0.22, 1, 0.36, 1) both;
}
@keyframes sato-cycle-grow {
  from { width: 0; }
  to { width: var(--sato-cycle-w, 0%); }
}

.maintenance-check-hover svg {
  transition: transform 220ms cubic-bezier(0.34, 1.56, 0.64, 1);
}
.sato-cal-btn svg {
  transition: transform 220ms cubic-bezier(0.34, 1.56, 0.64, 1);
}
.sato-close-btn svg {
  transition: transform 300ms cubic-bezier(0.22, 1, 0.36, 1);
}
@media (hover: hover) and (pointer: fine) {
  .maintenance-check-hover:hover svg { transform: scale(1.18) rotate(-4deg); }
  .sato-cal-btn:hover svg { transform: translateY(-1.5px); }
  .sato-close-btn:hover svg { transform: rotate(90deg); }
}
.maintenance-check-hover:active svg { transform: scale(0.92); }
@media (prefers-reduced-motion: reduce) {
  .sato-maint-modal-in,
  .sato-maint-glyph,
  .sato-cycle-bar,
  .sato-maint-row { animation: none !important; }
  .maintenance-check-hover svg,
  .sato-cal-btn svg,
  .sato-close-btn svg { transition: none !important; }
}
</style>
