// Redraw the game's own icons in Assets/_/Art/Sprites (resource icons, round buttons, a few marks) from Lucide
// glyphs (ISC, see lucide/LICENSE) and plain shapes, at the old sizes, so the sprite .meta files (GUIDs, slicing)
// stay valid.
//   node scripts/uikit/render_art_icons.mjs
// Requires @resvg/resvg-js (npm install @resvg/resvg-js, or set RESVG to its path).
import { createRequire } from 'module'
import { writeFileSync } from 'fs'
import { dirname, join } from 'path'
import { fileURLToPath } from 'url'

const require = createRequire(import.meta.url)
const { Resvg } = require(process.env.RESVG || '@resvg/resvg-js')
const here = dirname(fileURLToPath(import.meta.url))
const root = join(here, '../..')
const art = join(root, 'Assets/_/Art/Sprites')
const font = join(root, 'Assets/_/Fonts/Roboto/RobotoFlex-Regular.ttf')

const navy = '#29384B'
const paper = '#F9F9F9'

// Lucide paths (24x24 grid).
const glyph = {
  house: '<path d="M15 21v-8a1 1 0 0 0-1-1h-4a1 1 0 0 0-1 1v8"/><path d="M3 10a2 2 0 0 1 .709-1.528l7-6a2 2 0 0 1 2.582 0l7 6A2 2 0 0 1 21 10v9a2 2 0 0 1-2 2H5a2 2 0 0 1-2-2z"/>',
  building: '<path d="M10 12h4"/><path d="M10 8h4"/><path d="M14 21v-3a2 2 0 0 0-4 0v3"/><path d="M6 10H4a2 2 0 0 0-2 2v7a2 2 0 0 0 2 2h16a2 2 0 0 0 2-2V9a2 2 0 0 0-2-2h-2"/><path d="M6 21V5a2 2 0 0 1 2-2h8a2 2 0 0 1 2 2v16"/>',
  dollar: '<line x1="12" x2="12" y1="2" y2="22"/><path d="M17 5H9.5a3.5 3.5 0 0 0 0 7h5a3.5 3.5 0 0 1 0 7H6"/>',
  bulb: '<path d="M15 14c.2-1 .7-1.7 1.5-2.5 1-.9 1.5-2.2 1.5-3.5A6 6 0 0 0 6 8c0 1 .2 2.2 1.5 3.5.7.7 1.3 1.5 1.5 2.5"/><path d="M9 18h6"/><path d="M10 22h4"/>',
  cloud: '<path d="M17.5 19H9a7 7 0 1 1 6.71-9h1.79a4.5 4.5 0 1 1 0 9Z"/>',
  help: '<path d="M9.09 9a3 3 0 0 1 5.83 1c0 2-3 3-3 3"/><path d="M12 17h.01"/>',
  arrow: '<path d="M5 12h14"/><path d="m12 5 7 7-7 7"/>',
  volume: '<path d="M11 4.702a.705.705 0 0 0-1.203-.498L6.413 7.587A1.4 1.4 0 0 1 5.416 8H3a1 1 0 0 0-1 1v6a1 1 0 0 0 1 1h2.416a1.4 1.4 0 0 1 .997.413l3.383 3.384A.705.705 0 0 0 11 19.298z" fill="currentColor"/><path d="M16 9a5 5 0 0 1 0 6"/><path d="M19.364 18.364a9 9 0 0 0 0-12.728"/>',
  files: '<path d="M15 2h-4a2 2 0 0 0-2 2v11a2 2 0 0 0 2 2h8a2 2 0 0 0 2-2V8"/><path d="M16.706 2.706A2.4 2.4 0 0 0 15 2v5a1 1 0 0 0 1 1h5a2.4 2.4 0 0 0-.706-1.706z"/><path d="M5 7a2 2 0 0 0-2 2v11a2 2 0 0 0 2 2h8a2 2 0 0 0 1.732-1"/>',
  coin: '<circle cx="12" cy="12" r="10"/><path d="M16 8h-6a2 2 0 1 0 0 4h4a2 2 0 1 1 0 4H8"/><path d="M12 18V6"/>',
  ban: '<circle cx="12" cy="12" r="10"/><path d="M4.929 4.929 19.07 19.071"/>',
}

// Our own additions on the same grid: rays round the bulb, a group of three people, a bar chart.
const rays = [-160, -125, -90, -55, -20].map(a => {
  const r = Math.PI * a / 180, c = [12, 8]
  return `<path d="M${(c[0] + 8.6 * Math.cos(r)).toFixed(2)} ${(c[1] + 8.6 * Math.sin(r)).toFixed(2)}L${(c[0] + 10.8 * Math.cos(r)).toFixed(2)} ${(c[1] + 10.8 * Math.sin(r)).toFixed(2)}"/>`
}).join('') + '<path d="M0.4 11.5h1.6"/><path d="M22 11.5h1.6"/>'
const people = '<circle cx="12" cy="8.2" r="3.3"/><path d="M5.6 21v-1.6a4.6 4.6 0 0 1 4.6-4.6h3.6a4.6 4.6 0 0 1 4.6 4.6V21"/>'
  + '<circle cx="4.6" cy="9.4" r="2.4"/><path d="M0.6 18v-1.1a3.3 3.3 0 0 1 3.3-3.3h1.6"/>'
  + '<circle cx="19.4" cy="9.4" r="2.4"/><path d="M23.4 18v-1.1a3.3 3.3 0 0 0-3.3-3.3h-1.6"/>'
const cottage = '<path d="M16 4.4V2.2h2.6v4.4"/>'
  + '<path d="M1.6 10.4 11.2 2.3a1.2 1.2 0 0 1 1.6 0l9.6 8.1a1.2 1.2 0 0 1-1.5 1.9L12 5.1l-8.9 7.2a1.2 1.2 0 0 1-1.5-1.9z"/>'
  + '<path d="M4.8 11.3V20a1 1 0 0 0 1 1h4.2v-4.6h4V21h4.2a1 1 0 0 0 1-1v-8.7"/>'
const bars = '<path d="M2.5 20.5h19"/>' + [[5, 15], [8.5, 8], [12, 10], [15.5, 5], [19, 12.5]].map(([x, y]) => `<path d="M${x} 18.5V${y}"/>`).join('')

// A round badge: filled disc, ring, glyph centred (24-grid scaled to `size` units of a 100 box).
function badge(fill, ring, ringW, ink, body, { size = 54, stroke = 2.4, dy = 0, extra = '' } = {}) {
  const s = size / 24, o = 50 - size / 2
  return `<circle cx="50" cy="50" r="${50 - ringW / 2 - 0.5}" fill="${fill}" stroke="${ring}" stroke-width="${ringW}"/>`
    + `<g transform="translate(${o} ${o + dy}) scale(${s})" fill="none" stroke="${ink}" color="${ink}" stroke-width="${stroke}" stroke-linecap="round" stroke-linejoin="round">${body}</g>${extra}`
}

const co2 = `<text x="12.2" y="14.9" font-family="Roboto Flex" font-size="7" text-anchor="middle" fill="#000" stroke="#000" stroke-width="0.45">CO<tspan font-size="4.4" dy="0.9">2</tspan></text>`

const icons = {
  'Resources/moneyICON.png': [400, 400, badge('#BED649', '#000', 8, '#000', glyph.dollar, { size: 66, stroke: 2.3 })],
  'Resources/co2ICON.png': [400, 400, badge('#D95D5D', '#000', 8, '#000', glyph.cloud + co2, { size: 72, stroke: 1.9, dy: -1 })],
  'Resources/populationICON2.png': [400, 400, badge('#9ECBDB', '#000', 8, '#000', people, { size: 70, stroke: 2.1 })],
  'Resources/bizICON.png': [400, 400, badge('#DB8525', '#000', 8, '#000', glyph.building, { size: 64, stroke: 2.1 })],
  'Resources/houseICON (1).png': [400, 400, badge('#DB8525', '#000', 8, '#000', cottage, { size: 66, stroke: 2.1 })],
  'Resources/awareICON.png': [400, 400, badge('#E8C43C', '#000', 8, '#000', glyph.bulb + rays, { size: 68, stroke: 1.9, dy: 4 })],
  'Buttons/HelpIcon.png': [103, 103, badge(paper, navy, 7, navy, glyph.help, { size: 112, stroke: 1.9, dy: 5 })],
  'Buttons/SummaryPageIcon.png': [103, 103, badge(paper, navy, 7, navy, bars, { size: 70, stroke: 2.2 })],
  'Buttons/VolumeButton.png': [164, 164, badge(paper, navy, 7, navy, glyph.volume, { size: 70, stroke: 2 })],
  'TaxManager/TaxManagerIcon.png': [103, 103, badge(paper, navy, 7, navy,
    glyph.files + '<path d="M12 7h5M12 10h6M12 13h6"/><g transform="translate(2.2 12.6) scale(0.42)"><circle cx="12" cy="12" r="10" fill="#F9F9F9"/>' + glyph.coin + '</g>',
    { size: 68, stroke: 1.3 })],
  'UI/DisableIcon.png': [512, 512, `<g transform="translate(-0.8 -0.8) scale(4.23)" fill="none" stroke-linecap="round"><g stroke="#FFFFFF" stroke-width="4">${glyph.ban}</g><g stroke="#DF4839" stroke-width="3.3">${glyph.ban}</g></g>`],
  'UI/WhiteCircle.png': [120, 120, '<circle cx="50" cy="50" r="49.5" fill="#FFFFFF"/>'],
}

// The dotted round arrow: a solid arc over the top ending in an arrowhead on the left, dashes on the right.
function arc(a0, a1, r) {
  const p = a => [50 + r * Math.cos(Math.PI * a / 180), 50 + r * Math.sin(Math.PI * a / 180)].map(v => v.toFixed(2)).join(' ')
  return `M${p(a0)} A${r} ${r} 0 ${Math.abs(a1 - a0) > 180 ? 1 : 0} 1 ${p(a1)}`
}
icons['UI/RoundArrowDotted.png'] = [626, 626, `<g fill="none" stroke="#FFFFFF" stroke-width="8.5">`
  + `<path d="${arc(176, 350, 33)}"/><path d="${arc(358, 470, 33)}" stroke-dasharray="7 6"/></g>`
  + `<path d="M1 44 L33 44 L17 64 Z" fill="#FFFFFF"/>`]

// NEXT TURN: a round arrow badge with a ribbon across its bottom.
const ribbon = `<svg xmlns="http://www.w3.org/2000/svg" width="273" height="172" viewBox="0 0 273 172">`
  + `<circle cx="136.5" cy="76" r="71" fill="${paper}" stroke="${navy}" stroke-width="8"/>`
  + `<g transform="translate(42 -20) scale(8)" fill="none" stroke="${navy}" stroke-width="2.6" stroke-linecap="round" stroke-linejoin="round">${glyph.arrow}</g>`
  + `<path d="M6 104 H52 V136 H6 L20 120 Z M267 104 H221 V136 H267 L253 120 Z" fill="${paper}" stroke="${navy}" stroke-width="5" stroke-linejoin="round"/>`
  + `<rect x="36" y="112" width="201" height="40" fill="${paper}" stroke="${navy}" stroke-width="5"/>`
  + `<text x="136.5" y="141.5" font-family="Roboto Flex" font-size="27" text-anchor="middle" fill="${navy}" stroke="${navy}" stroke-width="1.6" letter-spacing="0.5">NEXT TURN</text></svg>`

function render(svg, w, h) {
  return new Resvg(svg, { background: 'rgba(0,0,0,0)', fitTo: { mode: 'width', value: w }, font: { fontFiles: [font], loadSystemFonts: false, defaultFontFamily: 'Roboto Flex' } }).render().asPng()
}

for (const [rel, [w, h, body]] of Object.entries(icons)) {
  const svg = `<svg xmlns="http://www.w3.org/2000/svg" width="${w}" height="${h}" viewBox="0 0 100 ${100 * h / w}">${body}</svg>`
  writeFileSync(join(art, rel), render(svg, w, h))
  console.log(rel, w + 'x' + h)
}
writeFileSync(join(art, 'Buttons/NextTurnButton_2.png'), render(ribbon, 273, 172))
console.log('Buttons/NextTurnButton_2.png 273x172')

// The resource sheet: the same six badges in the 3x2 cells its .meta slices (money, CO2, population on top).
const order = ['moneyICON', 'co2ICON', 'populationICON2', 'bizICON', 'houseICON (1)', 'awareICON']
const cells = order.map((name, i) => {
  const x = 1 + (i % 3) * 86.33, y = Math.floor(i / 3) * 87
  return `<svg x="${x + 0.5}" y="${y + 0.5}" width="85.3" height="86" viewBox="0 0 100 100">${icons['Resources/' + name + '.png'][2]}</svg>`
}).join('')
writeFileSync(join(art, 'Resources/ResourcesSpriteSheet.png'), render(`<svg xmlns="http://www.w3.org/2000/svg" width="260" height="174" viewBox="0 0 260 174">${cells}</svg>`, 260, 174))
console.log('Resources/ResourcesSpriteSheet.png 260x174')
