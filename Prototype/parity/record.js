// Plays the web prototype with made-up fingers and writes down every frame, so the C# version can be held against it.
// node record.js <gate 0-4> <weapon 0-2> <player: hands, keys or clumsy> <out file>
const fs = require('fs'), path = require('path'), THREE = require('three');
const [, , gateNo, weaponNo, who, out] = process.argv, here = (f) => fs.readFileSync(path.join(__dirname, '..', f), 'utf8');

// ---------- A page with nothing on it ----------
const element = () => { const e = { style: {}, dataset: {}, hidden: false, textContent: '', className: '', children: [], focus() {}, setAttribute() {}, setPointerCapture() {}, addEventListener() {}, append(...c) { e.children.push(...c); }, replaceChildren(...c) { e.children = c; }, get firstElementChild() { return e.children[0] || (e.children[0] = element()); } }; return e; };
const page = {}, doc = { getElementById: (id) => page[id] || (page[id] = element()), createElement: element };
for (const id of ['sideL', 'sideR']) doc.getElementById(id).children = [element(), element()];

// ---------- A renderer that only keeps count ----------
const sum = { boxes: [0, 0, 0, 0], discs: [0, 0, 0, 0] }, clear = () => { for (const k in sum) sum[k] = [0, 0, 0, 0]; };
const weigh = (k) => ({ n: 0, top: 1600, setMatrixAt(n, m) { const e = m.elements, s = sum[k], w = 1 + (n % 97) * 0.01; s[0] += w * (e[0] + 2 * e[4] + 3 * e[8]) + w * 1.5 * (e[1] + 2 * e[5] + 3 * e[9]) + w * 1.7 * (e[2] + 2 * e[6] + 3 * e[10]); s[1] += w * e[12]; s[2] += w * (e[13] + 0.5 * (e[14] - m.shift)); }, setColorAt(n, c) { sum[k][3] += c.getHex() * (1 + n % 7); }, instanceMatrix: {}, instanceColor: {} });
let seedV = 1; const chance = () => { seedV = (seedV * 1664525 + 1013904223) >>> 0; return seedV / 4294967296; };

const src = ['game.js', 'fight.js', 'view.js', 'main.js'].map(here).join('\n').replace(/const hot = [\s\S]*$/, '');
const play = new Function('THREE', 'document', 'window', 'navigator', 'localStorage', 'performance', 'Math', 'fs', 'sum', 'clear', 'weigh', 'reseed', 'who', 'gateNo', 'weaponNo', 'out', src + '\n' + '{' + here('parity/player.js') + '}');
const maths = Object.create(Math); for (const k of Object.getOwnPropertyNames(Math)) maths[k] = Math[k]; maths.random = chance;
maths.hypot = (x, y, z = 0) => Math.sqrt(x * x + y * y + z * z); // the way C# does it: a tie between two feet can turn on the last decimal
play(THREE, doc, {}, {}, { setItem() {}, getItem() { return null; } }, { now: () => 0 }, maths, fs, sum, clear, weigh, (v) => { seedV = v; }, who, +gateNo, +weaponNo, out);
