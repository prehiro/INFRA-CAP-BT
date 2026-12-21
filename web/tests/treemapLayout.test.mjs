import test from 'node:test'
import assert from 'node:assert/strict'
import { layoutTreemap } from '../app/utils/treemapLayout.ts'

// The dashboard's real Model Treemap data (descending) and the two box sizes it is measured at:
// 403.5x276 on a 1920x1080 screen and 250.7x211 on the office 1366x768 laptop.
const MODELS = [100, 85, 84, 80, 79, 18, 6, 4, 3, 1]
const G11 = 6 // index of the 6-unit G11 model

const aspect = r => Math.max(r.w / r.h, r.h / r.w)

function assertValidLayout(rects, width, height) {
  let area = 0
  for (const [i, r] of rects.entries()) {
    assert.ok(r.w >= -1e-6 && r.h >= -1e-6, `rect ${i} has negative size`)
    assert.ok(r.x >= -1e-6 && r.y >= -1e-6, `rect ${i} starts outside the box`)
    assert.ok(r.x + r.w <= width + 1e-6 && r.y + r.h <= height + 1e-6, `rect ${i} overflows the box`)
    area += r.w * r.h
    for (const [j, o] of rects.entries()) {
      if (j <= i) continue
      const overlapX = Math.min(r.x + r.w, o.x + o.w) - Math.max(r.x, o.x)
      const overlapY = Math.min(r.y + r.h, o.y + o.h) - Math.max(r.y, o.y)
      const overlap = Math.max(overlapX, 0) * Math.max(overlapY, 0)
      assert.ok(overlap < 1e-6, `rects ${i} and ${j} overlap by ${overlap}px2`)
    }
  }
  assert.ok(Math.abs(area - width * height) < 1e-3, `area ${area} != box ${width * height}`)
}

test('minimax layout keeps the G11 tile a normal rectangle at desktop and laptop sizes', () => {
  for (const [w, h] of [[403.5, 276], [250.7, 211], [236, 211], [236, 173], [428, 211]]) {
    const rects = layoutTreemap(MODELS, w, h)
    assert.equal(rects.length, MODELS.length)
    assertValidLayout(rects, w, h)
    const g11 = rects[G11]
    // Squarify gave G11 a 2:1 flanking column at 250.7x211 (18.5x37.3) and 29.8x48.7 at 403.5x276;
    // the optimal partition gives it an ordinary cell whose shape matches its neighbours.
    assert.ok(aspect(g11) <= 1.5, `G11 aspect ${aspect(g11).toFixed(2)} at ${w}x${h}`)
  }
})

test('minimax layout never does worse than the greedy squarify on the worst aspect ratio', () => {
  // Squarify's worst aspects on this data were 2.45 at 403.5x276 and 3.02 at 250.7x211.
  assert.ok(Math.max(...layoutTreemap(MODELS, 403.5, 276).map(aspect)) <= 2.14)
  assert.ok(Math.max(...layoutTreemap(MODELS, 250.7, 211).map(aspect)) <= 2.18)
  assert.ok(Math.max(...layoutTreemap(MODELS, 236, 211).map(aspect)) <= 2.18)
})

test('every tile keeps its area proportional to its value', () => {
  const w = 403.5, h = 276
  const total = MODELS.reduce((n, v) => n + v, 0)
  const rects = layoutTreemap(MODELS, w, h)
  MODELS.forEach((v, i) => {
    const expected = (v / total) * w * h
    assert.ok(Math.abs(rects[i].w * rects[i].h - expected) < 1e-3, `tile ${i} area drifted`)
  })
})

test('longer lists use the squarify fallback and still fill the box', () => {
  const values = Array.from({ length: 16 }, (_, i) => 80 - i * 4).concat([3, 2, 1])
  const w = 403.5, h = 276
  const rects = layoutTreemap(values, w, h)
  assert.equal(rects.length, values.length)
  assertValidLayout(rects, w, h)
})

test('degenerate input is handled without NaN rects', () => {
  assert.deepEqual(layoutTreemap([], 400, 200), [])
  assert.deepEqual(layoutTreemap([5, 2], 0, 200), [{ x: 0, y: 0, w: 0, h: 0 }, { x: 0, y: 0, w: 0, h: 0 }])
  assert.deepEqual(layoutTreemap([0, 0], 400, 200), [{ x: 0, y: 0, w: 0, h: 0 }, { x: 0, y: 0, w: 0, h: 0 }])
  const single = layoutTreemap([7], 400, 200)
  assert.deepEqual(single, [{ x: 0, y: 0, w: 400, h: 200 }])
  const withZero = layoutTreemap([10, 0, 5], 300, 150)
  assert.equal(withZero.length, 3)
  assert.ok(Number.isFinite(withZero[0].w) && Number.isFinite(withZero[2].w))
  assert.deepEqual(withZero[1], { x: 0, y: 0, w: 0, h: 0 })
  assert.ok(Math.abs(withZero[0].w * withZero[0].h - 300 * 150 * (10 / 15)) < 1e-3)
  for (const r of withZero) for (const k of ['x', 'y', 'w', 'h']) assert.ok(Number.isFinite(r[k]))
})
