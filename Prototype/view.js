// Draws everything as plain boxes and discs. Grey is the world, red hurts and cannot be parried, yellow is a guard and the chance you get when it breaks.
const C = { sky: 0xd5d8db, floor: 0xc3c7cb, line: 0xb3b8bd, deck: 0xe2e4e7, deckSide: 0x9ba1a8, wall: 0xaeb3b9, seam: 0x9fa5ac, abyss: 0x2c2f34, man: 0x666c75, manDark: 0x4d535b, hero: 0x17191d, limb: 0x3f454d, blade: 0xffffff, plate: 0x8d939b, red: 0xd3291f, pale: 0xdb9f9b, gold: 0xf2b705, dim: 0x7d6a2a, open: 0xb09a55, dust: 0xf1f2f4, white: 0xffffff, shade: 0xa6abb1, boss: 0x3c4148, bossDark: 0x2b2f35, block: 0x858b93, far: 0xa3a8af, farDark: 0x8f959d };
const FAR = 78, BACK = 9;
let R, scene, cam, boxes, discs, shades = [], base = new THREE.Matrix4();
const M = new THREE.Matrix4(), Q = new THREE.Quaternion(), EU = new THREE.Euler(0, 0, 0, 'YXZ'), P = new THREE.Vector3(), Z = new THREE.Vector3(), COL = new THREE.Color();

function startView(canvas) {
  R = new THREE.WebGLRenderer({ canvas, antialias: true, powerPreference: 'high-performance' }); scene = new THREE.Scene(); scene.background = new THREE.Color(C.sky); scene.fog = new THREE.Fog(C.sky, 38, FAR); cam = new THREE.PerspectiveCamera(74, 0.5, 0.1, 120);
  scene.add(new THREE.HemisphereLight(0xffffff, 0x9aa0a8, 0.72)); const sun = new THREE.DirectionalLight(0xffffff, 0.42); sun.position.set(-3, 9, 5); scene.add(sun);
  const pool = (geo, n) => { const m = new THREE.InstancedMesh(geo, new THREE.MeshLambertMaterial(), n); m.frustumCulled = false; m.setColorAt(0, COL.set(0)); m.instanceMatrix.setUsage(THREE.DynamicDrawUsage); m.instanceColor.setUsage(THREE.DynamicDrawUsage); scene.add(m); m.n = 0; m.top = n; return m; };
  boxes = pool(new THREE.BoxGeometry(1, 1, 1), 1600); const g = new THREE.CylinderGeometry(0.5, 0.5, 1, 20); g.rotateX(Math.PI / 2); discs = pool(g, 320);
}
function put(pool, color, x, y, z, w, h, l, rx = 0, ry = 0, rz = 0) { // y is the middle. Everything is placed inside whatever at() set last
  if (pool.n >= pool.top) return; M.compose(P.set(x, y, z), Q.setFromEuler(EU.set(rx, ry, rz)), Z.set(w, h, l)).premultiply(base); pool.setMatrixAt(pool.n, M); pool.setColorAt(pool.n++, COL.set(color));
}
const box = (...a) => put(boxes, ...a), disc = (...a) => put(discs, ...a);
const at = (x, y, d, rx = 0, ry = 0, rz = 0, k = 1) => base.compose(P.set(x, y, -d), Q.setFromEuler(EU.set(rx, ry, rz)), Z.set(k, k, k)), home = () => base.identity();

// A man facing you unless turned round. sw: how far the legs swing. arm: how the right arm is held
function man(body, dark, sw, arm = 0, tuck = 0, legs = true, sleeve = body) {
  if (legs) { box(dark, -0.15, 0.4 + tuck * 0.18, sw * 0.28 - tuck * 0.2, 0.22, 0.82 - tuck * 0.3, 0.26, sw * 0.8 + tuck * 0.9); box(dark, 0.15, 0.4 + tuck * 0.18, -sw * 0.28 + tuck * 0.1, 0.22, 0.82 - tuck * 0.3, 0.26, -sw * 0.8 - tuck * 0.5); }
  box(body, 0, 1.1, 0, 0.62, 0.68, 0.36); box(dark, 0, 1.63, 0, 0.32, 0.34, 0.32); box(sleeve, -0.41, 1.12, -sw * 0.2, 0.17, 0.62, 0.2, -sw * 0.7); box(sleeve, 0.41, 1.12, sw * 0.2, 0.17, 0.62, 0.2, arm || sw * 0.7);
}
// ---------- Feet. A foot on the floor stays where it is and the leg reaches for it, so nobody glides ----------
const LEG = 0.96, SPOT = new THREE.Vector3(), LOWER = new THREE.Matrix4();
const atHip = (x, y, d, rx, ry, rz, hip, k = 1) => { at(x, y + hip * k, d, rx, ry, rz, k); base.multiply(LOWER.makeTranslation(0, -0.8, 0)); }; // like at(), but bends at the hips, which sit at this height
const hips = () => [-0.15, 0.15].map((x) => { SPOT.set(x, 0.8, 0).applyMatrix4(base); return [SPOT.x, SPOT.y, SPOT.z]; });
function bone(color, a, b, w) { const x = b[0] - a[0], y = b[1] - a[1], z = b[2] - a[2], n = Math.hypot(x, y, z) || 0.01; box(color, (a[0] + b[0]) / 2, (a[1] + b[1]) / 2, (a[2] + b[2]) / 2, w, n + w * 0.4, w, Math.acos(clamp(y / n, -1, 1)), Math.atan2(x, z)); }
function leg(color, hip, foot, fx, fz, k = 1) { // fx, fz: which way he faces, so which way the knee goes
  const to = [foot.x, foot.y + 0.08 * k, -foot.d], n = Math.hypot(to[0] - hip[0], to[1] - hip[1], to[2] - hip[2]), max = LEG * k; if (window.__slip) window.__slip(foot, Math.max(0, n - max)); if (n > max) for (let i = 0; i < 3; i++) to[i] = hip[i] + (to[i] - hip[i]) * max / n;
  const out = Math.sqrt(Math.max(0, max * max - Math.min(n, max) ** 2)) / 2, knee = [(hip[0] + to[0]) / 2 + fx * out, (hip[1] + to[1]) / 2 + out * 0.25, (hip[2] + to[2]) / 2 + fz * out]; home(); bone(color, hip, knee, 0.21 * k); bone(color, knee, to, 0.18 * k); box(color, to[0] + fx * 0.07 * k, to[1] - 0.02 * k, to[2] + fz * 0.07 * k, 0.2 * k, 0.13 * k, 0.34 * k, 0, Math.atan2(fx, fz));
}
const stood = new WeakMap(), newFeet = (x, d) => ({ x, d, feet: [-1, 1].map((q) => ({ q, x: x + q * 0.17, d: d + q * 0.14, y: 0, t: 1 })) });
function footwork(o, x, d, y, dt, k = 1, wide = 0.2) { // o keeps two feet. One steps when the body has moved too far from it, while the other holds
  const vx = dt ? (x - o.x) / dt : 0, vd = dt ? (d - o.d) / dt : 0, speed = Math.hypot(vx, vd), time = clamp(0.15 - speed * 0.009, 0.07, 0.15); o.x = x; o.d = d; let down = 0;
  const want = (f) => [x + f.q * wide * k + clamp(vx * 0.075, -0.6, 0.6), d + f.q * 0.17 * k + clamp(vd * 0.075, -0.6, 0.6)], off = (f) => { const w = want(f); return Math.hypot(w[0] - f.x, w[1] - f.d); };
  for (const f of o.feet) if (f.t < 1) { const w = want(f), left = Math.max(0.001, 1 - f.t), go = Math.min(1, dt / time / left); f.t = Math.min(1, f.t + dt / time); f.x += (w[0] - f.x) * go; f.d += (w[1] - f.d) * go; f.y = y + Math.sin(f.t * Math.PI) * (0.12 + Math.min(0.2, speed * 0.02)) * k; if (f.t >= 1) { f.y = y; down = speed; } } else f.y = y;
  const [a, b] = off(o.feet[0]) > off(o.feet[1]) ? o.feet : [o.feet[1], o.feet[0]]; if (a.t >= 1 && off(a) > 0.24 * k && (b.t >= 1 || off(a) > 0.75 * k)) a.t = 0; return down;
}
function dust(x, y, d, n, up = 2, back = 0, size = 0.13) { for (let i = 0; i < n; i++) { const w = size * (0.6 + Math.random() * 0.8); bits.push({ x: x + (Math.random() - 0.5) * 0.4, y: y + 0.08, low: y + w / 2, d: d + (Math.random() - 0.5) * 0.3, w, h: w, l: w, color: C.dust, vx: (Math.random() - 0.5) * 5, vy: Math.random() * up, vd: back + (Math.random() - 0.5) * 3, r: Math.random(), vr: 5, t: 0.25 + Math.random() * 0.2 }); } }
// The rules let his middle reach HALF. The walls stand further out, so all of him fits. Anything that reaches HALF is drawn up to the wall
const SPARE = 0.7, ROOM = HALF + SPARE, toWall = (x) => Math.abs(x) > HALF - 0.01 ? Math.sign(x) * ROOM : x, sides = (r) => { const m = toWall(r[0]), n = toWall(r[1]); return [n - m, (m + n) / 2]; };
function spans(list, a, b) { let out = [[a, b]]; for (const r of list) out = out.flatMap(([p, q]) => r[1] <= p || r[0] >= q ? [[p, q]] : [[p, r[0]], [r[1], q]].filter(([m, n]) => n - m > 0.02)); return out; }
const holes = (s, d) => s.pits.filter((p) => d > p.d && d < p.d + p.len).map((p) => p.r.map(toWall));

let bits = [], phase = 0, swing = 0, hook = 0, hookAt = null, shake = 0, flinch = 0, slam = 0, lean = 0, lift = 0, wide = 0, near = 0, orbit = 0, guard = 0, spark = null, punch = 0, tilt = 0, dipped = 0, aside = 0, away = 0, look = 0, me = null;
function clearView() { bits = []; swing = hook = shake = flinch = slam = lean = lift = near = orbit = punch = guard = tilt = aside = away = look = 0; spark = null; me = null; }
function seen(s, e) { // things that just happened
  const [k, a, b, c, t] = e, bit = (x, y, d, w, h, l, color, up) => bits.push({ x, y, d, w, h, l, color, vx: (Math.random() - 0.5) * 5 + (x - s.x) * 1.5, vy: up + Math.random() * 2, vd: s.v * 0.7 + Math.random() * 5, r: 0, vr: (Math.random() - 0.5) * 14, t: 0.8 });
  if (k === 'cut') { bit(a, b + 1.25, c, 0.62, 0.8, 0.36, C.man, 5); bit(a, b + 0.45, c, 0.5, 0.75, 0.3, C.manDark, 2); if (t === 'shield') bit(a, b + 0.9, c, 1.2, 1.3, 0.12, C.plate, 4); swing = 0.18; if (s.weapon === 'hook') { hook = 0.12; hookAt = [a, b + 1, c]; } }
  if (k === 'smash') { for (let i = -1; i < 2; i++) bit(a + i * 0.7, 0.4, c, 0.7, 0.6, 0.3, C.block, 5); swing = 0.18; }
  if (me && k === 'jump') { me.push = 0.12; me.land = 0; dust(s.x, Math.max(0, s.y - 0.1), s.d, 7, 3, s.v * 0.4); } if (me && k === 'kick') dust(Math.sign(s.x) * ROOM * 0.97, s.y + 0.4, s.d, 7, 3, s.v * 0.5);
  if (me && k === 'land') { const hard = clamp((a - 0.12) * 2.4, 0, 1); if (hard > 0) { me.land = 0.2; me.hard = hard; dust(s.x, s.y, s.d, Math.round(4 + hard * 8), 3, s.v * 0.55); shake = Math.max(shake, hard * 0.07); } } if (me && k === 'fight') { me.brake = 0.4; dust(s.x, 0, s.d + 0.4, 14, 3, 3); }
  if (k === 'hurt') shake = 0.35; if (k === 'swing' && a === 'slam') shake = Math.max(shake, 0.2);
  // In a fight a and b are where he stands: across, and how far in front of you
  const chips = (n, x, z, color, up, wide = 0.16) => { for (let i = 0; i < n; i++) bits.push({ x: x + (Math.random() - 0.5) * 0.5, y: 1.2 + Math.random() * 0.5, d: s.d + z - 0.3, w: wide, h: wide, l: wide, color, vx: (Math.random() - 0.5) * 9, vy: up * Math.random() + 1, vd: (Math.random() - 0.5) * 6, r: 0, vr: (Math.random() - 0.5) * 20, t: 0.35 + Math.random() * 0.25 }); };
  if (k === 'hit') { swing = 0.18; chips(c ? 7 : 2, a, b, c ? C.gold : C.plate, c ? 5 : 3); if (c) punch = Math.max(punch, 0.06); } if (k === 'slash') { swing = 0.18; punch = 0.1; chips(e[4] ? 9 : 5, b, c, e[4] ? C.gold : C.man, 5); }
  if (k === 'parry') { spark = { x: lerp(s.x, b, 0.5), z: 1, t: 0.22, big: a }; punch = a ? 0.2 : 0.12; shake = Math.max(shake, a ? 0.16 : 0.08); swing = 0; guard = 0.24; chips(a ? 16 : 8, lerp(s.x, b, 0.5), 1.1, C.white, 6, 0.1); }
  if (k === 'stage') { shake = 0.4; punch = 0.15; const q = s.fight.front; if (q) { dust(q.x, 0, s.d + q.z, 30, 5, -3, 0.2); chips(18, q.x, q.z, C.red, 9, 0.2); } }
  if (k === 'swing' && b) { shake = Math.max(shake, 0.32); dust(s.fight ? s.fight.atk ? s.fight.atk.aim : s.fight.front ? s.fight.front.x : 0 : 0, 0, s.d + 1.6, 18, 4, 0, 0.2); }
  if (k === 'break') { punch = 0.2; chips(16, a, b, C.gold, 7); } if (k === 'combo' && a) { shake = Math.max(shake, 0.18); chips(10, c, e[4], b ? C.gold : C.man, 7, 0.22); }
  if (k === 'fight' && a > 5) { shake = 0.2; punch = 0.2; }
  if (k === 'kill') { const z = FOES[c].size, big = c === 'king', two = [[1.25, 0.62, 0.7, C.man], [0.45, 0.5, 0.75, C.manDark]]; for (let i = 0; i < (big ? 12 : 1); i++) for (const [y, w, h, color] of two) bits.push({ x: a, y: y * z, d: s.d + b, w: w * z, h: h * z, l: 0.4 * z, color, vx: (a - s.x) * 1.5 + (Math.random() - 0.5) * (big ? 9 : 4), vy: 4 + Math.random() * 3, vd: 5 + Math.random() * 4, r: 0, vr: (Math.random() - 0.5) * 12, t: big ? 1.6 : 0.9 }); }
}

function hall(s) {
  const a = s.d - BACK, b = s.d + FAR, cuts = [a, b]; for (const p of s.pits) { if (p.d > a && p.d < b) cuts.push(p.d); if (p.d + p.len > a && p.d + p.len < b) cuts.push(p.d + p.len); } cuts.sort((x, y) => x - y);
  home(); box(C.abyss, 0, -7.5, -(a + b) / 2, 26, 0.2, b - a);
  for (let i = 1; i < cuts.length; i++) { const p = cuts[i - 1], q = cuts[i]; if (q - p < 0.01) continue; for (const [m, n] of spans(holes(s, (p + q) / 2), -ROOM, ROOM)) box(C.floor, (m + n) / 2, -1.5, -(p + q) / 2, n - m, 3, q - p); }
  for (let d = Math.ceil(a / 5) * 5; d < b; d += 5) { for (const [m, n] of spans(holes(s, d), -ROOM, ROOM)) box(C.line, (m + n) / 2, 0.005, -d, n - m, 0.02, 0.14); for (const k of [-1, 1]) box(C.seam, k * (ROOM + 0.02), 1.4, -d, 0.06, 8.6, 0.3); }
  for (const k of [-1, 1]) { box(C.wall, k * (ROOM + 0.4), 1.4, -(a + b) / 2, 0.8, 8.6, b - a); box(C.seam, k * (ROOM + 0.4), 5.75, -(a + b) / 2, 0.95, 0.14, b - a); }
  for (const k of s.decks) if (k.d < b && k.d + k.len > a) { const [w, x] = sides(k.r), len = k.len - k.ramp; if (k.ramp) { const r = Math.atan2(k.h, k.ramp), n = Math.hypot(k.h, k.ramp); box(C.deck, x, k.h / 2 - 0.09, -(k.d + k.ramp / 2), w, 0.18, n, r); box(C.deckSide, x, k.h / 2 - 0.3, -(k.d + k.ramp / 2 + 0.25), w - 0.06, 0.3, n, r); } box(C.deckSide, x, k.h / 2 - 0.08, -(k.d + k.ramp + len / 2), w, k.h - 0.16, len); box(C.deck, x, k.h - 0.08, -(k.d + k.ramp + len / 2), w + 0.06, 0.16, len); }
}
function thing(s, i) {
  const pat = Math.sin(s.t * 9 + i.d);
  switch (i.t) {
    case 'arena': home(); box(C.line, 0, 0.012, -(i.d + 1.6), ROOM * 2, 0.02, 8); for (const e of i.foes) foeView(s, null, e, i.d); break;
    case 'enemy': at(i.x, i.y, i.d); disc(C.shade, 0, 0.02, 0, 0.95, 0.95, 0.02, Math.PI / 2); man(C.man, C.manDark, pat * 0.25, -1.1); break;
    case 'climber': at(toWall(i.x) - Math.sign(i.x) * 0.05, i.y + 0.1, i.d, 0, 0, Math.sign(i.x) * 1.45); man(C.man, C.manDark, pat * 0.4, -1.1); break;
    case 'shield': at(i.x, i.y, i.d); disc(C.shade, 0, 0.02, 0, 1.3, 1.3, 0.02, Math.PI / 2); man(C.man, C.manDark, 0); box(C.red, 0, 0.92, 0.42, 1.44, 1.42, 0.08); box(C.plate, 0, 0.92, 0.47, 1.18, 1.16, 0.08); break;
    case 'lancer': if (i.st) { home(); const from = Math.max(s.d - 1, 0), len = i.d - from; if (len > 0) for (const p of s.pits.concat([{ none: 1 }])) if (p.none) box(i.st === 1 && s.t * 12 % 2 < 1 ? C.pale : C.red, i.aim, 0.03, -(from + len / 2), 1.3, 0.03, len); }
      at(i.x, i.y, i.d); man(C.man, C.manDark, i.st === 2 ? Math.sin(s.t * 26) : 0, -1.5); box(C.manDark, 0.41, 1.05, 1, 0.09, 0.09, 2.6); box(C.red, 0.41, 1.05, 2.4, 0.2, 0.2, 0.5); break;
    case 'low': { home(); const [w, x] = sides(i.r); box(C.block, x, 0.3, -i.d, w, 0.6, 0.4); box(C.red, x, 0.68, -i.d, w, 0.18, 0.44); break; }
    case 'high': { home(); const [w, x] = sides(i.r); box(C.block, x, 1.85, -i.d, w, 0.9, 0.4); box(C.red, x, 1.3, -i.d, w, 0.2, 0.44); for (const k of i.r) if (Math.abs(k) < ROOM - 0.1) box(C.manDark, k, 1.15, -i.d, 0.12, 2.3, 0.3); break; }
    case 'tall': { home(); const [w, x] = sides(i.r); box(C.block, x, 1.6, -(i.d + i.len / 2), w, 3.2, i.len); box(C.red, x, 1.6, -i.d + 0.04, w + 0.02, 3.22, 0.1); break; }
    case 'saw': home(); if (!i.y) box(C.manDark, i.x0, 0.02, -i.d, i.swing * 2 + 0.5, 0.05, 0.16); at(i.x, i.y + 0.55, i.d, 0, 0, s.t * 9); disc(C.red, 0, 0, 0, 1.6, 1.6, 0.1); for (let k = 0; k < 3; k++) box(C.red, 0, 0, 0, 1.3, 1.3, 0.09, 0, 0, k * 0.52); disc(C.manDark, 0, 0, 0, 0.6, 0.6, 0.2); break;
    case 'gate': home(); box(C.manDark, i.side * ROOM * 0.97, 2, -i.d, 0.2, 4, 0.4); box(C.manDark, 0, 2, -i.d, 0.24, 4, 0.4); box(C.manDark, i.side * ROOM / 2, 4, -i.d, ROOM, 0.3, 0.4); box(C.white, i.side * ROOM / 2, 0.03, -i.d, ROOM - 0.5, 0.03, 1.2); break;
  }
}
// ---------- You ----------
const ease = (v, to, rate, dt) => v + (to - v) * (1 - Math.exp(-rate * dt));
function hero(s, dt) {
  if (!me) me = { ...newFeet(s.x, s.d), vx: 0, wasX: s.x, hip: 0.84, pitch: 0, yaw: 0, roll: 0, land: 0, hard: 0, push: 0, brake: 0, close: 0, ox: 0, oz: 0, trail: 0 };
  const m = me, run = s.mode === 'run', fightOn = !!s.fight, f = floorAt(s, s.x, s.d), air = !s.ground && !s.wall && !s.carry, low = s.slide > 0 && s.ground, sliding = low && run, duck = low && fightOn;
  if (dt) { m.vx = ease(m.vx, clamp((s.x - m.wasX) / dt, -SIDE, SIDE), 28, dt); m.wasX = s.x; for (const k of ['land', 'push', 'brake', 'close']) m[k] = Math.max(0, m[k] - dt); }
  // In a fight he steps in to hit and stays in while he keeps hitting, then steps back out
  if (s.lunge) { m.close = 0.4; m.foe = s.lunge.foe; } const a0 = fightOn && s.fight.atk, red = a0 && a0.blows[a0.i].k !== 'cut', inn = fightOn && m.close > 0 && m.foe && !red && Math.abs(s.tx - s.x) < 0.3, gx = inn ? clamp((m.foe.x - s.x) * 0.72, -2.2, 2.2) : 0, gz = inn ? Math.max(0, m.foe.z - 1.3) : 0, far = Math.hypot(gx - m.ox, gz - m.oz), hop = Math.min(1, (inn ? 17 : 8) * dt / Math.max(0.001, far)); m.ox += (gx - m.ox) * hop; m.oz += (gz - m.oz) * hop;
  if (!s.wall) m.cling = 0; const X = s.x + m.ox, Dd = s.d + m.oz, y = s.y; if (f > -9) { at(X, f + 0.09, Dd); const k = Math.max(0.5, 1.05 - (s.y - f) * 0.15); disc(C.shade, 0, 0.01, 0, k, k, 0.02, Math.PI / 2); }
  // The run: each foot lands, stays put while the body passes over it, then swings through
  const stride = 3.1 + s.v * 0.16, was = phase; if (run && !air && !sliding && !s.carry) phase += s.v * dt / stride; const beat = Math.sin(phase * Math.PI * 2);
  if (run && !air && !sliding && !s.wall && !s.carry) { const HOLD = 0.8 / stride; for (const g of m.feet) { const shift = g.q > 0 ? 0.5 : 0, p = (phase + shift) % 1, before = (was + shift) % 1; if (p < HOLD) { if (before > p || !g.on) { g.x = X + g.q * 0.12 + m.vx * 0.02; g.d = Dd + 0.42 - p * stride; g.on = true; if (Math.abs(m.vx) > 5) dust(g.x, y, g.d, 2, 2, s.v * 0.5); } g.y = clamp(floorAt(s, g.x, g.d), y - 0.35, y + 0.35); } else { g.on = false; const u = (p - HOLD) / (1 - HOLD); g.x = ease(g.x, X + g.q * 0.12 + m.vx * 0.03, 30, dt); g.d = Dd + lerp(-0.42, 0.42, u * u * (3 - 2 * u)); g.y = y + Math.sin(u * Math.PI) * (0.38 + s.v * 0.006) + (u < 0.4 ? 0.12 : 0); } } }
  else if (sliding) { m.feet[0].x = X - 0.1; m.feet[0].d = Dd + 0.85; m.feet[0].y = y + 0.02; m.feet[1].x = X + 0.3; m.feet[1].d = Dd + 0.28; m.feet[1].y = y + 0.02; if ((m.trail += dt) > 0.025) { m.trail = 0; dust(X, y, Dd + 0.5, 2, 3, s.v * 0.45, 0.16); } }
  else if (air || s.carry) { const u = clamp(s.vy / 9, -1, 1), L = m.lead = m.lead || 1; for (const g of m.feet) { const front = g.q === L; g.on = false; g.x = ease(g.x, X + g.q * 0.15, 30, dt); g.d = Dd + (front ? 0.42 - Math.max(0, u) * 0.05 : lerp(0.2, -0.6, (u + 1) / 2)); g.y = y + (front ? lerp(0.05, 0.5, (u + 1) / 2) : lerp(0.12, 0.28, (u + 1) / 2)); } }
  else if (!s.wall) { const hit = footwork(m, X, Dd, y, dt, 1, duck ? 0.34 : 0.22); if (hit > 5) dust(X, y, Dd, 2, 2); }
  // The body: turns and leans into a move, sinks on landing, drops flat back into a slide
  const squash = m.land > 0 ? Math.sin(m.land / 0.2 * Math.PI) * 0.34 * m.hard : 0, turned = run ? clamp(m.vx / Math.max(9, s.v) * 1.1, -0.85, 0.85) : clamp(m.vx * 0.05, -0.4, 0.4), rate = sliding || duck ? 34 : 20;
  m.hip = ease(m.hip, sliding ? 0.26 : duck ? 0.4 : air ? 0.86 : m.brake > 0 ? 0.62 : fightOn ? 0.76 : 0.82, rate, dt); m.pitch = ease(m.pitch, sliding ? 0.95 : duck ? -0.75 : air ? (s.vy > 0 ? -0.3 : 0.05) : m.brake > 0.1 ? 0.35 : run ? -0.2 - clamp((s.top - s.v) * 0.02, 0, 0.2) : inn ? -0.3 : -0.1, rate, dt); m.yaw = ease(m.yaw, -turned, 22, dt); m.roll = ease(m.roll, clamp(m.vx * -0.034, -0.5, 0.5) + (sliding ? 0.2 : 0), 20, dt);
  if (s.safe > 0 && s.t * 16 % 2 < 0.8 && s.mode !== 'lose') return;
  const cutting = swing > 0 ? 1 - swing / 0.18 : -1, arm = cutting >= 0 ? 1.5 : 0;
  if (s.mode === 'lose') { at(s.x, Math.max(y, 0) + 0.25, s.d, -1.5, 0, 0); man(C.hero, C.limb, 0, arm, 0, true, C.limb); } else if (s.wall) { m.cling = ease(m.cling || 0, SPARE - 0.25, 18, dt); at(s.x + s.wall * m.cling, y, s.d, -0.12, 0, s.wall * 0.95); phase += s.v * dt / stride; man(C.hero, C.limb, beat, arm, 0, true, C.limb); }
  else { const hip = m.hip - squash + (run && !air && !sliding ? Math.abs(beat) * 0.09 - 0.03 : fightOn ? Math.sin(s.t * 5) * 0.015 : 0) + (m.push > 0 ? 0.06 : 0); atHip(X, y, Dd, m.pitch, m.yaw, m.roll, hip); const h = hips(), fx = -Math.sin(m.yaw), fz = -Math.cos(m.yaw), keep = base.clone(); h.forEach((q, n) => leg(C.limb, q, m.feet[n], fx, fz)); base.copy(keep); man(C.hero, C.hero, run && !air && !sliding ? beat : air ? 0.7 : fightOn ? 0.35 : 0, arm, 0, false, C.limb); }
  // The weapon. A swing is one flat sweep in front of him
  const a = cutting >= 0 ? (1.9 - cutting * 3.8) * (s.fight ? s.side : 1) : 0, long = 1.35 + (has(s, 'reach') ? 0.6 : 0), held = cutting < 0;
  if (guard > 0) { box(C.blade, 0, 1.35, -0.62, s.weapon === 'hammer' ? 1.3 : 1.7, 0.12, 0.12, 0, 0, s.side * 0.5); if (s.weapon === 'hammer') box(C.blade, s.side * 0.55, 1.35 + 0.3, -0.62, 0.5, 0.5, 0.6, 0, 0, s.side * 0.5); return; }
  if (s.weapon === 'sword') held ? box(C.blade, 0.5, 1.05, 0.5, 0.09, 0.13, long, 0.5) : box(C.blade, Math.sin(-a) * long * 0.7, 1.15, -Math.cos(a) * long * 0.7, 0.12, 0.08, long * 1.2, 0, a);
  if (s.weapon === 'hammer') { const px = held ? 0.5 : Math.sin(-a) * 1.1, pz = held ? 0.55 : -Math.cos(a) * 1.1; box(C.manDark, px * (held ? 1 : 0.6), held ? 1.1 : 1.15, pz * 0.6, 0.1, 0.1, 1.3, held ? 0.5 : 0, held ? 0 : a); box(C.blade, px, held ? 0.72 : 1.15, held ? 1 : pz * 1.15, 0.5, 0.5, 0.7, 0, held ? 0 : a); }
  if (s.weapon === 'hook') { box(C.blade, 0.5, 0.95, 0.1, 0.3, 0.3, 0.12); if (hook > 0 && hookAt) { home(); const dx = hookAt[0] - s.x, dd = hookAt[2] - s.d, n = Math.hypot(dx, dd); box(C.blade, s.x + dx / 2, y + 1.05, -(s.d + dd / 2), 0.09, 0.09, n, 0, Math.atan2(-dx, dd)); } }
}
// A stick from one point, by pitch (0 up, half pi towards you) and yaw. Gives back its far end
function rod(color, x, y, z, pitch, yaw, len, w, l) { const a = Math.sin(pitch) * Math.sin(yaw), b = Math.cos(pitch), c = Math.sin(pitch) * Math.cos(yaw); box(color, x + a * len / 2, y + b * len / 2, z + c * len / 2, w, len, l, pitch, yaw); return [x + a * len, y + b * len, z + c * len]; }
const POSES = { // [pitch, yaw] wound up, then at the end of the swing. Cuts come from alternating sides
  cut: [[[-0.45, 0.3], [2, -0.2]], [[1.15, 2], [1.75, -1.2]]], low: [[[2.15, 2], [2.1, -1.7]]], high: [[[1.2, 2.1], [1.45, -1.7]]], slam: [[[-0.8, 0], [1.95, 0]]]
};
const ARMS = { goon: [0.75, 0.13, C.manDark], blade: [1.2, 0.11, C.white], twin: [0.85, 0.1, C.white], brute: [1.35, 0.32, C.bossDark], king: [1.6, 0.16, C.white] };
let tick0 = 0; // this frame's time, for their feet
function foeView(s, f, e, d) {
  if (e.dead) return; const k = FOES[e.k].size, a = f && f.atk && f.atk.foe === e ? f.atk : null, lead = GATES[s.gate].lead, Y = e.y || 0; let b = a && a.blows[a.i], left = b ? b.t - a.t : 9; const now = b;
  if (b && b.far) { let j = a.i; while (j < a.blows.length - 1 && b.k !== 'slam' && left < WAVE - 0.12) { b = a.blows[++j]; left += b.t; } if (b.k !== 'slam') left -= WAVE; } // a wave leaves him well before it reaches you
  const broken = f && f.combo && f.combo.foe === e, D = d + e.z, king = e.k === 'king';
  const wind = b && b.far ? clamp(1 - (left - lead) / 0.5, 0, 1) : b ? clamp((a.t + (a.i ? 0.1 : 0)) / Math.max(0.1, (b.t - lead) * 0.75), 0, 1) : 0, go = b && left < lead ? Math.pow(1 - Math.max(0, left) / lead, 2.2) : 0, red = b && b.k !== 'cut', bob = Math.sin(s.t * 3 + e.hx * 2) * 0.03, open = !broken && e.open > 0, back = e.recoil / 0.34, hit = (e.flinch > 0 ? e.flinch * 2.2 : 0) + back * 0.9;
  if (f) { home(); if (!f.combo && target(s) === e && e.z < 5) disc(C.white, e.x, 0.03, -D, 1.35 * k, 1.35 * k, 0.03, Math.PI / 2); }
  const idle = f && !king && f.front !== e && !a && !e.open; // those waiting their turn are pale, so the one to watch stands out
  const body = broken ? C.gold : open ? C.open : king ? C.boss : idle ? C.far : C.man, dark = broken ? C.dim : king ? C.bossDark : idle ? C.farDark : C.manDark;
  let o = stood.get(e); if (!o) stood.set(e, (o = newFeet(e.x, D))); footwork(o, e.x, D - go * 0.35, Y, tick0, k, 0.24); if (Y > 0.05) for (const t of o.feet) { t.x = e.x + t.q * 0.2 * k; t.d = D + 0.25 * k + t.q * 0.2; t.y = Y + (t.q > 0 ? 0.35 : 0.1) * k; t.t = 1; } const pace = Math.min(1, Math.hypot(e.x - (o.lx === undefined ? e.x : o.lx), D - (o.ld === undefined ? D : o.ld)) / Math.max(0.001, tick0) / 5); if (tick0) { o.sway = ease(o.sway || 0, clamp((e.x - (o.lx === undefined ? e.x : o.lx)) / tick0 * 0.05, -0.3, 0.3), 14, tick0); o.lx = e.x; o.ld = D; }
  home(); disc(C.shade, e.x, 0.02, -D, k, k, 0.02, Math.PI / 2); const face = clamp((s.x - e.x) * 0.3, -0.7, 0.7);
  atHip(e.x, Y, D + hit * 0.5 - go * 0.35, broken ? 0.12 : go * 0.34 + pace * 0.12 - hit * 0.5, face, (broken ? 0.16 : 0) - (o.sway || 0), broken ? 0.46 : 0.8 - (b ? wind * 0.12 : 0.02) + Math.sin(s.t * 3 + e.hx * 2) * 0.012, k); { const keep = base.clone(); hips().forEach((q, n) => leg(dark, q, o.feet[n], Math.sin(face), Math.cos(face), k)); base.copy(keep); }
  const wide = e.k === 'brute' || king ? 0.8 : 0.62; box(body, 0, 1.12 + bob, 0, wide, 0.7, 0.38); box(dark, 0, 1.65 + bob, 0.03, 0.33, 0.34, 0.33); if (king) for (const x of [-0.13, 0, 0.13]) box(C.gold, x, 1.9 + bob, 0.03, 0.08, 0.2, 0.08);
  // Arms and weapon
  const [len, thick, plain] = ARMS[e.k], rest = [2.15, 0.45], set = b ? POSES[b.k][a.i % POSES[b.k].length] : null, mix = (p, q, t) => [lerp(p[0], q[0], t), lerp(p[1], q[1], t)], pose = broken ? [2.9, 0.4] : back > 0 ? mix([1.5, 0.9], [-0.9, 0.9], Math.min(1, (1 - back) * 3)) : open && !b ? [2.75, 1.3] : b ? (go > 0 ? mix(set[0], set[1], go) : mix(rest, set[0], wind)) : rest, color = red ? C.red : plain, side = wide / 2 + 0.1, y = 1.38 + bob;
  const arm = (x, p, yaw) => { const h = rod(body, x, y, 0, p, yaw, 0.55, 0.18, 0.2); return rod(color, ...h, p, yaw, len, thick, e.k === 'brute' ? 0.34 : 0.07); }; const tip = arm(-side, pose[0], pose[1]); if (e.k === 'twin') arm(side, pose[0], -pose[1]); else rod(body, side, y, 0, b ? 2 : 2.4, -0.5, 0.6, 0.18, 0.2);
  if (b && !red && GATES[s.gate].glint && left < lead + 0.02 && left > lead - 0.11) { box(C.white, ...tip, 0.5, 0.09, 0.09); box(C.white, ...tip, 0.09, 0.5, 0.09); }
  if (!f) return; home();
  // Overhead: yellow guard, red health
  const top = 2.35 * k + 0.1, bar = (color, y, h, n, of) => { const w = king ? 1.7 : 1.15; box(C.abyss, e.x, y, -D, w + 0.06, h + 0.06, 0.02); if (n > 0) box(color, e.x - w * (1 - n / of) / 2, y, -D + 0.03, w * n / of, h, 0.02); }; if (a && f.front !== e && !broken) { box(C.white, e.x, top + 0.35, -D, 0.16, 0.42, 0.1); box(C.white, e.x, top + 0.02, -D, 0.16, 0.14, 0.1); const n = Math.hypot(s.x - e.x, e.z); box(C.white, (e.x + s.x) / 2, 0.02, -(d + e.z / 2), 0.1, 0.02, n, 0, Math.atan2(s.x - e.x, e.z)); } else if (e.gmax && !broken && !king && !idle) { bar(C.gold, top, 0.13, e.guard, e.gmax); bar(C.red, top - 0.19, 0.07, e.hp, e.max); }
  // Red blows show where they will pass, pale first and then red
  if (now && now.far) { let t = now.t - a.t; for (let j = a.i; j < a.blows.length; j++) { const w = a.blows[j]; if (j > a.i) t += w.t; if (w.k !== 'slam') { if (t < WAVE) { const z = lerp(0.75, AWAY - 1, t / WAVE), h = w.k === 'low' ? 0.28 : 1.62; box(C.red, 0, h, -(d + z), ROOM * 2, 0.34, 0.24); if (w.k === 'low') box(C.pale, 0, 0.02, -(d + z), ROOM * 2, 0.02, 0.7); } } else if (t < 1.25) { box(C.pale, a.aim, 0.05, -(d + 0.9), 2.1, 0.03, 3.4); const g = clamp(1 - t / 1.25, 0, 1); box(C.red, a.aim, 0.065, -(d + 0.9), 2.1 * g, 0.03, 3.4 * g); } } }
  else if (red) { const on = left < lead, c = on ? C.red : C.pale; if (b.k === 'slam') { box(C.pale, a.aim, 0.05, -(d + 0.4), 1.9, 0.03, 3.6); const g = clamp(a.t / b.t, 0, 1); box(C.red, a.aim, 0.065, -(d + 2.2 - 1.8 * g), 1.9, 0.03, 3.6 * g); } else { const w = ROOM * 2 * (on ? clamp(go * 1.5 + 0.15, 0, 1) : 1), h = b.k === 'low' ? 0.28 : 1.62; box(c, on ? -ROOM + w / 2 : 0, h, -(d + 0.75), w, on ? 0.3 : 0.07, 0.1); } }
  // The beat: a square closing on him. Flick when it meets the inner one
  if (broken) { const c = f.combo, sq = (r, t, color) => { for (const q of [-1, 1]) { box(color, e.x + q * r, 1.1 * k, -D + 0.75, t, r * 2 + t, 0.04); box(color, e.x, 1.1 * k + q * r, -D + 0.75, r * 2 + t, t, 0.04); } }; sq(0.85, 0.07, C.white); if (c.seq) { const r = 0.85 + Math.max(0, BEAT - c.t) * 2.6; if (c.t < BEAT + GATES[s.gate].beat) sq(r, 0.09, Math.abs(c.t - BEAT) <= GATES[s.gate].beat ? C.gold : C.hero); } }
}
// ---------- Nobody leaves the picture. Moves the camera sideways and back by the least that fits everyone ----------
const SEEN = new THREE.Vector3();
function squeeze(points) { // [x, y, distance along the hall, how close to the screen's edge it may get]
  cam.updateMatrixWorld(); const t = Math.tan(cam.fov * Math.PI / 360) * cam.aspect; let lo = -1e9, hi = 1e9, m = 1; for (const [x, y, d, edge] of points) { SEEN.set(x, y, -d).applyMatrix4(cam.matrixWorldInverse); const w = -SEEN.z * edge * t; lo = Math.max(lo, SEEN.x - w); hi = Math.min(hi, SEEN.x + w); m = Math.min(m, edge); }
  const back = Math.max(0, (lo - hi) / (2 * m * t)); return [clamp(0, lo - m * t * back, hi + m * t * back), back];
}
function keepIn(s, dt) {
  const X = s.x + (me ? me.ox : 0), D = s.d + (me ? me.oz : 0), you = []; for (const q of [-0.65, 0.65]) for (const y of [0.1, 1.8]) you.push([X + q, s.y + y, D, 0.88]);
  const f = s.fight, all = you.slice(); if (f) for (const e of f.foes) if (!e.dead && e.z < 6 && (!f.combo || f.combo.foe === e)) all.push([e.x, 1, s.d + e.z, 0.86]);
  const [x, back] = f ? squeeze(all) : [0, 0]; aside = ease(aside, x, 9, dt); away = ease(away, back, 6, dt); cam.translateX(aside); cam.translateZ(away); cam.translateX(squeeze(you)[0]); // the last one is exact: you are never cut off, even mid-move
}
function drawView(s, dt) {
  boxes.n = discs.n = 0; const live = s.stop > 0 ? 0 : dt; swing = Math.max(0, swing - live); hook = Math.max(0, hook - dt); flinch = Math.max(0, flinch - dt); punch = Math.max(0, punch - dt); guard = Math.max(0, guard - live); shake = Math.max(0, shake - dt);
  tick0 = live; hall(s); for (let n = s.from; n < s.items.length; n++) { const i = s.items[n]; if (i.d - s.d > FAR) break; if (!i.done && i.d + (i.len || 0) > s.d - BACK) thing(s, i); }
  if (s.fight) { home(); box(C.line, 0, 0.012, -(s.d + 1.6), ROOM * 2, 0.02, 8); for (const e of s.fight.foes) foeView(s, s.fight, e, s.d); if (spark) { home(); const r = (spark.big ? 2.3 : 1.4) * (1.25 - spark.t * 4); for (const q of [0.4, -0.9, 1.6]) box(spark.big ? C.gold : C.white, spark.x, 1.3, -(s.d + spark.z), r, 0.07, 0.07, 0, 0, q); if ((spark.t -= dt) <= 0) spark = null; } }
  hero(s, live);
  bits = bits.filter((b) => (b.t -= live) > 0); for (const b of bits) { b.x = clamp(b.x + b.vx * live, -ROOM + 0.3, ROOM - 0.3); b.vy -= 20 * live; b.y = Math.max(b.low || 0.2, b.y + b.vy * live); b.d += b.vd * live; b.r += b.vr * live; at(b.x, b.y, b.d, b.r, b.r * 0.5, b.r * 0.7); const k = Math.min(1, b.t * 4); box(b.color, 0, 0, 0, b.w * k, b.h * k, b.l * k); }
  for (const p of [boxes, discs]) { p.count = p.n; p.instanceMatrix.needsUpdate = p.instanceColor.needsUpdate = true; }
  lift += (Math.max(0, s.y) * 0.45 - lift) * Math.min(1, dt * 6); const fast = s.mode === 'run' ? clamp((s.v - 14) / 16, 0, 1) : 0; wide += (fast - wide) * Math.min(1, dt * 3); const j = shake * 0.6, side = s.x * 0.7;
  near += ((s.fight || s.mode === 'win' ? 1 : 0) - near) * Math.min(1, dt * 5); const n = near, push = punch * 3, c = s.fight && s.fight.combo, aim = look = ease(look, c ? c.foe.x * 0.6 : s.x * 0.2, 11, dt); orbit += ((c ? (c.foe.x + s.x > 0.5 ? -2.3 : 2.3) : 0.3) - orbit) * Math.min(1, dt * 7); const fx = s.x * 0.25 + orbit; // fights bring the camera down behind his shoulder
  cam.position.set(lerp(side, fx, n) + (Math.random() - 0.5) * j, lerp(6.9 + lift, 4.2 - push * 0.4, n) + (Math.random() - 0.5) * j, -(s.d - lerp(7, 5.3 - push, n))); cam.lookAt(lerp(side * 1.05, aim, n), lerp(0.6 + lift * 0.8, 0.8, n), -(s.d + lerp(6.6, 2.2, n))); cam.fov = lerp(70 + wide * 12, 63, n); if (me) { const sink = (me.land > 0 ? Math.sin(me.land / 0.2 * Math.PI) * me.hard * 0.3 : 0) + (s.slide > 0 && s.mode === 'run' ? 0.55 : 0); dipped = ease(dipped, sink, 16, dt); tilt = ease(tilt, clamp(me.vx * -0.0045, -0.06, 0.06), 9, dt); cam.position.y -= dipped; cam.rotateZ(tilt); cam.fov += dipped * 5; } cam.updateProjectionMatrix(); keepIn(s, dt); R.render(scene, cam);
}
function sizeView(w, h, dpr) { R.setPixelRatio(dpr); R.setSize(w, h, false); cam.aspect = w / h; cam.updateProjectionMatrix(); }
