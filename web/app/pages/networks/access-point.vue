<script setup lang="ts">
import type { AccessPoint, AccessPointInput, FloorMapDetail, FloorMapSummary } from '~/types'
import type { DeletedFloorSummary } from '~/composables/useApi'

const { isAdmin } = useAuth()
const toast = useToast()
const floors = ref<FloorMapSummary[]>([])
const activeId = ref<number | null>(null)
const floor = ref<FloorMapDetail | null>(null)
const imageUrl = ref('')
const selectedId = ref<number | null>(null)
const loading = ref(true)
const busy = ref(false)
const error = ref('')
// View vs Edit Layout: placing/dragging markers only happens in edit mode, and the page opens in
// View (HIRO, 2026-12-08: default saja view) - click Edit Layout to start placing or dragging.
const editMode = ref(false)
watch(isAdmin, (admin) => {
  if (!admin) editMode.value = false
})
const uploadName = ref('')
const uploadFile = ref<File | null>(null)
const uploadInput = ref<HTMLInputElement | null>(null)
const uploadPreviewUrl = ref('')
const uploadError = ref('')
const showUpload = ref(false)
const replacingId = ref<number | null>(null)
// SuggestInput keeps its <input> inside its own root element, so an id on the component lands on the
// wrapper - the caret has to be claimed through it.
function focusSuggest(id: string) {
  requestAnimationFrame(() => {
    const el = document.querySelector(`#${id} input`) as HTMLInputElement | null
    if (!el) return
    el.focus()
    const end = el.value.length
    el.setSelectionRange?.(end, end)
  })
}
// Opening an add/edit dialog should land the caret in the first text box, no extra click.
function focusField(id: string) {
  // The modal grabs focus while it mounts, so wait a frame and then claim it back.
  requestAnimationFrame(() => {
    const el = document.getElementById(id) as HTMLInputElement | null
    if (!el) return
    el.focus()
    const end = el.value.length
    el.setSelectionRange?.(end, end)
  })
}
watch(showUpload, async (open) => { if (open) { await nextTick(); focusField('floor-name') } })
const floorListEl = ref<HTMLElement | null>(null)
// The strip is a hidden-scrollbar row; it is panned with the mouse like a filmstrip.
const floorPan = reactive({ active: false, pointerId: -1, startX: 0, startLeft: 0, moved: 0 })
function startFloorPan(event: PointerEvent) {
  const el = floorListEl.value
  if (!el || event.button !== 0 || event.pointerType === 'touch') return
  if (el.scrollWidth <= el.clientWidth + 2) return
  floorPan.active = true
  floorPan.pointerId = event.pointerId
  floorPan.startX = event.clientX
  floorPan.startLeft = el.scrollLeft
  floorPan.moved = 0
  window.addEventListener('pointermove', moveFloorPan)
  window.addEventListener('pointerup', endFloorPan)
  window.addEventListener('pointercancel', endFloorPan)
}
function moveFloorPan(event: PointerEvent) {
  const el = floorListEl.value
  if (!floorPan.active || !el || event.pointerId !== floorPan.pointerId) return
  const dx = event.clientX - floorPan.startX
  if (Math.abs(dx) > floorPan.moved) floorPan.moved = Math.abs(dx)
  if (floorPan.moved <= 3) return
  event.preventDefault()
  el.scrollLeft = floorPan.startLeft - dx
}
function endFloorPan() {
  if (!floorPan.active) return
  floorPan.active = false
  window.removeEventListener('pointermove', moveFloorPan)
  window.removeEventListener('pointerup', endFloorPan)
  window.removeEventListener('pointercancel', endFloorPan)
  // Let the flag survive the click that follows the pointerup, then clear it.
  setTimeout(() => { floorPan.moved = 0 }, 0)
}
const floorNav = reactive({ left: false, right: false })
function syncFloorNav() {
  const el = floorListEl.value
  if (!el) return
  floorNav.left = el.scrollLeft > 4
  floorNav.right = el.scrollLeft + el.clientWidth < el.scrollWidth - 4
}
function scrollFloors(dir: number) {
  const el = floorListEl.value
  if (!el) return
  el.scrollBy({ left: dir * Math.max(176, el.clientWidth * 0.7), behavior: 'smooth' })
}
watch([floorListEl, floors, activeId], async () => { await nextTick(); syncFloorNav() }, { deep: false })
if (typeof window !== 'undefined') window.addEventListener('resize', syncFloorNav)
// A drag must not also select the floor it ended on.
function selectFloor(id: number) {
  if (floorPan.moved > 3) return
  void loadFloor(id)
}
const showEditor = ref(false)
const showDetails = ref(false)
watch(showEditor, async (open) => { if (open) { await nextTick(); focusSuggest('ap-brand') } })
const detailError = ref('')
const copiedIpId = ref<number | null>(null)
let copyFeedbackTimer: ReturnType<typeof setTimeout> | null = null
const editingId = ref<number | null>(null)
const editorError = ref('')
const draft = reactive<AccessPointInput>({ brandModel: '', hostname: '', ipAddress: '', position: '', apType: 'primary', x: 0.5, y: 0.5 })

/**
 * Brand/Model already used across the whole register, most used first - the suggestion pool for the
 * first field of this dialog. Server-side grouped query, not a distinct over the current floor: the
 * page only holds one floor's access points, and the useful pool is every AP anyone has registered.
 */
/**
 * True only when THIS field is the thing that failed validation - not while a save is running.
 * It used to be wired to `busy`, which painted the box red for the whole request: on the cold remote
 * SQL server that is seconds of red on a field that is perfectly fine.
 */
const brandInvalid = ref(false)
watch(() => draft.brandModel, (v) => { if (v.trim()) brandInvalid.value = false })

const brandValues = ref<{ value: string, count: number }[]>([])
async function loadBrandValues() {
  brandValues.value = await apiAccessPointValues().catch(() => [])
}
const brandSuggestions = computed(() => brandValues.value.map(v => ({
  value: v.value,
  label: v.value,
  meta: v.count === 1 ? 'used once' : `used ${v.count} times`,
  // The chip under the box says where the value came from, like the register's own smart-fill.
  hint: 'Selected from existing records'
})))
loadBrandValues()
const mapEl = ref<HTMLElement | null>(null)
const mapStageEl = ref<HTMLElement | null>(null)
const mapNatural = ref<{ w: number; h: number } | null>(null)
const mapFit = ref<{ w: number; h: number } | null>(null)
let mapResizeObserver: ResizeObserver | null = null
// Only keep a few images in this page's memory; never persist protected images to disk.
const floorImages = new Map<number, Blob>()
const pendingFloorImages = new Map<number, Promise<Blob>>()
let disposed = false

function getFloorImage(id: number): Promise<Blob> {
  const cached = floorImages.get(id)
  if (cached) {
    floorImages.delete(id)
    floorImages.set(id, cached)
    return Promise.resolve(cached)
  }
  const pending = pendingFloorImages.get(id)
  if (pending) return pending
  const request = apiGetNetworkFloorImage(id).then(blob => {
    if (!disposed) {
      floorImages.set(id, blob)
      if (floorImages.size > 3) floorImages.delete(floorImages.keys().next().value!)
    }
    return blob
  }).finally(() => pendingFloorImages.delete(id))
  pendingFloorImages.set(id, request)
  return request
}

// Switching floors used to wait for a fresh blob download, and on a cold remote SQL Server that first
// read is the slow one (the API answers warm in a few ms, MISS reads take seconds). Warm the remaining
// plans of this page one per idle slot so switching tabs is instant; each blob lands in floorImages
// (max 3 kept), which getFloorImage already serves from.
function prefetchFloorImages() {
  const pending = floors.value.map(f => f.id).filter(id => !floorImages.has(id) && !pendingFloorImages.has(id))
  const step = () => {
    const id = pending.shift()
    if (id === undefined || disposed) return
    getFloorImage(id)
      .catch(() => {})
      .finally(() => {
        if (typeof requestIdleCallback === 'function') requestIdleCallback(step, { timeout: 4000 })
        else setTimeout(step, 500)
      })
  }
  if (typeof requestIdleCallback === 'function') requestIdleCallback(step, { timeout: 4000 })
  else setTimeout(step, 800)
}

function fitMap() {
  const stage = mapStageEl.value
  const nat = mapNatural.value
  if (!stage || !nat || nat.w <= 0 || nat.h <= 0) return
  const cw = stage.clientWidth, ch = stage.clientHeight
  if (cw <= 0 || ch <= 0) return
  const scale = Math.min(cw / nat.w, ch / nat.h)
  mapFit.value = { w: Math.max(1, Math.floor(nat.w * scale)), h: Math.max(1, Math.floor(nat.h * scale)) }
}
function onMapImageLoad(event: Event) {
  const img = event.target as HTMLImageElement
  if (img.naturalWidth > 0) mapNatural.value = { w: img.naturalWidth, h: img.naturalHeight }
  fitMap()
}
const mapFitStyle = computed(() => mapFit.value ? { width: `${mapFit.value.w}px`, height: `${mapFit.value.h}px` } : undefined)

watch(mapStageEl, el => {
  mapResizeObserver?.disconnect()
  mapResizeObserver = null
  if (el) {
    mapResizeObserver = new ResizeObserver(() => fitMap())
    mapResizeObserver.observe(el)
  }
  fitMap()
})
const activeSummary = computed(() => floors.value.find(f => f.id === activeId.value) ?? null)
const selectedPoint = computed(() => floor.value?.accessPoints.find(p => p.id === selectedId.value) ?? null)
let loadVersion = 0
let suppressMarkerClickId: number | null = null
let suppressMarkerClickUntil = 0
let drag: { id: number; mapId: number; pointer: number; startX: number; startY: number; clientX: number; clientY: number; moved: boolean } | null = null

watch(showUpload, open => {
  if (open) return
  uploadName.value = ''; uploadFile.value = null; uploadError.value = ''
  if (uploadInput.value) uploadInput.value.value = ''
  setUploadPreviewUrl('')
})
watch(showDetails, open => { if (!open) { selectedId.value = null; copiedIpId.value = null } })

function message(e: any): string { return e?.data?.message || e?.message || 'The request could not be completed.' }
function setImageUrl(url: string) {
  if (imageUrl.value) URL.revokeObjectURL(imageUrl.value)
  imageUrl.value = url
}
function setUploadPreviewUrl(url: string) {
  if (uploadPreviewUrl.value) URL.revokeObjectURL(uploadPreviewUrl.value)
  uploadPreviewUrl.value = url
}
async function loadFloor(id: number) {
  const version = ++loadVersion
  showDetails.value = false
  showEditor.value = false
  activeId.value = id
  floor.value = null
  selectedId.value = null
  setImageUrl('')
  mapNatural.value = null
  mapFit.value = null
  error.value = ''
  try {
    const [detail, blob] = await Promise.all([apiGetNetworkFloor(id), getFloorImage(id)])
    if (version !== loadVersion) return
    floor.value = detail
    setImageUrl(URL.createObjectURL(blob))
  } catch (e) { if (version === loadVersion) error.value = message(e) }
}
async function refresh(preferId?: number) {
  loading.value = true
  error.value = ''
  try {
    floors.value = await apiListNetworkFloors('ap')
    const next = preferId && floors.value.some(f => f.id === preferId) ? preferId
      : floors.value.some(f => f.id === activeId.value) ? activeId.value! : floors.value[0]?.id
    if (next) { await loadFloor(next); prefetchFloorImages() }
    else { ++loadVersion; activeId.value = null; floor.value = null; setImageUrl('') }
    await loadDeleted()
  } catch (e) { error.value = message(e) }
  finally { loading.value = false }
}
onMounted(() => { void refresh() })
onBeforeUnmount(() => { disposed = true; ++loadVersion; floorImages.clear(); pendingFloorImages.clear(); mapResizeObserver?.disconnect(); if (copyFeedbackTimer) clearTimeout(copyFeedbackTimer); setImageUrl(''); setUploadPreviewUrl('') })

function pickImage(event: Event) {
  uploadFile.value = (event.target as HTMLInputElement).files?.[0] ?? null
  uploadError.value = ''
  setUploadPreviewUrl(uploadFile.value && ['image/png', 'image/jpeg', 'image/webp'].includes(uploadFile.value.type)
    ? URL.createObjectURL(uploadFile.value) : '')
}
function openUpload() {
  if (!isAdmin.value || busy.value) return
  replacingId.value = null
  uploadName.value = ''
  uploadFile.value = null
  setUploadPreviewUrl('')
  uploadError.value = ''
  showUpload.value = true
}
function openReplace(item: FloorMapSummary) {
  if (!isAdmin.value || busy.value) return
  replacingId.value = item.id
  uploadName.value = item.name
  uploadFile.value = null
  setUploadPreviewUrl('')
  uploadError.value = ''
  showUpload.value = true
}
async function createFloor() {
  if (!isAdmin.value || busy.value) return
  // Replacing keeps the name and markers; only a new image is mandatory.
  if (replacingId.value === null && !uploadFile.value) { uploadError.value = 'Enter a floor name and choose a plan image.'; return }
  if (!uploadName.value.trim()) { uploadError.value = 'Enter a floor name.'; return }
  if (uploadFile.value && uploadFile.value.size > 8 * 1024 * 1024) { uploadError.value = 'The image must be smaller than 8 MB.'; return }
  const uploadedFile = uploadFile.value
  const replaceTarget = replacingId.value
  busy.value = true; uploadError.value = ''
  try {
    if (replaceTarget !== null) {
      const updated = await apiUpdateNetworkFloor(replaceTarget, uploadName.value.trim(), uploadedFile)
      // Drop the cached copy: it is the old picture.
      floorImages.delete(replaceTarget)
      if (uploadedFile) {
        floorImages.set(replaceTarget, uploadedFile)
        if (floorImages.size > 3) floorImages.delete(floorImages.keys().next().value!)
      }
      showUpload.value = false
      replacingId.value = null
      await refresh(updated.id)
      notify({
        icon: 'iconoven:floor-plan',
        color: 'primary',
        title: 'Floor plan updated',
        description: uploadFile.value ? `${uploadName.value.trim()} \u00b7 markers keep their positions` : uploadName.value.trim(),
        duration: 6000
      })
    } else {
      const created = await apiCreateNetworkFloor(uploadName.value.trim(), uploadedFile!, 'ap')
      // The browser already has these bytes; the first view needs no image request.
      floorImages.set(created.id, uploadedFile!)
      if (floorImages.size > 3) floorImages.delete(floorImages.keys().next().value!)
      showUpload.value = false
      await refresh(created.id)
      notify({ icon: 'iconoven:floor-plan', color: 'primary', title: 'Floor plan added', description: created.name })
    }
  } catch (e) { uploadError.value = message(e) }
  finally { busy.value = false }
}
// A destructive action about a named plan deserves more than the browser's grey confirm().
const deletePlan = ref<FloorMapSummary | null>(null)
const showDeletePlan = ref(false)
// Deleted plans are kept, so a mis-click is a Restore away. The list is loaded with the page and
// refreshed whenever the strip changes.
const showDeleted = ref(false)
const deletedFloors = ref<DeletedFloorSummary[]>([])
const restoringId = ref<number | null>(null)

// Reka pauses a toast's close timer whenever the pointer moves over the toast area, and that area
// sits bottom-right over the very map the user is clicking. A page toast therefore never expired
// while the mouse was anywhere near it. Removing by id ignores the pause.
const toastSkin = {
  root: 'gap-3 rounded-xl bg-linear-to-r from-primary/12 via-transparent to-transparent p-3.5 shadow-xl shadow-black/25',
  icon: 'mt-0.5 size-4.5',
  title: 'text-[13px] font-semibold leading-snug text-highlighted',
  description: 'mt-1 text-[11px] leading-relaxed text-muted',
  actions: 'mt-3'
}
function notify(o: Record<string, any> & { title: string }) {
  const { duration = 4500, ui, ...rest } = o
  const t = toast.add({ ...rest, ui: { ...toastSkin, ...ui } })
  setTimeout(() => toast.remove(t.id), duration)
  return t
}

// No dayjs on this page; the dialog only needs a readable stamp.
function deletedLabel(iso: string): string {
  const d = new Date(iso)
  return isNaN(d.getTime()) ? '' : d.toLocaleString()
}

async function loadDeleted() {
  if (!isAdmin.value) { deletedFloors.value = []; return }
  // Scoped to this page: a shared plan detached from AP has to show up here, not only plans
  // deleted outright.
  try { deletedFloors.value = await apiListDeletedFloors('ap') }
  catch { deletedFloors.value = [] }
}

const deletedGroups = computed(() => ([
  { key: 'deleted', label: 'Deleted', items: deletedFloors.value.filter(f => !f.detached) },
  { key: 'detached', label: 'Detached from this page', items: deletedFloors.value.filter(f => f.detached) }
] as { key: string; label: string; items: DeletedFloorSummary[] }[]).filter(g => g.items.length))

async function restoreFloor(id: number, name?: string) {
  restoringId.value = id
  try {
    const res = await apiRestoreNetworkFloor(id)
    const points = res.accessPoints ?? 0
    deletedFloors.value = deletedFloors.value.filter(f => f.id !== id)
    await refresh(id)
    notify({
      icon: 'i-lucide-archive-restore',
      color: 'primary',
      title: 'Floor plan restored',
      description: [name, points ? `${points} access point${points === 1 ? '' : 's'} back` : 'markers intact'].filter(Boolean).join(' \u00b7 ')
    })
  } catch (e) { notify({ title: 'Could not restore', description: message(e), color: 'error', icon: 'i-lucide-triangle-alert' }) }
  finally { restoringId.value = null }
}
// Permanent delete: the one irreversible action on this page, so it gets its own confirmation and
// the row dims while the request flies. The server refuses while the plan still holds racks.
const purgePlan = ref<DeletedFloorSummary | null>(null)
const showPurge = ref(false)
const purging = ref(false)
const purgingId = ref<number | null>(null)
const purgeDialog = computed(() => {
  const plan = purgePlan.value
  if (!plan) return { description: '', rows: [] as { label: string; value: string }[] }
  return {
    description: plan.detached
      ? 'This plan lives on the Network Rack page. Deleting it permanently here removes it there too, and there is no way back.'
      : 'This plan and its markers are removed for good. Restore cannot bring this back.',
    rows: [
      { label: 'Floor plan', value: plan.name },
      { label: 'Access points', value: String(plan.accessPointCount) },
      { label: 'Status', value: plan.detached ? 'On Network Rack' : `Deleted ${deletedLabel(plan.deletedAt ?? '')}` }
    ]
  }
})
function askPurge(item: DeletedFloorSummary) {
  if (!isAdmin.value || busy.value || purgingId.value !== null) return
  purgePlan.value = item
  showPurge.value = true
}
async function confirmPurge() {
  if (!isAdmin.value || !purgePlan.value || purging.value) return
  const plan = purgePlan.value
  purging.value = true; purgingId.value = plan.id
  try {
    await apiPermanentDeleteNetworkFloor(plan.id)
    deletedFloors.value = deletedFloors.value.filter(f => f.id !== plan.id)
    purgePlan.value = null; showPurge.value = false
    notify({
      icon: 'i-lucide-trash-2',
      color: 'neutral',
      title: 'Floor plan permanently deleted',
      description: [plan.name, `${plan.accessPointCount} access point${plan.accessPointCount === 1 ? '' : 's'}`].filter(Boolean).join(' \u00b7 ')
    })
  } catch (e) { notify({ title: 'Could not delete permanently', description: message(e), color: 'error', icon: 'i-lucide-triangle-alert' }) }
  finally { purging.value = false; purgingId.value = null }
}
const deletingPlan = ref(false)
const deletePlanDialog = computed(() => {
  const plan = deletePlan.value
  if (!plan) return { description: '', rows: [] as { label: string; value: string }[] }
  const shared = plan.scope === 'both'
  return {
    description: shared
      ? 'This removes the plan from Access Point together with every marker on it. The Network Rack page keeps the same plan and its racks.'
      : 'The plan and every access point marker on it are removed together. Undo is on the confirmation, or restore it later from Deleted.',
    rows: [
      { label: 'Floor plan', value: plan.name },
      { label: 'Access points', value: String(plan.accessPointCount) },
      ...(shared ? [{ label: 'Still on', value: 'Network Rack' }] : [])
    ]
  }
})
function deleteFloor(item: FloorMapSummary) {
  if (!isAdmin.value || busy.value) return
  deletePlan.value = item
  showDeletePlan.value = true
}
async function confirmDeleteFloor() {
  const plan = deletePlan.value
  if (!plan) return
  deletingPlan.value = true; busy.value = true; error.value = ''
  try {
    await apiDeleteNetworkFloor(plan.id, 'ap')
    floorImages.delete(plan.id)
    if (activeId.value === plan.id) activeId.value = null
    showDeletePlan.value = false
    deletePlan.value = null
    await refresh()
    // The moment a delete is most likely to be a mistake is right now, so the way back is on the
    // toast instead of three clicks away in a dialog. Long enough to notice it, with the plan it
    // took named so an accidental click is obvious.
    // Undo sits under the text, not squeezed beside it: this toast exists to offer one action,
    // so the action gets its own line instead of competing with the title for width.
    notify({
      icon: 'i-lucide-trash-2',
      color: 'neutral',
      title: 'Floor plan deleted',
      description: [plan.name, plan.accessPointCount ? `${plan.accessPointCount} access point${plan.accessPointCount === 1 ? '' : 's'}` : 'no markers'].filter(Boolean).join(' \u00b7 '),
      duration: 9000,
      actions: [{ label: 'Undo', icon: 'i-lucide-rotate-ccw', color: 'primary', variant: 'solid', onClick: () => restoreFloor(plan.id, plan.name) }]
    })
  } catch (e) { error.value = message(e) }
  finally { deletingPlan.value = false; busy.value = false }
}
// Floor actions live in one dropdown now instead of three buttons competing in the header bar.
const floorMenuItems = computed(() => {
  const items: any[][] = [
    [
      {
        label: 'Add new floor plan',
        icon: 'iconoven:floor-plan',
        onSelect: () => openUpload()
      }
    ]
  ]

  if (activeSummary.value) {
    items[0].push({
      label: 'Replace map image',
      icon: 'i-lucide-image-up',
      onSelect: () => openReplace(activeSummary.value!)
    })
  }

  items.push([
    {
      label: deletedFloors.value.length ? `Deleted plans (${deletedFloors.value.length})` : 'Deleted plans',
      icon: 'i-lucide-archive-restore',
      onSelect: () => { showDeleted.value = true }
    }
  ])

  if (activeSummary.value) {
    items.push([
      {
        label: `Delete "${activeSummary.value.name}"`,
        icon: 'i-lucide-trash-2',
        color: 'error',
        onSelect: () => deleteFloor(activeSummary.value!)
      }
    ])
  }

  return items
})

function openAdd(x = 0.5, y = 0.5) {
  if (!isAdmin.value || !floor.value || busy.value) return
  showDetails.value = false
  editingId.value = null
  Object.assign(draft, { brandModel: '', hostname: '', ipAddress: '', position: '', apType: 'primary', x, y })
  editorError.value = ''; brandInvalid.value = false; showEditor.value = true
}
function openDetails(point: AccessPoint) {
  if (point.id === suppressMarkerClickId && performance.now() < suppressMarkerClickUntil) return
  copiedIpId.value = null
  selectedId.value = point.id
  detailError.value = ''
  showDetails.value = true
}
async function copyIpAddress(point: AccessPoint) {
  try {
    if (window.isSecureContext && navigator.clipboard?.writeText) {
      await navigator.clipboard.writeText(point.ipAddress)
    } else {
      // The office runs over HTTP, where the Clipboard API is unavailable.
      const previous = document.activeElement as HTMLElement | null
      const selection = window.getSelection()
      const ranges = selection ? Array.from({ length: selection.rangeCount }, (_, i) => selection.getRangeAt(i).cloneRange()) : []
      const input = document.createElement('textarea')
      input.value = point.ipAddress
      input.readOnly = true
      input.style.cssText = 'position:fixed;left:-9999px;top:0;opacity:0'
      document.body.appendChild(input)
      try {
        input.select()
        if (!document.execCommand('copy')) throw new Error('Clipboard unavailable')
      } finally {
        input.remove()
        previous?.focus({ preventScroll: true })
        if (selection) { selection.removeAllRanges(); ranges.forEach(range => selection.addRange(range)) }
      }
    }
    if (showDetails.value && selectedPoint.value?.id === point.id) {
      copiedIpId.value = point.id
      if (copyFeedbackTimer) clearTimeout(copyFeedbackTimer)
      copyFeedbackTimer = setTimeout(() => { copiedIpId.value = null; copyFeedbackTimer = null }, 1600)
    }
  } catch {
    copiedIpId.value = null
    if (copyFeedbackTimer) { clearTimeout(copyFeedbackTimer); copyFeedbackTimer = null }
    toast.add({ id: 'ap-ip-copy-error', title: 'Unable to copy IP address', description: 'Allow clipboard access or copy the IP address manually.', color: 'error' })
  }
}
function openEdit(point: AccessPoint) {
  if (!isAdmin.value || busy.value) return
  showDetails.value = false
  editingId.value = point.id
  Object.assign(draft, { brandModel: point.brandModel ?? '', hostname: point.hostname, ipAddress: point.ipAddress, position: point.position, apType: point.apType, x: point.x, y: point.y })
  editorError.value = ''; brandInvalid.value = false; showEditor.value = true
}
async function savePoint() {
  if (!isAdmin.value || !floor.value || busy.value) return
  if (!draft.brandModel.trim()) {
    brandInvalid.value = true
    editorError.value = 'Brand/Model is required - pick one from the list or type a new one.'
    focusSuggest('ap-brand')
    return
  }
  if (!draft.hostname.trim() || !draft.ipAddress.trim()) { editorError.value = 'Hostname and IP address are required.'; return }
  const id = floor.value.id
  busy.value = true; editorError.value = ''
  try {
    const payload = { ...draft, brandModel: draft.brandModel.trim(), hostname: draft.hostname.trim(), ipAddress: draft.ipAddress.trim(), position: draft.position.trim() }
    const saved = editingId.value === null ? await apiCreateAccessPoint(id, payload)
      : await apiUpdateAccessPoint(id, editingId.value, payload)
    if (floor.value?.id === id) {
      const index = floor.value.accessPoints.findIndex(p => p.id === saved.id)
      if (index < 0) floor.value.accessPoints.push(saved)
      else floor.value.accessPoints[index] = saved
      selectedId.value = saved.id
    }
    floors.value = floors.value.map(f => f.id === id ? { ...f, accessPointCount: floor.value?.accessPoints.length ?? 0 } : f)
    showEditor.value = false
    // The value just saved becomes a suggestion for the next access point.
    loadBrandValues()
    notify({
      icon: editingId.value === null ? 'bi:router' : 'i-lucide-pencil',
      color: 'primary',
      title: editingId.value === null ? 'Access point added' : 'Access point updated',
      description: [draft.hostname.trim(), draft.ipAddress.trim(), floor.value.name].filter(Boolean).join(' \u00b7 ')
    })
  } catch (e) {
    editorError.value = message(e)
    if (/brand\/model/i.test(editorError.value)) brandInvalid.value = true
  }
  finally { busy.value = false }
}
// A marker is a real record with a hostname and an IP; a grey browser confirm() said none of that.
const showDeletePoint = ref(false)
const deletingPoint = ref(false)
const deletePointDialog = computed(() => {
  const p = selectedPoint.value
  if (!p) return { description: '', rows: [] as { label: string; value: string }[] }
  return {
    description: `The marker leaves ${floor.value?.name ?? 'this plan'} and its Wi-Fi slot is freed. Deleted markers can be restored from the database by an administrator.`,
    rows: [
      { label: 'Hostname', value: p.hostname },
      { label: 'IP address', value: p.ipAddress },
      { label: 'Type', value: p.apType === 'bcp' ? 'BCP - backup network' : 'Primary - main network' },
      { label: 'Brand/Model', value: p.brandModel || '-' }
    ]
  }
})
function deletePoint() {
  if (!isAdmin.value || !floor.value || !selectedPoint.value || busy.value) return
  showDeletePoint.value = true
}
async function confirmDeletePoint() {
  if (!isAdmin.value || !floor.value || !selectedPoint.value || busy.value) return
  const id = floor.value.id, point = selectedPoint.value
  deletingPoint.value = true; busy.value = true; error.value = ''
  try {
    await apiDeleteAccessPoint(id, point.id)
    if (floor.value?.id === id) floor.value.accessPoints = floor.value.accessPoints.filter(p => p.id !== point.id)
    floors.value = floors.value.map(f => f.id === id ? { ...f, accessPointCount: floor.value?.accessPoints.length ?? 0 } : f)
    selectedId.value = null; showEditor.value = false; showDetails.value = false; showDeletePoint.value = false
    notify({
      icon: 'i-lucide-trash-2',
      color: 'neutral',
      title: 'Access point deleted',
      description: [point.hostname, point.ipAddress].filter(Boolean).join(' \u00b7 ')
    })
  } catch (e) { showDeletePoint.value = false; detailError.value = message(e) }
  finally { deletingPoint.value = false; busy.value = false }
}
function placeOnMap(event: MouseEvent) {
  if (!isAdmin.value || !editMode.value || !mapEl.value || event.target !== mapEl.value && event.target !== mapEl.value.querySelector('img')) return
  const rect = mapEl.value.getBoundingClientRect()
  openAdd(Math.max(0, Math.min(1, (event.clientX - rect.left) / rect.width)),
    Math.max(0, Math.min(1, (event.clientY - rect.top) / rect.height)))
}
function pointerDown(event: PointerEvent, point: AccessPoint) {
  selectedId.value = point.id
  if (!isAdmin.value || !editMode.value || !floor.value || busy.value) return
  event.preventDefault()
  ;(event.currentTarget as HTMLElement).setPointerCapture(event.pointerId)
  drag = { id: point.id, mapId: floor.value.id, pointer: event.pointerId, startX: point.x, startY: point.y,
    clientX: event.clientX, clientY: event.clientY, moved: false }
}
function pointerMove(event: PointerEvent, point: AccessPoint) {
  if (!drag || drag.pointer !== event.pointerId || drag.id !== point.id || drag.mapId !== floor.value?.id || !mapEl.value) return
  const dx = event.clientX - drag.clientX, dy = event.clientY - drag.clientY
  if (!drag.moved && Math.hypot(dx, dy) < 4) return
  drag.moved = true
  const rect = mapEl.value.getBoundingClientRect()
  point.x = Math.max(0, Math.min(1, Math.round((drag.startX + dx / rect.width) * 10000) / 10000))
  point.y = Math.max(0, Math.min(1, Math.round((drag.startY + dy / rect.height) * 10000) / 10000))
}
async function pointerUp(event: PointerEvent, point: AccessPoint, cancelled = false) {
  if (!drag || drag.pointer !== event.pointerId || drag.id !== point.id) return
  const current = drag; drag = null
  if (current.moved) { suppressMarkerClickId = point.id; suppressMarkerClickUntil = performance.now() + 250 }
  if (cancelled) { point.x = current.startX; point.y = current.startY; return }
  if (!current.moved || current.mapId !== floor.value?.id) return
  try {
    const saved = await apiMoveAccessPoint(current.mapId, point.id, point.x, point.y)
    if (floor.value?.id === current.mapId) { point.x = saved.x; point.y = saved.y }
  } catch (e) {
    if (floor.value?.id === current.mapId) { point.x = current.startX; point.y = current.startY }
    error.value = message(e)
  }
}
</script>

<template>
  <UDashboardPanel id="network-access-point" :ui="{ body: 'flex min-h-0 flex-col p-4 sm:p-6' }">
    <template #header><PageHeader title="Access Point" /></template>
    <template #body>
      <div class="ap-page-enter mx-auto flex min-h-0 w-full max-w-[1500px] flex-1 flex-col gap-4">
        <!-- Top Command Bar: Identitas (Kiri) | Floor Switcher (Tengah) | Mode & Floor Menu (Kanan) -->
        <div class="ap-header-row flex flex-wrap items-center justify-between gap-x-4 gap-y-3 rounded-xl border border-default bg-elevated px-4 py-3">
          <!-- 1. Brand / Title -->
          <div class="flex min-w-0 items-center gap-3">
            <span class="title-boot grid size-10 shrink-0 place-items-center rounded-xl bg-primary/10 text-primary ring-1 ring-inset ring-primary/20" aria-hidden="true">
              <RecordAddIcon size="md" random-halo>
                <span class="pl-title-glyph">
                  <svg class="pc-add-tilt size-6" viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="1.5" stroke-linecap="round" stroke-linejoin="round" focusable="false">
                    <path class="ap-wifi-outer" d="M2 8.8a15 15 0 0 1 20 0" />
                    <path class="ap-wifi-mid" d="M5 12a10 10 0 0 1 14 0" />
                    <path class="ap-wifi-inner" d="M8.5 15.2a5 5 0 0 1 7 0" />
                    <circle class="ap-wifi-dot" cx="12" cy="19" r="1" fill="currentColor" stroke="none" />
                  </svg>
                </span>
              </RecordAddIcon>
            </span>
            <div class="min-w-0">
              <div class="flex items-center gap-2">
                <h2 class="truncate text-base font-bold tracking-wide text-highlighted">BTCAP AP Map</h2>
                <UBadge v-if="editMode" color="amber" variant="soft" size="xs" class="font-semibold">Editing</UBadge>
              </div>
              <p class="truncate text-xs text-muted">
                {{ editMode ? 'Click plan to place AP · Drag markers to reposition' : 'Select a marker to inspect network details' }}
              </p>
            </div>
          </div>

          <!-- 2. Floor Switcher (Bersih tanpa tombol hapus yang menempel) -->
          <div class="ap-floor-strip order-3 w-full xl:order-2 xl:w-auto">
            <button v-if="floorNav.left" type="button" class="ap-floor-nav" aria-label="Show earlier floor plans" @click="scrollFloors(-1)">
              <UIcon name="i-lucide-chevron-left" class="size-3.5" />
            </button>
            <div v-if="floors.length" ref="floorListEl" class="ap-floor-list flex w-full min-w-0 gap-2 overflow-x-auto"
              :class="[floorPan.active ? 'ap-floor-dragging' : '']" aria-label="Floor plans" @pointerdown="startFloorPan" @scroll="syncFloorNav">
              <div class="ap-floor-switch inline-flex items-center gap-0.5 rounded-xl bg-default/50 p-1 ring-1 ring-inset ring-default">
                <button v-for="(item, idx) in floors" :key="item.id" type="button"
                  class="ap-floor-tab flex shrink-0 items-center gap-2 rounded-lg px-3 py-1.5 text-xs font-semibold focus-visible:outline-2 focus-visible:outline-offset-2 focus-visible:outline-primary"
                  :class="activeId === item.id ? 'bg-primary text-inverted shadow-sm' : 'text-muted hover:bg-elevated/70 hover:text-highlighted'"
                  :aria-pressed="activeId === item.id" :disabled="busy" @click="selectFloor(item.id)">
                  <span class="font-mono text-[10px] font-medium tabular-nums opacity-60">{{ String(idx + 1).padStart(2, '0') }}</span>
                  <span class="max-w-[11rem] truncate" :title="item.name">{{ item.name }}</span>
                  <span class="rounded px-1.5 py-0.5 text-[10px] font-bold leading-none tabular-nums"
                    :class="activeId === item.id ? 'bg-black/15 text-inverted' : 'bg-default/70 text-dimmed'">{{ item.accessPointCount }}</span>
                </button>
              </div>
            </div>
            <button v-if="floorNav.right" type="button" class="ap-floor-nav" aria-label="Show later floor plans" @click="scrollFloors(1)">
              <UIcon name="i-lucide-chevron-right" class="size-3.5" />
            </button>
          </div>

          <!-- 3. Admin Controls: Toggle View/Edit + Floor Management Dropdown -->
          <div v-if="isAdmin" class="ap-header-actions order-2 flex shrink-0 items-center justify-end gap-2 xl:order-3">
            <UButton
              v-if="floors.length"
              type="button"
              size="sm"
              :color="editMode ? 'primary' : 'neutral'"
              :variant="editMode ? 'solid' : 'soft'"
              :icon="editMode ? 'i-lucide-check' : 'i-lucide-pencil-ruler'"
              class="ap-edit-toggle stable-hover-hitbox"
              :disabled="busy || !floor"
              @click="editMode = !editMode"
            >
              {{ editMode ? 'Done Editing' : 'Edit Layout' }}
            </UButton>

            <UDropdownMenu :items="floorMenuItems" :content="{ align: 'end' }">
              <UButton
                type="button"
                size="sm"
                color="neutral"
                variant="outline"
                icon="iconoven:floor-plan"
                trailing-icon="i-lucide-chevron-down"
                class="relative stable-hover-hitbox"
                :disabled="busy"
              >
                Floor Plans
                <span v-if="deletedFloors.length" class="ml-1 rounded-full bg-primary/15 px-1.5 py-0.5 text-[10px] font-bold leading-none tabular-nums text-primary">
                  {{ deletedFloors.length }}
                </span>
              </UButton>
            </UDropdownMenu>
          </div>
        </div>

        <p v-if="error" role="alert" class="rounded-lg border border-error/30 bg-error/10 px-3 py-2 text-sm text-error">{{ error }}</p>

        <div v-if="loading" class="flex items-center justify-center py-10 text-sm text-muted">
          <RegisterLoading label="Loading floor plans..." />
        </div>

        <UCard v-else-if="!floors.length" :ui="{ body: 'p-10 text-center' }">
          <div class="mx-auto grid size-14 place-items-center rounded-2xl bg-primary/10 text-primary"><UIcon name="i-lucide-wifi" class="size-7" /></div>
          <h3 class="mt-4 font-semibold text-highlighted">No floor plans yet</h3>
          <p class="mt-1 text-sm text-muted">{{ isAdmin ? 'Upload a plan to start mapping access points.' : 'An administrator can add the first floor plan.' }}</p>
          <div v-if="isAdmin" class="mt-5">
            <UButton type="button" size="sm" icon="iconoven:floor-plan" @click="openUpload()">Upload First Floor Plan</UButton>
          </div>
        </UCard>

        <template v-else>
          <UCard
            :ui="{ body: 'relative flex min-h-0 flex-1 flex-col p-2 sm:p-3' }"
            class="flex min-h-0 min-w-0 flex-1 flex-col transition-shadow"
            :class="editMode ? 'ring-2 ring-primary/40' : ''"
          >
            <!-- Floating Edit Toolbar (Hanya muncul saat Edit Layout Mode aktif) -->
            <Transition
              enter-active-class="transition duration-200 ease-out"
              enter-from-class="-translate-y-2 opacity-0"
              enter-to-class="translate-y-0 opacity-100"
              leave-active-class="transition duration-150 ease-in"
              leave-from-class="translate-y-0 opacity-100"
              leave-to-class="-translate-y-2 opacity-0"
            >
              <div
                v-if="isAdmin && editMode && floor"
                class="absolute left-1/2 top-3 z-20 flex max-w-[calc(100%-24px)] -translate-x-1/2 items-center gap-2 rounded-xl border border-primary/30 bg-default/95 px-3 py-1.5 shadow-xl shadow-black/25 backdrop-blur-md"
              >
                <span class="hidden items-center gap-1.5 text-xs font-medium text-muted sm:flex">
                  <UIcon name="i-lucide-mouse-pointer-click" class="size-3.5 text-primary" />
                  Click plan to add · Drag to move
                </span>
                <div class="hidden h-4 w-px bg-default sm:block" />
                <UButton
                  type="button"
                  size="xs"
                  color="primary"
                  icon="bi:router"
                  class="ap-ap-add-action record-add-hover stable-hover-hitbox"
                  :disabled="busy"
                  @click="openAdd()"
                >
                  Add AP
                </UButton>
                <UButton
                  type="button"
                  size="xs"
                  color="neutral"
                  variant="soft"
                  icon="i-lucide-image-up"
                  class="stable-hover-hitbox"
                  :disabled="busy"
                  @click="openReplace(floor)"
                >
                  Replace Image
                </UButton>
              </div>
            </Transition>

            <!-- Legenda Ringkas di Pojok Kiri Bawah Peta (View & Edit Mode) -->
            <div v-if="floor && imageUrl" class="pointer-events-none absolute bottom-4 left-4 z-10 flex items-center gap-3 rounded-lg border border-default/80 bg-default/85 px-2.5 py-1.5 text-[11px] font-medium text-muted shadow-sm backdrop-blur-sm">
              <span class="flex items-center gap-1.5">
                <span class="size-2.5 rounded-full bg-primary ring-2 ring-white/80" />
                Primary
              </span>
              <span class="flex items-center gap-1.5">
                <span class="size-2.5 rotate-45 rounded-[2px] bg-amber-400 ring-1 ring-white/80" />
                BCP
              </span>
            </div>

            <div v-if="floor && imageUrl" ref="mapStageEl" class="flex min-h-0 flex-1 items-center justify-center overflow-hidden">
              <div
                ref="mapEl"
                :style="mapFitStyle"
                class="relative shrink-0 overflow-hidden rounded-lg border border-default bg-elevated"
                :class="editMode ? 'cursor-crosshair' : 'cursor-default'"
                @click="placeOnMap"
              >
                <img :src="imageUrl" :alt="`Floor plan: ${floor.name}`" draggable="false" decoding="async" class="block h-full w-full select-none" @load="onMapImageLoad" />
                <button
                  v-for="point in floor.accessPoints"
                  :key="point.id"
                  type="button"
                  class="ap-marker absolute grid size-8 -translate-x-1/2 -translate-y-1/2 place-items-center border-2 transition-[box-shadow] focus-visible:outline-2 sm:size-9"
                  :class="[
                    point.apType === 'bcp' ? 'rounded-full border-transparent bg-transparent outline-amber-400' : 'rounded-full border-white bg-primary text-white shadow-md outline-primary',
                    point.apType !== 'bcp' && (selectedId === point.id ? 'ring-4 ring-primary/40' : 'hover:ring-4 hover:ring-primary/30'),
                    editMode ? 'cursor-grab active:cursor-grabbing touch-none ring-2 ring-dashed ring-white/60' : 'cursor-pointer'
                  ]"
                  :style="{ left: `${point.x * 100}%`, top: `${point.y * 100}%` }"
                  :aria-label="`${point.apType === 'bcp' ? 'BCP' : 'Primary'} access point ${point.hostname}, ${point.ipAddress}${point.position ? `, ${point.position}` : ''}`"
                  :title="editMode ? `Drag to move · ${point.hostname}` : (point.apType === 'bcp' ? `BCP · ${point.hostname}` : point.hostname)"
                  @click.stop="openDetails(point)"
                  @pointerdown.stop="pointerDown($event, point)"
                  @pointermove="pointerMove($event, point)"
                  @pointerup="pointerUp($event, point)"
                  @pointercancel="pointerUp($event, point, true)"
                >
                  <template v-if="point.apType === 'bcp'">
                    <span class="ap-bcp-orbit pointer-events-none absolute -inset-[5px] rounded-full" aria-hidden="true" />
                    <span class="ap-bcp-core pointer-events-none absolute inset-1 rotate-45 rounded-[5px] border-2 border-white bg-amber-400" aria-hidden="true" />
                    <svg aria-hidden="true" viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="2" stroke-linecap="round" class="ap-bcp-wifi pointer-events-none relative z-10 size-4 text-slate-950">
                      <path d="M2 8.8a15 15 0 0 1 20 0" />
                      <path d="M5 12a10 10 0 0 1 14 0" />
                      <path d="M8.5 15.2a5 5 0 0 1 7 0" />
                      <circle cx="12" cy="19" r="1" fill="currentColor" stroke="none" />
                    </svg>
                  </template>
                  <template v-else>
                    <span class="ap-marker-ping absolute -inset-1 rounded-full border-2" aria-hidden="true" />
                    <svg aria-hidden="true" viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="2" stroke-linecap="round" class="relative z-10 size-4 pointer-events-none">
                      <path class="ap-wifi-outer" d="M2 8.8a15 15 0 0 1 20 0" />
                      <path class="ap-wifi-mid" d="M5 12a10 10 0 0 1 14 0" />
                      <path class="ap-wifi-inner" d="M8.5 15.2a5 5 0 0 1 7 0" />
                      <circle cx="12" cy="19" r="1" fill="currentColor" stroke="none" />
                    </svg>
                  </template>
                </button>
              </div>
            </div>
            <div v-else class="flex min-h-0 flex-1 items-center justify-center p-3 text-sm text-muted">
              <RegisterLoading label="Loading floor-plan image..." />
            </div>
          </UCard>
        </template>
      </div>

      <!-- Deleted Floor Plans Slideover -->
      <USlideover v-if="isAdmin" v-model:open="showDeleted" side="right" :overlay="true" :close="false"
        :ui="{ content: 'ap-trash-panel bottom-auto h-auto max-h-[calc(100vh-24px)] fixed right-3 top-3 w-[360px] max-w-[calc(100vw-24px)] rounded-xl ring ring-default shadow-2xl', body: 'p-0 flex flex-col min-h-0' }">
        <template #body>
          <div class="ap-trash-head shrink-0 px-4 pb-3 pt-3">
            <p class="flex items-center gap-2 text-sm font-semibold text-highlighted">
              Recoverable plans
              <span v-if="deletedFloors.length" class="rounded-full bg-primary/15 px-1.5 py-px text-[10px] font-bold leading-none tabular-nums text-primary ring-1 ring-inset ring-primary/30">{{ deletedFloors.length }}</span>
            </p>
            <p class="mt-0.5 text-[11px] leading-snug text-muted">Deleting only hides a plan. Restore puts its markers back exactly where they were.</p>
            <button type="button" class="ap-trash-close" aria-label="Close" @click="showDeleted = false">
              <UIcon name="i-lucide-x" class="size-3.5" />
            </button>
          </div>
          <div class="min-h-0 flex-1 overflow-y-auto px-2 pb-2">
            <div v-if="!deletedFloors.length" class="ap-trash-empty">
              <span class="ap-trash-empty-icon"><UIcon name="i-lucide-archive-restore" class="size-5" /></span>
              <p class="mt-3 text-sm font-semibold text-highlighted">Nothing to recover</p>
              <p class="mt-1 text-[11px] leading-snug text-muted">Plans you delete or detach will wait here.</p>
            </div>
            <template v-else>
              <div v-for="group in deletedGroups" :key="group.key" class="mt-1 first:mt-0">
                <p class="ap-trash-group">{{ group.label }}<span class="tabular-nums">{{ group.items.length }}</span></p>
                <div v-for="(item, idx) in group.items" :key="item.id" class="ap-trash-row" :class="{ 'is-leaving': restoringId === item.id || purgingId === item.id }" :style="{ '--i': idx }">
                  <span class="ap-trash-glyph" :class="item.detached ? 'is-detached' : ''">
                    <UIcon :name="item.detached ? 'i-lucide-unplug' : 'iconoven:floor-plan'" class="size-4" />
                  </span>
                  <div class="min-w-0 flex-1">
                    <p class="truncate text-xs font-semibold text-highlighted" :title="item.name">{{ item.name }}</p>
                    <p class="mt-0.5 truncate text-[10px] leading-tight text-muted">
                      <template v-if="item.detached">{{ item.accessPointCount ? `${item.accessPointCount} AP hidden here` : 'Still on Network Rack' }}</template>
                      <template v-else>{{ item.accessPointCount }} AP · {{ deletedLabel(item.deletedAt) }}</template>
                    </p>
                  </div>
                  <UButton type="button" size="2xs" color="error" variant="ghost" icon="i-lucide-trash-2" class="ap-trash-purge"
                    aria-label="Delete permanently" title="Delete permanently"
                    :disabled="restoringId !== null || purgingId !== null"
                    @click="askPurge(item)" />
                  <UButton type="button" size="2xs" color="primary" variant="soft" icon="i-lucide-rotate-ccw" class="ap-trash-restore"
                    :loading="restoringId === item.id" :disabled="restoringId !== null"
                    @click="restoreFloor(item.id, item.name)">Restore</UButton>
                </div>
              </div>
            </template>
          </div>
        </template>
      </USlideover>

      <!-- Upload / Replace Modal -->
      <!-- Permanent delete: no Undo on this one, by design - the confirmation says so out loud. -->
      <UModal v-if="isAdmin" v-model:open="showPurge" :dismissible="!purging" :close="!purging" :ui="{ content: 'max-w-md network-modal-glow' }">
        <template #content>
          <div class="ap-delete-plan overflow-hidden rounded-xl">
            <div class="relative overflow-hidden px-5 pb-5 pt-5">
              <div class="ap-delete-head relative flex items-start gap-3">
                <span class="grid size-11 shrink-0 place-items-center rounded-full bg-error/10 text-error ring-1 ring-inset ring-error/25">
                  <UIcon name="i-lucide-trash-2" class="ap-delete-glyph size-5" />
                </span>
                <div class="min-w-0">
                  <h2 class="text-sm font-semibold text-highlighted">Delete this plan permanently?</h2>
                  <p class="mt-1 text-xs leading-relaxed text-muted">{{ purgeDialog.description }}</p>
                </div>
              </div>
              <dl class="ap-delete-rows relative mt-4 grid grid-cols-[104px_minmax(0,1fr)] gap-x-4 gap-y-1.5 rounded-lg bg-elevated/60 p-3 text-xs ring-1 ring-inset ring-default">
                <template v-for="row in purgeDialog.rows" :key="row.label">
                  <dt class="text-muted">{{ row.label }}</dt>
                  <dd class="truncate font-medium text-highlighted">{{ row.value }}</dd>
                </template>
              </dl>
            </div>
            <div class="ap-delete-footer flex items-center justify-end gap-2 bg-elevated/40 px-5 py-4">
              <UButton type="button" color="neutral" variant="ghost" label="Cancel" :disabled="purging" @click="showPurge = false; purgePlan = null" />
              <UButton type="button" color="error" class="record-delete-hover" label="Delete permanently" :loading="purging" :disabled="purging" @click="confirmPurge">
                <template #leading>
                  <TrashBinIcon class="size-5" data-slot="leadingIcon" />
                </template>
              </UButton>
            </div>
          </div>
        </template>
      </UModal>

      <UModal v-if="isAdmin" v-model:open="showUpload" :title="replacingId === null ? 'Add floor plan' : 'Update floor plan'" :description="replacingId === null ? 'Upload an image and give this map a clear name.' : 'Replace the map image — the markers stay where they are.'" :dismissible="!busy" :close="!busy" :ui="{ content: 'max-w-lg ap-upload-modal network-modal-glow', header: 'relative z-10', body: 'relative z-10 p-4 sm:p-5' }">
        <template #body>
          <form class="space-y-4" @submit.prevent="createFloor">
            <div class="flex items-start gap-3 rounded-xl border border-primary/20 bg-primary/5 p-3 text-sm text-muted">
              <span class="ap-modal-icon grid size-9 shrink-0 place-items-center rounded-lg bg-primary/10 text-primary" :class="{ 'ap-modal-icon-active': showUpload }"><UIcon :name="replacingId === null ? 'i-lucide-upload' : 'i-lucide-image-up'" class="ap-upload-glyph size-5" /></span>
              <p v-if="replacingId === null">Set floor name and floor layout, then switch to Edit Layout to place access points.</p>
              <p v-else>Markers keep their relative positions. If the new drawing is cropped differently, drag them into place afterwards.</p>
            </div>
            <div><label for="floor-name" class="mb-1.5 block text-sm font-medium text-highlighted">Floor name</label><UInput id="floor-name" v-model="uploadName" placeholder="e.g. Building A · Level 2" class="w-full" :disabled="busy" maxlength="120" /></div>
            <div>
              <label for="floor-image" class="mb-1.5 block text-sm font-medium text-highlighted">Floor-plan image</label>
              <div class="flex min-w-0 items-center gap-3 rounded-xl border border-dashed border-default bg-elevated/40 p-3">
                <input id="floor-image" ref="uploadInput" type="file" accept="image/png,image/jpeg,image/webp" class="ap-file-input sr-only" :disabled="busy" @change="pickImage" />
                <label for="floor-image" class="ap-file-trigger inline-flex shrink-0 items-center gap-2 rounded-lg border border-primary/25 bg-primary/10 px-3 py-2 text-sm font-semibold text-primary" :class="{ 'ap-file-disabled': busy }">
                  <UIcon name="i-lucide-upload" class="ap-choose-icon size-4" aria-hidden="true" />Choose file
                </label>
                <span class="min-w-0 truncate text-sm" :class="uploadFile ? 'text-highlighted' : 'text-muted'" :title="uploadFile?.name || 'No file selected'">{{ uploadFile?.name || 'No file selected' }}</span>
              </div>
              <p class="mt-1.5 text-xs text-muted">{{ replacingId === null ? 'PNG, JPG or WebP · up to 8 MB' : 'Leave empty to keep the current image. PNG, JPG or WebP · up to 8 MB' }}</p>
              <div v-if="uploadPreviewUrl" class="mt-3 overflow-hidden rounded-lg border border-default bg-elevated p-2">
                <img :src="uploadPreviewUrl" alt="Preview of selected floor plan" class="h-36 w-full object-contain" />
                <p class="mt-1.5 truncate text-xs text-muted">{{ uploadFile?.name }}</p>
              </div>
            </div>
            <p role="alert" class="min-h-5 text-sm text-error">{{ uploadError }}</p>
            <div class="flex justify-end gap-2 border-t border-default pt-4">
              <UButton type="button" color="red" variant="ghost" icon="basil:cancel-outline" class="cancel-hover" :disabled="busy" @click="showUpload = false">Cancel</UButton>
              <UButton type="submit" :icon="replacingId === null ? 'i-lucide-upload' : 'i-lucide-save'" class="record-save-hover stable-hover-hitbox" :loading="busy" :disabled="busy">{{ replacingId === null ? 'Upload plan' : 'Save changes' }}</UButton>
            </div>
          </form>
        </template>
      </UModal>

      <!-- Add / Edit AP Modal -->
      <UModal v-if="isAdmin" v-model:open="showEditor" :title="editingId === null ? 'Add access point' : 'Edit access point'" :description="editingId === null ? 'Place a network device on this floor plan.' : 'Update this device’s network details.'" :dismissible="!busy" :close="!busy" :ui="{ content: 'max-w-lg network-modal-glow', body: 'p-4 sm:p-5' }">
        <template #body>
          <form class="space-y-4" @submit.prevent="savePoint">
            <div class="flex items-center gap-3 rounded-xl border border-primary/20 bg-primary/5 p-3">
              <span v-if="draft.apType === 'bcp'" class="relative grid size-10 shrink-0 place-items-center rounded-xl bg-amber-400/10"><span class="absolute inset-2 rotate-45 rounded-[5px] border-2 border-white bg-amber-400" /><span class="relative text-[9px] font-black text-slate-950">BCP</span></span>
              <span v-else class="ap-modal-icon grid size-10 shrink-0 place-items-center rounded-xl bg-primary/10 text-primary" :class="{ 'ap-modal-icon-active': showEditor }"><UIcon name="i-lucide-wifi" class="size-5" /></span>
              <div class="min-w-0"><p class="text-sm font-medium text-highlighted">{{ floor?.name }}</p><p class="text-xs text-muted">Position: {{ Math.round(draft.x * 100) }}% across · {{ Math.round(draft.y * 100) }}% down</p></div>
            </div>
            <fieldset :disabled="busy">
              <legend class="mb-1.5 text-sm font-medium text-highlighted">Access point type</legend>
              <div class="grid grid-cols-2 gap-2">
                <label class="flex min-w-0 items-center gap-2 rounded-xl border p-3 focus-within:ring-2 focus-within:ring-primary/40" :class="[draft.apType === 'primary' ? 'border-primary/60 bg-primary/10' : 'border-default bg-elevated/40', busy ? 'cursor-not-allowed opacity-60' : 'cursor-pointer']">
                  <input v-model="draft.apType" type="radio" name="ap-type" value="primary" class="sr-only" />
                  <span class="grid size-8 shrink-0 place-items-center rounded-full border-2 border-white bg-primary text-white shadow-sm"><UIcon name="i-lucide-wifi" class="size-4" /></span>
                  <span class="min-w-0"><span class="block text-sm font-semibold text-highlighted">Primary</span><span class="block text-xs text-muted">Main network</span></span>
                </label>
                <label class="flex min-w-0 items-center gap-2 rounded-xl border p-3 focus-within:ring-2 focus-within:ring-amber-400/40" :class="[draft.apType === 'bcp' ? 'border-amber-400/70 bg-amber-400/10' : 'border-default bg-elevated/40', busy ? 'cursor-not-allowed opacity-60' : 'cursor-pointer']">
                  <input v-model="draft.apType" type="radio" name="ap-type" value="bcp" class="sr-only" />
                  <span class="relative grid size-8 shrink-0 place-items-center"><span class="absolute inset-1 rotate-45 rounded-[4px] border-2 border-white bg-amber-400" /><span class="relative text-[9px] font-black text-slate-950">BCP</span></span>
                  <span class="min-w-0"><span class="block text-sm font-semibold text-highlighted">BCP</span><span class="block text-xs text-muted">Backup network</span></span>
                </label>
              </div>
            </fieldset>
            <div class="grid items-start gap-4 sm:grid-cols-2">
              <div id="ap-brand">
                <label class="mb-1.5 block text-sm font-medium text-highlighted">Brand/Model</label>
                <SuggestInput
                  v-model="draft.brandModel"
                  :suggestions="brandSuggestions"
                  :invalid="brandInvalid"
                  placeholder="e.g. Aruba AP-515"
                  header="Brand/Model already in the register"
                  header-bottom-gap
                />
              </div>
              <div><label for="ap-hostname" class="mb-1.5 block text-sm font-medium text-highlighted">Hostname</label><UInput id="ap-hostname" v-model="draft.hostname" class="w-full" maxlength="160" placeholder="e.g. AP-L2-01" :disabled="busy" /></div>
              <div><label for="ap-ip" class="mb-1.5 block text-sm font-medium text-highlighted">IP address</label><UInput id="ap-ip" v-model="draft.ipAddress" class="w-full" maxlength="45" placeholder="e.g. 192.168.1.10" :disabled="busy" /></div>
              <div><label for="ap-position" class="mb-1.5 block text-sm font-medium text-highlighted">Position / location</label><UInput id="ap-position" v-model="draft.position" class="w-full" maxlength="200" placeholder="e.g. North corridor ceiling" :disabled="busy" /></div>
            </div>
            <p class="text-xs text-muted">You can drag the marker on the plan while in Edit Layout mode to adjust its position.</p>
            <p role="alert" class="min-h-5 text-sm text-error">{{ editorError }}</p>
            <div class="flex justify-end gap-2 border-t border-default pt-4">
              <UButton type="button" color="red" variant="ghost" icon="basil:cancel-outline" class="cancel-hover" :disabled="busy" @click="showEditor = false">Cancel</UButton>
              <UButton type="submit" :icon="editingId === null ? 'i-lucide-plus' : 'i-lucide-pencil'" :class="editingId === null ? 'record-add-hover stable-hover-hitbox' : 'record-save-hover stable-hover-hitbox'" :loading="busy" :disabled="busy">{{ editingId === null ? 'Add AP' : 'Save changes' }}</UButton>
            </div>
          </form>
        </template>
      </UModal>

      <!-- AP Details Modal -->
      <UModal v-model:open="showDetails" title="Access point details" description="Selected marker on this floor plan." :dismissible="!busy" :close="!busy" :ui="{ content: 'max-w-md network-modal-glow', body: 'p-4 sm:p-5' }">
        <template #body>
          <div v-if="selectedPoint" class="space-y-4">
            <div class="flex items-center gap-3">
              <span v-if="selectedPoint.apType === 'bcp'" class="relative grid size-12 shrink-0 place-items-center rounded-xl bg-amber-400/10 ring-1 ring-inset ring-amber-400/25"><span class="absolute inset-2 rotate-45 rounded-[6px] border-2 border-white bg-amber-400" /><span class="relative text-[10px] font-black text-slate-950">BCP</span></span>
              <span v-else class="ap-modal-icon grid size-12 shrink-0 place-items-center rounded-xl bg-primary/10 text-primary ring-1 ring-inset ring-primary/20" :class="{ 'ap-modal-icon-active': showDetails }">
                <svg class="size-6" viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="1.5" stroke-linecap="round" stroke-linejoin="round" aria-hidden="true">
                  <path class="ap-wifi-outer" d="M2 8.8a15 15 0 0 1 20 0" />
                  <path class="ap-wifi-mid" d="M5 12a10 10 0 0 1 14 0" />
                  <path class="ap-wifi-inner" d="M8.5 15.2a5 5 0 0 1 7 0" />
                  <circle cx="12" cy="19" r="1" fill="currentColor" stroke="none" />
                </svg>
              </span>
              <div class="min-w-0"><h3 class="truncate text-base font-semibold text-highlighted">{{ selectedPoint.hostname }}</h3><p class="truncate text-xs text-muted">{{ floor?.name }}</p></div>
            </div>
            <dl class="divide-y divide-default overflow-hidden rounded-xl border border-default bg-elevated/40 text-sm">
              <div class="grid grid-cols-[105px_minmax(0,1fr)] gap-3 px-3 py-3"><dt class="text-muted">Type</dt><dd class="font-semibold" :class="selectedPoint.apType === 'bcp' ? 'text-amber-700 dark:text-amber-400' : 'text-primary'">{{ selectedPoint.apType === 'bcp' ? 'BCP · Backup' : 'Primary · Main network' }}</dd></div>
              <div class="grid grid-cols-[105px_minmax(0,1fr)] gap-3 px-3 py-3">
                <dt class="text-muted">Brand/Model</dt>
                <dd class="min-w-0 break-words font-semibold text-highlighted">{{ selectedPoint.brandModel || '—' }}</dd>
              </div>
              <div class="grid grid-cols-[105px_minmax(0,1fr)] gap-3 px-3 py-3">
                <dt class="text-muted">IP address</dt>
                <dd class="flex min-w-0 items-center gap-2">
                  <span class="min-w-0 flex-1 break-all font-mono text-highlighted">{{ selectedPoint.ipAddress }}</span>
                  <UButton type="button" size="sm" color="neutral" variant="ghost" class="size-9 shrink-0 justify-center" :disabled="busy"
                    :aria-label="`${copiedIpId === selectedPoint.id ? 'Copied' : 'Copy'} IP address ${selectedPoint.ipAddress}`" @click="copyIpAddress(selectedPoint)">
                    <svg v-if="copiedIpId === selectedPoint.id" aria-hidden="true" viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="2" stroke-linecap="round" stroke-linejoin="round" class="size-4">
                      <path d="M20 6 9 17l-5-5" />
                    </svg>
                    <svg v-else aria-hidden="true" viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="2" stroke-linecap="round" stroke-linejoin="round" class="size-4">
                      <rect x="8" y="8" width="13" height="13" rx="2" /><path d="M16 8V5a2 2 0 0 0-2-2H5a2 2 0 0 0-2 2v9a2 2 0 0 0 2 2h3" />
                    </svg>
                  </UButton>
                  <span role="status" class="sr-only">{{ copiedIpId === selectedPoint.id ? 'IP address copied' : '' }}</span>
                </dd>
              </div>
              <div class="grid grid-cols-[105px_minmax(0,1fr)] gap-3 px-3 py-3"><dt class="text-muted">Location</dt><dd class="break-words text-highlighted">{{ selectedPoint.position || 'Not specified' }}</dd></div>
            </dl>
            <p v-if="isAdmin" role="alert" class="min-h-5 text-sm text-error">{{ detailError }}</p>
            <div class="flex justify-end gap-2 border-t border-default pt-4">
              <UButton type="button" color="neutral" variant="ghost" icon="i-lucide-x" class="ap-close-action" :disabled="busy" @click="showDetails = false">Close</UButton>
              <template v-if="isAdmin">
                <UButton type="button" icon="i-lucide-pencil" variant="soft" class="record-add-hover stable-hover-hitbox" :disabled="busy" @click="openEdit(selectedPoint)">Edit</UButton>
                <UButton type="button" icon="i-lucide-trash-2" color="error" variant="soft" class="record-delete-hover ap-stable-action" :disabled="busy" @click="deletePoint">Delete</UButton>
              </template>
            </div>
          </div>
        </template>
      </UModal>

      <!-- Delete AP Modal -->
      <UModal v-model:open="showDeletePoint" :dismissible="!deletingPoint" :close="!deletingPoint" :ui="{ content: 'max-w-md network-modal-glow' }">
        <template #content>
          <div class="ap-delete-plan ap-delete-ap overflow-hidden rounded-xl">
            <div class="relative overflow-hidden px-5 pb-5 pt-5">
              <div class="ap-delete-head relative flex items-start gap-3">
                <span class="grid size-11 shrink-0 place-items-center rounded-full bg-error/10 text-error ring-1 ring-inset ring-error/25">
                  <svg class="ap-delete-glyph ap-signal-glyph size-5" viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="1.7" stroke-linecap="round" stroke-linejoin="round" aria-hidden="true">
                    <path d="M2 8.8a15 15 0 0 1 20 0" /><path d="M5 12a10 10 0 0 1 14 0" /><path d="M8.5 15.2a5 5 0 0 1 7 0" />
                    <circle cx="12" cy="19" r="1" fill="currentColor" stroke="none" />
                  </svg>
                </span>
                <div class="min-w-0">
                  <h2 class="text-sm font-semibold text-highlighted">Delete this access point?</h2>
                  <p class="mt-1 text-xs leading-relaxed text-muted">{{ deletePointDialog.description }}</p>
                </div>
              </div>
              <dl class="ap-delete-rows relative mt-4 grid grid-cols-[88px_minmax(0,1fr)] gap-x-4 gap-y-1.5 rounded-lg bg-elevated/60 p-3 text-xs ring-1 ring-inset ring-default">
                <template v-for="row in deletePointDialog.rows" :key="row.label">
                  <dt class="text-muted">{{ row.label }}</dt>
                  <dd class="truncate font-medium text-highlighted" :title="row.value">{{ row.value }}</dd>
                </template>
              </dl>
            </div>
            <div class="ap-delete-footer flex items-center justify-end gap-2 bg-elevated/40 px-5 py-4">
              <UButton type="button" color="neutral" variant="ghost" label="Cancel" :disabled="deletingPoint" @click="showDeletePoint = false" />
              <UButton type="button" color="error" label="Delete access point" :loading="deletingPoint" :disabled="deletingPoint" @click="confirmDeletePoint">
                <template #leading>
                  <UIcon name="i-lucide-trash-2" class="size-4" />
                </template>
              </UButton>
            </div>
          </div>
        </template>
      </UModal>

      <!-- Delete Floor Plan Modal -->
      <UModal v-model:open="showDeletePlan" :dismissible="!deletingPlan" :close="!deletingPlan" :ui="{ content: 'max-w-md network-modal-glow' }">
        <template #content>
          <div class="ap-delete-plan overflow-hidden rounded-xl">
            <div class="relative overflow-hidden px-5 pb-5 pt-5">
              <div class="ap-delete-head relative flex items-start gap-3">
                <span class="grid size-11 shrink-0 place-items-center rounded-full bg-error/10 text-error ring-1 ring-inset ring-error/25">
                  <UIcon name="i-lucide-trash-2" class="ap-delete-glyph size-5" />
                </span>
                <div class="min-w-0">
                  <h2 class="text-sm font-semibold text-highlighted">Delete this floor plan?</h2>
                  <p class="mt-1 text-xs leading-relaxed text-muted">{{ deletePlanDialog.description }}</p>
                </div>
              </div>
              <dl class="ap-delete-rows relative mt-4 grid grid-cols-[104px_minmax(0,1fr)] gap-x-4 gap-y-1.5 rounded-lg bg-elevated/60 p-3 text-xs ring-1 ring-inset ring-default">
                <template v-for="row in deletePlanDialog.rows" :key="row.label">
                  <dt class="text-muted">{{ row.label }}</dt>
                  <dd class="truncate font-medium text-highlighted">{{ row.value }}</dd>
                </template>
              </dl>
            </div>
            <div class="ap-delete-footer flex items-center justify-end gap-2 bg-elevated/40 px-5 py-4">
              <UButton type="button" color="neutral" variant="ghost" label="Cancel" :disabled="deletingPlan" @click="showDeletePlan = false; deletePlan = null" />
              <UButton type="button" color="error" class="record-delete-hover" label="Delete floor plan" :loading="deletingPlan" @click="confirmDeleteFloor">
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
/* The dialog lands as one piece: head, rows, footer rise in sequence. */
.ap-delete-head, .ap-delete-rows, .ap-delete-footer { animation: ap-delete-rise 320ms cubic-bezier(.22, 1, .36, 1) backwards; }
.ap-delete-rows { animation-delay: 60ms; }
.ap-delete-footer { animation-delay: 110ms; }
.ap-delete-glyph { animation: ap-delete-lid 2.6s ease-in-out 420ms infinite; }
/* Access point dialog only: the Wi-Fi arcs drop out one by one, the way a radio actually goes
   quiet, then rebuild - outer, middle, inner - before the dot blinks out. Sealed inside
   .ap-delete-ap so the floor-plan confirmation keeps its plain lid animation. */
.ap-delete-ap .ap-signal-glyph { animation: none; }
.ap-delete-ap .ap-signal-glyph > path { transform-box: fill-box; transform-origin: center bottom; animation: ap-signal-drop 2.8s cubic-bezier(.4, 0, .2, 1) 300ms infinite; }
.ap-delete-ap .ap-signal-glyph > path:nth-of-type(2) { animation-delay: 380ms; }
.ap-delete-ap .ap-signal-glyph > path:nth-of-type(3) { animation-delay: 460ms; }
.ap-delete-ap .ap-signal-glyph > circle { animation: ap-signal-dot 2.8s ease-in-out 300ms infinite; }
/* The error ring answers the icon once on entry rather than pulsing forever. */
.ap-delete-ap .ap-delete-head > span { animation: ap-delete-ring 620ms cubic-bezier(.22, 1, .36, 1) 120ms backwards; }
/* Rows arrive as a list, not as one slab. */
.ap-delete-ap .ap-delete-rows > * { animation: ap-delete-row 340ms cubic-bezier(.22, 1, .36, 1) backwards; }
.ap-delete-ap .ap-delete-rows > *:nth-child(1), .ap-delete-ap .ap-delete-rows > *:nth-child(2) { animation-delay: 90ms; }
.ap-delete-ap .ap-delete-rows > *:nth-child(3), .ap-delete-ap .ap-delete-rows > *:nth-child(4) { animation-delay: 140ms; }
.ap-delete-ap .ap-delete-rows > *:nth-child(5), .ap-delete-ap .ap-delete-rows > *:nth-child(6) { animation-delay: 190ms; }
.ap-delete-ap .ap-delete-rows > *:nth-child(7), .ap-delete-ap .ap-delete-rows > *:nth-child(8) { animation-delay: 240ms; }
@keyframes ap-signal-drop {
  0%, 8% { opacity: 1; transform: translateY(0) scaleY(1); }
  18% { opacity: .18; transform: translateY(1.4px) scaleY(.72); }
  26%, 100% { opacity: 1; transform: translateY(0) scaleY(1); }
}
@keyframes ap-signal-dot {
  0%, 26% { opacity: 1; }
  40% { opacity: .25; }
  52%, 100% { opacity: 1; }
}
@keyframes ap-delete-ring {
  0% { opacity: 0; transform: scale(.72); }
  55% { opacity: 1; transform: scale(1.08); }
  100% { opacity: 1; transform: scale(1); }
}
@keyframes ap-delete-row {
  from { opacity: 0; transform: translate3d(0, 5px, 0); }
  to { opacity: 1; transform: none; }
}
@keyframes ap-delete-rise {
  from { opacity: 0; transform: translate3d(0, 8px, 0); }
  to { opacity: 1; transform: none; }
}
@keyframes ap-delete-lid {
  0%, 72%, 100% { transform: translate3d(0, 0, 0) rotate(0deg); }
  80% { transform: translate3d(0, -2px, 0) rotate(-6deg); }
  90% { transform: translate3d(0, 0, 0) rotate(0deg); }
}
@media (prefers-reduced-motion: reduce) {
  .ap-delete-head, .ap-delete-rows, .ap-delete-footer, .ap-delete-glyph,
  .ap-delete-ap .ap-signal-glyph > path, .ap-delete-ap .ap-signal-glyph > circle,
  .ap-delete-ap .ap-delete-head > span, .ap-delete-ap .ap-delete-rows > * { animation: none; }
}
.ap-modal-icon-active :deep(.ap-upload-glyph) { animation: ap-upload-rise 2.2s ease-in-out .42s infinite; }
@keyframes ap-upload-rise {
  0%, 100% { transform: translate3d(0, 0, 0); }
  40% { transform: translate3d(0, -3px, 0); }
  72% { transform: translate3d(0, 1px, 0); }
}
.ap-file-trigger {
  cursor: pointer;
  transition: background-color 180ms ease, border-color 180ms ease, box-shadow 180ms ease;
}
.ap-file-trigger :deep(.ap-choose-icon) { transition: transform 180ms ease; }
.ap-file-trigger.ap-file-disabled { cursor: not-allowed; opacity: .5; }
.ap-file-input:focus-visible + .ap-file-trigger { outline: 2px solid var(--ui-primary); outline-offset: 2px; }
@media (hover: hover) and (pointer: fine) {
  .ap-file-trigger:not(.ap-file-disabled):hover {
    background-color: color-mix(in srgb, var(--ui-primary) 18%, transparent);
    border-color: var(--ui-primary);
    box-shadow: 0 3px 10px color-mix(in srgb, var(--ui-primary) 12%, transparent);
  }
  .ap-file-trigger:not(.ap-file-disabled):hover :deep(.ap-choose-icon) { transform: translate3d(0, -2px, 0); }
}
@media (prefers-reduced-motion: reduce) {
  .ap-modal-icon-active :deep(.ap-upload-glyph) { animation: none; }
  .ap-file-trigger, .ap-file-trigger :deep(.ap-choose-icon) { transition: none; transform: none !important; }
}

@keyframes ap-router-wake {
  0%, 100% { transform: scale(1) rotate(0deg); }
  40% { transform: scale(1.15) rotate(-6deg); }
  70% { transform: scale(1.08) rotate(4deg); }
}
.ap-ap-add-action.record-add-hover:not(:disabled):focus-visible :deep([data-slot='leadingIcon']) { animation: ap-router-wake 650ms ease-in-out; }
@media (hover: hover) and (pointer: fine) {
  .ap-ap-add-action.record-add-hover:not(:disabled):hover :deep([data-slot='leadingIcon']) { animation: ap-router-wake 650ms ease-in-out; }
}
@media (prefers-reduced-motion: reduce) {
  .ap-ap-add-action :deep([data-slot='leadingIcon']) { animation: none !important; }
}

/* Only actions on this map opt in; keep button hitboxes fixed during hover. */
/* Equal side tracks align the floor-card strip with the centred map image, not the space between controls. */
@media (min-width: 1280px) {
  /* Fits three 176px cards plus the arrow that says another floor is waiting. */
  .ap-header-row { display: grid; grid-template-columns: minmax(0, 1fr) minmax(0, 620px) minmax(0, 1fr); }
  .ap-header-actions { grid-column: 3; }
}
/* Centre the floor cards when they fit; overflow falls back to start so every card stays reachable. */
.ap-floor-list { justify-content: safe center; scrollbar-width: none; cursor: grab; }
/* No scrollbar: the strip is panned by dragging it. */
.ap-floor-list.ap-floor-dragging { cursor: grabbing; scroll-behavior: auto; user-select: none; }
.ap-floor-strip { display: flex; min-width: 0; align-items: center; gap: 4px; }
/* A small chevron that only exists while another floor is off-screen. */
.ap-floor-nav {
  display: grid;
  flex: none;
  place-items: center;
  width: 22px;
  height: 32px;
  border-radius: 6px;
  border: 1px solid var(--ui-border);
  background: color-mix(in srgb, var(--ui-bg-elevated) 88%, transparent);
  color: var(--ui-text-muted);
  transition: color 160ms ease, border-color 160ms ease, background-color 160ms ease;
}
.ap-floor-nav:hover { color: var(--ui-primary); border-color: color-mix(in srgb, var(--ui-primary) 55%, transparent); background: color-mix(in srgb, var(--ui-primary) 12%, transparent); }
.ap-floor-list::-webkit-scrollbar { display: none; }
/* Trash panel: a floating column, so the map underneath keeps its size. */
/* The slideover root pins itself inset-y-0; this one is a short floating card that grows with its
   list (and scrolls inside once it is long), so it releases the bottom edge and the fixed height.
   Those three are utilities above, not scoped CSS: the panel is teleported out of this component
   and never inherits its data-v attribute. */
.ap-trash-panel { background: var(--ui-bg); }
.ap-trash-head { position: relative; border-bottom: 1px solid var(--ui-border); }
.ap-trash-close {
  position: absolute; right: 10px; top: 10px; display: grid; place-items: center;
  width: 22px; height: 22px; border-radius: 6px; color: var(--ui-text-muted);
  transition: color 150ms ease, background-color 150ms ease;
}
.ap-trash-close:hover { color: var(--ui-text-highlighted); background: var(--ui-bg-elevated); }
.ap-trash-group {
  display: flex; align-items: center; justify-content: space-between;
  padding: 8px 8px 4px; font-size: 10px; font-weight: 700; letter-spacing: .04em;
  text-transform: uppercase; color: var(--ui-text-dimmed);
}
.ap-trash-row {
  display: flex; align-items: center; gap: 8px; padding: 7px 8px;
  border-radius: 8px; transition: background-color 150ms ease;
}
.ap-trash-row:hover { background: var(--ui-bg-elevated); }
.ap-trash-glyph {
  display: grid; place-items: center; flex: none; width: 28px; height: 28px;
  border-radius: 7px; color: var(--ui-text-muted);
  background: color-mix(in srgb, var(--ui-bg-elevated) 90%, transparent);
  box-shadow: inset 0 0 0 1px color-mix(in srgb, var(--ui-border) 80%, transparent);
}
.ap-trash-glyph.is-detached { color: #fbbf24; background: color-mix(in srgb, #fbbf24 12%, transparent); }
.ap-trash-empty { display: grid; place-items: center; padding: 34px 16px; text-align: center; }
.ap-trash-empty-icon {
  display: grid; place-items: center; width: 40px; height: 40px; border-radius: 12px;
  color: var(--ui-text-dimmed); background: var(--ui-bg-elevated);
}
/* Panel chrome: rows rise in one by one, the head underlines itself with the accent, and a row
   being restored dims as it leaves. All scoped to this slideover's own classes. */
.ap-trash-head::after {
  content: ""; position: absolute; left: 0; right: 0; bottom: -1px; height: 2px;
  background: linear-gradient(90deg, var(--ui-primary), transparent 72%);
  transform-origin: left; animation: ap-trash-line 520ms cubic-bezier(.22, 1, .36, 1) 80ms backwards;
}
.ap-trash-row {
  position: relative;
  animation: ap-trash-row-in 380ms cubic-bezier(.22, 1, .36, 1) backwards;
  animation-delay: calc(70ms + var(--i, 0) * 55ms);
  transition: background-color 160ms ease, opacity 240ms ease, transform 240ms cubic-bezier(.22, 1, .36, 1);
}
.ap-trash-row::before {
  content: ""; position: absolute; left: 0; top: 7px; bottom: 7px; width: 3px; border-radius: 3px;
  background: var(--ui-primary); transform: scaleY(0); transform-origin: center;
  transition: transform 200ms cubic-bezier(.22, 1, .36, 1);
}
.ap-trash-row:hover::before { transform: scaleY(1); }
.ap-trash-row.is-leaving { opacity: .4; transform: scale(.965); filter: saturate(.35); }
.ap-trash-glyph { transition: transform 200ms cubic-bezier(.22, 1, .36, 1), color 200ms ease, box-shadow 200ms ease; }
.ap-trash-row:hover .ap-trash-glyph {
  transform: translateY(-1px) scale(1.07); color: var(--ui-primary);
  box-shadow: inset 0 0 0 1px color-mix(in srgb, var(--ui-primary) 45%, transparent), 0 4px 10px rgb(0 0 0 / .18);
}
.ap-trash-restore { transition: transform 180ms cubic-bezier(.22, 1, .36, 1), box-shadow 180ms ease; }
.ap-trash-restore:hover:not(:disabled) { transform: translateY(-1px); box-shadow: 0 4px 12px rgb(0 0 0 / .22); }
.ap-trash-restore:active:not(:disabled) { transform: translateY(0) scale(.97); }
.ap-trash-close svg { transition: transform 260ms cubic-bezier(.22, 1, .36, 1); }
.ap-trash-close:hover svg { transform: rotate(90deg); }
.ap-trash-empty-icon { animation: ap-trash-float 3.4s ease-in-out infinite; }
@keyframes ap-trash-row-in {
  from { opacity: 0; transform: translate3d(10px, 0, 0); }
  to { opacity: 1; transform: none; }
}
@keyframes ap-trash-line {
  from { transform: scaleX(0); opacity: 0; }
  to { transform: scaleX(1); opacity: 1; }
}
@keyframes ap-trash-float {
  0%, 100% { transform: translateY(0); }
  50% { transform: translateY(-3px); }
}
@media (prefers-reduced-motion: reduce) {
  .ap-trash-head::after, .ap-trash-row, .ap-trash-empty-icon { animation: none; }
  .ap-trash-row, .ap-trash-glyph, .ap-trash-restore, .ap-trash-close svg, .ap-trash-row::before { transition: none; }
  .ap-trash-row.is-leaving { transform: none; }
}
.ap-floor-tab { transition: border-color 180ms ease, background-color 180ms ease, box-shadow 180ms ease; }
/* Edit Layout toggle: pencil-ruler does a small scribble and the button lifts a hair on hover.
   Hover-only, like every other glyph motion here; the hitbox never moves. */
.ap-edit-toggle { transition: transform 180ms cubic-bezier(.22, 1, .36, 1), box-shadow 180ms ease; }
@media (hover: hover) {
  .ap-edit-toggle:not(:disabled):hover { transform: translateY(-1px); }
  .ap-edit-toggle:not(:disabled):hover :deep([data-slot='leadingIcon']) { animation: ap-edit-scribble 560ms ease-in-out; }
}
@keyframes ap-edit-scribble {
  0%, 100% { transform: rotate(0deg); }
  30% { transform: rotate(-11deg) translateY(-1px); }
  62% { transform: rotate(5deg); }
}
.ap-trash-purge { transition: transform 160ms ease, background-color 160ms ease; }
.ap-trash-purge:hover:not(:disabled) { transform: scale(1.14); }
@media (prefers-reduced-motion: reduce) {
  .ap-edit-toggle, .ap-trash-purge { transition: none; }
  .ap-edit-toggle:not(:disabled):hover, .ap-trash-purge:hover:not(:disabled) { transform: none; }
  .ap-edit-toggle :deep([data-slot='leadingIcon']) { animation: none !important; }
}
.ap-close-action :deep([data-slot='leadingIcon']) { transition: transform 220ms cubic-bezier(.2,.8,.2,1); }
.ap-marker > svg:not(.ap-bcp-wifi) { transition: transform 200ms ease-out; }
.ap-modal-icon-active { animation: ap-icon-arrive 420ms cubic-bezier(.2,.8,.2,1) both; }
@keyframes ap-icon-arrive {
  from { transform: scale(.88) rotate(-9deg); opacity: .55; }
  to { transform: scale(1) rotate(0); opacity: 1; }
}
@media (hover: hover) and (pointer: fine) {
  .ap-floor-tab:hover { box-shadow: 0 3px 10px color-mix(in srgb, var(--ui-primary) 14%, transparent); }
  .ap-close-action:not(:disabled):hover :deep([data-slot='leadingIcon']) { transform: scale(1.14) rotate(12deg); }
  .ap-marker:hover:not(:active) > svg:not(.ap-bcp-wifi) { transform: scale(1.12); }
}
.ap-marker:focus-visible > svg:not(.ap-bcp-wifi) { transform: scale(1.12); }
.ap-stable-action.record-delete-hover:not(:disabled):not([aria-disabled='true']):is(:hover, :focus-visible) { transform: none; }
@media (prefers-reduced-motion: reduce) {
  .ap-floor-tab, .ap-close-action :deep([data-slot='leadingIcon']), .ap-marker > svg { transition: none; transform: none !important; }
  .ap-modal-icon-active { animation: none; }
}

/* BCP keeps its diamond and Wi-Fi glyph still; two moving amber segments signal standby. */
.ap-bcp-orbit {
  background: conic-gradient(from 0deg, #fbbf24 0deg 40deg, transparent 40deg 178deg, #f59e0b 178deg 204deg, transparent 204deg 360deg);
  -webkit-mask: radial-gradient(farthest-side, transparent calc(100% - 2px), #000 calc(100% - 1px));
  mask: radial-gradient(farthest-side, transparent calc(100% - 2px), #000 calc(100% - 1px));
  filter: drop-shadow(0 0 3px #f59e0b);
  animation: ap-bcp-scan 3.6s linear infinite;
}
.ap-bcp-core {
  box-shadow: 0 3px 9px rgba(107, 70, 21, .35);
  animation: ap-bcp-glow 3.6s ease-in-out infinite;
}
@keyframes ap-bcp-scan { to { transform: rotate(360deg); } }
@keyframes ap-bcp-glow {
  0%, 100% { box-shadow: 0 3px 9px rgba(107, 70, 21, .35); }
  50% { box-shadow: 0 3px 9px rgba(107, 70, 21, .35), 0 0 13px 3px rgba(245, 158, 11, .45); }
}
@media (prefers-reduced-motion: reduce) {
  .ap-bcp-orbit, .ap-bcp-core { animation: none; }
}

/* Wi-Fi emission. The old version faded whole arcs in one after another, which read as a level
   meter rather than a signal. Each arc now GROWS OUT OF THE DOT - transform-origin sits on the dot
   at 12,19 in the 24-unit viewBox - holds at full strength, then settles back, with each arc
   offset by 0.26s so the wave ripples outward: inner, middle, outer.

   The arcs never fall below .45 opacity and the dot keeps a steady .6, so the mark still reads as
   Wi-Fi between waves instead of blinking out; the emphasis comes from scale, not from disappearing.
   All three arcs move on one shared keyframe plus a delay, so the three phases cannot drift. */
.ap-wifi-inner,
.ap-wifi-mid,
.ap-wifi-outer {
  transform-box: view-box;
  transform-origin: 12px 19px;
  animation: ap-wifi-emit 3.4s cubic-bezier(.25, .9, .3, 1) infinite;
  /* backwards, not the shorthand's default: without it an arc renders at its NORMAL style for the
     0.26s / 0.52s it waits, so the whole mark flashes fully drawn before the ripple starts. */
  animation-fill-mode: backwards;
}
.ap-wifi-mid { animation-delay: .26s; }
.ap-wifi-outer { animation-delay: .52s; }
@keyframes ap-wifi-emit {
  0%   { opacity: .45; transform: scale(.62); }
  22%  { opacity: 1;   transform: scale(1); }
  62%  { opacity: 1;   transform: scale(1); }
  100% { opacity: .45; transform: scale(.62); }
}
/* The dot is the transmitter, so it pulses on the same beat - brightest exactly when the inner arc
   lands. fill-box keeps the origin on the dot itself, which is r=1. */
.ap-wifi-dot {
  transform-box: fill-box;
  transform-origin: center;
  animation: ap-wifi-beacon 3.4s cubic-bezier(.25, .9, .3, 1) infinite;
}
@keyframes ap-wifi-beacon {
  0%   { opacity: .6;  transform: scale(1); }
  20%  { opacity: 1;   transform: scale(1.9); }
  55%  { opacity: .85; transform: scale(1.15); }
  100% { opacity: .6;  transform: scale(1); }
}
.ap-marker-ping {
  border-color: var(--ui-primary);
  box-shadow: 0 0 8px 2px color-mix(in srgb, var(--ui-primary) 75%, transparent),
              0 0 16px 4px color-mix(in srgb, var(--ui-primary) 30%, transparent);
  pointer-events: none;
  animation: ap-marker-breathe 2.7s ease-in-out infinite;
}
@keyframes ap-marker-breathe {
  0%, 100% { opacity: .2; transform: scale(.92); }
  50% { opacity: .65; transform: scale(1.27); }
}
@media (prefers-reduced-motion: reduce) {
  .ap-wifi-inner, .ap-wifi-mid, .ap-wifi-outer { animation: none; opacity: 1; }
  .ap-wifi-dot { animation: none; opacity: 1; transform: none; }
  .ap-marker-ping { animation: none; opacity: 0; }
  .ap-page-enter { animation: none; }
}

/* Page load: the whole body eases in once (fade + 10px rise) instead of popping. */
.ap-page-enter { animation: ap-page-arrive 420ms cubic-bezier(.2,.8,.2,1) both; }
@keyframes ap-page-arrive {
  from { opacity: 0; transform: translate3d(0, 10px, 0); }
  to { opacity: 1; transform: translate3d(0, 0, 0); }
}
</style>
