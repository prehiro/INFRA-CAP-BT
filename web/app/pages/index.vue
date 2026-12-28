<script setup lang="ts">
import type { EntityMeta } from '~/types'
/**
 * Dashboard landing page.
 *
 * WHAT IS ON IT
 * Welcome banner, the module tiles, and the live Server Metrics rail down the right edge - one tile
 * per module that has a page - plus two chassis doughnuts ("All Capacitor PC's" for the whole fleet,
 * "Active PC's" for the active PC Ledger list) and the Switches per Rack card (how many switches sit
 * in each rack, ranked).
 *
 * Factory PC and UPS Register tiles were removed: both were single-number counts of registers that
 * already have their own pages, and the two chassis doughnuts answer the question better.
 *
 * WHY TWO DOUGHNUTS AND NOT ONE
 * They answer different questions and count different populations: All Capacitor PC's is pc_ledger +
 * Factory PC (463), Active PC's is only the ACTIVE rows of the pc_ledger list (447 - the count the
 * PC Ledger page's own header shows). They share ONE fetch (see the watcher below) but keep separate
 * DERIVED state: what drifted apart last time was two cards sharing mutable state, and two immutable
 * projections of one response cannot drift.
 *
 * TILE SPANS
 * Two doughnuts and two one-column cards up top, then a double-width treemap; the second row is UPS,
 * Switches per Rack (double) and Access Points - so the grid holds eight cells and fills 4+4 at four
 * columns. At three and two columns the two double-width cards each take a row of their own.
 *
 * WHY SWITCH PER RACK REPLACED THE ACCESS POINTS TILE, AND WHY THE TILE CAME BACK AS A CHART
 * The old AP tile was one number plus per-floor chips - it answered "how many APs" and nothing else,
 * and the count is already on the page's own header. The rack card has the same double-width footprint
 * and a question worth the space: which rack holds the most switches. It first carried a second track
 * with U usage as well, and that was cut (HIRO: "hapus saja grafik u nya pada dashboard jadi fokus ke
 * jumlah switch per rack") - two units in one row forced the reader to compare buah against slot, and
 * the rack page already shows capacity where it can be read against the elevation.
 * The AP chart that came back is a different answer, not the old tile: how the APs are SPREAD (one
 * column per floor, tallest first, a floor with none still drawn). It fills the cell the rack card
 * leaves free, so the row still holds four columns.
 *
 * Audit Log and User Management are deliberately NOT here: they are admin/system pages, not data
 * modules, and both are role-gated - a tile would be a dead end for anyone without Admin.
 */
const token = useToken()

const authHeaders = computed(() => {
  const h: Record<string, string> = {}
  if (token.value) h.Authorization = `Bearer ${token.value}`
  return h
})

// Deliberately NOT awaited. Four awaits in a row made the dashboard's own requests run one after
// another, so every card after the first paid for the one before it. useFetch starts the request the
// moment it is called and the refs below fill in on their own - nothing here needs the value at setup
// time, only in the template and in the watchers further down.
const { data: entities } = useFetch<EntityMeta[]>('/entities', {
  baseURL: useRuntimeConfig().public.apiBase,
  headers: authHeaders as unknown as HeadersInit,
  default: () => []
})

/** One row per rack across every floor: switches it holds and how much U they occupy.
 *  GET /api/network/racks/summary - one call for the whole building, so the card does not walk
 *  floor by floor. usedU already includes the UPS reservation. */
type RackRow = {
  rackId: number
  rackName: string
  floorId: number
  floorName: string
  switchCount: number
}

const { data: rackRows, error: rackError } = useFetch<RackRow[]>('/network/racks/summary', {
  baseURL: useRuntimeConfig().public.apiBase,
  headers: authHeaders as unknown as HeadersInit,
  default: () => []
})

/** One row of the UPS register (api/Controllers/UpsController.cs). */
type UpsUnit = { id: number, brand: string, model: string, serialNumber: string, location: string, createdAt: string }

// The register is 20 rows, not the EAV record table, so one list call is the whole population - no
// distribution endpoint needed and nothing to aggregate server-side.
const { data: upsUnits, error: upsError } = useFetch<UpsUnit[]>('/ups', {
  baseURL: useRuntimeConfig().public.apiBase,
  headers: authHeaders as unknown as HeadersInit,
  default: () => []
})

const list = computed(() => (entities.value as EntityMeta[]) ?? [])

/** Resolved by slug, never by id: dev and prod databases number their entities differently. */
const pcLedgerId = computed(() => list.value.find(e => e.slug === 'pc_ledger')?.id ?? null)

type DistItem = { value: string, count: number, split?: { value: string, count: number }[] }
type Distribution = { field: string, label: string, total: number, items: DistItem[] }

const chassis = ref<{ value: string, count: number, parts: { label: string, count: number }[] }[]>([])
const chassisTotal = ref(0)
const chassisState = ref<'loading' | 'ready' | 'error'>('loading')

/** Resolved by slug, never by id: dev and prod databases number their entities differently. */
const factoryId = computed(() => list.value.find(e => e.slug === 'factory_pc')?.id ?? null)

/**
 * One list of chassis types, each carrying how many of them sit in each register - that is what the
 * hover tooltip breaks down.
 *
 * pc_ledger is the only one of the two with a status, so its rows come back split on asset_status;
 * Factory PC is a separate entity with no status, so all of its rows land in the "Factory PC" column.
 * "PC Ledger" collects the empty and 'Active' rows - exactly how pages/device/pcledger.vue reads them -
 * so the four add up to the type's own total and the pie's denominator is the whole fleet (463), not
 * the pc_ledger entity on its own (453 rows, 447 of them active).
 */
function mergeChassis(ledger: DistItem[], factory: DistItem[]) {
  const factoryOf = new Map(factory.map(i => [i.value, i.count]))
  const names = new Set([...ledger.map(i => i.value), ...factoryOf.keys()])
  const pick = (split: DistItem['split'], test: (v: string) => boolean) =>
    (split ?? []).filter(s => test(s.value)).reduce((n, s) => n + s.count, 0)

  return [...names]
    .map((name) => {
      const split = ledger.find(i => i.value === name)?.split
      const parts = [
        { label: 'PC Ledger', count: pick(split, v => v === '' || v === '(kosong)' || v === 'Active') },
        { label: 'Standby PC', count: pick(split, v => v === 'Standby') },
        { label: 'Factory PC', count: factoryOf.get(name) ?? 0 },
        { label: 'Dispose', count: pick(split, v => v === 'Plan Dispose') }
      ]
      return { value: name, count: parts.reduce((n, p) => n + p.count, 0), parts }
    })
    .filter(i => i.count > 0)
    .sort((a, b) => b.count - a.count)
}

/**
 * The second doughnut: the PC Ledger list, active rows only (447), split by chassis - the same response
 * as the fleet doughnut above, filtered to the active slices. No `parts`: the slice is already a
 * single register, so the tooltip has nothing to break it down into.
 */
const activeChassis = ref<{ value: string, count: number }[]>([])
const activeTotal = ref(0)
const activeState = ref<'loading' | 'ready' | 'error'>('loading')

/** An empty asset_status (or the literal 'Active') is an active PC - the same predicate
 *  pages/device/pcledger.vue filters its default table on. */
const isActive = (v: string) => v === '' || v === '(kosong)' || v === 'Active'

function activeOnly(rows: DistItem[]) {
  return rows
    .map(row => ({
      value: row.value,
      count: (row.split ?? []).filter(s => isActive(s.value)).reduce((n, s) => n + s.count, 0)
    }))
    .filter(i => i.count > 0)
}

/**
 * ONE watcher feeds BOTH doughnuts. They used to be two watchers that each fetched the exact same
 * URL - `/records/{id}/distribution?field=chassis&splitBy=asset_status` - so every dashboard load paid
 * the EAV group-by twice (~130-250 ms of SQL work each, and two chances to catch the remote dev SQL
 * server's multi-second link stall instead of one). The split that keeps the cards independent is the
 * derivation, not the request: the fleet doughnut merges in the Factory PC counts, the Domain-Joined
 * doughnut keeps only the active slices of the same immutable response. If the fetch fails both cards
 * say so together - which is also what the old code did, because both watchers hit the same URL.
 */
watch(pcLedgerId, async (id) => {
  if (!id) return
  chassisState.value = 'loading'
  activeState.value = 'loading'
  const opts = { baseURL: useRuntimeConfig().public.apiBase, headers: authHeaders.value }
  const fid = factoryId.value
  try {
    // Two questions, answered in parallel: what the fleet is made of (split by register, for the
    // tooltip) and how many of each chassis the Factory PC entity holds. Each call fails on its own -
    // a prod database without asset_status must not cost us the doughnut.
    const [mix, factoryMix] = await Promise.all([
      $fetch<Distribution>(`/records/${id}/distribution?field=chassis&splitBy=asset_status`, opts).catch(() => null),
      fid
        ? $fetch<Distribution>(`/records/${fid}/distribution?field=chassis`, opts).catch(() => null)
        : Promise.resolve(null)
    ])
    if (!mix) {
      chassisState.value = 'error'
      activeState.value = 'error'
      return
    }
    chassis.value = mergeChassis(mix.items, factoryMix?.items ?? [])
    chassisTotal.value = chassis.value.reduce((n, i) => n + i.count, 0)
    chassisState.value = 'ready'
    activeChassis.value = activeOnly(mix.items)
    // Summed from the slices, not taken from mix.total: that one is the whole entity (453).
    activeTotal.value = activeChassis.value.reduce((n, i) => n + i.count, 0)
    activeState.value = 'ready'
  }
  catch {
    // A failed pie must not take the rest of the dashboard with it - the tile says so and moves on.
    chassisState.value = 'error'
    activeState.value = 'error'
  }
}, { immediate: true })

const models = ref<{ label: string, value: number }[]>([])
const modelsTotal = ref(0)
const modelsState = ref<'loading' | 'ready' | 'error'>('loading')

watch(pcLedgerId, async (id) => {
  if (!id) return
  modelsState.value = 'loading'
  const res = await $fetch<Distribution>(
    `/records/${id}/distribution?field=computer_model&splitBy=asset_status`,
    { baseURL: useRuntimeConfig().public.apiBase, headers: authHeaders.value }
  ).catch(() => null)

  if (!res) {
    modelsState.value = 'error'
    return
  }
  models.value = res.items
    .map(row => ({
      label: row.value,
      value: (row.split ?? []).filter(s => isActive(s.value)).reduce((n, s) => n + s.count, 0)
    }))
    .filter(i => i.value > 0)
  // Summed from the tiles, not res.total: that one counts all 453 records, active or not.
  modelsTotal.value = models.value.reduce((n, i) => n + i.value, 0)
  modelsState.value = 'ready'
}, { immediate: true })

/**
 * UPS aggregates for the fleet card.
 *
 * One population: every row of the UPS register (20 units). Grouped by model for the bars, and the
 * brand is carried on each row so the card can derive the ribbon from the SAME rows - a second
 * grouping would be a second source of truth that can drift from the bars.
 */
const upsModels = computed(() => {
  const groups = new Map<string, { label: string, brand: string, count: number, places: Set<string> }>()
  for (const u of (upsUnits.value as UpsUnit[]) ?? []) {
    const label = u.model?.trim() || '(tanpa model)'
    const brand = u.brand?.trim() || '(tanpa merek)'
    const g = groups.get(label) ?? { label, brand, count: 0, places: new Set<string>() }
    g.count += 1
    if (u.location?.trim()) g.places.add(u.location.trim())
    groups.set(label, g)
  }
  return [...groups.values()]
    .map(g => ({ label: g.label, brand: g.brand, count: g.count, locations: g.places.size }))
    .sort((a, b) => b.count - a.count || a.label.localeCompare(b.label))
})

/** The card shows its own error line rather than an empty chart. */
const upsState = computed<'loading' | 'ready' | 'error'>(() => (upsError.value ? 'error' : 'ready'))

/** Summed from the rows, so the card's denominator is the register itself. */
const upsTotal = computed(() => upsModels.value.reduce((n, m) => n + m.count, 0))

/** Distinct locations across the register - the card's footer line. */
const upsLocations = computed(() =>
  new Set(((upsUnits.value as UpsUnit[]) ?? []).map(u => u.location?.trim()).filter(Boolean)).size
)

/** The card shows its own error line rather than an empty chart. */
const rackState = computed<'loading' | 'ready' | 'error'>(() => (rackError.value ? 'error' : 'ready'))

/** Floor plans with the access points on them. GET /api/network/floor-maps projects the counts onto every
 *  floor - total, primary and BCP - so the AP card costs exactly one call and never walks the floors. */
type ApFloor = {
  id: number
  name: string
  accessPointCount: number
  primaryAccessPointCount: number
  bcpAccessPointCount: number
  rackCount: number
}

const { data: apFloors, error: apError, pending: apPending } = useFetch<ApFloor[]>('/network/floor-maps', {
  baseURL: useRuntimeConfig().public.apiBase,
  headers: authHeaders as unknown as HeadersInit,
  default: () => []
})

const apRows = computed(() =>
  ((apFloors.value as ApFloor[]) ?? [])
    .map(f => ({
      id: f.id,
      name: f.name,
      aps: f.accessPointCount ?? 0,
      // Fall back to the total when the API does not send the split: the SPA and the API deploy as two
      // separate IIS applications, and a card that read "0 primary · 0 BCP" against an older API would
      // look like every access point had vanished. Everything that is not BCP is a main AP.
      main: f.primaryAccessPointCount ?? f.accessPointCount ?? 0,
      bcp: f.bcpAccessPointCount ?? 0,
      racks: f.rackCount ?? 0
    }))
)

/** Summed from the floors, so the card's denominator is the sum of what it draws. */
const apTotal = computed(() => apRows.value.reduce((n, f) => n + f.aps, 0))

/** The split the card's legend shows. Also summed from the rows, for the same reason. */
const apMain = computed(() => apRows.value.reduce((n, f) => n + f.main, 0))
const apBcp = computed(() => apRows.value.reduce((n, f) => n + f.bcp, 0))

/** Pending, not "empty": before the first answer the card must show its skeleton, not "No access
 *  points yet." - a flash of the empty state on every load reads as data loss. useFetch's own `pending`
 *  is what tells the two apart; an empty list AFTER the answer is a real "no access points yet". */
const apState = computed<'loading' | 'ready' | 'error'>(() => {
  if (apError.value) return 'error'
  return apPending.value ? 'loading' : 'ready'
})
</script>

<template>
  <UDashboardPanel :ui="{ body: 'p-6' }">
    <template #header>
      <PageHeader title="Dashboard" />
    </template>

    <template #body>
      <!-- min-h-full + flex-1: the metrics column is as tall as the space left under the banner, so the
           panel reaches the bottom of the viewport instead of stopping where its content ends. -->
      <div class="flex min-h-full flex-col gap-6">
        <!-- Greeting lives in the body, not the navbar: the navbar is locked to 64px. -->
        <WelcomeBanner class="anim-fade-up" />

        <!-- Tiles on the left, metrics on the RIGHT. The split only happens at xl: below that the
             metrics panel is full width (its own @container keeps the three charts side by side when
             it has room, stacked when it is the narrow right column).
             min-h-0 on both children is what keeps the page scroll-free: a flex/grid item defaults to
             min-height:auto, so without it the tiles' min-content height pushes the whole page taller
             than the viewport and the app's page wrapper grows a scrollbar. -->
        <div class="grid grid-cols-1 gap-4 sm:gap-5 xl:min-h-0 xl:flex-1 xl:grid-cols-[minmax(0,1fr)_300px]">
          <!-- @container, not the viewport: the tile columns follow the width this block actually
               gets once the metrics column takes its 300px, so four columns only appear where four
               columns fit. 860px, not 1060: at 1060 a 1440-wide window only got three columns, which
               made three rows of cards and pushed the page past the viewport height. -->
          <div class="@container min-w-0 xl:h-full">
            <!-- xl:grid-rows-[minmax(0,1fr)_auto] instead of xl:auto-rows-fr: with equal rows the grid
             forced BOTH rows to half the remaining height (~307px), but the row-2 cards (UPS Fleet,
             Switches per Rack, Access Points) have a taller min-content (~332px: 5 ranked rows each)
             and cannot shrink - they spilled ~36px past the panel and gave the whole dashboard page a
             scrollbar at normal resolutions. Row 1 is the elastic half (doughnut/treemap cards
             compress gracefully), row 2 takes exactly its content height, and the grid fits the
             panel again. -->
            <div class="dash-grid grid grid-cols-1 gap-4 sm:gap-4 @min-[520px]:grid-cols-2 @min-[700px]:grid-cols-3 @min-[860px]:grid-cols-4 xl:h-full xl:grid-rows-[minmax(0,1fr)_auto]">
              <ChassisMixCard
                class="col-span-1"
                title="Registered PC"
                icon="fleet"
                label="Overall PC"
                source="By form factor"
                :items="chassis"
                :total="chassisTotal"
                :state="chassisState"
              />

              <!-- The new doughnut, one slot right of the first: the PC Ledger list by chassis.
                   One column wide, like its neighbours. -->
              <ChassisMixCard
                class="col-span-1"
                title="Domain-Joined PC"
                icon="domain"
                label="Assigned to users"
                source="By form factor"
                to="/device/pcledger"
                :items="activeChassis"
                :total="activeTotal"
                :state="activeState"
              />

              <!-- Treemap of the active PCs per model, two columns wide: twelve categories is too many
                   for a pie but reads fine as tiles, and the width gives the small models a readable
                   block instead of a sliver. -->
              <TreemapCard
                class="col-span-1 @min-[560px]:col-span-2"
                title="Model Treemap"
                label="Domain-Joined PC"
                source="By brand/model"
                :items="models"
                :total="modelsTotal"
                :state="modelsState"
              />

              <!-- UPS Fleet, one column: the register's brand split as a ribbon and its four models
                   ranked underneath. Replaces the Network Racks tile, which was a single count of a
                   page that is still in the sidebar. -->
              <UpsFleetCard
                class="col-span-1"
                title="UPS Fleet"
                label="Registered units"
                source="By model"
                to="/device/ups"
                :models="upsModels"
                :total="upsTotal"
                :locations="upsLocations"
                :state="upsState"
              />

              <!-- Switches per Rack, two columns wide like the Access Points tile it replaces: one row
                   per rack, the bar is how many switches sit in it, ranked. It deliberately carries
                   switch counts only - a second track with U usage made every row a comparison of two
                   different units, and the rack page is where capacity is looked at properly. -->
              <RackCapacityCard
                class="col-span-1 @min-[560px]:col-span-2"
                title="Switches per Rack"
                label="Installed"
                source="Ranked by count"
                to="/networks/network-rack"
                :racks="(rackRows as RackRow[] ?? [])"
                :state="rackState"
              />

              <!-- Access Points, one column: the last cell of the second row, the one the rack card
                   leaves free. It is a COLUMN chart on purpose - every other card in this row runs
                   horizontally, so this is the only shape that reads as "per floor" without repeating
                   the rack card's rows. Each column is stacked: main APs in the accent, BCP units in
                   amber on top, because a BCP unit is standby capacity rather than another AP. -->
              <AccessPointCard
                class="col-span-1"
                title="Access Points"
                label="Per floor"
                source="Ranked by count"
                to="/networks/access-point"
                :floors="apRows"
                :total="apTotal"
                :main="apMain"
                :bcp="apBcp"
                :state="apState"
              />
            </div>
          </div>

          <!-- System Metrics panel, right column. It renders its own UCard: a card inside a card
               would double the padding and the header. -->
          <MetricsChart />
        </div>
      </div>
    </template>
  </UDashboardPanel>
</template>

<style scoped>
/* The shared .anim-stagger utility is tuned for dense list pages (340ms, 60ms steps) and two logbook
   registers use it, so the dashboard carries its own slower stagger instead of changing theirs - a page
   that shows eight cards is a different problem from a table with thirty rows. 900ms per card with 90ms
   steps lets the eye follow the grid in; the shared curve (0.22, 1, 0.36, 1) is 90% spent in the first
   third of its duration, which is why the old entrance read as a snap rather than a move. */
.dash-grid > * {
  animation: infra-fade-up 900ms cubic-bezier(0.4, 0, 0.2, 1) both;
}
.dash-grid > *:nth-child(1) { animation-delay: 0ms; }
.dash-grid > *:nth-child(2) { animation-delay: 90ms; }
.dash-grid > *:nth-child(3) { animation-delay: 180ms; }
.dash-grid > *:nth-child(4) { animation-delay: 270ms; }
.dash-grid > *:nth-child(5) { animation-delay: 360ms; }
.dash-grid > *:nth-child(6) { animation-delay: 450ms; }
.dash-grid > *:nth-child(7) { animation-delay: 540ms; }
.dash-grid > *:nth-child(8) { animation-delay: 630ms; }
.dash-grid > *:nth-child(n + 9) { animation-delay: 720ms; }

/* Cancel outright, the same way the shared utilities do: a partial fade still moves. */
@media (prefers-reduced-motion: reduce) {
  .dash-grid > * {
    animation: none !important;
    opacity: 1 !important;
    transform: none !important;
  }
}
</style>
