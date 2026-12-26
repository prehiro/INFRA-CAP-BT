import type { EntityMeta } from '~/types'

/**
 * Idle prefetch of the dashboard's reads, so opening the Dashboard is not the first time the
 * server (and the SQL link) hears about them.
 *
 * WHY IDLE, AND WHY IT CANNOT SLOW THE LOGIN CLICK
 * The work is scheduled with `requestIdleCallback` (setTimeout fallback): the browser runs it only
 * in idle slices, after the current paint and interaction have their budget. The login POST itself is
 * a separate request that completes first; this never sits on that path.
 *
 * WHY IT SKIPS THE DASHBOARD ROUTE
 * The first Dashboard view after login fetches everything itself, so prefetching there would only
 * double the burst. The prefetch fires while the user is anywhere else, so the second and later
 * visits (and the first visit after a browser refresh on another page) land on warm tables.
 *
 * NOTHING IS CACHED. The payloads are discarded: the Dashboard still fetches and refreshes its own
 * data, so nothing can go stale - the prefetch only warms the server-side path (SQL buffer cache,
 * app-pool, the remote dev link).
 *
 * Fail-soft by construction (every fetch has its own .catch) and fires ONCE per browser session:
 * the flag lives in the composable instance, which the persistent layout creates exactly once.
 */
export function useDashboardPrefetch() {
  if (import.meta.server) return

  const { user } = useAuth()
  const token = useToken()
  const route = useRoute()
  let fired = false

  async function run() {
    if (fired) return
    if (!token.value) return
    // Not on the dashboard itself - there the page's own fetches are the (only) burst.
    if (route.path === '/' || route.path === '') return
    fired = true

    const baseURL = useRuntimeConfig().public.apiBase
    const headers = { Authorization: `Bearer ${token.value}` }
    const opts = { baseURL, headers }

    // Entities first: the distribution URLs need the entity ids, resolved by slug because dev and
    // prod number their entities independently.
    const entities = await $fetch<EntityMeta[]>('/entities', opts).catch(() => null)
    if (!entities) return
    const pcLedgerId = entities.find(e => e.slug === 'pc_ledger')?.id
    const factoryId = entities.find(e => e.slug === 'factory_pc')?.id
    if (!pcLedgerId) return

    // The dashboard's reads, exactly as pages/index.vue makes them - same URLs, discarded payloads.
    const calls: Promise<unknown>[] = [
      $fetch(`/records/${pcLedgerId}/distribution?field=chassis&splitBy=asset_status`, opts).catch(() => {}),
      $fetch(`/records/${pcLedgerId}/distribution?field=computer_model&splitBy=asset_status`, opts).catch(() => {})
    ]
    if (factoryId) calls.push($fetch(`/records/${factoryId}/distribution?field=chassis`, opts).catch(() => {}))
    calls.push($fetch('/ups', opts).catch(() => {}))
    calls.push($fetch('/network/racks/summary', opts).catch(() => {}))
    calls.push($fetch('/network/floor-maps', opts).catch(() => {}))

    // User Management's reads (HIRO: "page user management lama load"). The page fires users+roles
    // the instant it mounts, and on the remote dev SQL link the FIRST request after an idle gap can
    // stall for seconds (measured: GET /api/users 4836 ms cold-in-session vs 7-27 ms warm, with the
    // SqlWarmup tick logging every minute either way - the stall is the link, not the table).
    // Warming the pair here moves that stall off the click. Admin-only: a non-admin prefetch would
    // just collect 403s. Skipped ON the /users route for the same reason the dashboard calls skip
    // '/': when the one-shot fires while the user is already on the page, the page's own mount
    // fetches ARE the burst and the prefetch would only double it.
    if (user.value?.roles?.some(r => r.name === 'Admin') && !route.path.startsWith('/users')) {
      calls.push($fetch('/users', opts).catch(() => {}))
      calls.push($fetch('/users/roles', opts).catch(() => {}))
    }
    await Promise.all(calls)
  }

  function schedule() {
    if (typeof window.requestIdleCallback === 'function') window.requestIdleCallback(() => { run() }, { timeout: 5000 })
    else setTimeout(() => { run() }, 1500)
  }

  // Watch the user STATE, not a one-time read: the layout mounts before the session is restored from
  // the stored token, so a read-once prefetch would silently never fire on a page refresh.
  watch(user, (u) => {
    if (u && !fired) schedule()
  }, { immediate: true })

  // The idle callback that ran on the Dashboard route skipped without consuming the one-shot, so a
  // refresh that lands on '/' needs a second chance once the user navigates anywhere else.
  watch(() => route.path, () => {
    if (user.value && !fired) schedule()
  })
}
