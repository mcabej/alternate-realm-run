// Runs inside the prototype's own scope: see record.js
R = { render() {} }; scene = {}; cam = new THREE.PerspectiveCamera(74, 390 / 844, 0.1, 120); boxes = weigh('boxes'); discs = weigh('discs'); W = 390; H = 844; makeCards();
save.gate = TIERS[gateNo]; save.weapon = Object.keys(WEAPONS)[weaponNo];
let dice = 77 + gateNo * 31 + weaponNo * 7; const roll = () => { dice = (dice * 1103515245 + 12345) % 2147483648; return dice / 2147483648; }, norm = () => Math.sqrt(-2 * Math.log(1 - roll())) * Math.cos(6.283 * roll());
const lines = [], send = (...a) => lines.push(a.join(' ')), num = (v) => +v.toFixed(7), MODES = ['run', 'fight', 'win', 'lose'];
const clumsy = who === 'clumsy', useKeys = who === 'keys', err = clumsy ? 0.09 : 0.035, wrong = clumsy ? 0.12 : 0.03;
let ms = 1000, fx = 195, fy = 500, frameNo = 0, back = 0;
// Every touch and key goes to the prototype and into the file
const ev = (kind, id, x, y) => { ms += 0.5; const e = { pointerId: id, clientX: x, clientY: y, timeStamp: ms }; send(kind, id, x, y, ms); ({ P: press, D: drag, R: release })[kind](e); };
const NAMES = { l: 'ArrowLeft', r: 'ArrowRight', u: 'ArrowUp', d: 'ArrowDown', x: ' ' }, tapKey = (k) => { send('K', k); key({ key: NAMES[k], preventDefault() {} }, true); if (k !== 'l' && k !== 'r') key({ key: NAMES[k], preventDefault() {} }, false); }, holdKeys = (l, r) => { if (!!keys.l !== l || !!keys.r !== r) { send('H', +l, +r); keys.l = l; keys.r = r; } };
const steerTo = (x) => { if (useKeys) { const by = x - g.tx; holdKeys(by < -0.3, by > 0.3); return; } const by = (x - g.tx) / STEER * W; if (Math.abs(by) > 0.01) { fx += by; ev('D', 1, fx, fy); } };
const up = () => { if (useKeys) return tapKey('u'); ev('D', 1, fx, fy); fy -= 34; ev('D', 1, fx, fy); back = 0.1; }, down = () => { if (useKeys) return tapKey('d'); ev('D', 1, fx, fy); fy += 34; ev('D', 1, fx, fy); back = 0.1; };
const tapIt = () => { if (useKeys) return tapKey('x'); ev('P', 2, 300, 700); ev('R', 2, 300, 700); };
// A held arrow does not count as a flick, so let go first
const flickIt = (k) => { if (useKeys) { holdKeys(false, false); tapKey(k); return; } ev('R', 1, fx, fy); ev('P', 1, fx, fy); ev('D', 1, fx, fy); ev('D', 1, fx + (k === 'l' ? -50 : k === 'r' ? 50 : 0), fy + (k === 'u' ? -50 : k === 'd' ? 50 : 0)); ev('R', 1, fx, fy); ev('P', 1, fx, fy); };

// ---------- The player: looks a second ahead on the run, answers each blow in a fight ----------
const XS = [-4.4, -2.7, -1.9, -1, 0, 1, 1.9, 2.7, 4.4];
const copy = (s) => { const c = { ...s, ev: { push() {} }, from: 0, items: [], powers: s.powers.slice() }; for (let n = s.from; n < s.items.length; n++) { const i = s.items[n]; if (i.d > s.d + s.v * 1.7 + 4) break; if (!i.done && i.t !== 'arena') c.items.push({ ...i }); } return c; };
const guess = (x, v) => { const c = copy(g), h = c.hits, k = c.cuts; c.tx = x; if (v === 1) jump(c); if (v === 2) slide(c); let t = 0; while (t < 1.2) { t += 1 / 40; step(c, 1 / 40); if (c.hits > h) return -1000 + t * 200; } return (c.cuts - k) * 5 - Math.abs(x - g.tx) * 0.15 - (v ? 0.6 : 0) - Math.abs(x) * 0.05 + roll() * (clumsy ? 12 : 0.5); };
let think = 0, nextTap = 0, clock = 0, m = {}, goal = 0;
function runOn() { if (clock >= think) { think = clock + 0.08; let best = -1e9, pick = [0, 0]; for (const x of XS) for (let v = 0; v < 3; v++) { const n = guess(x, v); if (n > best) { best = n; pick = [x, v]; } } goal = pick[0]; if (pick[1] === 1) up(); if (pick[1] === 2) down(); } steerTo(goal); }
function fightOn() {
  const f = g.fight; if (f.done) return; if (f.combo) { const c = f.combo; if (m.combo !== c) { m.combo = c; m.at = clock + 0.4; m.list = ['lrl', 'ddu', 'llr', 'ud', 'rlr', 'rrl'][Math.floor(roll() * 6)]; if (roll() < wrong) m.list = 'lu'; } if (clock >= m.at && m.list) { flickIt(m.list[0]); m.list = m.list.slice(1); m.at = clock + 0.42 + norm() * err; } return; }
  const a = f.atk, b = a && a.blows[a.i]; if (b) { if (m.blow !== b) { m.blow = b; m.err = norm() * err; m.wrong = roll() < wrong; m.did = false; } const left = b.t - a.t, lead = b.k === 'cut' ? 0.05 : b.k === 'slam' ? 0.42 : 0.2; if (left <= lead + m.err && !m.did) { m.did = true; if (b.k === 'cut') { if (!m.wrong) tapIt(); } else if (b.k === 'slam') m.away = m.wrong ? undefined : a.aim + (a.aim > 0 ? -1.7 : 1.7); else (b.k === 'low') !== m.wrong ? up() : down(); } if (b.k === 'slam' && m.did && m.away !== undefined) steerTo(m.away); if (left < 0.6) return; } else { m.away = undefined; if (roll() < 0.004) m.push = clock + 0.3; steerTo(m.push > clock ? 4 : 0); }
  if (clock > nextTap) { nextTap = clock + 0.2 + roll() * 0.25; tapIt(); }
}

// ---------- Play ----------
const immortal = !clumsy; let goes = 0, ends = 0;
const go = (seed) => { send('B', seed); reseed(seed); begin(newRun(save.gate, save.weapon, seed)); fx = 195; fy = 500; think = clock = nextTap = back = 0; m = {}; if (!useKeys) ev('P', 1, fx, fy); };
menu(); reseed(5); send('M', gateNo, weaponNo);
const look_ = () => { cam.updateMatrixWorld(); const e = cam.matrixWorld.elements; return [e[0], e[1], e[2], e[4], e[5], e[6], e[12], e[13], e[14], cam.fov].map(num); };
function shot(dt) {
  const s0 = g || demo; clear(); THREE.Matrix4.prototype.shift = 0; paint(dt); const s = g || demo; let n = [boxes.n, discs.n];
  send('F', dt, MODES.indexOf(s.mode), ...[s.d, s.x, s.y, s.tx, s.v, s.vy, s.charge, s.hold, s.stop, s.safe].map(num), s.lives, s.chain, s.cuts, s.hits, s.blows, s.answered, s.combos, s.pot, ...n, ...sum.boxes.map(num), ...sum.discs.map(num), ...look_(), num(red));
  send('T', JSON.stringify([hint ? hint.words : '', g && call > 0 ? page_('call') : '', g && g.fight ? '' : g ? page_('first') : ''])); frameNo++;
}
const page_ = (id) => $(id).textContent;
for (let i = 0; i < 30; i++) shot(1 / 60);
go(1000 + gateNo * 100 + weaponNo * 10); let deep = 0;
while (frameNo < 24000 && goes < 3) {
  const dt = roll() < 0.05 ? 0.034 : roll() < 0.02 ? 0.05 : 1 / 60; ms += dt * 1000; clock += dt * pace;
  if (immortal && g && g.lives < 2 && active(g)) { send('L', 2); g.lives = 2; }
  if (g && active(g)) { if (back > 0 && (back -= dt) <= 0) { fy = 500; if (!useKeys) ev('D', 1, fx, fy); } g.mode === 'run' ? runOn() : fightOn(); }
  $('end').hidden = true; shot(dt);
  if (!$('end').hidden) { send('E', JSON.stringify([page_('endTitle'), page_('pay'), page_('endText')])); if (useKeys) holdKeys(false, false); if (g.mode === 'win' && deep < 2) { deep++; send('G'); begin(goDeeper(g)); fx = 195; fy = 500; think = clock = nextTap = back = 0; m = {}; if (!useKeys) ev('P', 1, fx, fy); } else { goes++; deep = 0; if (g.mode === 'win') { send('S'); save.coins += g.pot; menu(); shot(1 / 60); } if (goes < 3) go(5000 + goes * 77 + gateNo); } }
}
fs.writeFileSync(out, lines.join('\n') + '\n'); console.log(out, frameNo, 'frames');
