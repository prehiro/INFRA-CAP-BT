/**
 * Maps a Device Ledger chassis value to its tag class (styles in assets/css/main.css).
 *
 * Only the three registered chassis types get a coloured tag; anything else (empty, the legacy
 * "0") returns '' so the cell keeps rendering plain text exactly as before.
 */
export function chassisTagClass(value: unknown): string {
  const key = String(value ?? '').trim().toLowerCase()
  if (key === 'desktop') return 'chassis-tag chassis-tag--desktop'
  if (key === 'notebook') return 'chassis-tag chassis-tag--notebook'
  if (key === 'tablet') return 'chassis-tag chassis-tag--tablet'
  return ''
}
