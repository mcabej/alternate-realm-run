// The fighting: you stop, they come at you. Tap hits, a tap as the blow lands parries, red blows must be jumped, slid under or sidestepped.
// A parry or a dodged red blow leaves him open for a moment, and that is when hits count. Break his guard and you get a combo: two or three flicks, best on the beat. Uses the helpers in game.js.

// ---------- Tuning ----------
const FOES = { // guard: how much it takes to break him. hp: what combos take off once he is broken. size: how big he is drawn
  goon: { hp: 2, guard: 0, size: 0.95 }, blade: { hp: 3, guard: 13, size: 1.08 }, twin: { hp: 3, guard: 14, size: 1.02 }, brute: { hp: 6, guard: 17, size: 1.35 }, king: { hp: 18, guard: 23, size: 1.55 }
};
// Each blow is [kind, seconds since the one before], and the gate's pace scales the seconds. cut can be parried, the others are red
const MOVES = {
  goon: [[['cut', 1.15]]],
  blade: [[['cut', 1]], [['cut', 1], ['cut', 0.62]], [['cut', 1], ['high', 0.95]]],
  twin: [[['cut', 0.9], ['cut', 0.44], ['cut', 0.44]], [['cut', 0.9], ['cut', 0.44], ['low', 0.95]], [['cut', 0.9], ['cut', 0.44]]],
  brute: [[['slam', 1.35]], [['cut', 1.55]], [['low', 1.2], ['slam', 1.1]], [['cut', 1.35], ['cut', 1]]],
  side: [[['cut', 1.15]]] // whoever cuts in from the side: always one blow, and you can always parry it
};
// The king has three stages and goes through each list in order, so you can learn him. far: he jumps away, sends waves down the hall and comes back with a leap.
// flurry: parry every cut of it and his guard breaks on the spot
const KING = [
  [{ blows: [['cut', 1.1], ['cut', 0.62]] }, { blows: [['low', 1.1], ['cut', 0.9]] }, { blows: [['cut', 1], ['cut', 0.6], ['cut', 0.46]] }, { blows: [['slam', 1.25]] }],
  [{ far: true, blows: [['low', 1.75], ['low', 0.95], ['slam', 1.35]] }, { blows: [['cut', 1], ['cut', 0.5], ['high', 0.95]] }, { blows: [['cut', 1.6], ['cut', 0.46]] }, { far: true, blows: [['low', 1.65], ['high', 0.9], ['low', 0.95], ['slam', 1.3]] }, { blows: [['slam', 1.1], ['cut', 0.8]] }],
  [{ flurry: true, blows: [['cut', 1.3], ['cut', 0.5], ['cut', 0.5], ['cut', 0.5], ['cut', 0.85]] }, { far: true, blows: [['high', 1.6], ['low', 0.9], ['high', 0.9], ['slam', 1.25]] }, { blows: [['high', 1], ['low', 0.9], ['cut', 0.85]] }, { blows: [['slam', 1.05], ['slam', 0.85]] }]
];
const WAVE = 0.85, LEAP = 0.62, AWAY = 8.5; // seconds a wave takes to reach you, seconds he is in the air, and how far off he goes
const COMBOS = { // l and r may be swapped. dmg and sharp: off the beat and on it
  flurry: { name: 'Flurry', keys: 'lrl', dmg: 3, sharp: 4, text: 'fast cuts' }, launcher: { name: 'Launcher', keys: 'ddu', dmg: 4, sharp: 6, text: 'hits hardest' },
  sweep: { name: 'Sweep', keys: 'llr', dmg: 2, sharp: 3, text: 'hits them all' }, shove: { name: 'Shove', keys: 'ud', dmg: 1, sharp: 2, text: 'breaks the next one' }
};
const LATE = 0.06, SPOIL = 0.48, OPEN_FOR = { good: 0.95, perfect: 1.35, dodge: 1.15 }, BEAT = 0.42, OPEN_TIME = 2.8; // SPOIL: tap this long before a blow, but outside the parry window, and the window shrinks. Do it twice and it is gone
const GROUPS = [ // who waits at the first and second stop, by how nasty the gate is
  [[['goon', 'blade', 'goon']], [['goon', 'brute', 'goon'], ['goon', 'twin', 'goon']]], [[['goon', 'blade', 'goon'], ['goon', 'twin', 'goon']], [['goon', 'brute', 'blade'], ['blade', 'twin', 'goon']]],
  [[['blade', 'twin', 'goon'], ['goon', 'brute', 'goon']], [['blade', 'brute', 'goon'], ['twin', 'brute', 'goon']]], [[['blade', 'twin', 'goon'], ['blade', 'brute', 'goon']], [['twin', 'brute', 'blade'], ['blade', 'brute', 'twin']]]
];
const MORE = [[['goon', 'goon'], ['goon', 'blade']], [['goon', 'blade'], ['goon', 'twin']], [['goon', 'twin'], ['goon', 'blade', 'goon']], [['goon', 'blade'], ['goon', 'twin', 'goon']]]; // who steps in as others fall
const makeFoe = (k, x, z, more = 1, tough = 1) => ({ k, x, z, hx: x, hz: z, hp: FOES[k].hp * more, max: FOES[k].hp * more, guard: FOES[k].guard * tough, gmax: FOES[k].guard * tough, y: 0, side: Math.sign(x), rest: 0, open: 0, openBy: '', recoil: 0, heat: 0, pat: 5, flinch: 0, dead: false });
function makeGroup(s, n, level) {
  if (n === 2) return { foes: [makeFoe('king', 0, 3.3, 1 + (s.depth - 1) * 0.12, GATES[s.gate].tough)], more: [] }; const tier = level < 1.3 ? 0 : level < 2.1 ? 1 : level < 2.9 ? 2 : 3;
  return { foes: choose(s, GROUPS[tier][n]).map((k, i) => makeFoe(k, (i - 1) * 1.95, i === 1 ? 3.3 : 2.9, 1, GATES[s.gate].tough)), more: MORE[tier][n].slice() };
}

// ---------- Starting and finishing ----------
const alive = (f) => f.foes.filter((e) => !e.dead);
// One of them steps up to you and the rest circle further off. Your taps go to whoever is open, otherwise to the one in front
const target = (s) => { const f = s.fight, up = alive(f); return up.filter((e) => e.open > 0).sort((a, b) => b.open - a.open)[0] || (f.front && !f.front.dead ? f.front : null); };
const waiting = (f) => alive(f).filter((e) => e !== f.front && e.z < 5.8);
function stepUp(s, e) { const f = s.fight, old = f.front; if (!e || e === old) return; if (old && !old.dead) old.side = e.side || 1; e.side = 0; f.front = e; s.ev.push(['front', e.k]); }
function nextUp(s) { stepUp(s, alive(s.fight).sort((a, b) => Math.abs(a.x - s.x) + a.z - Math.abs(b.x - s.x) - b.z)[0]); }
function startFight(s, stop) {
  const share = s.charge / FULL * GATES[s.gate].first; stop.done = true; Object.assign(s, { mode: 'fight', d: stop.d, y: 0, vy: 0, wall: 0, carry: 0, ground: true, slide: 0, tx: clamp(s.tx, -3.1, 3.1), safe: 0.4, lock: 0, lunge: null, charge: 0 });
  s.fight = { foes: stop.foes, boss: !!stop.boss, stop, more: stop.more.slice(), share, atk: null, combo: null, wait: 1.1, done: 0, front: null, turn: 0, stage: 0, step: 0, far: false, push: 0, t: 0 }; s.fight.front = stop.foes.find((e) => !e.side);
  for (const e of stop.foes) e.guard = e.gmax * (1 - share); s.ev.push(['fight', Math.round(share * 100), !!stop.boss]);
}
function endFight(s) { if (s.fight.boss) { s.mode = 'win'; s.pay = payFor(s); s.pot += s.pay; s.ev.push(['win']); return; } s.fight = null; s.mode = 'run'; s.v = 7; s.safe = 0.5; s.hold = holdTime(s); s.ev.push(['go']); }
function die(s, e) { e.dead = true; e.hp = 0; s.chain++; s.bestChain = Math.max(s.bestChain, s.chain); s.ev.push(['kill', e.x, e.z, e.k]); if (s.fight.atk && s.fight.atk.foe === e) { s.fight.atk = null; } if (!s.fight.atk) s.fight.wait = Math.max(s.fight.wait, 0.45 + 0.4 * GATES[s.gate].rest); if (s.fight.front === e) nextUp(s); if (s.fight.more.length) { const taken = alive(s.fight).map((o) => o.side), n = makeFoe(s.fight.more.shift(), (taken.includes(-1) ? 1 : -1) * 2.5, 3, 1, GATES[s.gate].tough); n.z = 9; n.guard *= 1 - s.fight.share; s.fight.foes.push(n); s.ev.push(['join', n.k]); if (!s.fight.front || s.fight.front.dead) stepUp(s, n); } if (!alive(s.fight).length) { s.fight.done = s.fight.boss ? 0.7 : 0.75; s.fight.combo = null; } }

// ---------- Tap: parry if a blow is about to land, otherwise strike ----------
const parryWindow = (s) => GATES[s.gate].window * weapon(s).parry * (has(s, 'steady') ? 1.4 : 1);
const perfectWindow = (s) => Math.min(0.075, GATES[s.gate].window * 0.38);
const coming = (s) => { const a = s.fight.atk, b = a && a.blows[a.i]; return b && b.k === 'cut' && !a.parried && Math.abs(s.x - a.aim) < 1.15 ? b.t - a.t : 9; }; // seconds until a blow you could parry
const inTime = (s) => coming(s) <= parryWindow(s) * (s.fight.atk.early ? 0.45 : 1) && s.fight.atk.early < 2;
function tap(s) {
  const f = s.fight; if (s.mode !== 'fight' || f.done || f.combo || s.quiet > 0) return; const left = coming(s); // quiet: a second tap right after a parry is a nervous thumb, not a choice
  if (left < 9 && inTime(s)) { if (s.commit > 0) { s.want = 0.2; return; } return parry(s, f.atk, Math.abs(left) < perfectWindow(s)); }
  if (s.late > 0) { s.late = 0; s.ev.push(['late']); return; } if (left < SPOIL) { f.atk.early++; s.ev.push(['early']); }
  if (s.lock > 0 || !s.ground) return; const e = target(s); if (!e || e.z > 5) return; const w = weapon(s); s.lock = w.beat; s.commit = w.commit; s.slide = 0; s.side = -(s.side || 1); s.lunge = { foe: e, t: 0, dur: w.beat }; e.flinch = 0.12; s.ev.push(['hit', e.x, e.z, e.open > 0]); s.stop = Math.max(s.stop, e.open > 0 ? 0.035 : 0.02);
  if (e.k === 'goon') { e.hp -= 1; if (f.atk && f.atk.foe === e) { f.atk = null; f.wait = 0.45; } if (e.hp <= 0) die(s, e); return; }
  e.heat += w.hit; e.rest = 2; wear(s, e, w.hit * (e.open > 0 ? w[e.openBy] : w.guarded) * (has(s, 'smash') ? 1.5 : 1));
  if (f.atk || e.dead || f.combo || e.open > 0) return; if (e.heat >= e.pat) { e.pat = 3 + Math.floor(rand(s) * 3); attack(s, e, 0.8); } // hammer on a closed guard and he swings back. Heavy hits provoke him sooner
}
function parry(s, a, perfect) {
  const e = a.foe; a.parried = true; s.lock = s.commit = s.want = 0; s.quiet = 0.16; s.lunge = null; s.side = -(s.side || 1); e.recoil = 0.34; e.rest = 2.4; s.stop = perfect ? 0.13 : 0.07; s.chain++; s.bestChain = Math.max(s.bestChain, s.chain); s.ev.push(['parry', perfect, e.x, e.z]); answered(s);
  if (a.flurry && (a.caught = (a.caught || 0) + 1) >= a.flurry) { s.ev.push(['flurry']); return breakGuard(s, e); }
  if (perfect && !a.flurry) a.blows = a.blows.filter((b, i) => i <= a.i || b.foe !== e); // a perfect one stops the rest of his attack
  if (e.k === 'goon') return die(s, e); e.open = perfect ? OPEN_FOR.perfect : OPEN_FOR.good; e.openBy = 'parried'; wear(s, e, perfect ? 5 : 3); // a parried goon is finished
}
function answered(s) { s.blows++; s.answered++; }
function wear(s, e, n) { e.guard -= n; if (e.guard <= 0) breakGuard(s, e); }
function breakGuard(s, e) { const f = s.fight; e.guard = 0; stepUp(s, e); f.atk = null; f.far = false; f.combo = { foe: e, seq: '', t: 0, left: OPEN_TIME, sharp: true }; s.slide = 0; s.stop = 0.12; s.lunge = null; s.ev.push(['break', e.x, e.z]); }

// ---------- Combos ----------
const swapSides = (k) => k.replace(/[lr]/g, (c) => (c === 'l' ? 'r' : 'l')), fits = (seq) => Object.keys(COMBOS).filter((c) => COMBOS[c].keys.startsWith(seq) || swapSides(COMBOS[c].keys).startsWith(seq));
function flick(s, dir) {
  const f = s.fight, c = f && f.combo; if (!c || s.mode !== 'fight') return; if (c.seq) { if (c.t < 0.09) return; if (Math.abs(c.t - BEAT) > GATES[s.gate].beat) c.sharp = false; }
  const onBeat = c.sharp; c.seq += dir; c.t = 0; c.left = 1.15; c.foe.flinch = 0.14; s.side = dir === 'r' ? 1 : -1; s.lunge = { foe: c.foe, t: 0, dur: 0.3 }; s.stop = 0.04; const now = fits(c.seq), whole = now.find((n) => COMBOS[n].keys.length === c.seq.length); s.ev.push(['slash', dir, c.foe.x, c.foe.z, onBeat]); if (!now.length) finish(s, null); else if (whole) finish(s, whole);
}
function finish(s, name) {
  const f = s.fight, c = f.combo, e = c.foe, k = name && COMBOS[name], sharp = !!k && c.sharp, more = has(s, 'heavy') ? 1.5 : 1, dmg = (k ? (sharp ? k.sharp : k.dmg) : 1) * more; f.combo = null; f.wait = 0.75; s.stop = k ? 0.13 : 0.05; s.combos += k ? 1 : 0; s.ev.push(['combo', name, sharp, e.x, e.z]);
  const others = alive(f).filter((o) => o !== e); if (name === 'sweep') for (const o of others) { o.flinch = 0.2; if (o.k === 'goon') die(s, o); else { o.rest = 2; o.guard = Math.max(1, o.guard - (sharp ? 7 : 4)); } }
  const floor = e.k === 'king' && f.stage < 2 ? e.max * (2 - f.stage) / 3 : 0; e.hp = Math.max(floor, e.hp - dmg); if (e.hp <= 0) { die(s, e); if (sharp && !GATES[s.gate].noHeal && s.lives < maxLives(s)) { s.lives++; s.ev.push(['life']); } } else { e.guard = e.gmax * (k ? 1 : 0.6); e.heat = 0; if (floor && e.hp <= floor) { f.stage++; f.step = 0; f.wait = 1; s.ev.push(['stage', f.stage]); } }
  if (name === 'shove') { const o = others.filter((q) => !q.dead).sort((p, q) => Math.abs(p.x - e.x) - Math.abs(q.x - e.x))[0]; if (o) { if (o.k === 'goon') die(s, o); else breakGuard(s, o); } }
}

// ---------- Their side ----------
function attack(s, e, quick = 1) {
  const f = s.fight, T = GATES[s.gate], extra = Math.max(0, s.depth - TIERS.length), pace = T.pace * (1 - Math.min(0.2, extra * 0.05)), vary = () => 1 + (rand(s) - 0.35) * T.twist, king = e.k === 'king', plan = king ? KING[f.stage][f.step++ % KING[f.stage].length] : null;
  const moves = king ? plan.blows : e === f.front ? choose(s, T.level < 1.5 && e.k === 'blade' ? MOVES.blade.slice(0, 2) : MOVES[e.k]) : MOVES.side[0];
  const blows = moves.map(([k, t], i) => ({ k, foe: e, far: !!(plan && plan.far), t: t * (plan && plan.far ? Math.max(0.8, pace) : pace) * (i ? 1 : quick) * vary() })), mate = !king && rand(s) < T.joint && choose(s, alive(f).filter((o) => o !== e && o.z < 5.8)); // sometimes a second one follows straight on
  if (mate) blows.push({ k: 'cut', foe: mate, t: Math.max(0.5, 0.95 * pace * vary()) });
  blows.forEach((b, i) => { b.t = Math.max(T.lead + 0.04, b.far && !i ? WAVE + 0.6 : 0, b.far && b.k === 'slam' ? LEAP + 0.45 : 0, i && b.k === 'low' && blows[i - 1].k === 'low' ? 0.76 : 0, b.t); }); // two jumps in a row need time to land
  f.far = !!(plan && plan.far); f.atk = { foe: e, i: 0, t: 0, aim: s.x, early: 0, parried: false, blows, flurry: plan && plan.flurry ? blows.length : 0 }; e.heat = 0; s.ev.push(['wind', e.k, e !== f.front, plan && plan.far ? 'far' : plan && plan.flurry ? 'flurry' : '']);
}
const go = (v, to, by) => v + clamp(to - v, -by, by);
function place(s, e, dt) { // where he wants to stand
  const f = s.fight, a = f.atk, b = a && a.blows[a.i], mine = a && a.foe === e, front = f.front === e, deep = 1.75 + (FOES[e.k].size - 1); let x, z, fast = 2.6, y = 0;
  if (f.far && e.k === 'king') { // away down the hall, then back through the air onto the spot you stood on
    const left = b ? b.t - a.t : 9; if (b && b.k === 'slam' && left < LEAP) { const p = clamp(1 - left / LEAP, 0, 1); e.x = lerp(e.x, a.aim, p); e.z = lerp(AWAY, deep + 0.2, p); e.y = Math.sin(p * Math.PI) * 3.2; return; }
    e.x = go(e.x, clamp(s.x, -1.6, 1.6), 3 * dt); e.z = go(e.z, AWAY, 13 * dt); e.y = e.z < AWAY - 0.05 ? Math.sin(clamp((e.z - 2) / (AWAY - 2), 0, 1) * Math.PI) * 1.3 : 0; return;
  }
  if (mine) { x = front ? clamp(s.x, -2.6, 2.6) : clamp(s.x + e.side * 1.15, -3, 3); z = front ? deep : deep - 0.15; fast = 6.5; } else if (e.open > 0) { x = e.x; z = Math.min(e.z, 2.6); } else if (front) { x = clamp(s.x * 0.8, -2, 2); z = a ? 3.5 : 2.8; fast = 3.4; } else { x = e.side * (2.45 + Math.sin(f.t * 0.9 + e.side) * 0.3); z = 4.7 + Math.cos(f.t * 0.7 + e.side) * 0.25; }
  e.x = go(e.x, x, fast * dt); e.z = lerp(e.z, z, 1 - Math.exp(-(mine ? 5 : 3.5) * dt)); e.y = y;
}
function fight(s, dt) {
  const f = s.fight; f.t += dt; for (const k of ['lock', 'commit', 'quiet', 'late', 'want']) s[k] = Math.max(0, s[k] - dt); if (s.lunge && (s.lunge.t += dt) > s.lunge.dur) s.lunge = null; for (const e of f.foes) { e.flinch = Math.max(0, e.flinch - dt); e.open = Math.max(0, e.open - dt); e.recoil = Math.max(0, e.recoil - dt); }
  if (f.done) { if ((f.done -= dt) <= 0) endFight(s); return; }
  if (f.combo) { const c = f.combo; c.t += dt; for (const e of alive(f)) if (e !== c.foe) place(s, e, dt); if ((c.left -= dt) <= 0) { if (c.seq) finish(s, null); else { c.foe.guard = c.foe.gmax * 0.5; f.combo = null; f.wait = 0.5; s.ev.push(['missed']); } } return; }
  const up = alive(f), a = f.atk; for (const e of up) { place(s, e, dt); if ((e.rest -= dt) < 0 && e.gmax && !f.far) e.guard = Math.min(e.gmax, e.guard + 1.8 * dt); } // leave him alone and he gets his guard back
  if (!a) { // push against an edge to call out whoever is waiting there
    f.push = Math.abs(s.tx) > 2.9 ? f.push + dt : 0; if (f.push > 0.15) { const e = waiting(f).find((o) => o.side === Math.sign(s.tx)); if (e) { stepUp(s, e); f.push = -1; } }
    if ((f.wait -= dt) > 0) return; const near = waiting(f), often = GATES[s.gate].level < 2 ? 3 : 2; f.turn++; if (f.front.z > 4.4 && !near.length) return; attack(s, near.length && (f.turn % often === 0 || f.front.z > 4.4) ? choose(s, near) : f.front); return;
  }
  a.t += dt; const b = a.blows[a.i], left = b.t - a.t, lock = b.k === 'slam' ? 0.5 : 0.16; if (left > lock) a.aim += clamp(s.x - a.aim, -8.5 * dt, 8.5 * dt); if (s.want > 0 && s.commit <= 0 && inTime(s)) parry(s, a, false); if (f.atk !== a) return;
  if (left < 0.03) { const inLine = Math.abs(s.x - a.aim) < (b.k === 'slam' ? 0.95 : 1.15); if (b.k === 'cut' ? a.parried || !inLine : b.k === 'low' ? s.y > 0.35 : b.k === 'high' ? s.slide > 0 : !inLine) b.safe = true; }
  if (left > -LATE) return;
  if (b.safe) { if (!a.parried) { answered(s); s.ev.push(['dodge', b.k, !(b.far && b.k !== 'slam')]); if (b.k !== 'cut') { a.foe.open = b.far && b.k !== 'slam' ? 0 : OPEN_FOR.dodge * (b.far ? 1.6 : 1); a.foe.openBy = 'dodged'; a.foe.rest = 1.5; } } } else if (hurt(s, 'by-' + b.k)) { s.blows++; s.late = b.k === 'cut' ? 0.16 : 0; if (s.mode !== 'fight') return; }
  a.i++; a.t -= b.t; a.early = 0; a.parried = false; while (a.i < a.blows.length && a.blows[a.i].foe.dead) a.i++; if (a.i < a.blows.length) a.foe = a.blows[a.i].foe; s.ev.push(['swing', b.k, b.far && b.k === 'slam']); if (a.i >= a.blows.length) { f.atk = null; f.far = false; for (const e of f.foes) e.y = 0; f.wait = Math.max(between(s, 0.3, 0.8) * GATES[s.gate].rest, b.safe ? 0.5 * GATES[s.gate].rest + 0.3 : 0); }
}
