/**
 * Iteration 4 (permission rework): page-level VIEW gate.
 *
 * A user without the page's permission never sees the page: the sidebar does not render it
 * (layouts/default.vue PAGE_KEYS) and typing the URL directly bounces to the Dashboard with
 * replace (no dead-end entry in history). The API remains the real enforcement layer - this
 * middleware is UX, not security (Iteration 3 gates every endpoint).
 *
 * The Dashboard is exempt by design (HIRO 2026-12-26: "biarkan semua user dapat melihat semua
 * data di dashboard") and unlisted paths (login) are untouched.
 *
 * Route paths here are exact - every gated page is a static route with no params. When a new
 * page is added, register it here AND in the layout's PAGE_KEYS (one map is the source of
 * truth for both, kept adjacent on purpose).
 *
 * Runs after auth.global.ts (alphabetical) so `user` is already restored on a hard refresh.
 */
export default defineNuxtRouteMiddleware((to) => {
  if (import.meta.server) return
  const key = PAGE_PERMISSION_KEYS[to.path]
  if (!key) return
  const { user, canRead } = useAuth()
  // Session not restored yet (login flow): let the auth middleware deal with it - do not bounce
  // half-restored users who may well have access.
  if (!user.value) return
  if (!canRead(key)) return navigateTo('/', { replace: true })
})

/** Page path -> permission key. Mirrors layouts/default.vue PAGE_KEYS. */
export const PAGE_PERMISSION_KEYS: Record<string, string> = {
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
