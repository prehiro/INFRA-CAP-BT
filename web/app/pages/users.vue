<script setup lang="ts">
import type { Role, User } from '~/types'

const toast = useToast()
const { user: me, isAdmin, canRead, canWrite, refreshUser } = useAuth()

const users = ref<User[]>([])

// ---- Iteration 5: page-permission matrix ---------------------------------------------
// One row per permission key, two checkboxes: View (row existence) and Edit (CanWrite).
// Checking Edit implies View - the API model stores view as the base row, write as a flag on
// it, so a write without view cannot exist. Admin-role users show the matrix disabled with a
// "full access" note: their access is implicit and deliberately lives outside the table.
const PERMISSION_LABELS: { key: string; label: string }[] = [
  { key: 'dashboard', label: 'Dashboard' },
  { key: 'pc_ledger', label: 'PC Ledger (+ Standby PC, Plan Dispose)' },
  { key: 'factory_pc', label: 'Factory PC' },
  { key: 'cctv_log', label: 'CCTV Access Log' },
  { key: 'handover_log', label: 'Handover Log (+ Issued Form, NOA)' },
  { key: 'network', label: 'Networks (Access Point, Rack)' },
  { key: 'ups', label: 'UPS' },
  { key: 'sato', label: 'SATO Printer' },
  { key: 'data_import', label: 'Data Import' },
  { key: 'audit_log', label: 'Log Audit' },
  { key: 'user_mgmt', label: 'User Management' }
]
// UI grouping for the redesigned modal: sections give the 11 keys a scannable structure
// that matches the sidebar's mental model. flatIndex keeps the staggered entrance delay
// continuous across sections. Single-item and odd-tail sections render their last cell
// full-width so the 2-column grid never shows a hole.
const PERM_SECTIONS = (() => {
  const defs: { title: string; keys: string[] }[] = [
    { title: 'Overview', keys: ['dashboard'] },
    { title: 'Registers & Log Books', keys: ['pc_ledger', 'factory_pc', 'cctv_log', 'handover_log', 'data_import'] },
    { title: 'Device Fleet', keys: ['network', 'ups', 'sato'] },
    { title: 'Administration', keys: ['audit_log', 'user_mgmt'] }
  ]
  const sections: { title: string; cells: { key: string; label: string }[]; oddTail: boolean; offset: number }[] = []
  let flat = 0
  for (const d of defs) {
    sections.push({
      title: d.title,
      cells: d.keys.map(key => ({ key, label: PERMISSION_LABELS.find(l => l.key === key)!.label })),
      oddTail: d.keys.length % 2 === 1,
      offset: flat
    })
    flat += d.keys.length
  }
  return sections
})()
const permUser = ref<User | null>(null)
// UModal's v-model:open wants a boolean; permUser doubles as the open state so the modal
// closes itself when the save succeeds (permUser = null) exactly like the edit dialog.
const permOpen = computed({
  get: () => !!permUser.value,
  set: (v: boolean) => { if (!v) permUser.value = null }
})
const permDraft = ref<Record<string, { view: boolean; write: boolean }>>({})
const permSaving = ref(false)
const permError = ref('')

function openPermissions(u: User) {
  permUser.value = u
  permError.value = ''
  const draft: Record<string, { view: boolean; write: boolean }> = {}
  for (const { key } of PERMISSION_LABELS) {
    const p = u.permissions?.find(x => x.key === key)
    draft[key] = { view: !!p, write: !!p?.canWrite }
  }
  permDraft.value = draft
}

/** Checking Edit auto-enables View; unchecking View drops Edit with it. */
function onViewToggle(key: string) {
  const d = permDraft.value[key]
  if (!d.view && d.write) d.write = false
}
function onWriteToggle(key: string) {
  const d = permDraft.value[key]
  if (d.write) d.view = true
}

const permTargetIsAdmin = computed(() =>
  !!permUser.value?.roles.some(r => r.name === 'Admin'))

// Live matrix stats for the redesigned modal header/footer.
const permViewCount = computed(() => Object.values(permDraft.value).filter(d => d.view).length)
const permWriteCount = computed(() => Object.values(permDraft.value).filter(d => d.write).length)

async function savePermissions() {
  if (!permUser.value) return
  permSaving.value = true
  permError.value = ''
  try {
    const body = Object.entries(permDraft.value)
      .filter(([, d]) => d.view)
      .map(([key, d]) => ({ key, canWrite: d.write }))
    await apiUpdateUserPermissions(permUser.value.id, body)
    // Refresh the row's own permissions so reopening the matrix reflects what was saved.
    permUser.value.permissions = body.map(p => ({ ...p }))
    const row = users.value.find(u => u.id === permUser.value!.id)
    if (row) row.permissions = permUser.value.permissions
    toast.add({
      title: 'Permissions saved',
      description: `${permUser.value.username} · ${body.length} page(s) granted`,
      color: 'primary'
    })
    // Editing YOUR OWN grants changes your sidebar immediately - refresh the session
    // so the menu follows without a re-login.
    if (permUser.value.id === me.value?.id) await refreshUser()
    permUser.value = null
  } catch (e: any) {
    permError.value = e?.data?.message || 'Could not save permissions'
  } finally {
    permSaving.value = false
  }
}
const roles = ref<Role[]>([])
const loading = ref(false)
const search = ref('')

const modalOpen = ref(false)
const editing = ref<User | null>(null)
const saving = ref(false)
const formErrors = reactive<Record<string, string>>({})

const form = reactive({
  username: '',
  password: '',
  email: '',
  fullName: '',
  isActive: true,
  roleIds: [] as number[]
})

async function load() {
  loading.value = true
  try {
    const [u, r] = await Promise.all([apiListUsers(), apiListRoles()])
    users.value = u
    roles.value = r
  } catch (e: any) {
    toast.add({ title: 'Could not load users', description: e?.data?.message || e?.message, color: 'error' })
  } finally {
    loading.value = false
  }
}

/** UForm validation rejection. Reported rather than swallowed, so a future schema change
 *  cannot reintroduce the silent no-op this page just lived through. */
function onFormError(e: any) {
  const list = e?.errors ?? []
  const text = Array.isArray(list)
    ? list.map((x: any) => (typeof x === 'string' ? x : `${(x?.path ?? []).join('.')}: ${x?.message}`)).join('; ')
    : String(list)
  toast.add({ title: 'Check the form', description: text || 'Some fields are not valid.', color: 'error' })
}

function openCreate() {
  editing.value = null
  Object.assign(form, { username: '', password: '', email: '', fullName: '', isActive: true, roleIds: [] })
  Object.keys(formErrors).forEach(k => delete formErrors[k])
  modalOpen.value = true
}

/**
 * Auto-focus the Username box when the ADD dialog opens (HIRO: "form add user ketika dibuka cursor
 * ke textbox username"). UModal mounts its content during the open transition and its own focus
 * management can steal focus back, so the focus is retried on animation frames and re-checked once
 * at 350 ms - the same pattern the logbook dialogs use. Edit is untouched: its Username is disabled
 * and the row's own values are on screen.
 */
watch(modalOpen, (open) => {
  if (!open || editing.value) return
  let tries = 0
  const step = () => {
    const el = document.querySelector<HTMLInputElement>('.users-record-modal input[placeholder="jsmith"]')
    if (el) el.focus()
    else if (++tries < 30) requestAnimationFrame(step)
  }
  requestAnimationFrame(step)
  window.setTimeout(() => {
    const el = document.querySelector<HTMLInputElement>('.users-record-modal input[placeholder="jsmith"]')
    if (el && document.activeElement !== el) el.focus()
  }, 350)
})

function openEdit(u: User) {
  editing.value = u
  Object.assign(form, {
    username: u.username,
    password: '',
    email: u.email,
    fullName: u.fullName,
    isActive: u.isActive,
    roleIds: u.roles.map(r => r.id)
  })
  Object.keys(formErrors).forEach(k => delete formErrors[k])
  modalOpen.value = true
}

/**
 * Coerce whatever the Role multi-select put into `form.roleIds` into a clean number[].
 *
 * WHY THIS IS NEEDED - the real cause behind "The req field is required":
 * the server rejected the create with
 *   "The JSON value could not be converted to System.Int32. Path: $.roleIds[0]"
 * A failed body bind leaves the `req` parameter null, and ASP.NET then ALSO reports
 * "The req field is required" - so that message was never the real problem, just the
 * shadow it cast. My own API tests all passed because I posted `roleIds: [3]`, a real
 * number; the select was sending something else.
 *
 * Three shapes are handled, because a select can legitimately yield any of them:
 * a number, a numeric string, or the whole `{ label, value }` item. Anything that does not
 * resolve to a finite number is dropped rather than sent, so a stray entry produces a
 * clean validation error instead of an unbindable body.
 */
function normaliseRoleIds(raw: any): number[] {
  const list = Array.isArray(raw) ? raw : (raw == null ? [] : [raw])
  const out: number[] = []
  for (const item of list) {
    const v = (item && typeof item === 'object') ? (item as any).value : item
    const n = Number(v)
    if (Number.isFinite(n) && !out.includes(n)) out.push(n)
  }
  return out
}

async function save() {
  saving.value = true
  Object.keys(formErrors).forEach(k => delete formErrors[k])

  // A user with no role can sign in but sees nothing useful, which reads as a broken
  // account. Require at least one role up front instead of failing confusingly later.
  if (!normaliseRoleIds(form.roleIds).length) {
    formErrors.roleIds = 'Select at least one role'
    saving.value = false
    return
  }

  try {
    if (editing.value) {
      // Iteration 7: role changes are Admin-role-only server-side; a delegated editor who
      // cannot touch roles must not send them at all, or an unchanged resubmit would 400.
      const body: Record<string, any> = {
        email: form.email,
        fullName: form.fullName,
        isActive: form.isActive,
        // Only send a password when the admin actually typed a new one.
        password: form.password || null
      }
      if (isAdmin.value) body.roleIds = normaliseRoleIds(form.roleIds)
      await apiUpdateUser(editing.value.id, body)
      toast.add({ title: 'User updated', color: 'primary' })
    } else {
      await apiCreateUser({
        username: form.username,
        password: form.password,
        email: form.email,
        fullName: form.fullName,
        isActive: form.isActive,
        roleIds: normaliseRoleIds(form.roleIds)
      })
      toast.add({ title: 'User created', color: 'primary' })
    }
    modalOpen.value = false
    await load()

    // If the account just edited is the one signed in, re-read it from the server.
    //
    // WHY: the Dashboard welcome banner, the sidebar user menu and the avatar initials all read
    // `useUser()`, a global useState written once at login. Saving a rename updated the database
    // but left that state holding the OLD name, so the dashboard kept showing it until a full
    // browser refresh re-ran restore(). Only the self-edit needs this - editing somebody else's
    // account does not change what the signed-in user is called.
    if (editing.value && me.value && editing.value.id === me.value.id) {
      await refreshUser()
    }
  } catch (e: any) {
    if (e?.data?.errors) Object.assign(formErrors, e.data.errors)
    // A silent catch here made a broken submit look like a no-op, so the reason is
    // always surfaced. Server validation errors arrive as a {field: message} map.
    const serverErrors = e?.data?.errors as Record<string, string> | undefined
    const description = e?.data?.message
      ?? (serverErrors ? Object.values(serverErrors).join('; ') : null)
      ?? e?.message
      ?? 'Unknown error'

    toast.add({ title: 'Could not save the user', description, color: 'error' })
  } finally {
    saving.value = false
  }
}

/* ------------------------------------------------------------------------------------------
   DELETE CONFIRMATION

   Replaces a bare confirm() - the browser's own unstyleable grey dialog - with a UModal that
   names the account being removed. Same construction as the CCTV row-delete dialog: a soft
   danger wash, a danger disc, and the target's identity repeated so an admin can see they are
   confirming the account they meant rather than the one above it in the list.
   ------------------------------------------------------------------------------------------ */
const showDelete = ref(false)
const deleteTarget = ref<User | null>(null)
const deleting = ref(false)

function askDelete(u: User) {
  deleteTarget.value = u
  showDelete.value = true
}

async function confirmDelete() {
  if (!deleteTarget.value) return
  deleting.value = true
  try {
    await apiDeleteUser(deleteTarget.value.id)
    toast.add({ title: 'User deleted', color: 'primary' })
    showDelete.value = false
    deleteTarget.value = null
    await load()
  } catch (e: any) {
    toast.add({ title: 'Delete failed', description: e?.data?.message || e?.message, color: 'error' })
  } finally {
    deleting.value = false
  }
}

/**
 * True when the account being edited is an ACTIVE Admin and the ONLY active Admin.
 *
 * WHY THIS IS NEEDED - the lockout it prevents:
 *  - /api/users is gated by `[Authorize(Roles = "Admin")]`, so only an Admin can ever turn a
 *    user back on.
 *  - Login already rejects inactive users (AuthController checks `!user.IsActive`).
 *  - Deactivating the last active Admin therefore locks EVERY admin account out permanently,
 *    recoverable only by editing the database by hand.
 *  - Worse, the UI could cause it silently: the delete button is hidden for `admin`, but the
 *    Status switch in this very modal had no guard at all.
 *
 * Keyed on "last active admin" rather than on the username `admin`, so the restriction does
 * not outlive its reason: the moment a second active Admin exists, either account can be
 * deactivated freely.
 *
 * This is a UI guard only, which is what HIRO asked for. The API will still accept
 * `isActive: false` from anything holding a valid Admin token, so this closes the accidental
 * case rather than the deliberate one.
 */
const deactivateBlocked = computed(() => {
  const u = editing.value
  if (!u || !u.isActive) return false
  const isAdmin = (x: User) => x.roles.some(r => String(r.name).toLowerCase() === 'admin')
  if (!isAdmin(u)) return false
  return !users.value.some(o => o.id !== u.id && o.isActive && isAdmin(o))
})

/**
 * Search runs entirely on the loaded list.
 *
 * The list is every user this admin can see - there is no paging and no per-keystroke fetch,
 * so there is nothing to gain from a round trip. Unlike the CCTV register, this haystack is
 * built only from plain text fields, so there is no risk of matching a base64 blob the way the
 * signature columns did there.
 */
const visibleUsers = computed(() => {
  const q = search.value.trim().toLowerCase()
  if (!q) return users.value
  return users.value.filter(u => [u.username, u.fullName, u.email, ...u.roles.map(r => r.name)]
    .some(v => String(v ?? '').toLowerCase().includes(q)))
})

/** Initials for the avatar, with the same fallback chain used by WelcomeBanner and UserMenu:
 *  full name first, then username, so an account can never render an empty avatar. */
function initialsOf(u: User): string {
  const src = (u.fullName || u.username || '').trim()
  const parts = src.split(/\s+/).filter(Boolean)
  if (!parts.length) return '?'
  if (parts.length === 1) return parts[0].slice(0, 2).toUpperCase()
  return (parts[0][0] + parts[parts.length - 1][0]).toUpperCase()
}

function fmtDate(v: string): string {
  if (!v) return ''
  const d = new Date(v)
  if (Number.isNaN(d.getTime())) return String(v)
  return d.toLocaleDateString('en-GB', { day: '2-digit', month: 'short', year: 'numeric' })
}

onMounted(() => {
  // Iteration 6: the page used to load only for role-Admin, but the permission rework made
  // user_mgmt a VIEW claim - anyone holding it sees the register (writes stay gated by
  // canWrite on the buttons, and the API enforces the real line anyway).
  if (me.value && canRead('user_mgmt')) load()
})
</script>
<template>
  <UDashboardPanel>
    <template #header>
      <!-- PageHeader carries the sidebar collapse control in the navbar's #leading slot,
           exactly as the Nuxt dashboard template does on every page. -->
      <PageHeader title="User Management" />
    </template>

    <template #body>
      <div class="space-y-4">
        <!-- Non-Admins get the shared RestrictedAccess panel: what the page holds, the role that
             blocked them, and two ways forward. Was a bare warning UAlert. -->
        <RestrictedAccess
          v-if="!canRead('user_mgmt')"
          title="User Management"
          description="Only an Admin can view and manage users. Ask an Admin to grant your account access."
          :features="[
            { icon: 'i-lucide-users', label: 'Every account with its roles' },
            { icon: 'i-lucide-user-plus', label: 'Create users and reset their passwords' },
            { icon: 'i-lucide-shield-check', label: 'Assign Admin, Manager or Staff access' }
          ]"
        />

        <template v-else>
          <!-- Sheet header, built to match the CCTV register's block exactly: the same
               `rounded-lg border border-default bg-elevated p-4` card, the same
               `justify-between` split with the title on the left and the actions on the right,
               and the same `text-lg font-bold tracking-wide` h1.

               Deliberately NOT a PageHeader subtitle. The navbar is locked to a fixed
               h-(--ui-header-height) = 4rem = 64px, which is why PageHeader is title-only and
               carries no subtitle prop at all - a stacked title plus subtitle measured a 0px
               gap between the lines there and they touched. The sheet header lives in the
               panel body instead, below the navbar, which is where the CCTV page puts its own.
               That is also why the page still reads as two distinct things: "User Management"
               in the navbar names the SCREEN, "Registered User" below names the REGISTER. -->
          <div class="users-page-block rounded-lg border border-default bg-elevated p-4">
            <div class="flex flex-wrap items-center justify-between gap-3">
              <div>
                <h1 class="text-lg font-bold tracking-wide">Registered User</h1>
              </div>
              <div class="flex items-center gap-2">
                <UInput
                  v-model="search"
                  icon="i-lucide-search"
                  placeholder="Search..."
                  class="w-48"
                />
                <!-- Iteration 7: creating an account assigns a role and role assignment is Admin-role-only
             server-side, so the button follows the ACTOR's role, not the user_mgmt write claim. -->
                <UButton v-if="isAdmin" icon="i-lucide-user-plus" label="Add User" class="record-add-hover" @click="openCreate" />
              </div>
            </div>
          </div>

          <!-- The table is capped in height and scrolls on its own, with a sticky header, so a
               long list never pushes the page into a second scrollbar.

               `overflow-y-auto`, NOT `overflow-y-scroll`. The scroll variant always paints the
               track, which is the right trade for a list that is almost always full - with three
               users it drew a permanently visible, permanently useless scrollbar. `auto` shows
               the bar only when there is something to scroll to. The stable gutter stays so the
               column widths do not jump the moment the bar appears. -->
          <!-- Outer card owns the border and radius; the scroll area sits inside it and the
               footer below shares its bottom edge. This is the CCTV register's structure
               verbatim - `overflow-hidden rounded-xl border border-default bg-elevated`
               wrapping `.logbook-scroll` plus a footer div. -->
          <div class="users-page-block overflow-hidden rounded-xl border border-default bg-elevated">
          <div class="users-scroll max-h-[70vh] overflow-y-auto scrollbar-gutter-stable">
            <table class="w-full table-fixed text-sm">
              <colgroup>
                <col class="w-[26%]" />
                <col class="w-[22%]" />
                <col class="w-[16%]" />
                <col class="w-[11%]" />
                <col class="w-[15%]" />
                <col class="w-[10%]" />
              </colgroup>
              <thead class="users-sticky-head sticky top-0 z-10 bg-elevated">
                <tr class="border-b border-default text-left text-xs font-semibold uppercase tracking-wide text-muted">
                  <th class="px-4 py-3">User</th>
                  <th class="px-4 py-3">Email</th>
                  <th class="px-4 py-3">Role</th>
                  <th class="px-4 py-3">Status</th>
                  <th class="px-4 py-3">Created</th>
                  <th class="px-4 py-3 text-right">Actions</th>
                </tr>
              </thead>

              <tbody v-if="loading">
                <tr v-for="i in 4" :key="`sk-${i}`">
                  <td v-for="c in 6" :key="c" class="px-4 py-3">
                    <USkeleton class="h-4 w-full" />
                  </td>
                </tr>
              </tbody>

              <tbody v-else-if="!visibleUsers.length">
                <tr>
                  <td colspan="6" class="px-4 py-14 text-center">
                    <UIcon name="i-lucide-user-x" class="mx-auto mb-3 size-8 text-dimmed" />
                    <p class="text-sm font-medium text-default">
                      {{ search.trim() ? 'No user matches your search' : 'No users yet' }}
                    </p>
                    <p class="mt-1 text-sm text-muted">
                      {{ search.trim() ? 'Try a different name, email or role.' : 'Add the first account to get started.' }}
                    </p>
                  </td>
                </tr>
              </tbody>

              <tbody v-else>
                <tr
                  v-for="u in visibleUsers"
                  :key="u.id"
                  class="users-row border-b border-default/60 last:border-0"
                >
                  <!-- Identity as ONE block: avatar, full name, @username beneath. These were
                       two separate columns before, which split the single thing a person
                       actually recognises about a row across the table. -->
                  <td class="px-4 py-3">
                    <div class="flex min-w-0 items-center gap-3">
                      <!-- color/variant are the component's own props, so the avatar follows the
                           chosen accent automatically. An earlier attempt styled this with a
                           scoped `:global(.dark)` rule and it broke the whole page: Vue's scoped
                           transform does not survive a leading `:global()`, so the selector
                           collapsed to a bare `.dark { background: ... }` and tinted the ENTIRE
                           document, sidebar included. The component's own props do the same job
                           with no custom rule and no such risk. -->
                      <UAvatar
                        :alt="initialsOf(u)"
                        :text="initialsOf(u)"
                        size="sm"
                        color="primary"
                        variant="soft"
                        class="shrink-0"
                      />
                      <div class="min-w-0">
                        <div class="flex items-center gap-1.5">
                          <span class="truncate font-medium text-default">{{ u.fullName || u.username }}</span>
                          <UBadge v-if="u.id === me?.id" color="primary" variant="soft" size="sm">You</UBadge>
                        </div>
                        <span class="block truncate text-xs text-muted">@{{ u.username }}</span>
                      </div>
                    </div>
                  </td>
                  <td class="px-4 py-3">
                    <span class="block truncate text-muted">{{ u.email || '—' }}</span>
                  </td>
                  <td class="px-4 py-3">
                    <div class="flex flex-wrap gap-1">
                      <UBadge v-for="r in u.roles" :key="r.id" color="neutral" variant="soft" size="sm">
                        {{ r.name }}
                      </UBadge>
                      <span v-if="!u.roles.length" class="text-muted">—</span>
                    </div>
                  </td>
                  <td class="px-4 py-3">
                    <UBadge :color="u.isActive ? 'success' : 'error'" variant="soft" size="sm"
                            class="users-status" :data-status="u.isActive ? 'active' : 'inactive'">
                      {{ u.isActive ? 'Active' : 'Inactive' }}
                    </UBadge>
                  </td>
                  <!-- createdBy used to sit inline beside the date with no separation, so the
                       two read as one run-on string. The author is now on its own dimmed line. -->
                  <td class="px-4 py-3">
                    <span class="block tabular-nums text-default">{{ fmtDate(u.createdAt) }}</span>
                    <span v-if="u.createdBy" class="block truncate text-xs text-dimmed">by {{ u.createdBy }}</span>
                  </td>
                  <td class="px-4 py-3">
                    <div class="flex items-center justify-end gap-1">
                      <!-- Iteration 5: opens the page-permission matrix. Shown for every user;
                           the matrix itself explains that Admin access is implicit. -->
                      <UButton
                        size="xs"
                        color="neutral"
                        variant="ghost"
                        class="shield-hover"
                        :aria-label="`Permissions ${u.username}`"
                        @click="openPermissions(u)"
                      >
                        <template #leading>
                          <UIcon name="i-lucide-shield-check" class="size-4" data-slot="leadingIcon" />
                        </template>
                      </UButton>
                      <!-- Row Edit/Delete behind the user_mgmt WRITE claim; the shield (view)
                           stays for everyone who can see the register. -->
                      <UButton
                        v-if="canWrite('user_mgmt')"
                        size="xs"
                        color="neutral"
                        variant="ghost"
                        class="pencil-hover"
                        :aria-label="`Edit ${u.username}`"
                        @click="openEdit(u)"
                      >
                        <template #leading>
                          <PencilIcon class="size-4" data-slot="leadingIcon" />
                        </template>
                      </UButton>
                      <!-- Hidden for the built-in `admin`, and for the SIGNED-IN account:
                           deactivating the last active Admin is already guarded on the Status
                           switch, but deleting YOUR OWN account had no guard at all - a
                           differently-named sole active Admin could remove themselves and lock
                           every admin out (recoverable only by editing the database). Deleting
                           yourself is never a real workflow anyway; another admin removes you. -->
                      <UButton
                        v-if="canWrite('user_mgmt') && u.username !== 'admin' && u.id !== me?.id"
                        size="xs"
                        color="error"
                        variant="ghost"
                        class="trash-bin-hover"
                        :aria-label="`Delete ${u.username}`"
                        @click="askDelete(u)"
                      >
                        <template #leading>
                          <TrashBinIcon class="size-4" data-slot="leadingIcon" />
                        </template>
                      </UButton>
                    </div>
                  </td>
                </tr>
              </tbody>
            </table>
          </div>

          <!-- Table footer, mirroring the CCTV register's: row count on the left, the
               "Showing X of Y" pair on the right, separated by a top rule on a subtly
             raised surface. BOTH numbers follow the SEARCH, so they can never disagree with
               the rows on screen - the same reason the CCTV left count follows its filters
               rather than the raw DB total. -->
          <div class="flex items-center justify-between gap-3 border-t border-default bg-default/30 px-4 py-2.5 text-xs text-muted">
            <span>{{ visibleUsers.length }} {{ visibleUsers.length === 1 ? 'user' : 'users' }}</span>
            <span class="tabular-nums">Showing {{ visibleUsers.length }} of {{ users.length }}</span>
          </div>
          </div>
        </template>
      </div>

      <!-- ADD / EDIT USER
           Built to the CCTV record dialog's EXACT structure, because the first attempt at this
           silently did nothing and it is worth recording why.

           The first attempt used UModal's #content slot and nested the UForm inside it. The
           form's submit event fired (a capture listener counted it) but @submit NEVER CALLED
           save(): no spinner, no request, no toast, dialog simply sat there. Same UForm, same
           :validate-on="[]", same buttons-inside-the-form - but it only works from the #body
           slot, which is what the CCTV dialog uses and the only shape verified to save. The
           Cancel/Save row therefore lives INSIDE the UForm here too, not in #footer: that
           footer slot is separately known to swallow @click on a submit button.

           Keep the vendor's title/description and close button, including their accessible IDs.
           The title slot adds an animated local icon; the form stays in #body. -->
      <!-- The header and body get `relative z-10` so they sit ABOVE the ::after glow painted below.
           The glow itself is a ::after on the content element (CSS in the non-scoped block at the
           foot of this file), NOT a div in the #content slot: that slot previously made the form's
           @submit never reach save(), and a real element would also have to be re-parented by the
           vendor on every state change. -->
      <UModal
        v-model:open="modalOpen"
        :ui="{
          content: 'sm:max-w-xl users-record-modal',
          header: 'relative z-10',
          wrapper: 'relative min-h-9 pl-12',
          body: 'relative z-10 p-4 sm:p-5'
        }"
        :title="editing ? 'Edit user' : 'Add user'"
        :description="editing
          ? 'Update this account. The username cannot be changed.'
          : 'Create a new account and assign at least one role.'"
      >
        <template #title>
          <span class="absolute left-0 top-0 grid size-9 place-items-center rounded-lg bg-primary/10 text-primary ring-1 ring-inset ring-primary/20" aria-hidden="true">
            <RecordAddIcon :name="editing ? 'i-lucide-user-pen' : 'i-lucide-user-plus'" />
          </span>
          {{ editing ? 'Edit user' : 'Add user' }}
        </template>
        <template #body>
          <!-- Every UFormField below carries a `name` matching a key of `form`, and that is
               load-bearing, not decoration. UForm's submit wrapper runs _validate() BEFORE
               props.onSubmit, and if validation throws it emits "error" and NEVER calls the
               handler - so with `:validate-on="[]"` the page looked completely dead on submit:
               no spinner, no request, no toast, no visible error. Each UFormField registered
               itself with no name, so a required field could never be satisfied and validation
               failed every single time. The CCTV dialog has had `name` on its fields all along,
               which is why it works. -->
          <!-- @error is surfaced as a toast so UForm's own validation can never fail
               silently again. Previously nothing listened, which is why a rejected submit
               looked identical to a button that was simply broken. -->
          <UForm
            :state="form"
            :validate-on="[]"
            @submit="save"
            @error="onFormError"
          >
            <!-- TWO COLUMNS, deliberately. This form used to be one field per row, which made
                 the dialog taller than the viewport at ordinary laptop heights, so UModal's
                 body scrolled and the Cancel/Create row had to be scrolled to reach. Pairing
                 the short fields side by side roughly halves the height:
                   Username | Full Name
                   Password | Email
                   Role            (spans both - the cards need the width)
                   Status          (spans both - its help text can be a full sentence)
                 Nothing here is hidden and nothing scrolls; if a future role list grows long
                 the RolePicker itself is the only thing that would need to change. -->
            <div class="users-record-grid grid grid-cols-2 gap-x-4 gap-y-3.5">
              <!-- `data-no-capitalize` is LOAD-BEARING, not decoration. The auto-capitalise plugin skips any
                   input carrying it, which is how the username stays lowercase while Full Name
                   capitalises on the same page. The whole /users page used to be excluded from
                   that plugin, but HIRO asked for Full Name to auto-capitalise on 2026-10-05.
                   Capitalising the username would save "budi" as "Budi" and lock that person out
                   of the account name they were given, so the protection moved from the page
                   down to this one field. -->
              <UFormField
                name="username"
                label="Username"
                required
                :error="formErrors.username"
                :help="editing ? 'Cannot be changed.' : undefined"
              >
                <UInput
                  v-model="form.username"
                  data-no-capitalize
                  :disabled="!!editing"
                  class="w-full"
                  placeholder="jsmith"
                />
              </UFormField>

              <UFormField name="fullName" label="Full Name" :error="formErrors.fullName">
                <UInput v-model="form.fullName" class="w-full" placeholder="John Smith" />
              </UFormField>

              <UFormField
                name="password"
                :label="editing ? 'New password' : 'Password'"
                :required="!editing"
                :error="formErrors.password"
                :help="editing ? 'Blank keeps current.' : 'At least 6 characters.'"
              >
                <UInput v-model="form.password" type="password" class="w-full" placeholder="••••••••" />
              </UFormField>

              <UFormField name="email" label="Email" :error="formErrors.email">
                <UInput v-model="form.email" type="email" class="w-full" placeholder="user@company.local" />
              </UFormField>

              <!-- Role is now RolePicker: radio-LOOKING cards that are multi-select toggles.
                   This replaced <USelectMenu multiple>, which was genuinely hostile here.
                   Two real defects are gone rather than relocated:
                    - it STAYS OPEN after ticking, so as the last field before the footer it
                      opened straight over the "Create user" button and swallowed the click.
                      Zero requests were ever sent, and the natural next move - pressing Escape
                      to dismiss the popover - DISCARDED the ticked role, so the retry then
                      failed with "Select at least one role". The field had been moved up one
                      row purely to dodge that; the cards have no popover at all.
                    - nothing showed WHAT a role could do, because each description only ever
                      appeared inside the closed popover. They are always visible now.
                   `name` stays on UFormField because it is load-bearing: UForm's submit
                   wrapper runs _validate() first, and a field with no name can never be
                   satisfied, which made submit look completely dead.
                   Multi-select is deliberate - one user can hold several roles (AppUser.
                   UserRoles is a collection and [Authorize(Roles=...)] reads every claim).
                   A real radio would be single-select and would drop that capability. -->
              <UFormField
                name="roleIds"
                label="Role"
                :error="formErrors.roleIds"
                :help="formErrors.roleIds ? undefined : 'Select at least one. A user can hold more than one.'"
                class="col-span-2"
              >
                <RolePicker
                  v-model="form.roleIds"
                  :roles="roles"
                  :invalid="!!formErrors.roleIds"
                  :disabled="!isAdmin"
                />
              </UFormField>

              <UFormField
                name="isActive"
                label="Status"
                :help="deactivateBlocked
                  ? 'This is the only active Admin. Deactivating it would lock every admin account out, with no one left to switch it back on.'
                  : undefined"
                class="col-span-2"
              >
                <USwitch
                  v-model="form.isActive"
                  label="User is active"
                  :disabled="deactivateBlocked"
                />
              </UFormField>
            </div>

            <div class="mt-5 flex items-center justify-end gap-2 border-t border-default pt-4">
              <UButton color="red" variant="ghost" icon="basil:cancel-outline" label="Cancel" class="cancel-hover" @click="modalOpen = false" />
              <UButton type="submit" class="record-save-hover" :loading="saving" :label="editing ? 'Save changes' : 'Create user'">
                <template v-if="editing" #leading><SaveIcon /></template>
                <template v-else #leading><UserPlusIcon /></template>
              </UButton>
            </div>
          </UForm>
        </template>
      </UModal>

      <!-- DELETE USER -->
      <UModal
        v-model:open="showDelete"
        :ui="{ content: 'sm:max-w-md', body: 'p-0', footer: 'p-0 border-t border-default/70' }"
      >
        <template #content>
          <div class="overflow-hidden rounded-xl">
            <div class="relative overflow-hidden px-6 pb-5 pt-6">
              <div
                aria-hidden="true"
                class="pointer-events-none absolute -right-16 -top-24 size-48 rounded-full bg-error/20 blur-3xl"
              />
              <div class="relative flex items-start gap-4">
                <span class="grid size-11 shrink-0 place-items-center rounded-full bg-error/10 ring-1 ring-inset ring-error/25 dark:bg-error/15">
                  <UIcon name="i-lucide-user-x" class="size-5 text-error" />
                </span>
                <div class="min-w-0 flex-1">
                  <h2 class="text-base font-semibold text-default">Delete this user?</h2>
                  <p class="mt-1 text-sm text-muted">
                    The account will be removed and can no longer sign in. This cannot be undone.
                  </p>
                </div>
              </div>

              <dl
                v-if="deleteTarget"
                class="relative mt-5 grid grid-cols-[7.5rem_1fr] items-baseline gap-x-5 gap-y-3 rounded-xl bg-elevated/60 px-5 py-4 ring-1 ring-inset ring-default"
              >
                <dt class="text-xs font-medium uppercase tracking-wide text-dimmed">Username</dt>
                <dd :title="deleteTarget.username" class="line-clamp-2 break-words text-sm font-medium text-default">
                  {{ deleteTarget.username }}
                </dd>

                <dt class="text-xs font-medium uppercase tracking-wide text-dimmed">Full Name</dt>
                <dd :title="deleteTarget.fullName" class="line-clamp-2 break-words text-sm font-medium text-default">
                  {{ deleteTarget.fullName || '—' }}
                </dd>

                <dt class="text-xs font-medium uppercase tracking-wide text-dimmed">Role</dt>
                <dd class="flex flex-wrap gap-1">
                  <UBadge v-for="r in deleteTarget.roles" :key="r.id" color="neutral" variant="soft" size="sm">
                    {{ r.name }}
                  </UBadge>
                  <span v-if="!deleteTarget.roles.length" class="text-sm text-default">—</span>
                </dd>
              </dl>
            </div>

            <div class="flex items-center justify-end gap-2 bg-elevated/40 px-6 py-4">
              <UButton label="Cancel" color="neutral" variant="ghost" :disabled="deleting" @click="showDelete = false" />
              <UButton label="Delete user" class="record-delete-hover trash-bin-hover" color="error" :loading="deleting" @click="confirmDelete">
                <template #leading>
                  <TrashBinIcon class="size-5" data-slot="leadingIcon" />
                </template>
              </UButton>
            </div>
          </div>
        </template>
      </UModal>

      <!-- PERMISSIONS (Iteration 5) - page-permission matrix. Two checkboxes per page: View
           (row existence in UserPermissions) and Edit (the CanWrite flag). Checking Edit
           auto-ticks View, unchecking View unticks Edit, so the two can never disagree - the
           API model has no way to store a write without its base view row anyway. Admin-role
           targets are read-only: their access is implicit and lives outside the table. -->
      <UModal
        v-model:open="permOpen"
        :ui="{ content: 'sm:max-w-2xl perm-modal-shell', body: 'p-0', footer: 'p-0 border-t border-default/70' }"
      >
        <template #content>
          <div class="perm-modal overflow-hidden rounded-xl">
            <!-- Header: badge + title + live stats. English only. -->
            <div class="relative overflow-hidden px-6 pb-4 pt-6">
              <div
                aria-hidden="true"
                class="pointer-events-none absolute -right-16 -top-24 size-48 rounded-full bg-primary/15 blur-3xl"
              />
              <div class="relative flex items-start gap-4">
                <span class="grid size-11 shrink-0 place-items-center rounded-full bg-primary/10 ring-1 ring-inset ring-primary/25">
                  <UIcon name="i-lucide-shield-check" class="size-5 text-primary" />
                </span>
                <div class="min-w-0 flex-1">
                  <div class="flex items-center justify-between gap-3">
                    <h2 class="text-base font-semibold text-default">Page permissions</h2>
                    <span
                      v-if="!permTargetIsAdmin"
                      class="perm-stat shrink-0 rounded-full bg-elevated px-2.5 py-0.5 text-[11px] font-medium tabular-nums text-muted"
                    >
                      {{ permViewCount }}/{{ PERMISSION_LABELS.length }} · {{ permWriteCount }} editable
                    </span>
                  </div>
                  <p class="mt-1 text-sm text-muted">
                    {{ permTargetIsAdmin
                      ? 'Admins have implicit full access and are not managed through this matrix.'
                      : 'View opens the page, Edit allows changes. Dashboard data stays visible to every signed-in user.' }}
                  </p>
                </div>
              </div>

              <!-- Live access meter: fraction of pages this user can see, animates on every toggle. -->
              <div v-if="!permTargetIsAdmin" class="relative mt-4">
                <div class="h-1 w-full overflow-hidden rounded-full bg-elevated">
                  <div
                    class="perm-meter h-full rounded-full bg-primary transition-all duration-300 ease-out"
                    :style="{ width: `${(permViewCount / PERMISSION_LABELS.length) * 100}%` }"
                  />
                </div>
              </div>

              <p v-if="permError" class="relative mt-4 rounded-md bg-error/10 px-3 py-2 text-sm text-error">
                {{ permError }}
              </p>
            </div>

            <!-- Admin target: implicit full access, nothing to edit. -->
            <div v-if="permTargetIsAdmin" class="relative px-6 pb-6">
              <div class="perm-cell flex items-center gap-3 rounded-xl bg-elevated/60 px-5 py-4">
                <span class="grid size-8 shrink-0 place-items-center rounded-full bg-primary/10">
                  <svg viewBox="0 0 24 24" width="14" height="14" fill="none" stroke="currentColor" stroke-width="2.5" stroke-linecap="round" stroke-linejoin="round" aria-hidden="true"><path d="M20 6 9 17l-5-5" /></svg>
                </span>
                <div class="min-w-0">
                  <p class="text-sm font-medium text-default">{{ permUser?.username }} · Full access</p>
                  <p class="mt-0.5 text-xs text-muted">Every page, every write — granted by the Admin role itself.</p>
                </div>
              </div>
            </div>

            <!-- Matrix: sectioned 2-column grid, staggered entrance, no scroll. -->
            <div v-else class="relative px-6">
              <div v-for="sec in PERM_SECTIONS" :key="sec.title" class="perm-section mb-3 last:mb-0">
                <div class="perm-section-head mb-1 flex items-center gap-2">
                  <span class="text-[10px] font-semibold uppercase tracking-widest text-muted">{{ sec.title }}</span>
                  <span class="h-px flex-1 bg-default/10" />
                </div>
                <div class="grid grid-cols-2 gap-1.5">
                <div
                  v-for="({ key, label }, idx) in sec.cells"
                  :key="key"
                  class="perm-cell flex flex-col gap-1 rounded-lg border border-transparent bg-elevated/60 px-3 py-2 transition-colors duration-150"
                  :class="{
                    'perm-cell-write': permDraft[key]?.write,
                    'col-span-2': sec.oddTail && idx === sec.cells.length - 1
                  }"
                  :style="{ animationDelay: `${(sec.offset + idx) * 26}ms` }"
                >
                  <span class="w-full text-xs font-medium text-default">{{ label }}</span>
                  <div class="flex items-center gap-1">
                    <label
                      class="perm-chip"
                      :class="{ 'perm-chip-on': permDraft[key]?.view }"
                      :title="`View ${label}`"
                    >
                      <input
                        type="checkbox"
                        class="sr-only"
                        :checked="permDraft[key]?.view"
                        @change="permDraft[key]!.view = ($event.target as HTMLInputElement).checked; onViewToggle(key)"
                      />
                      <svg
                        v-if="permDraft[key]?.view"
                        :key="`v-${key}`"
                        class="perm-chip-check"
                        viewBox="0 0 24 24"
                        width="10"
                        height="10"
                        fill="none"
                        stroke="currentColor"
                        stroke-width="3"
                        stroke-linecap="round"
                        stroke-linejoin="round"
                        aria-hidden="true"
                      ><path d="M20 6 9 17l-5-5" /></svg>
                      View
                    </label>
                    <label
                      class="perm-chip perm-chip-edit"
                      :class="{ 'perm-chip-on': permDraft[key]?.write }"
                      :title="`Edit ${label}`"
                    >
                      <input
                        type="checkbox"
                        class="sr-only"
                        :checked="permDraft[key]?.write"
                        @change="permDraft[key]!.write = ($event.target as HTMLInputElement).checked; onWriteToggle(key)"
                      />
                      <svg
                        v-if="permDraft[key]?.write"
                        :key="`w-${key}`"
                        class="perm-chip-check"
                        viewBox="0 0 24 24"
                        width="10"
                        height="10"
                        fill="none"
                        stroke="currentColor"
                        stroke-width="3"
                        stroke-linecap="round"
                        stroke-linejoin="round"
                        aria-hidden="true"
                      ><path d="M20 6 9 17l-5-5" /></svg>
                      Edit
                    </label>
                  </div>
                </div>
                </div>
              </div>
            </div>

            <!-- Footer: live summary left, actions right. -->
            <div class="relative mt-4 flex items-center justify-between gap-3 bg-elevated/40 px-6 py-4">
              <p v-if="!permTargetIsAdmin" class="text-xs tabular-nums text-muted">
                {{ permViewCount }} of {{ PERMISSION_LABELS.length }} pages · {{ permWriteCount }} editable
              </p>
              <span v-else />
              <div class="flex items-center gap-2">
                <UButton label="Cancel" color="neutral" variant="ghost" :disabled="permSaving" @click="permOpen = false" />
                <UButton
                  v-if="!permTargetIsAdmin"
                  label="Save permissions"
                  class="record-save-hover"
                  :loading="permSaving"
                  @click="savePermissions"
                >
                  <template #leading><SaveIcon /></template>
                </UButton>
              </div>
            </div>
          </div>
        </template>
      </UModal>
    </template>
  </UDashboardPanel>
</template>

<style scoped>
/* Sticky header: the table scrolls inside its own capped box, so the header has to be opaque
   or rows show through it. `bg-elevated` is a real token rather than a fixed colour, so it
   stays correct in both themes and against whatever accent is chosen. */
.users-sticky-head {
  backdrop-filter: saturate(140%) blur(6px);
}

/* Decorative outline only: persisted status, labels and semantic colors remain authoritative.
   Shared timing keeps every status outline in sync, as requested. */
.users-status { position: relative; }
.users-status::after {
  content: '';
  position: absolute;
  inset: 0;
  border: 1px solid currentColor;
  border-radius: inherit;
  pointer-events: none;
  opacity: 0;
  animation-delay: 0s;
  animation-duration: 2.8s;
  animation-timing-function: ease-out;
  animation-iteration-count: infinite;
}
.users-status[data-status='active']::after {
  animation-name: users-status-active;
}
.users-status[data-status='inactive']::after {
  animation-name: users-status-inactive;
}
@keyframes users-status-active {
  0%, 8% { transform: scale(1); opacity: 0; }
  15% { transform: scale(1); opacity: .4; }
  48%, 100% { transform: scale(1.16, 1.35); opacity: 0; }
}
@keyframes users-status-inactive {
  0%, 8%, 48%, 100% { opacity: 0; }
  15% { opacity: .35; }
}
@media (prefers-reduced-motion: reduce), print {
  .users-status::after { display: none; animation: none !important; }
}

.users-row {
  transition: background-color 140ms ease;
}

.users-row:hover {
  background-color: var(--ui-bg-accented);
}

@media (prefers-reduced-motion: reduce) {
  .users-row {
    transition: none !important;
  }
}

</style>

<!-- NON-SCOPED, and it has to be. UModal teleports to <body>, so a scoped rule
     (which compiles to .users-record-modal[data-v-xxx]) can never match the dialog content
     element - it does not carry this component's scope id. This is exactly why the CCTV
     dialog keeps its reveal CSS in a plain <style>. -->
<style>
/* ============================================================================================
   MOTION, matched deliberately to the CCTV Access register so both screens feel like one app.

   HIRO asked for the Add/Edit User dialog to animate like the CCTV New Record dialog, plus an
   animation on page load.

   Two things carried over from the CCTV implementation because they were measured there, not
   guessed:

   1. TRANSLATE + OPACITY ONLY, NEVER SCALE. The vendor centres this dialog with
      `left-1/2 top-1/2 -translate-x-1/2 -translate-y-1/2`, and Tailwind v4 emits those as the
      STANDALONE `translate` property (computed style is `translate: -50% -50%` with
      `transform: none`). Animating `transform` therefore COMPOSES with `translate` instead of
      overwriting it, so the dialog stays centred on every frame - the same trick that keeps the
      CCTV dialog from flying into the corner. Scaling is also avoided because it re-rasterises
      text, which is what caused the sidebar "ghost text" bug elsewhere in this app.

   2. THE SELECTOR CARRIES THREE COMPONENTS (specificity 0,3,0) so it beats the vendor utility
      `data-[state=open]:animate-[scale-in...]` at (0,2,0) WITHOUT disabling the vendor
      transition - disabling it would also cost its focus-trap timing.

   Position and fade run as TWO animations with different curves and different durations, the
   same split the CCTV dialog settled on: a single shared curve meant the content was still
   sliding after it had finished fading, which read as unsmooth. Both curves keep every y
   control point at or below 1, so the motion is monotonic - it settles rather than wobbling.
   ============================================================================================ */

@keyframes users-modal-reveal-pos {
  from { transform: translateY(14px); }
  to   { transform: translateY(0); }
}

@keyframes users-modal-reveal-fade {
  from { opacity: 0; }
  to   { opacity: 1; }
}

/* Exiting ACCELERATES away: cubic-bezier(0.4, 0, 1, 1) has a rising slope, so the dialog
   leaves decisively instead of lingering on screen. */
@keyframes users-modal-dismiss-pos {
  from { transform: translateY(0); }
  to   { transform: translateY(8px); }
}

@keyframes users-modal-dismiss-fade {
  from { opacity: 1; }
  to   { opacity: 0; }
}

.users-record-modal[data-slot='content'][data-state='open'] {
  animation:
    users-modal-reveal-pos 440ms cubic-bezier(0.3, 0, 0.2, 1) both,
    users-modal-reveal-fade 240ms cubic-bezier(0.4, 0, 0.2, 1) both;
}

.users-record-modal[data-slot='content'][data-state='closed'] {
  animation:
    users-modal-dismiss-pos 200ms cubic-bezier(0.4, 0, 1, 1) both,
    users-modal-dismiss-fade 160ms cubic-bezier(0.4, 0, 1, 1) both;
}

/* Fields arrive in reading order instead of the whole form arriving as one slab. `both` keeps
   each field at its from-state while it waits its turn, which is what makes the stagger read as
   a sequence rather than a flash. The per-field curve deliberately avoids an initial slope
   above ~1.2 - cubic-bezier(0.22, 1, 0.36, 1) starts at 1/0.22 = 4.5, so a field snapped 0.23
   of its opacity in a single frame when measured on the CCTV form. */
@keyframes users-field-reveal-pos {
  from { transform: translateY(8px); }
  to   { transform: translateY(0); }
}

@keyframes users-field-reveal-fade {
  from { opacity: 0; }
  to   { opacity: 1; }
}

.users-record-grid > * {
  animation:
    users-field-reveal-pos 320ms cubic-bezier(0.3, 0, 0.2, 1) both,
    users-field-reveal-fade 210ms cubic-bezier(0.4, 0, 0.35, 1) both;
}

/* Six children in the two-column grid: Username|Full Name, Password|Email, Role, Status. */
.users-record-grid > *:nth-child(1) { animation-delay: 0ms; }
.users-record-grid > *:nth-child(2) { animation-delay: 38ms; }
.users-record-grid > *:nth-child(3) { animation-delay: 76ms; }
.users-record-grid > *:nth-child(4) { animation-delay: 114ms; }
.users-record-grid > *:nth-child(5) { animation-delay: 150ms; }
.users-record-grid > *:nth-child(n + 6) { animation-delay: 182ms; }

/* ---- page load ----
   The sheet header and the table card settle into place one after the other, so arriving on
   the page has a beginning and an end rather than everything simply being there. Both blocks
   animate ONCE on mount - this is not tied to `loading`, so a background refresh (create,
   delete, edit) does not replay it and make the page twitch under the user's cursor. */
@keyframes users-page-enter-pos {
  from { transform: translateY(10px); }
  to   { transform: translateY(0); }
}

@keyframes users-page-enter-fade {
  from { opacity: 0; }
  to   { opacity: 1; }
}

.users-page-block {
  animation:
    users-page-enter-pos 380ms cubic-bezier(0.3, 0, 0.2, 1) both,
    users-page-enter-fade 260ms cubic-bezier(0.4, 0, 0.2, 1) both;
}

.users-page-block:nth-of-type(2) {
  animation-delay: 90ms;
}

/* ---- accent glow in the top-right corner ----
   Same recipe as the WelcomeBanner glow, which was measured against the reference template:
   it is NOT a CSS gradient, it is a plain circle of `bg-primary` with an enormous blur, so the
   "gradient" is nothing but the blur falloff.

   `bg-primary` is a SEMANTIC token, so the glow follows whichever accent the user picked in
   the sidebar Appearance menu - switching to violet retints it with no extra work. A hard-coded
   colour here would have gone stale the moment the accent changed.

   WHY A ::after rather than a real element:
    - UModal's #content slot is documented in this file's own history as the thing that stopped
      the form's @submit from ever reaching save(), so it is not a safe place to add markup.
    - the content element is already `overflow: hidden`, which is exactly the clipping needed to
      make the glow read as light bleeding in from the corner rather than a floating blob.

   `pointer-events: none` is essential: the orb is a circle sitting over the header, and without
   this it would swallow clicks on the close button. z-0 keeps it below the header and body,
   which were given `relative z-10` in the :ui prop.

   TUNED DOWN on HIRO's second pass ("make the radius smaller, dont make the color too strong"),
   from 380px / blur 90px / opacity 0.28 to what is below. The first pass read as a coloured wash
   over the top-right of the dialog rather than as a highlight: it reached far enough down to sit
   behind the Username and Password labels, and at 0.28 on the dark navy it was strong enough to
   tint those labels. Smaller circle, tighter blur, and roughly half the opacity keeps it in the
   corner where it belongs. */
.users-record-modal[data-slot='content']::after {
  content: '';
  position: absolute;
  top: -110px;
  right: -90px;
  width: 250px;
  height: 250px;
  border-radius: 9999px;
  background-color: var(--ui-primary);
  opacity: 0.14;
  filter: blur(60px);
  pointer-events: none;
  z-index: 0;
}

/* Light mode needs a lighter touch still: the same value that is barely perceptible on the dark
   navy surface turns into a visible stain on a near-white one. */
:root:not(.dark) .users-record-modal[data-slot='content']::after {
  opacity: 0.09;
}

/* No half-built animation may ever be captured, on paper or under the OS reduce-motion
   setting. This mirrors the rule already used by the CCTV dialog. */
@media (prefers-reduced-motion: reduce) {
  .users-record-modal[data-slot='content'][data-state],
  .users-record-grid > *,
  .users-page-block {
    animation: none !important;
    opacity: 1 !important;
    transform: none !important;
  }
}

/* ============================================================================================
   PAGE PERMISSIONS MODAL (redesign 2026-12-27, HIRO): 2-column chip matrix, no scrollbar.
   Plain <style> on purpose - UModal teleports its content to <body>, and this block is
   already the dialog's unscoped motion home. Prefix everything with perm- so nothing leaks.
   ============================================================================================ */

/* Staggered entrance for the matrix cells (and the admin full-access card). */
.perm-cell {
  opacity: 0;
  animation: perm-cell-in 300ms ease-out forwards;
}
@keyframes perm-cell-in {
  from { opacity: 0; transform: translateY(5px); }
  to { opacity: 1; transform: none; }
}

/* View / Edit chips replace the old native checkboxes: pill off, accent when granted. */
.perm-chip {
  display: inline-flex;
  align-items: center;
  gap: 0.25rem;
  cursor: pointer;
  user-select: none;
  border-radius: 9999px;
  border: 1px solid var(--ui-border);
  padding: 0.125rem 0.5rem;
  font-size: 11px;
  line-height: 1.35;
  color: var(--ui-text-muted);
  background: transparent;
  transition: background-color 160ms ease, border-color 160ms ease, color 160ms ease, transform 160ms ease;
}
.perm-chip:hover {
  border-color: var(--ui-primary);
  color: var(--ui-text);
  transform: translateY(-1px);
}
.perm-chip-on {
  border-color: color-mix(in oklab, var(--ui-primary) 45%, transparent);
  background: color-mix(in oklab, var(--ui-primary) 14%, transparent);
  color: var(--ui-primary);
}
.perm-chip-on:hover { color: var(--ui-primary); }

/* Edit chips go SOLID when granted - a page you can change reads stronger than one
   you can merely look at. Contrast color keeps the glyph legible on any accent. */
.perm-chip.perm-chip-edit.perm-chip-on {
  border-color: transparent;
  background: var(--ui-primary);
  color: var(--ui-text-inverted);
}
.perm-chip.perm-chip-edit.perm-chip-on:hover { color: var(--ui-text-inverted); }

/* The check glyph pops in when a chip flips on (re-created via :key, so the animation
   replays on every toggle and never lingers). */
.perm-chip-check {
  animation: perm-chip-pop 240ms cubic-bezier(0.34, 1.56, 0.64, 1);
}
@keyframes perm-chip-pop {
  from { opacity: 0; transform: scale(0.4); }
  to { opacity: 1; transform: scale(1); }
}

/* Live stat pill in the header counts with a small fade when the value changes. */
.perm-stat { transition: background-color 160ms ease; }

/* Section headers: quiet dividers that structure the 11 keys like the sidebar does. */
.perm-section-head span:first-child { letter-spacing: 0.08em; }

/* A cell whose key holds WRITE gets a hairline accent ring + slightly lifted surface,
   so "this user can edit here" is visible without reading every chip. */
.perm-cell:hover {
  border-color: color-mix(in oklab, var(--ui-primary) 30%, transparent);
  background: color-mix(in oklab, var(--ui-primary) 5%, var(--ui-bg-elevated));
}
.perm-cell-write {
  border-color: color-mix(in oklab, var(--ui-primary) 35%, transparent);
  background: color-mix(in oklab, var(--ui-primary) 7%, transparent);
}
.perm-cell-write:hover {
  background: color-mix(in oklab, var(--ui-primary) 11%, transparent);
}

/* Keyboard focus stays visible on the hidden-checkbox chips. */
.perm-chip:focus-within {
  outline: 2px solid var(--ui-primary);
  outline-offset: 2px;
}

@media (prefers-reduced-motion: reduce) {
  .perm-cell { animation: none; opacity: 1; }
  .perm-chip, .perm-chip:hover { transition: none; transform: none; }
  .perm-chip-check { animation: none; }
}
</style>
