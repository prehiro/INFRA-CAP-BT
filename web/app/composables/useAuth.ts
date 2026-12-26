export function useAuth() {
  const token = useToken()
  const user = useUser()

  const isAuthenticated = computed(() => !!token.value)
  const isAdmin = computed(() => user.value?.roles?.some(r => r.name === 'Admin') ?? false)
  const roleNames = computed(() => user.value?.roles?.map(r => r.name) ?? [])

  /**
   * Iteration 4 (permission rework): page-permission checks. The API expands Admin-role users
   * to the FULL catalogue at login/me, so there is no role special case here - canRead/canWrite
   * are the single source of truth for the sidebar and the pages. Old sessions (signed in
   * before this shipped) carry no permissions array; they see nothing but the Dashboard until
   * the next sign-in, which is the safe direction (re-login restores everything).
   */
  const permissionMap = computed(() => {
    const m = new Map<string, boolean>()
    for (const p of user.value?.permissions ?? []) m.set(p.key, p.canWrite)
    return m
  })
  const canRead = (key: string) => permissionMap.value.has(key)
  const canWrite = (key: string) => permissionMap.value.get(key) === true

  async function login(username: string, password: string) {
    const res = await apiLogin(username, password)
    token.value = res.token
    user.value = res.user
    writeStoredToken(res.token)
  }

  function logout() {
    token.value = null
    user.value = null
    writeStoredToken(null)
    // Deliberately no useRoute() here: this composable is also used from route
    // middleware, where useRoute() is invalid (Nuxt NUXT_E2005).
    return navigateTo('/login')
  }

  /** Restore the session after a page reload in SPA mode. */
  async function restore() {
    if (token.value && user.value) return true
    const stored = readStoredToken()
    if (!stored) return false
    token.value = stored
    try {
      user.value = await apiMe()
      return true
    } catch {
      token.value = null
      writeStoredToken(null)
      return false
    }
  }

  /**
   * Re-read the signed-in user from the server.
   *
   * WHY THIS EXISTS: `useUser()` is a global useState populated once at login, and the
   * Dashboard's WelcomeBanner, the sidebar UserMenu and the avatar initials all read from it.
   * Editing your OWN account on /users updated the database but left that state untouched, so
   * a renamed user kept seeing the old name everywhere until a full browser refresh re-ran
   * `restore()`. Callers that mutate the current user must call this afterwards.
   *
   * Returns true when the refresh succeeded. It deliberately does NOT log out or clear the
   * token on failure: a transient network error must not sign the user out of a session that
   * is still valid, and the next refresh will pick the change up.
   */
  async function refreshUser(): Promise<boolean> {
    if (!token.value) return false
    try {
      user.value = await apiMe()
      return true
    } catch {
      return false
    }
  }

  return { token, user, isAuthenticated, isAdmin, roleNames, canRead, canWrite, login, logout, restore, refreshUser }
}
