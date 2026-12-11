// Rasterize the Lucide SVGs in this folder onto the existing UI PNGs.
// Most icons are a white stroke on transparent, so the button color tints them.
// The bell and book are filled gold, and the map pin is filled red. Those three
// are precolored, so their Image tint stays white.
//   node scripts/uikit/render_lucide.mjs
// Requires @resvg/resvg-js (npm install @resvg/resvg-js).
import { createRequire } from 'module'
import { writeFileSync, mkdirSync } from 'fs'
import { dirname, join } from 'path'
import { fileURLToPath } from 'url'

const require = createRequire(import.meta.url)
const { Resvg } = require(process.env.RESVG || '@resvg/resvg-js')

const here = dirname(fileURLToPath(import.meta.url))
const root = join(here, '../..')

const icons = {
  settings: '<path d="M9.671 4.136a2.34 2.34 0 0 1 4.659 0 2.34 2.34 0 0 0 3.319 1.915 2.34 2.34 0 0 1 2.33 4.033 2.34 2.34 0 0 0 0 3.831 2.34 2.34 0 0 1-2.33 4.033 2.34 2.34 0 0 0-3.319 1.915 2.34 2.34 0 0 1-4.659 0 2.34 2.34 0 0 0-3.32-1.915 2.34 2.34 0 0 1-2.33-4.033 2.34 2.34 0 0 0 0-3.831A2.34 2.34 0 0 1 6.35 6.051a2.34 2.34 0 0 0 3.319-1.915"/><circle cx="12" cy="12" r="3"/>',
  house: '<path d="M15 21v-8a1 1 0 0 0-1-1h-4a1 1 0 0 0-1 1v8"/><path d="M3 10a2 2 0 0 1 .709-1.528l7-6a2 2 0 0 1 2.582 0l7 6A2 2 0 0 1 21 10v9a2 2 0 0 1-2 2H5a2 2 0 0 1-2-2z"/>',
  play: '<path d="M5 5a2 2 0 0 1 3.008-1.728l11.997 6.998a2 2 0 0 1 .003 3.458l-12 7A2 2 0 0 1 5 19z"/>',
  x: '<path d="M18 6 6 18"/><path d="m6 6 12 12"/>',
  bell: '<path d="M10.268 21a2 2 0 0 0 3.464 0"/><path d="M3.262 15.326A1 1 0 0 0 4 17h16a1 1 0 0 0 .74-1.673C19.41 13.956 18 12.499 18 8A6 6 0 0 0 6 8c0 4.499-1.411 5.956-2.738 7.326"/>',
  book: '<path d="M4 19.5v-15A2.5 2.5 0 0 1 6.5 2H19a1 1 0 0 1 1 1v18a1 1 0 0 1-1 1H6.5a1 1 0 0 1 0-5H20"/>',
  'map-pin': '<path d="M20 10c0 4.993-5.539 10.193-7.399 11.799a1 1 0 0 1-1.202 0C9.539 20.193 4 14.993 4 10a8 8 0 0 1 16 0"/><circle cx="12" cy="10" r="3"/>',
  'chevron-left': '<path d="m15 18-6-6 6-6"/>',
  'chevron-right': '<path d="m9 18 6-6-6-6"/>',
  'chevron-down': '<path d="m6 9 6 6 6-6"/>',
  image: '<rect width="18" height="18" x="3" y="3" rx="2" ry="2"/><circle cx="9" cy="9" r="2"/><path d="m21 15-3.086-3.086a2 2 0 0 0-2.828 0L6 21"/>',
  'log-out': '<path d="m16 17 5-5-5-5"/><path d="M21 12H9"/><path d="M9 21H5a2 2 0 0 1-2-2V5a2 2 0 0 1 2-2h4"/>',
  droplet: '<path d="M12 22a7 7 0 0 0 7-7c0-2-1-3.9-3-5.5s-3.5-4-4-6.5c-.5 2.5-2 4.9-4 6.5C6 11.1 5 13 5 15a7 7 0 0 0 7 7z"/>',
  'rotate-ccw-clock': '<path d="M3 12a9 9 0 1 0 9-9 9.75 9.75 0 0 0-6.74 2.74L3 8"/><path d="M3 3v5h5"/><path d="M12 7v5l4 2"/>',
  'scroll-text': '<path d="M15 12h-5"/><path d="M15 8h-5"/><path d="M19 17V5a2 2 0 0 0-2-2H4"/><path d="M8 21h12a2 2 0 0 0 2-2v-1a1 1 0 0 0-1-1H11a1 1 0 0 0-1 1v1a2 2 0 1 1-4 0V5a2 2 0 1 0-4 0v2a1 1 0 0 0 1 1h3"/>',
  info: '<circle cx="12" cy="12" r="10"/><path d="M12 16v-4"/><path d="M12 8h.01"/>',
}

const ui = 'Assets/_/UI/'
const targets = {
  settings: [[ui + 'Sprites/Icons/Gear.png', 256, 256], [ui + 'Sprites/Icons/GearLarge.png', 512, 512]],
  house: [[ui + 'Sprites/Icons/House.png', 256, 256]],
  play: [[ui + 'Sprites/Icons/PlayArrow.png', 512, 512]],
  x: [[ui + 'Sprites/Icons/Cross.png', 128, 128]],
  bell: [[ui + 'Sprites/Icons/BellGold.png', 256, 256]],
  book: [[ui + 'Sprites/Icons/BookGold.png', 256, 256]],
  'map-pin': [[ui + 'Sprites/Icons/LocationPin.png', 256, 256], [ui + 'Sprites/Icons/LevelMarker.png', 155, 198]],
  'chevron-left': [[ui + 'Sprites/Icons/ChevronLeft.png', 512, 512]],
  'chevron-right': [[ui + 'Sprites/Icons/ChevronRight.png', 512, 512]],
  'chevron-down': [[ui + 'Sprites/Icons/ChevronDown.png', 256, 256]],
  image: [[ui + 'Sprites/Icons/Placeholder.png', 256, 256]],
  'log-out': [[ui + 'Sprites/Icons/LogOut.png', 256, 256]],
  droplet: [[ui + 'Sprites/Icons/Droplet.png', 256, 256]],
  'rotate-ccw-clock': [[ui + 'Sprites/Icons/ResetClock.png', 256, 256]],
  'scroll-text': [[ui + 'Sprites/Icons/QuestScroll.png', 256, 256]],
  info: [[ui + 'Sprites/Icons/InfoBadge.png', 256, 256]],
}

const filled = {
  bell: { fill: '#F0C14B', stroke: '#C4922A' },
  book: { fill: '#E8B23C', stroke: '#C4922A' },
}

function svgFor(name, w, h) {
  const pad = 4
  const vbW = 24 + pad * 2
  const vbH = vbW * (h / w)
  const x = -pad
  const y = -((vbH - 24) / 2)
  const open = `<svg xmlns="http://www.w3.org/2000/svg" width="${w}" height="${h}" viewBox="${x} ${y} ${vbW} ${vbH}" stroke-width="2" stroke-linecap="round" stroke-linejoin="round"`
  if (name === 'map-pin' && w === h) {
    return `${open} fill="#E53935" stroke="#C62828"><path d="M20 10c0 4.993-5.539 10.193-7.399 11.799a1 1 0 0 1-1.202 0C9.539 20.193 4 14.993 4 10a8 8 0 0 1 16 0"/><circle cx="12" cy="10" r="3" fill="#FFF6F4"/></svg>`
  }
  const paint = filled[name]
  if (paint) return `${open} fill="${paint.fill}" stroke="${paint.stroke}">${icons[name]}</svg>`
  return `${open} fill="none" stroke="#ffffff">${icons[name]}</svg>`
}

mkdirSync(join(here, 'lucide'), { recursive: true })
for (const [name, body] of Object.entries(icons)) {
  const src = `<svg xmlns="http://www.w3.org/2000/svg" width="24" height="24" viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="2" stroke-linecap="round" stroke-linejoin="round">${body}</svg>\n`
  writeFileSync(join(here, 'lucide', name + '.svg'), src)
  for (const [rel, w, h] of targets[name]) {
    const png = new Resvg(svgFor(name, w, h), { background: 'rgba(0,0,0,0)' }).render().asPng()
    writeFileSync(join(root, rel), png)
    console.log(rel, w + 'x' + h)
  }
}
