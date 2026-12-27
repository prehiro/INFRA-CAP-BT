<script setup lang="ts">
import type { NavigationMenuItem } from '@nuxt/ui'
import { apiListRoles, apiListUsers } from '~/composables/useApi'

/**
 * App shell, rebuilt on the Nuxt dashboard template (UDashboardGroup + collapsible
 * UDashboardSidebar + command palette).
 *
 * The nav is a fixed list; it no longer reads the entity tree from the API (the Master
 * Data / Transaksi groups and the Entity Designer were removed, so there is nothing
 * dynamic to enumerate). Note that `route`, the token and the entity fetch were dropped
 * with it — nothing in this layout used them.
 *
 * The "Log Book" entry is a `type: 'trigger'` group with `defaultOpen: true`, so it
 * renders as a collapsible section that starts open, holding CCTV Access and Handover.
 *
 * The sidebar collapse control is NOT here. It lives in each page's navbar (#leading slot
 * of UDashboardNavbar) via the shared PageHeader component, exactly as the template does
 * it. Putting it in the sidebar footer instead makes it overflow the 64px collapsed
 * sidebar and get covered by the content area, so expand stops working.
 */
// Iteration 4 (permission rework): the sidebar only renders what the signed-in user can VIEW.
// The API expands Admin-role users to the full catalogue, so admins see everything as before.
// The Dashboard is deliberately exempt (HIRO: "biarkan semua user dapat melihat semua data di
// dashboard") - every signed-in user sees it and its aggregate data, permission list or not.
// A trigger group whose children are all filtered out is dropped entirely (an empty collapsible
// header would be a dead control).
const { canRead } = useAuth()

/** Permission key per destination. Anything not listed here is admin-area (audit_log etc.) below. */
const PAGE_KEYS: Record<string, string> = {
  '/device/pcledger': 'pc_ledger',
  '/device/standbypc': 'pc_ledger',
  '/device/dispose': 'pc_ledger',
  '/device/factorypc': 'factory_pc',
  '/device/ups': 'ups',
  '/device/satoprinter': 'sato',
  '/networks/access-point': 'network',
  '/networks/network-rack': 'network',
  '/logbook/cctvacc': 'cctv_log',
  '/logbook/handover': 'handover_log',
  '/form/issuedform': 'handover_log',
  '/form/noa': 'handover_log',
  '/data-import': 'data_import',
  '/audit': 'audit_log',
  '/users': 'user_mgmt'
}

function itemAllowed(item: NavigationMenuItem): boolean {
  if (!item.to) return true // trigger headers: decided by their children
  const key = PAGE_KEYS[String(item.to)]
  return !key || canRead(key)
}

function groupAllowed(group: NavigationMenuItem[]): NavigationMenuItem[] {
  const kept = group
    .map((item) => {
      if (item.type === 'trigger' && Array.isArray(item.children)) {
        const children = item.children.filter(itemAllowed)
        return children.length ? { ...item, children } : null
      }
      return itemAllowed(item) ? item : null
    })
    .filter((i): i is NavigationMenuItem => i !== null)
  return kept
}

const links = computed<NavigationMenuItem[][]>(() => {
  const rawGroups: NavigationMenuItem[][] = [
  [
    { label: 'Dashboard', icon: 'i-lucide-layout-dashboard', to: '/' }
  ],
  [
    // Device Ledger groups the two asset registers, and is a `trigger` group like Log Book so it can
    // be collapsed. HIRO: "saya mau seperti ini: Device Ledger |- PC Ledger -> /device/pcledger
    // |- Factory PC -> /device/factorypc".
    //
    // PC Ledger used to sit in this slot on its own. Keeping the pair in their own group also leaves
    // the layout's `mt-auto` rule untouched: the LAST group is still Log Audit + User Management,
    // which is what pins them directly above the profile button.
    {
      label: 'Device Ledger',
      value: 'device-ledger',
      icon: 'i-lucide-hard-drive',
      type: 'trigger',
      defaultOpen: true,
      children: [
        { label: 'PC Ledger', icon: 'i-andrsrxn-device-pc-cpu', to: '/device/pcledger' },
        { label: 'Standby PC', icon: 'i-streamline-flex-desktop-screensaver-sleep', to: '/device/standbypc' },
        { label: 'Plan Dispose', icon: 'i-lucide-monitor-x', to: '/device/dispose' },
        { label: 'Factory PC', icon: 'i-ix-pc-tower-settings', to: '/device/factorypc' },
        { label: 'UPS', icon: 'i-lucide-battery-charging', to: '/device/ups' },
        { label: 'SATO Printer', icon: 'i-lucide-printer', to: '/device/satoprinter', class: 'sato-nav-sm' }
      ]
    }
  ],
  [
    {
      label: 'Networks',
      value: 'networks',
      icon: 'i-lucide-network',
      type: 'trigger',
      defaultOpen: true,
      children: [
        { label: 'Access Point', icon: 'i-lucide-wifi', to: '/networks/access-point' },
        { label: 'Network Rack', icon: 'game-icons:server-rack', to: '/networks/network-rack' }
      ]
    }
  ],
  [
    {
      label: 'Log Book',
      value: 'log-book',
      icon: 'i-lucide-book-open',
      type: 'trigger',
      defaultOpen: true,
      children: [
        { label: 'CCTV Access', icon: 'i-lucide-video', to: '/logbook/cctvacc' },
        { label: 'Handover', icon: 'i-lucide-clipboard-list', to: '/logbook/handover' }
      ]
    }
  ],
  [
    {
      label: 'Form',
      value: 'form',
      icon: 'i-lucide-files',
      type: 'trigger',
      defaultOpen: true,
      children: [
        { label: 'Issued Form', icon: 'i-lucide-file-pen-line', to: '/form/issuedform' },
        { label: 'NOA', icon: 'i-lucide-file-text', to: '/form/noa' }
      ]
    }
  ],
  [
    // Same group as User Management, and placed BEFORE it deliberately.
    //
    // The sidebar puts `mt-auto` on the LAST nav group, which is what pins that group to the
    // bottom of the sidebar, directly above the profile button in the footer. Giving Log Audit
    // its own group made IT the last one, so it inherited `mt-auto` and pushed User Management
    // up out of its position - HIRO: "jgn pindah posisi menu user management. posisi tetap
    // diatas tombol profile". Sharing the group keeps User Management last, so it keeps the
    // slot, and Log Audit simply sits above it in the same block.
    //
    // Data Import joins the same group, ABOVE Log Audit - HIRO: "posisi halaman ada diatas menu
    // log audit". It is admin-only like the other two, and bulk import is an administration task
    // rather than daily register work, so it belongs here and not next to the registers themselves.
    { label: 'Data Import', icon: 'i-lucide-file-up', to: '/data-import' },
    { label: 'Log Audit', icon: 'i-lucide-scroll-text', to: '/audit' },
    { label: 'User Management', icon: 'i-lucide-users', to: '/users' }
  ]
  ]
  // Filter every group through the permission map before it reaches the sidebar/palette.
  return rawGroups.map(groupAllowed)
})

// ---- Sidebar group open/closed state, remembered per user in this browser ----
// The vendor accordion keeps its open values internally, so the layout binds :model-value on each
// UNavigationMenu and writes the CLOSED group values to localStorage (empty list = all open, the
// old behaviour). Keyed per username so two people sharing a PC do not overwrite each other, and
// stored in the browser rather than the API: it must be there on the first painted frame.
const { user } = useAuth()
// Warms the dashboard's API reads while the user is anywhere else (idle, off the login path, no
// caching) - see composables/useDashboardPrefetch.ts for the reasoning.
useDashboardPrefetch()
const NAV_STATE_PREFIX = 'infra-cap.nav-open.v1:'
const navStateKey = computed(() =>
  user.value?.username ? `${NAV_STATE_PREFIX}${user.value.username.toLowerCase()}` : '')
const navClosed = ref<string[]>([])

/** Values of the accordion triggers (groups that can open/close) inside each nav group. */
const navGroupTriggers = computed(() =>
  links.value.map((group) => group
    .filter((item) => item.type === 'trigger' && Array.isArray(item.children) && item.children.length > 0)
    .map((item) => String(item.value ?? ''))
    .filter(Boolean))
)

function loadNavState() {
  navClosed.value = []
  if (!import.meta.client || !navStateKey.value) return
  try {
    const parsed = JSON.parse(localStorage.getItem(navStateKey.value) || '[]')
    if (Array.isArray(parsed)) navClosed.value = parsed.filter((v): v is string => typeof v === 'string')
  } catch { /* corrupt value: fall back to all open */ }
}

function saveNavState() {
  if (!import.meta.client || !navStateKey.value) return
  try { localStorage.setItem(navStateKey.value, JSON.stringify(navClosed.value)) } catch { /* storage unavailable */ }
}

watch(navStateKey, loadNavState, { immediate: true })

function navModel(groupIndex: number) {
  const triggers = navGroupTriggers.value[groupIndex] ?? []
  return triggers.filter((v) => !navClosed.value.includes(v))
}

function onNavModelUpdate(groupIndex: number, value: unknown) {
  const triggers = navGroupTriggers.value[groupIndex] ?? []
  if (!triggers.length) return
  const open = Array.isArray(value) ? value.map(String) : value ? [String(value)] : []
  const next = navClosed.value.filter((v) => !triggers.includes(v))
  for (const t of triggers) if (!open.includes(t)) next.push(t)
  if (next.length === navClosed.value.length && next.every((v, i) => v === navClosed.value[i])) return
  navClosed.value = next
  saveNavState()
}

// Command palette (Cmd/Ctrl+K). Listed explicitly rather than derived from links.value
// because links.value.flat() would include trigger items themselves, which are not
// a destination. Keeping it explicit also guarantees the palette and the sidebar never
// disagree about where things live.
const groups = computed(() => [
  {
    id: 'nav',
    label: 'Navigation',
    // Same PAGE_KEYS filter as the sidebar: the palette must never offer a page the sidebar
    // refuses to render. Dashboard stays for everyone (HIRO: all users see the dashboard).
    items: [
      { label: 'Dashboard', icon: 'i-lucide-layout-dashboard', to: '/' },
      { label: 'PC Ledger', icon: 'i-andrsrxn-device-pc-cpu', to: '/device/pcledger' },
      { label: 'Standby PC', icon: 'i-streamline-flex-desktop-screensaver-sleep', to: '/device/standbypc' },
      { label: 'Factory PC', icon: 'i-ix-pc-tower-settings', to: '/device/factorypc' },
      { label: 'Dispose', icon: 'i-lucide-monitor-x', to: '/device/dispose' },
      { label: 'UPS', icon: 'i-lucide-battery-charging', to: '/device/ups' },
      { label: 'Access Point', icon: 'i-lucide-wifi', to: '/networks/access-point' },
      { label: 'Network Rack', icon: 'game-icons:server-rack', to: '/networks/network-rack' },
      { label: 'CCTV Access', icon: 'i-lucide-video', to: '/logbook/cctvacc' },
      { label: 'Handover', icon: 'i-lucide-clipboard-list', to: '/logbook/handover' },
      { label: 'Data Import', icon: 'i-lucide-file-up', to: '/data-import' },
      { label: 'Issued Form', icon: 'i-lucide-file-pen-line', to: '/form/issuedform' },
      { label: 'NOA', icon: 'i-lucide-file-text', to: '/form/noa' },
      { label: 'User Management', icon: 'i-lucide-users', to: '/users' },
      { label: 'Log Audit', icon: 'i-lucide-scroll-text', to: '/audit' }
    ].filter((item) => {
      const key = PAGE_KEYS[String(item.to)]
      return !key || canRead(key)
    })
  }
])

/**
 * The sidebar spring is a response to the collapse/expand ACTION, never to a page load.
 *
 * The animation used to be keyed straight off the vendor's `data-collapsed` attribute in CSS, and
 * that selector also matches on the first render: every load replayed a 360ms translate across the
 * whole sidebar (all of its text moving at once), and a redundant write of the same attribute could
 * replay it again. HIRO: "flickering teks pada seluruh menu sidebar dan page header title".
 *
 * Watching the attribute here and writing `data-spring-dir` only when the VALUE really changes puts
 * the spring back on the flip alone. The observer is attached to <body> with subtree: true rather
 * than to the sidebar element: an earlier version watched the element itself and silently stopped
 * working after a re-mount, because it was watching a detached node.
 */
// Compact is presentation-only: Nuxt UI's collapsed=true disables its inline accordion.
// Keep the native accordion mounted in both widths, preserving links and open states.
const compactNavigationUi = {
  link: 'min-w-0 h-8 justify-center p-0',
  linkLabel: 'sr-only',
  linkTrailing: 'absolute end-0 bottom-0 m-0',
  linkTrailingIcon: 'size-2',
  childList: 'sidebar-compact-children ms-0 border-0',
  childItem: 'relative ps-0 ms-0'
}

// Forward keyboard focus to the tooltip without moving focus from the actual control.
function forwardCompactFocus(event: FocusEvent, type: 'focus' | 'blur') {
  if (!(event.target instanceof Element)) return
  event.target.closest('[data-slot="link"]')?.querySelector('[data-compact-tooltip]')
    ?.dispatchEvent(new FocusEvent(type))
}

const SPRING_ARM_MS = 700
let springArmed = false
let springObserver: MutationObserver | undefined

/**
 * Warm the admin registers once per session.
 *
 * WHY: /users is admin-only, so its two reads (/users and /users/roles) are never touched until the
 * moment someone clicks the menu - which is exactly when a first hit on a cold SQL connection costs
 * the most. Firing them while the browser is idle after sign-in moves that cost off the click; the
 * page's own load() still runs and still refreshes, it simply no longer has to wait for it.
 *
 * Deliberately NOT a cache: nothing here stores the payload, so a stale register is impossible.
 */
function warmAdminRegisters() {
  const { isAdmin } = useAuth()
  let warmed = false
  const warm = () => {
    if (warmed || !isAdmin.value) return
    warmed = true
    // Nothing is stored: the page still fetches, it just no longer pays for a cold connection.
    apiListUsers().catch(() => {})
    apiListRoles().catch(() => {})
  }
  const idle = () => {
    if (typeof window.requestIdleCallback === 'function') window.requestIdleCallback(warm, { timeout: 4000 })
    else window.setTimeout(warm, 1200)
  }
  // The layout can mount before the session is restored from the stored token, so watch instead of
  // reading once - otherwise a reload would silently skip the warm-up. The watcher is NOT stopped
  // from inside its own callback: with `immediate: true` the callback runs before the watch()
  // call returns, so the `stop` binding is still in its temporal dead zone and touching it throws
  // "Cannot access 'stop' before initialization". `warmed` already makes the callback idempotent.
  watch(isAdmin, (now) => { if (now) idle() }, { immediate: true })
}

onMounted(() => {
  warmAdminRegisters()
  // Everything the vendor writes while mounting the shell is ignored: arming late is what keeps the
  // spring off the initial paint, and a real user flip can only happen after the shell is up.
  window.setTimeout(() => { springArmed = true }, SPRING_ARM_MS)
  springObserver = new MutationObserver((records) => {
    if (!springArmed) return
    for (const rec of records) {
      const el = rec.target as HTMLElement
      const now = el.getAttribute('data-collapsed')
      if (now === null || now === rec.oldValue) continue
      el.setAttribute('data-spring-dir', now === 'true' ? 'open' : 'close')
    }
  })
  springObserver.observe(document.body, {
    attributes: true,
    attributeFilter: ['data-collapsed'],
    attributeOldValue: true,
    subtree: true
  })
})

onBeforeUnmount(() => springObserver?.disconnect())
</script>

<template>
  <UDashboardGroup unit="rem">
    <!-- Width: 13rem = 208px. The vendor default is defaultSize 15, so stock renders at
         240px, which is wider than this app needs. min 11rem still fits the longest label
         ("User Management"); max 18rem stops it eating the content area.

         IMPORTANT — why a stale width survives a hard refresh: useResizable defaults to
         `storage: "cookie", persistent: true` and keys that cookie as
         `${storageKey}-sidebar-${id}` -> "dashboard-sidebar-app". The cookie holds
         `{size, collapsed}`, and `size` is read from it INSTEAD of defaultSize whenever
         the cookie exists. So changing :default-size has NO effect on a browser that has
         already been here — that is not an HMR artifact and no amount of refreshing will
         clear it.

         `id` is bumped to "app-v2" so the old cookie is simply never read again. Bump it
         again (v3, v4, ...) whenever the intended default width changes, OR clear the
         `dashboard-sidebar-app` cookie in devtools. The collapsed width is NOT controlled
         here: it comes from the theme's `min-w-16` (64px) on the sidebar root. -->

    <!-- `resizable` is deliberately OFF. It was removed on the belief that it caused the
         "ResizeObserver loop completed with undelivered notifications" errors; that was
         wrong — those only ever appear during HMR updates, never from user interaction
         and never in a production build. So `resizable` can safely come back if
         drag-to-resize is wanted. What is lost without it is only the width drag; the
         sidebar still collapses via the button in each page's navbar. -->
    <UDashboardSidebar
      id="app-v2"
      collapsible
      class="bg-elevated/25 sidebar-spring"
      :ui="{ footer: 'lg:border-t lg:border-default' }"
      :default-size="13"
      :min-size="11"
      :max-size="18"
    >
      <template #header="{ collapsed }">
        <BrandMenu :collapsed="collapsed" />
      </template>

      <template #default="{ collapsed }">
        <UDashboardSearchButton :collapsed="collapsed" class="bg-transparent ring-default" />

        <!-- Rendered with v-for rather than links[0] / links[1] so adding a group to the
             nav list cannot be silently forgotten here.

             Long labels: the vendor already sets `truncate` on linkLabel/childLinkLabel,
             so an over-long label ellipsises instead of wrapping and breaking the sidebar
             rhythm. The `item-label` slot adds the native `title` attribute so hovering a
             truncated label still reveals the full text - the vendor has no per-item title
             support of its own. `min-w-0` on the link is what lets the truncation actually
             kick in inside the flex row; without it the text would push the sidebar wider
             than its configured size instead of shrinking. -->
        <UNavigationMenu
          v-for="(group, i) in links"
          :key="`nav-${i}`"
          :collapsed="false"
          :items="group"
          orientation="vertical"
          tooltip
          :model-value="navModel(i)"
          @update:model-value="onNavModelUpdate(i, $event)"
          :class="[i === links.length - 1 ? 'mt-auto' : '', { 'sidebar-compact-nav': collapsed }]"
          :ui="collapsed ? compactNavigationUi : { link: 'min-w-0' }"
          @focusin="collapsed && forwardCompactFocus($event, 'focus')"
          @focusout="collapsed && forwardCompactFocus($event, 'blur')"
        >
          <template v-if="collapsed" #item-leading="{ item, active, ui }">
            <UTooltip :text="item.label" :delay-duration="0" :ignore-non-keyboard-focus="false"
                      :content="{ side: 'right', sideOffset: 10 }">
              <span data-compact-tooltip class="grid h-8 w-full place-items-center">
                <UIcon v-if="item.icon" :name="item.icon" data-slot="linkLeadingIcon"
                       :class="ui.linkLeadingIcon({ active, disabled: !!item.disabled })" />
              </span>
            </UTooltip>
          </template>
          <template #item-label="{ item }">
            <span :title="item.label" class="truncate">{{ item.label }}</span>
          </template>
        </UNavigationMenu>
      </template>

      <template #footer="{ collapsed }">
        <UserMenu :collapsed="collapsed" />
      </template>
    </UDashboardSidebar>

    <UDashboardSearch :groups="groups" />

    <slot />
    <ThemeStudioPanel />
  </UDashboardGroup>
</template>

<style>
/* Sidebar scrollbar: thin, quiet, and it hands width back to the label column.
   MEASURED at 1366x768 (sidebar 208px, scroll area 639px tall vs 784px content): the stock 15px
   Windows scrollbar shrank the label column to 192px and clipped "Device Ledger" (text 93.3px,
   box 88px), "Network Rack" (92 -> 88) and "User Management" (120.2 -> 114).
   A 6px scrollbar makes the column 201px and lets every label fit (checked with a Range
   measurement, not just scrollWidth, because the truncate span is inline).
   NOTE: `scrollbar-width: thin` is DELIBERATELY NOT set for Chromium - it would override the
   webkit width and Chromium renders that thin bar 10px wide, which still clips "Device Ledger"
   (93.3 > 93) and "User Management" (120.2 > 119). Firefox gets thin via the guard below.
   Scoped to the sidebar's own scroll container (the application id + the vendor's one scroll
   class), so no other page's scrollbar is touched. */
#dashboard-sidebar-app-v2 .overflow-y-auto::-webkit-scrollbar { width: 6px; }
#dashboard-sidebar-app-v2 .overflow-y-auto::-webkit-scrollbar-track { background: transparent; }
#dashboard-sidebar-app-v2 .overflow-y-auto::-webkit-scrollbar-thumb {
  background: color-mix(in oklab, var(--ui-text) 28%, transparent);
  border-radius: 9999px;
}
/* Firefox has no ::-webkit-scrollbar pseudo-elements; give it the equivalent thin bar there only. */
@supports not selector(::-webkit-scrollbar) {
  #dashboard-sidebar-app-v2 .overflow-y-auto {
    scrollbar-width: thin;
    scrollbar-color: color-mix(in oklab, var(--ui-text) 28%, transparent) transparent;
  }
}

/* Compact rail only: tree guides stay outside child hit areas; expanded is untouched. */
.sidebar-compact-nav .sidebar-compact-children { position: relative; }
.sidebar-compact-nav .sidebar-compact-children::before {
  content: '';
  position: absolute;
  inset-block: 3px;
  inset-inline-start: -6px;
  width: 1px;
  border-radius: 1px;
  background: color-mix(in oklab, var(--ui-primary) 45%, transparent);
  pointer-events: none;
}
.sidebar-compact-nav .sidebar-compact-children > [data-slot='childItem']::before {
  content: '';
  position: absolute;
  inset-inline-start: -6px;
  top: 16px;
  width: 7px;
  height: 1px;
  background: color-mix(in oklab, var(--ui-primary) 45%, transparent);
  pointer-events: none;
}
.sidebar-compact-nav .sidebar-compact-children [data-slot='linkLeadingIcon'] {
  width: 1rem;
  height: 1rem;
}

/* UDashboardPanel already sets a main gutter; these two overrides stop the double
   padding that appears once a page renders its own panel. */
main[data-dashboard] {
  padding: 0;
}

/* Sidebar bounce.
   The width itself is animated by the vendor switching --width, so the transform here
   only adds the spring. scaleX slightly squashes the panel on collapse and overshoots on
   open, which reads as a bounce rather than a plain slide. transform-origin is the LEFT
   edge because the sidebar is anchored left and grows rightwards.
   The width transition is declared here too: without it the vendor's instant width swap
   would make the spring look like a glitch instead of a motion. */
/* NO width transition — deliberately.
   The spring earlier animated `width` over 320ms, which made the browser re-layout and
   re-rasterise every nav label on EVERY frame (measured: the nav row width stepped
   129 -> 165 -> 174px across three frames of one transition). That per-frame re-raster is
   what produced the "ghost text" on the labels - it was never page-specific, it just looked
   worst on whichever item the eye was on.
   Letting the width snap instantly (the stock behaviour) means the labels are laid out
   once, and the bounce is a pure transform on already-rasterised pixels, so every menu
   item transitions identically and the text stays sharp. */
.sidebar-spring {
  transform-origin: left center;
}

/* TRANSLATE ONLY — no scaleX.
   The spring originally used scaleX for a squash-and-stretch feel, but scaling forces the
   browser to re-rasterise the sidebar's text at a different size mid-animation, which left a
   visible "ghost" of the previous text frame for a moment (reported on the User Management
   label). translateX moves the already-rasterised pixels and never re-rasterises, so the
   motion still reads as a bounce but the text stays rock solid. Do not reintroduce scale
   here; if a squash is ever wanted again, apply it to a decorative layer, not to the
   sidebar root that contains the labels. */
@keyframes infra-sidebar-close {
  0%   { transform: translateX(0); }
  30%  { transform: translateX(5px); }
  65%  { transform: translateX(-2px); }
  85%  { transform: translateX(1px); }
  100% { transform: translateX(0); }
}

@keyframes infra-sidebar-open {
  0%   { transform: translateX(0); }
  25%  { transform: translateX(-8px); }
  60%  { transform: translateX(3px); }
  85%  { transform: translateX(-1px); }
  100% { transform: translateX(0); }
}

/* Driven by `data-spring-dir`, which the layout writes ONLY when the vendor's data-collapsed value
   actually changes (see the observer in the script block).
   Keying the animation straight off `data-collapsed` looked simpler but also matched on the first
   render, so every page load replayed the 360ms translate across the whole sidebar - and any
   redundant attribute write could replay it again. HIRO: "flickering teks pada seluruh menu
   sidebar". With the animation off the vendor's own attribute, CSS can no longer start it by
   itself; a real flip alternates close/open, so the animation name changes and the spring restarts. */
#dashboard-sidebar-app-v2[data-spring-dir='close'] { animation: infra-sidebar-close 360ms cubic-bezier(0.34, 1.4, 0.64, 1); }
#dashboard-sidebar-app-v2[data-spring-dir='open']  { animation: infra-sidebar-open  360ms cubic-bezier(0.34, 1.4, 0.64, 1); }

@media (prefers-reduced-motion: reduce) {
  #dashboard-sidebar-app-v2[data-spring-dir] { animation: none !important; }
}
/* `sedikit` smaller than the other sidebar glyphs (20px -> 17px): the printer's filled body reads larger than the outline glyphs around it at the same box size. Scoped to this one item via its class. */
.sato-nav-sm [data-slot="linkLeadingIcon"] {
  width: 17px;
  height: 17px;
}
</style>