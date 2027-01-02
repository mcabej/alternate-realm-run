// The rules, with no drawing in here. Distances are in metres: x across the hall, y up, d along it.
const HALF = 3.4, RISE = 31, FALL = 47, JUMP = 10.3, SIDE = 17, // RISE and FALL: gravity on the way up and down, so a jump hangs less and lands hard. SIDE: fastest sideways, metres a second
  TALL = 1.7, LOW = 0.8;

// ---------- Tuning. Change numbers here first. ----------
// speed: metres a second. level: how nasty the pieces get. hold: seconds a chain lasts without a cut.
// In fights, pace: how slowly they swing. lead: when the swing itself starts. window: how early a parry counts. beat: how far off the beat still counts. glint: a flash when the swing starts.
// first: the most a first strike takes off a guard. tough: scales guards. rest: scales the breaks between attacks. twist: how much they vary their timing. joint: how often two of them attack in one go. noHeal: combos on the beat give no life back
const GATES = {
  D: { speed: 14, level: 1, hold: 3.6, lives: 5, pace: 1.15, lead: 0.42, window: 0.26, beat: 0.17, glint: true, first: 0.6, tough: 1, rest: 1.2, twist: 0, joint: 0 },
  C: { speed: 16, level: 1.6, hold: 3.2, lives: 4, pace: 1, lead: 0.38, window: 0.22, beat: 0.15, glint: true, first: 0.5, tough: 1.1, rest: 1, twist: 0.1, joint: 0.15 },
  B: { speed: 18, level: 2.2, hold: 2.8, lives: 4, pace: 0.9, lead: 0.34, window: 0.19, beat: 0.13, glint: true, first: 0.42, tough: 1.25, rest: 0.8, twist: 0.2, joint: 0.35 },
  A: { speed: 21, level: 3, hold: 2.5, lives: 3, pace: 0.77, lead: 0.3, window: 0.155, beat: 0.12, glint: false, first: 0.34, tough: 1.45, rest: 0.6, twist: 0.35, joint: 0.5 },
  S: { speed: 25, level: 3, hold: 2.2, lives: 3, pace: 0.64, lead: 0.265, window: 0.13, beat: 0.1, glint: false, first: 0.25, tough: 1.55, rest: 0.3, twist: 0.6, joint: 0.8, noHeal: true }
};
const TIERS = Object.keys(GATES), PAYS = [1, 2, 3, 5, 8];
// reach, turn and hold are for the run. hit: guard a tap wears off, scaled by guarded while he is covered, parried once you have parried him and dodged once you have dodged a red blow.
// beat: seconds between taps. commit: how much of that you cannot parry in. parry: scales the parry window
const WEAPONS = {
  sword: { name: 'Sword', text: 'Easiest to parry with, and hits hardest after a parry.', reach: 1.35, turn: 21, hold: 1.35, hit: 1, guarded: 0.5, parried: 2.3, dodged: 1.7, beat: 0.27, commit: 0, parry: 1.15 },
  hammer: { name: 'Hammer', text: 'Batters guards and shields, but you can’t parry mid-swing.', reach: 1.25, turn: 14, hold: 1, hit: 2, guarded: 0.62, parried: 1.7, dodged: 1.7, beat: 0.5, commit: 0.2, parry: 0.95, smash: true },
  hook: { name: 'Hook', text: 'Cuts from far away. Deadly after you dodge a black blow.', reach: 2.5, turn: 19, hold: 1, hit: 0.8, guarded: 0.5, parried: 1.9, dodged: 2.8, beat: 0.2, commit: 0, parry: 1 }
};
const POWERS = {
  jump: { name: 'Double jump', text: 'Jump again in the air' }, steady: { name: 'Steady hands', text: 'Parries are easier to time' }, reach: { name: 'Long blade', text: 'Cut from further away on the run' }, heavy: { name: 'Heavy combos', text: 'Combos hit half as hard again' },
  smash: { name: 'Breaker', text: 'Run through shields, wear guards down faster' }, blood: { name: 'Life steal', text: 'A life every 25 chain' }, greed: { name: 'Greed', text: 'Double pay, one life less' }, bounce: { name: 'Ricochet', text: 'Every third cut hits another' }
};
const SECTIONS = 3, PIECES = 6, GAP = 7, WALL_TIME = 1.75, FULL = 100;

// ---------- Pieces of hall. The crowded line builds your chain and first strike, the other one is safer. Half of them come out mirrored ----------
// enemy(z, x) shield(z, x) lancer(z, x) low(z, x0, x1) high(z, x0, x1) tall(z, x0, x1, length) pit(z, x0, x1, length) deck(z, x0, x1, length, height) saw(z, x, swing) climber(z, side)
const PARTS = {
  pack: { lv: 1, len: 24, make: (p) => { [[4, -2.4], [7, -1.2], [10, 0], [13, 1.2], [16, 2.4]].forEach(([z, x]) => p.enemy(z, x)); p.shield(19, 2.6); p.enemy(21, -1); } },
  shieldWall: { lv: 1, len: 22, make: (p) => { [-2, 0, 2].forEach((x) => p.shield(9, x)); [-2, 0, 2].forEach((x) => p.enemy(12.5, x)); p.enemy(17, 0); } },
  leap: { lv: 1, len: 26, make: (p) => { p.enemy(3, -1.6); p.pit(6, -HALF, HALF, 6.5); p.enemy(16, 1.8); p.enemy(18, 0.6); p.enemy(20, -0.6); } },
  chasm: { lv: 1, len: 30, make: (p) => { p.pit(6, -HALF, HALF, 19); p.climber(11, 1); p.climber(16, 1); p.climber(21, 1); } },
  fork: { lv: 1, len: 28, make: (p) => { p.tall(7, -0.7, 0.7, 12); p.lancer(22, -2); p.enemy(10, -2); p.enemy(14, -2.4); p.enemy(17, -2); p.high(12, 0.7, HALF); } },
  deck: { lv: 1, len: 32, make: (p) => { p.deck(5, -HALF, -0.5, 20, 1.9); [12, 15, 18, 21].forEach((z) => p.enemy(z, -2, 1.9)); p.low(12, -0.5, HALF); p.high(20, -0.5, HALF); p.enemy(16, 1.6); } },
  hurdles: { lv: 1, len: 32, make: (p) => { p.low(7, -HALF, HALF); p.enemy(13, -1.5); p.enemy(15, 1.5); p.high(21, -HALF, HALF); p.enemy(26, 1); p.enemy(28, -1); } },
  lancers: { lv: 1.5, len: 32, make: (p) => { p.lancer(18, -1.5); p.enemy(9, 2.2); p.enemy(12, -2.2); p.lancer(27, 1.5); p.enemy(20, 0); } },
  ledge: { lv: 1.5, len: 30, make: (p) => { p.pit(6, -HALF, 0.9, 18); p.shield(15, 2.2); p.climber(11, -1); p.climber(15, -1); p.climber(19, -1); } },
  saws: { lv: 1.5, len: 32, make: (p) => { p.saw(8, 0, 2.4); p.saw(16, 0, 2.4); p.saw(24, 0, 2.4); p.enemy(12, -2.6); p.enemy(12, 0); p.enemy(20, 2.6); p.enemy(20, 0); } },
  islands: { lv: 1.5, len: 34, make: (p) => { p.pit(5, -HALF, HALF, 6.5); p.enemy(14.5, -1.8); p.enemy(14.5, 1.8); p.pit(18, -HALF, HALF, 6.5); p.shield(30, 0); p.enemy(32, 0); } },
  crowd: { lv: 1.5, len: 28, make: (p) => { p.tall(8, -0.6, 0.6, 14); [9, 12, 15, 18].forEach((z, i) => p.enemy(z, i % 2 ? -2.7 : -1.5)); p.shield(20.5, -2.1); p.low(15, 0.6, HALF); } },
  corridor: { lv: 2, len: 34, make: (p) => { p.tall(9, -HALF, -1.3, 9); p.tall(9, 1.3, HALF, 9); p.lancer(24, 0); p.enemy(14, 0); p.enemy(28, -2); p.enemy(28, 2); } },
  highRoad: { lv: 2, len: 42, make: (p) => { p.deck(4, -HALF, -0.8, 13, 1.9); p.deck(18, 0.8, HALF, 16, 1.9, true); p.pit(12, -0.8, HALF, 5); p.enemy(11, -2, 1.9); p.enemy(25, 2, 1.9); p.enemy(28, 2, 1.9); p.enemy(31, 2, 1.9); p.shield(24, -1.6); p.saw(31, -1.7, 1.2); } },
  gauntlet: { lv: 2, len: 40, make: (p) => { p.shield(7, -2.2); p.shield(7, 0); p.enemy(10, -2.2); p.enemy(10, 0); p.high(16, -HALF, 0.8); p.low(16, 0.8, HALF); p.lancer(30, 0); p.enemy(22, -2.6); p.enemy(25, 2.6); } },
  bigChasm: { lv: 2.5, len: 46, make: (p) => { p.pit(6, -HALF, HALF, 34); p.climber(11, -1); p.climber(15, -1); p.climber(27, 1); p.climber(31, 1); p.deck(20.5, -1.2, 1.2, 5, 0.2, true); } },
  sawDeck: { lv: 2.5, len: 38, make: (p) => { p.deck(5, 0.4, HALF, 24, 1.9); p.saw(17, 1.9, 1, 1.9); p.enemy(13, 1.9, 1.9); p.enemy(21, 1.9, 1.9); p.enemy(25, 1.9, 1.9); p.lancer(27, -1.5); p.low(12, -HALF, 0.4); p.enemy(19, -2.4); } },
  storm: { lv: 3, len: 42, make: (p) => { p.lancer(20, -2); p.lancer(24, 2); p.saw(12, 0, 2.4); p.low(28, -HALF, HALF); p.lancer(38, 0); p.enemy(16, 0); p.enemy(33, -2.2); p.enemy(33, 2.2); } }
};

// ---------- Setting up ----------
const clamp = (v, a, b) => Math.max(a, Math.min(b, v)), lerp = (a, b, k) => a + (b - a) * k;
function rand(s) { s.seed = (s.seed * 1664525 + 1013904223) >>> 0; return s.seed / 4294967296; }
const between = (s, a, b) => a + rand(s) * (b - a), choose = (s, list) => list[Math.floor(rand(s) * list.length)];
const has = (s, k) => s.powers.includes(k), weapon = (s) => WEAPONS[s.weapon], maxLives = (s) => GATES[s.gate].lives - (has(s, 'greed') ? 1 : 0);

function newRun(gate, weaponName, seed) { return enterGate({ gate, weapon: weaponName, seed: (seed || Math.random() * 4e9) >>> 0, depth: 1, pot: 0, powers: [], best: 0 }, 9); }
function goDeeper(s) { s.depth++; s.gate = TIERS[Math.min(TIERS.length - 1, TIERS.indexOf(s.gate) + 1)]; return enterGate(s, s.lives + 1); }
function enterGate(s, lives) {
  const T = GATES[s.gate], extra = Math.max(0, s.depth - 1 - (TIERS.length - 1)); // past S it just keeps getting faster
  Object.assign(s, { mode: 'run', t: 0, d: 0, x: 0, y: 0, tx: 0, vy: 0, v: T.speed, top: T.speed * (1 + extra * 0.07), slide: 0, ground: true, air: 0, jumps: 0, wall: 0, wallTime: 0, wallLast: 0, safe: 0, slow: 0, carry: 0, wantJump: 0, lives: Math.min(lives, maxLives(s)), chain: 0, hold: 0, bestChain: 0, charge: 0, cuts: 0, hits: 0, blows: 0, answered: 0, combos: 0, lock: 0, commit: 0, want: 0, quiet: 0, late: 0, side: 1, lunge: null, bounce: 0, stop: 0, fight: null, ev: [], items: [], pits: [], decks: [], walls: [] });
  build(s, T); return s;
}
const CUTTABLE = ['enemy', 'shield', 'lancer', 'climber'];
function build(s, T) {
  let at = 34, last = ''; const L = s.items, add = (o) => { L.push({ done: false, ...o }); };
  const lay = (name, flip, base) => {
    const m = flip ? -1 : 1, span = (a, b) => (m > 0 ? [a, b] : [-b, -a]), z = (v) => base + v;
    PARTS[name].make({
      enemy: (d, x, y = 0) => add({ t: 'enemy', d: z(d), x: x * m, y }), shield: (d, x, y = 0) => add({ t: 'shield', d: z(d), x: x * m, y }), lancer: (d, x) => add({ t: 'lancer', d: z(d), x: x * m, y: 0, st: 0, w: 0 }), climber: (d, side) => add({ t: 'climber', d: z(d), x: HALF * side * m, y: 1.5 }),
      low: (d, a, b) => add({ t: 'low', d: z(d), r: span(a, b) }), high: (d, a, b) => add({ t: 'high', d: z(d), r: span(a, b) }), tall: (d, a, b, len) => add({ t: 'tall', d: z(d), r: span(a, b), len }), saw: (d, x, swing, y = 0) => add({ t: 'saw', d: z(d), x0: x * m, x: x * m, y, swing, ph: rand(s) * 6.28 }),
      pit: (d, a, b, len) => s.pits.push({ d: z(d), r: span(a, b), len }), deck: (d, a, b, len, h, flat) => s.decks.push({ d: z(d), r: span(a, b), len, h, ramp: flat ? 0 : 4.5 })
    });
    return base + PARTS[name].len + GAP * (T.speed / 16);
  };
  const names = Object.keys(PARTS), used = [];
  for (let k = 0; k < SECTIONS; k++) {
    const lv = Math.min(3, T.level + k * 0.5 + (s.depth - 1) * 0.3), fit = names.filter((n) => PARTS[n].lv <= lv);
    for (let i = 0; i < PIECES; i++) { let n = choose(s, fit); for (let j = 0; j < 8 && (n === last || used.slice(-4).includes(n) || (lv > 2 && PARTS[n].lv < 1.5 && rand(s) < 0.5)); j++) n = choose(s, fit); if (s.gate === 'D' && s.depth === 1 && k === 0 && i < 3) n = ['pack', 'hurdles', 'leap'][i]; /* the easiest gate always opens gently */ last = n; used.push(n); at = lay(n, rand(s) < 0.5, at); }
    at += 12; add({ t: 'arena', d: at, boss: k === SECTIONS - 1, ...makeGroup(s, k, T.level + (s.depth - 1) * 0.3) }); s.end = at; // every section ends in a fight
    if (k < SECTIONS - 1) { at += 12; const left = Object.keys(POWERS).filter((p) => !has(s, p) && !(p === 'smash' && weapon(s).smash) && !L.some((i) => i.t === 'gate' && i.p === p)); const a = choose(s, left), b = choose(s, left.filter((p) => p !== a)); if (a && b) { add({ t: 'gate', d: at + 14, side: -1, p: a }); add({ t: 'gate', d: at + 14, side: 1, p: b }); at += 30; } }
  }
  s.names = used; s.total = L.filter((i) => CUTTABLE.includes(i.t)).length; L.sort((a, b) => a.d - b.d); s.from = 0;
}

// ---------- What you can do ----------
const active = (s) => s.mode === 'run' || s.mode === 'fight';
function jump(s) {
  if (!active(s)) return; s.wantJump = 0.14;
}
function tryJump(s) {
  if (s.wall) { s.wallLast = s.wall; s.wall = 0; s.vy = JUMP * 0.95; s.wantJump = 0; s.ev.push(['jump']); return; }
  if (s.ground || s.air < 0.11) { s.vy = JUMP; s.ground = false; s.air = 1; s.slide = 0; s.jumps = 0; s.wantJump = 0; s.ev.push(['jump']); }
  else if (has(s, 'jump') && s.jumps < 1) { s.vy = JUMP * 0.95; s.jumps++; s.wantJump = 0; s.ev.push(['jump']); }
}
function slide(s) { if (!active(s) || s.wall) return; if (!s.ground) s.vy = Math.min(s.vy, -24); if (s.mode === 'run') s.v = Math.max(s.v, s.top * 1.22); s.slide = 0.62; // a slide starts with a burst of speed
  s.ev.push(['slide']); }
const height = (s) => (s.slide > 0 ? LOW : TALL), holdTime = (s) => GATES[s.gate].hold * weapon(s).hold, reach = (s) => weapon(s).reach + (has(s, 'reach') ? 0.8 : 0), smashes = (s) => weapon(s).smash || has(s, 'smash');

// Pay: up to 500 a gate, for cutting the crowd, answering blows and staying unhurt
function score(s) { return 40 * Math.min(1, s.cuts / (s.total * 0.65)) + 35 * (s.blows ? s.answered / s.blows : 1) + 25 * Math.max(0, 1 - s.hits / 4); }
function payFor(s) { const n = score(s), base = n >= 88 ? 500 : n >= 74 ? 400 : n >= 58 ? 300 : n >= 42 ? 200 : 100; s.base = base; return base * PAYS[Math.min(PAYS.length, s.depth) - 1] * (has(s, 'greed') ? 2 : 1); }
function cut(s, i, free) {
  i.done = true; i.cut = true; s.cuts++; s.chain++; s.bestChain = Math.max(s.bestChain, s.chain); s.hold = holdTime(s); s.charge = Math.min(FULL, s.charge + 3.2 + Math.min(4, s.chain / 10)); if (!free) s.stop = 0.028; s.ev.push(['cut', i.x, i.y, i.d, i.t]);
  if (has(s, 'blood') && s.chain % 25 === 0 && s.lives < maxLives(s)) { s.lives++; s.ev.push(['life']); }
  if (!free && has(s, 'bounce') && ++s.bounce % 3 === 0) { const n = s.items.find((o) => !o.done && CUTTABLE.includes(o.t) && o.d > s.d + 1 && o.d < s.d + 16); if (n) cut(s, n, true); }
}
function hurt(s, why) {
  if (s.safe > 0 || s.carry) return false; s.lives--; s.hits++; s.chain = 0; s.hold = 0; s.safe = 1.1; s.slow = 1; s.stop = 0.09; s.ev.push(['hurt', why]); if (s.lives <= 0) { s.mode = 'lose'; s.why = why; s.ev.push(['lose']); } return true;
}

// ---------- One tick ----------
function floorAt(s, x, d) {
  let f = 0; for (const p of s.pits) if (d > p.d && d < p.d + p.len && x > p.r[0] && x < p.r[1]) { f = -99; break; }
  for (const k of s.decks) if (d > k.d && d < k.d + k.len && x > k.r[0] - 0.15 && x < k.r[1] + 0.15) f = Math.max(f, k.ramp ? k.h * clamp((d - k.d) / k.ramp, 0, 1) : k.h); return f;
}
const solid = (s, x, d) => s.items.some((i) => i.t === 'tall' && d > i.d - 0.2 && d < i.d + i.len && x > i.r[0] - 0.35 && x < i.r[1] + 0.35);
function step(s, dt) {
  if (s.stop > 0) { s.stop -= dt; return; } if (!active(s)) return; s.t += dt; s.safe = Math.max(0, s.safe - dt); s.slow = Math.max(0, s.slow - dt * 0.8); s.slide = Math.max(0, s.slide - dt);
  if (s.mode === 'run' && s.chain && (s.hold -= dt) <= 0) { s.ev.push(['drop', s.chain]); s.chain = 0; }
  const run = s.mode === 'run', want = s.top * (1 + Math.min(1, s.chain / 40) * 0.28) * (1 - s.slow * 0.45); s.v = run ? lerp(s.v, want, 1 - Math.exp(-4 * dt)) : 0; s.d += s.v * dt;
  // Across
  const lim = run ? HALF : 3.1, goal = clamp(s.tx, -lim, lim), gap = goal - s.x, quick = Math.min(run ? SIDE : 9.5, Math.abs(gap) * (run ? weapon(s).turn : 22) + 2), nx = s.x + Math.sign(gap) * Math.min(Math.abs(gap), quick * dt); // the + 2 makes it stop dead instead of easing to a halt
  if (!run || s.carry) s.x = nx; else if (!s.wall && !(solid(s, nx, s.d) && !solid(s, s.x, s.d)) && !(floorAt(s, nx, s.d) - s.y > 0.55)) s.x = nx;
  // Up and down
  s.wantJump -= dt; if (s.wantJump > 0) tryJump(s);
  if (s.carry) { s.y = lerp(s.y, 1.6, 1 - Math.exp(-9 * dt)); if (s.d > s.carry) { s.carry = 0; s.vy = 0; s.safe = 0.7; } }
  else if (s.wall) {
    s.wallTime += dt; s.x = HALF * s.wall; s.y = lerp(s.y, 1.75, 1 - Math.exp(-9 * dt)); s.vy = 0;
    if (s.tx * s.wall < HALF - 0.5) { s.wallLast = s.wall; s.wall = 0; s.vy = 6.4; s.ev.push(['kick']); } else if (s.wallTime > WALL_TIME) { s.wallLast = s.wall; s.wall = 0; }
  } else {
    const f = floorAt(s, s.x, s.d); s.vy -= (s.vy > 0 ? RISE : FALL) * dt; s.y += s.vy * dt; const near = s.ground && f > -9 && s.y - f < 0.6 && s.vy <= 0;
    if ((s.y <= f || near) && s.vy <= 0 && s.y > f - 1.2) { if (!s.ground) s.ev.push(['land', s.air, s.vy]); s.y = f; s.vy = 0; s.ground = true; s.air = 0; s.jumps = 0; s.wallLast = 0; } else { s.ground = false; s.air += dt; }
    if (run && !s.ground && s.y > 0.15 && s.vy < 7.5 && Math.abs(s.x) > HALF - 0.3 && Math.abs(s.tx) > HALF + 0.2 && Math.sign(s.tx) !== s.wallLast) { s.wall = Math.sign(s.tx); s.wallTime = 0; s.jumps = 0; s.slide = 0; s.ev.push(['wall']); }
    if (s.y < -1.3) { const p = s.pits.find((q) => s.d > q.d - 1 && s.d < q.d + q.len + 1); s.safe = 0; hurt(s, 'pit'); s.carry = (p ? p.d + p.len : s.d) + 1.5; s.y = -1; s.wall = 0; }
  }
  run ? things(s, dt) : fight(s, dt);
}
function things(s, dt) {
  while (s.from < s.items.length && s.items[s.from].d + (s.items[s.from].len || 0) < s.d - 6) s.from++;
  for (let n = s.from; n < s.items.length; n++) {
    const i = s.items[n], away = i.d - s.d; if (away > 60) break; if (i.done) continue; const dx = i.x - s.x, gap = Math.abs(dx);
    switch (i.t) {
      case 'arena': if (away <= 0) startFight(s, i); break;
      case 'enemy': case 'climber': if (away < 1.5 && away > -0.8 && gap < reach(s) && Math.abs(s.y - i.y) < 1.7) cut(s, i); break;
      case 'shield': {
        if (away > 1.4 || away < -0.6) break; const up = s.y - i.y; if (Math.abs(up) > 2.2) break;
        if (gap < 1.15 && (smashes(s) || s.slide > 0 && up < 0.8 || up > 0.75 && s.vy < 0)) { cut(s, i); if (up > 0.75) { s.vy = 7.2; s.jumps = 0; } } else if (gap < 0.85 && away < 0.7 && up < 1.3) { if (hurt(s, 'shield')) i.done = i.cut = true; } break; }
      case 'lancer': { // he marks a line at where you are, then charges down it. Slip past him close enough and you cut him
        const lead = s.v * 1.35; if (i.st === 0 && away < lead) { i.st = 1; i.w = 0; i.aim = clamp(s.x, -2.9, 2.9); s.ev.push(['aim']); } if (i.st === 1) { i.w += dt; i.x = lerp(i.x, i.aim, 1 - Math.exp(-12 * dt)); if (i.w > 0.5) i.st = 2; } if (i.st === 2) i.d -= 11 * dt;
        const a = i.d - s.d; if (a < 1.2 && a > -1) { if (gap < 0.75 && s.y < 1.15 && a < 0.9) { if (hurt(s, 'lancer')) i.done = i.cut = true; } else if (gap < Math.max(1.75, reach(s)) && a < 0.35) cut(s, i); } break; }
      case 'low': if (Math.abs(away) < 0.45 && s.x > i.r[0] - 0.2 && s.x < i.r[1] + 0.2 && s.y < 0.7) hurt(s, 'low'); break;
      case 'high': if (Math.abs(away) < 0.45 && s.x > i.r[0] - 0.1 && s.x < i.r[1] + 0.1 && s.y + height(s) > 1.1 && s.y < 2.3) hurt(s, 'high'); break;
      case 'tall': if (away < 0.2 && away > -i.len && s.x > i.r[0] - 0.25 && s.x < i.r[1] + 0.25 && s.y < 3) hurt(s, 'tall'); break;
      case 'saw': i.x = i.x0 + Math.sin(i.ph + s.t * 2.3) * i.swing; if (Math.abs(away) < 0.55 && Math.abs(i.x - s.x) < 0.95 && s.y - i.y < 1.35 && s.y - i.y > -1) hurt(s, 'saw'); break;
      case 'gate': if (away < 0 && Math.sign(s.x || 1) === i.side) { s.items.forEach((o) => { if (o.t === 'gate' && Math.abs(o.d - i.d) < 1) o.done = true; }); s.powers = [...s.powers, i.p]; i.got = true; s.lives = Math.min(s.lives, maxLives(s)); s.ev.push(['power', i.p]); } break;
    }
    if (s.mode !== 'run') return;
  }
}
