/**
 * Treemap layout for the dashboard's Model Treemap card.
 *
 * Input: ONE value per item, in DESCENDING order (the caller sorts), plus the pixel size of the
 * box. Output: one pixel rect per value in the same order (empty array for unusable input).
 *
 * WHY NOT JUST SQUARIFY
 * The greedy squarify (Bruls et al.) only looks at the current strip: it ends up with a tall,
 * narrow leftover column whenever the tail of the list cannot be grouped profitably. With the
 * dashboard's models in a 403.5x276 box it put the 6-unit G11 tile alone in a 29.8x48.7 column
 * beside two stacked rows - one box visibly out of line with its neighbours - and at the
 * 1366x768 office size (250.7x211 box) the same tile came out 18.5x37.3, a 2:1 sliver.
 *
 * So for the normal case the layout is an EXACT minimax guillotine partition (dynamic programming
 * over contiguous runs): for every sub-rectangle it tries a full-width row or a full-height column
 * of any length and keeps the split whose worst aspect ratio - in that strip AND anywhere in the
 * remainder - is smallest. Same data, same boxes: worst aspect 2.45 -> 2.13 at 403.5x276 and
 * 3.02 -> 2.17 at 250.7x211, and the G11 tile becomes a normal landscape cell (42.6x34.1 /
 * 31.6x21.8) instead of a flanking column. It also keeps the invariant squarify relies on: the
 * cells fill the box exactly with no overlaps.
 *
 * The DP's state count grows quickly with the number of items (measured: ~6.6k states for 10
 * items, 36k for 12, 144k for 14, 754k for 16), and the card re-runs the layout on every resize
 * observer tick, so above OPTIMAL_MAX_ITEMS the greedy squarify is used instead - same visuals as
 * before this change for lists that long.
 */
export type TreemapRect = { x: number, y: number, w: number, h: number }

/** Items above this count fall back to greedy squarify (see header). */
const OPTIMAL_MAX_ITEMS = 12
const EPS = 1e-9

/** Aspect ratio of the worst-shaped cell in a row laid along `side`. 1 is a perfect square. */
function worstRatio(row: number[], side: number): number {
  const sum = row.reduce((n, a) => n + a, 0)
  const thickness = sum / side
  return row.reduce((worst, area) => {
    const aspect = Math.max((thickness * thickness) / area, area / (thickness * thickness))
    return Math.max(worst, aspect)
  }, 0)
}

/** Greedy squarify (fallback for long lists). `areas` are px² in descending order. */
function squarify(areas: number[], width: number, height: number): TreemapRect[] {
  const out: TreemapRect[] = []
  let x = 0
  let y = 0
  let w = width
  let h = height
  let i = 0

  while (i < areas.length) {
    const side = Math.min(w, h)
    const row: number[] = []
    let sum = 0
    let best = Number.POSITIVE_INFINITY
    let j = i

    while (j < areas.length) {
      const area = areas[j]!
      const score = worstRatio([...row, area], side)
      // Stop before the ratio gets worse than the row we already have.
      if (row.length && score > best) break
      row.push(area)
      sum += area
      best = score
      j++
    }

    if (w >= h) {
      // Shorter side is vertical: a full-height strip on the left, cells stacked top to bottom.
      const thickness = sum / h
      let cy = y
      for (const area of row) {
        const cell = area / thickness
        out.push({ x, y: cy, w: thickness, h: cell })
        cy += cell
      }
      x += thickness
      w -= thickness
    }
    else {
      // Shorter side is horizontal: a full-width strip on top, cells side by side.
      const thickness = sum / w
      let cx = x
      for (const area of row) {
        const cell = area / thickness
        out.push({ x: cx, y, w: cell, h: thickness })
        cx += cell
      }
      y += thickness
      h -= thickness
    }
    i = j
  }

  return out
}

/**
 * Exact minimax guillotine partition. Every sub-rectangle is split either into a full-width row and
 * the remainder below, or a full-height column and the remainder to the right, at any boundary in
 * the (already descending) run. Ties keep the first candidate (a horizontal split).
 */
function optimal(areas: number[], width: number, height: number): TreemapRect[] {
  type Split = { horizontal: boolean, end: number, thickness: number }
  type Solution = { worst: number, split: Split | null }

  const memo = new Map<string, Solution>()
  const cacheKey = (i: number, j: number, w: number, h: number) => `${i}|${j}|${w.toFixed(3)}|${h.toFixed(3)}`

  const solve = (i: number, j: number, w: number, h: number): Solution => {
    // One item left: it fills the whole sub-rectangle, so its own shape is the box's shape.
    if (j - i === 1) return { worst: Math.max(w / h, h / w), split: null }
    const key = cacheKey(i, j, w, h)
    const hit = memo.get(key)
    if (hit) return hit

    let best: Solution = { worst: Number.POSITIVE_INFINITY, split: null }

    // Horizontal split: items i..end-1 share a full-width strip (side by side), the rest goes below.
    let sum = 0
    for (let end = i + 1; end < j; end++) {
      sum += areas[end - 1]!
      const thickness = sum / w
      if (thickness > h + EPS) break
      let stripWorst = 0
      for (let t = i; t < end; t++) {
        const cell = areas[t]! / thickness
        stripWorst = Math.max(stripWorst, cell / thickness, thickness / cell)
      }
      const rest = solve(end, j, w, h - thickness)
      const worst = Math.max(stripWorst, rest.worst)
      if (worst < best.worst - EPS) best = { worst, split: { horizontal: true, end, thickness } }
    }

    // Vertical split: items i..end-1 share a full-height strip (stacked), the rest goes to the right.
    sum = 0
    for (let end = i + 1; end < j; end++) {
      sum += areas[end - 1]!
      const thickness = sum / h
      if (thickness > w + EPS) break
      let stripWorst = 0
      for (let t = i; t < end; t++) {
        const cell = areas[t]! / thickness
        stripWorst = Math.max(stripWorst, cell / thickness, thickness / cell)
      }
      const rest = solve(end, j, w - thickness, h)
      const worst = Math.max(stripWorst, rest.worst)
      if (worst < best.worst - EPS) best = { worst, split: { horizontal: false, end, thickness } }
    }

    memo.set(key, best)
    return best
  }

  const out: TreemapRect[] = []
  const place = (i: number, j: number, x: number, y: number, w: number, h: number): void => {
    if (j - i === 1) {
      out[i] = { x, y, w, h }
      return
    }
    const split = solve(i, j, w, h).split!
    if (split.horizontal) {
      let cx = x
      for (let t = i; t < split.end; t++) {
        const cell = areas[t]! / split.thickness
        out[t] = { x: cx, y, w: cell, h: split.thickness }
        cx += cell
      }
      place(split.end, j, x, y + split.thickness, w, h - split.thickness)
    }
    else {
      let cy = y
      for (let t = i; t < split.end; t++) {
        const cell = areas[t]! / split.thickness
        out[t] = { x, y: cy, w: split.thickness, h: cell }
        cy += cell
      }
      place(split.end, j, x + split.thickness, y, w - split.thickness, h)
    }
  }

  place(0, areas.length, 0, 0, width, height)
  return out
}

/**
 * Lays `values` (descending) out in a `width` x `height` pixel box.
 * Non-positive values get a zero-size rect so callers can keep one rect per item.
 */
export function layoutTreemap(values: number[], width: number, height: number): TreemapRect[] {
  const zero = (): TreemapRect => ({ x: 0, y: 0, w: 0, h: 0 })
  if (!values.length) return []
  if (!(width > 0) || !(height > 0)) return values.map(zero)

  const total = values.reduce((n, v) => n + (v > 0 ? v : 0), 0)
  if (total <= 0) return values.map(zero)

  const unit = (width * height) / total
  const indexes = values.map((v, i) => i).filter(i => values[i]! > 0)
  const areas = indexes.map(i => values[i]! * unit)
  const rects = areas.length > OPTIMAL_MAX_ITEMS
    ? squarify(areas, width, height)
    : optimal(areas, width, height)

  const out = values.map(zero)
  indexes.forEach((itemIndex, k) => { out[itemIndex] = rects[k]! })
  return out
}
