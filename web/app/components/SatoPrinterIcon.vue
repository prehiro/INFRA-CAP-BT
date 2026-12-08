<template>
  <!-- SATO printer header glyph - a label printer with paper feeding in and a printed label coming
       out, drawn in the same stroke family as the other Device Ledger title icons (UpsIcon). The
       page passes `pc-add-tilt` so the whole mark shares the register pages' tilt animation. -->
  <svg class="sato-glyph" viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="1.5" stroke-linecap="round" stroke-linejoin="round" aria-hidden="true" focusable="false">
    <path class="sato-glyph-paper" d="M7 3.5h10V8H7z" />
    <rect class="sato-glyph-body" x="3" y="8" width="18" height="9" rx="2" />
    <path class="sato-glyph-label" d="M8 13.5h8V20H8z" />
    <path class="sato-glyph-print" d="M10.25 16h3.5" />
    <path class="sato-glyph-print sato-glyph-print-2" d="M10.25 18.25h3.5" />
  </svg>
</template>

<style scoped>
.sato-glyph { width: 100%; height: 100%; }

/* Print lines: the two printed strokes fade in turn, the way lines appear on a fresh label.
   Opacity only - no layout, no transform - so it cannot shift the title row. */
.sato-glyph-print { opacity: 0.85; animation: sato-print 3.2s ease-in-out infinite; }
.sato-glyph-print-2 { animation-delay: 0.8s; }

@keyframes sato-print {
  0%, 100% { opacity: 0.35; }
  50% { opacity: 1; }
}

@media (prefers-reduced-motion: reduce) {
  .sato-glyph-print { animation: none; opacity: 0.85; }
}
</style>
