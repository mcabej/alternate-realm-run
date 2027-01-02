// Fingers, words and screens. The rules are in game.js and fight.js, and the drawing is in view.js
const $ = (id) => document.getElementById(id), KEY = 'grey-run-1';
let save = { coins: 0, gate: 'D', weapon: 'sword', best: {}, paid: {}, known: {} }, g = null, demo = null, W = 360, H = 640, last = 0, pace = 1, keys = {}, hint = null, held = 0;
const store = () => { try { localStorage.setItem(KEY, JSON.stringify(save)); } catch {} }, text = (id, v) => { const e = $(id); if (e.textContent !== v) e.textContent = v; }, show = (id, on) => { if ($(id).hidden === on) $(id).hidden = !on; }, size = (id, v) => { $(id).style.transform = `scaleX(${clamp(v, 0, 1)})`; };
const buzz = (ms) => { try { navigator.vibrate && navigator.vibrate(ms); } catch {} };
const WHY = { pit: 'You fell down a pit.', low: 'You hit a low bar. Flick up to jump it.', high: 'You hit a high bar. Flick down to slide under it.', tall: 'You ran into a wall.', shield: 'You ran into a shield. Slide under it or jump on it.', lancer: 'A lancer ran you down. Get out of his way.', saw: 'You ran into a saw.', 'by-cut': 'You were cut. Tap just as the blow lands to parry it.', 'by-low': 'A low black blow caught you. Flick up to jump it.', 'by-high': 'A high black blow caught you. Flick down to slide under it.', 'by-slam': 'A slam caught you. Drag away from the lifting stones.' };

// ---------- Steering: drag anywhere to move, flick up or down ----------
const STEER = 11, FLICK = 26; // STEER: metres for a drag as wide as the screen. FLICK: how far a flick must travel, in 360ths of the width
let finger = null, px = 0, trail = [], rest = 0;
const playing = () => g && active(g), combo = () => g.fight && g.fight.combo;
const steer = (by) => { g.tx = clamp(g.tx + by, -4.5, 4.5); };
// In a fight every touch is a tap the moment it lands, so parries never wait for the finger to lift. A second finger can tap while the first steers.
function press(e) {
  if (!playing()) return; if (g.mode === 'fight' && !combo()) tap(g); if (finger !== null && e.pointerId !== finger) return;
  finger = e.pointerId; px = e.clientX; trail = [[e.timeStamp, e.clientX, e.clientY]]; rest = 0; stroke = null; try { $('gl').setPointerCapture(finger); } catch {}
}
let stroke = null; // a combo flick: fires as soon as the finger has gone far enough one way, and again if it turns back
function comboDrag(e) {
  const k = 360 / W, c = combo(); if (!stroke || stroke.c !== c) { stroke = { c, x: e.clientX, y: e.clientY, dir: '' }; return; }
  const dx = (e.clientX - stroke.x) * k, dy = (e.clientY - stroke.y) * k, dir = Math.abs(dx) > Math.abs(dy) ? (dx < 0 ? 'l' : 'r') : dy < 0 ? 'u' : 'd', far = Math.max(Math.abs(dx), Math.abs(dy));
  if (dir === stroke.dir) { stroke.x = e.clientX; stroke.y = e.clientY; return; } if (far < (stroke.dir ? 44 : 24)) return; stroke = { c, x: e.clientX, y: e.clientY, dir }; flick(g, dir); buzz(12);
}
function drag(e) {
  if (e.pointerId !== finger || !playing()) return; if (combo()) { comboDrag(e); px = e.clientX; trail = []; rest = e.timeStamp + 170; return; }
  const k = 360 / W, now = e.timeStamp; steer((e.clientX - px) / W * STEER); px = e.clientX;
  if (now < rest) { trail = [[now, e.clientX, e.clientY]]; return; } trail.push([now, e.clientX, e.clientY]); while (trail.length > 2 && now - trail[0][0] > 130) trail.shift();
  for (const p of trail) { // any moment in the last 130 ms will do as the start of the flick, so it still counts straight after steering sideways
    const dy = (e.clientY - p[2]) * k, dx = Math.abs(e.clientX - p[1]) * k; if (Math.abs(dy) < FLICK || Math.abs(dy) < dx * 1.1) continue;
    dy < 0 ? jump(g) : slide(g); rest = now + 170; trail = []; break; // the thumb gets a moment to come back without setting off the other one
  }
}
const release = (e) => { if (e.pointerId === finger) finger = null; };
function key(e, on) {
  const k = { ArrowLeft: 'l', a: 'l', ArrowRight: 'r', d: 'r', ArrowUp: 'u', w: 'u', ' ': 'x', Enter: 'x', ArrowDown: 'd', s: 'd' }[e.key]; if (!k || !playing()) return; e.preventDefault();
  if (on && !keys[k]) { if (combo()) { if (k !== 'x') { flick(g, k); keys[k] = 0; return; } } else if (k === 'u' || k === 'x' && g.mode === 'run') jump(g); else if (k === 'd') slide(g); else if (k === 'x') tap(g); } keys[k] = on;
}

// ---------- Words that turn up the first times something new is ahead ----------
const TEACH = [
  ['steer', () => g.t > 0.3, 'Drag anywhere to steer. You cut whoever you run into.'],
  ['low', () => ahead('low'), 'Flick up to jump'], ['high', () => ahead('high'), 'Flick down to slide'],
  ['shield', () => ahead('shield'), 'Shield: slide under it, or jump on it'],
  ['pit', () => g.pits.some((p) => p.r[1] - p.r[0] > 6 && p.len < 10 && soon(p.d)), 'Jump the gap'],
  ['wall', () => g.pits.some((p) => p.r[1] - p.r[0] > 6 && p.len > 10 && soon(p.d)), 'Too wide. Jump, then push into a side wall to run on it'],
  ['lancer', () => g.items.some((i) => i.t === 'lancer' && i.st > 0 && !i.done), 'Stones lift in his way. Get out of it'],
  ['hit', () => g.fight && g.fight.t > 0.3 && !g.fight.atk && !combo(), 'Tap to hit the one in front. The others wait their turn.'],
  ['open', () => g.fight && !combo() && !g.fight.atk && g.fight.foes.some((e) => !e.dead && e.open > 0.4), 'He’s open. Hit him now!'],
  ['side', () => blow('cut', 0.6) && g.fight.atk.foe !== g.fight.front, 'One cuts in from the side. Tap as it lands', true], ['parry', () => blow('cut', 0.5), 'Tap as the blow lands to parry', true], ['by-low', () => blow('low', 0.75), 'Black can’t be parried. Flick up!', true], ['by-high', () => blow('high', 0.75), 'Black can’t be parried. Flick down!', true], ['by-slam', () => blow('slam', 0.9), 'Stones lift where it lands. Drag away!', true]
];
const blow = (k, t) => { const a = g.fight && g.fight.atk, b = a && a.blows[a.i]; return !!b && b.k === k && b.t - a.t < t && !combo(); };
const soon = (d) => d - g.d > 2 && d - g.d < g.v * 1.7, ahead = (t) => g.items.some((i) => i.t === t && !i.done && soon(i.d) && (!i.r || g.x > i.r[0] - 0.5 && g.x < i.r[1] + 0.5) && (t !== 'shield' || Math.abs(i.x - g.x) < 1.6 && !smashes(g)));
function teach(dt) {
  if (hint && ((hint.t -= dt) <= 0 || hint.blow && !(g.fight && g.fight.atk && g.fight.atk.blows[g.fight.atk.i] === hint.blow))) hint = null; if (!hint || !hint.blow && g.fight && g.fight.atk) { const n = TEACH.find(([k, when]) => (save.known[k] || 0) < 2 && !g.told[k] && when()); if (n) { g.told[n[0]] = 1; hint = { t: n[3] ? 4 : n[0] === 'steer' || n[0] === 'hit' ? 2.6 : 1.5, words: n[2], blow: n[3] ? g.fight.atk.blows[g.fight.atk.i] : null, slow: !save.known[n[0]] && n[0] !== 'steer' && n[0] !== 'hit' }; save.known[n[0]] = (save.known[n[0]] || 0) + 1; store(); } }
  show('hint', !!hint); if (hint) $('hint').firstElementChild.textContent = hint.words; return hint && hint.slow ? (hint.blow ? 0.4 : 0.55) : 1;
}

// ---------- Screens ----------
function begin(s) { g = s; g.told = {}; hint = null; call = slow = 0; stroke = null; finger = null; keys = {}; clearView(); for (const p of ['menu', 'end']) show(p, false); show('hud', true); $('lives').dataset.n = ''; $('gl').focus({ preventScroll: true }); }
const start = () => begin(newRun(save.gate, save.weapon));
function menu() {
  g = null; demo = newRun('D', save.weapon, 7); demo.pits = []; demo.decks = []; demo.items = demo.items.filter((i) => i.t === 'enemy' && i.y < 1.5 && Math.abs(i.x) > 1.5); clearView(); show('hud', false); show('end', false); show('menu', true); const list = (id, names, on, label, pick) => { $(id).replaceChildren(...names.map((n) => { const b = document.createElement('button'); b.textContent = label(n); b.setAttribute('aria-pressed', n === on); b.onclick = () => { pick(n); store(); menu(); $(id).children[names.indexOf(n)].focus(); }; return b; })); };
  list('gates', TIERS, save.gate, (n) => n, (n) => { save.gate = n; }); list('weapons', Object.keys(WEAPONS), save.weapon, (n) => WEAPONS[n].name, (n) => { save.weapon = n; });
  const T = GATES[save.gate], best = save.paid[save.gate]; text('gateText', `${T.lives} lives${T.noHeal ? ', and no way to win them back' : ''}. ${best ? `Best pay ${best} of 500.` : 'Pays up to 500.'}${save.coins ? ` You have ${save.coins} coins.` : ''}`); text('weaponText', WEAPONS[save.weapon].text);
}
function over() {
  show('hud', false); show('end', true);
  const row = (name, v) => { const d = document.createElement('div'); for (const t of [name, v]) d.append(Object.assign(document.createElement('span'), { textContent: t })); return d; };
  $('score').replaceChildren(row('Enemies cut on the run', `${g.cuts} of ${g.total}`), row('Blows parried or dodged', `${g.answered} of ${g.blows}`), row('Combos landed', String(g.combos)), row('Hits taken', String(g.hits)));
  if (g.mode === 'win') {
    save.paid[g.gate] = Math.max(save.paid[g.gate] || 0, g.base); store(); const n = PAYS[Math.min(PAYS.length, g.depth + 1) - 1], next = TIERS[Math.min(TIERS.length - 1, TIERS.indexOf(g.gate) + 1)];
    text('endTitle', 'King down'); text('pay', `${g.base} of 500 coins`); text('endText', `${g.pot !== g.base ? `That makes ${g.pot} so far. ` : ''}Take the coins now, or run gate ${next} for ${n}× pay. Fall there and you lose all of it.`); text('again', `Go deeper for ${n}×`); text('back', `Bank ${g.pot} coins`); $('again').onclick = () => begin(goDeeper(g)); $('back').onclick = () => { save.coins += g.pot; store(); menu(); };
  } else {
    const far = Math.min(100, Math.round(g.d / g.end * 100)), f = g.fight, king = f && f.boss && f.foes[0]; text('endTitle', 'You fell'); text('pay', king ? `King at ${Math.ceil(king.hp / king.max * 100)}%` : `${far}% of the way`); text('endText', `${WHY[g.why] || ''}${g.pot ? ` You lost ${g.pot} coins.` : ''}`);
    text('again', 'Run again'); text('back', 'Change gate or weapon'); $('again').onclick = start; $('back').onclick = menu;
  }
}
function hud() {
  const top = maxLives(g), n = g.lives + '/' + top; if ($('lives').dataset.n !== n) { $('lives').dataset.n = n; $('lives').setAttribute('aria-label', `${g.lives} of ${top} lives`); $('lives').replaceChildren(...Array.from({ length: top }, (_, i) => { const e = document.createElement('i'); if (i >= g.lives) e.className = 'off'; return e; })); }
  const f = g.fight, king = f && f.boss && f.foes[0], c = f && f.combo; text('first', f ? '' : `First strike ${Math.round(g.charge / FULL * GATES[g.gate].first * 100)}%`); show('run', !king); show('boss', !!king); if (king) { size('hp', king.hp / king.max); size('guard', king.guard / king.gmax); } else size('far', g.d / g.end);
  $('chain').style.visibility = g.chain && !f ? 'visible' : 'hidden'; if (g.chain) { text('count', String(g.chain)); size('hold', g.hold / holdTime(g)); }
  show('combos', !!c); if (c) { hint = null; const key = c.seq + '|' + c.sharp; if ($('combos').dataset.k !== key) { $('combos').dataset.k = key; const ok = fits(c.seq); for (const n in COMBOS) { const e = cards[n], keys = COMBOS[n].keys, flip = ok.includes(n) && !keys.startsWith(c.seq); e.className = ok.includes(n) ? '' : 'no'; [...e.children[1].children].forEach((a, i) => { a.textContent = ARROWS[flip ? swapSides(keys[i]) : keys[i]]; a.className = ok.includes(n) && i < c.seq.length ? 'did' : ''; }); } } }
  show('call', call > 0);
  const gate = !f && g.items.find((i) => i.t === 'gate' && !i.done && i.d - g.d < g.v * 2.6 && i.d > g.d); show('sides', !!gate); if (gate) { hint = null; for (const i of g.items) if (i.t === 'gate' && i.d === gate.d) { const e = $(i.side < 0 ? 'sideL' : 'sideR'); if (e.dataset.p !== i.p) { e.dataset.p = i.p; e.children[0].textContent = POWERS[i.p].name; e.children[1].textContent = POWERS[i.p].text; } e.className = Math.sign(g.x || 1) === i.side ? 'in' : ''; } }
}
const ARROWS = { l: '←', r: '→', u: '↑', d: '↓' }, cards = {}; let red = 0, wait = 0, call = 0, slow = 0;
function makeCards() { $('combos').replaceChildren(...Object.keys(COMBOS).map((n) => { const e = document.createElement('div'), b = document.createElement('b'), k = document.createElement('p'), t = document.createElement('span'); b.textContent = COMBOS[n].name; t.textContent = COMBOS[n].text; k.append(...[...COMBOS[n].keys].map(() => document.createElement('i'))); e.append(b, k, t); return (cards[n] = e); })); }
const say = (words, t = 0.7, big) => { text('call', words); $('call').className = big ? 'big' : ''; call = t; };
function words(e) { // what the last moment was, in a word or two
  const [k, a, b] = e; if (k === 'parry') say(a ? 'Perfect parry' : 'Parry', 0.5, a); if (k === 'early') say('Too early', 0.6); if (k === 'late') say('Too late', 0.7); if (k === 'break' && !g.ev.some((o) => o[0] === 'flurry')) say('Guard broken. Flick a combo', 1.1, true); if (k === 'combo') say(a ? `${COMBOS[a].name}${b ? ', on the beat' : ''}` : 'Dropped it', 0.8, !!b); if (k === 'missed') say('Too slow', 0.7);
  if (k === 'stage') say(a === 1 ? 'Stage 2: he jumps away' : 'Last stage: he goes wild', 1.5, true); if (k === 'wind' && e[3] === 'flurry') say('Parry all five', 1.1, true); if (k === 'flurry') say('Parried them all', 1.1, true); if (k === 'life') say('Life back', 0.9, true); if (k === 'fight') say(a > 5 ? `First strike: ${a}% off their guard` : b ? 'The king' : 'Fight', 1.2, true); if (k === 'dodge' && a !== 'cut' && b) say('He’s open', 0.7);
}
function tick(dt) {
  if (keys.l) steer(-13 * dt); if (keys.r) steer(13 * dt); const n = Math.max(1, Math.ceil(dt * 60 - 0.01)); for (let i = 0; i < n; i++) step(g, dt / n * pace);
  call -= dt; for (const e of g.ev) { seen(g, e); words(e); if (e[0] === 'parry') buzz(e[1] ? 25 : 12); if (e[0] === 'break') buzz(35); if (e[0] === 'cut') buzz(8); if (e[0] === 'hurt') { buzz(60); red = 0.35; } if (e[0] === 'kill' && (e[3] === 'king' || g.fight && g.fight.done)) slow = e[3] === 'king' ? 0.9 : 0.4; if (e[0] === 'lose') wait = 0.45; if (e[0] === 'win') wait = 1.2; } g.ev = [];
}
function frame(now) {
  requestAnimationFrame(frame); const dt = Math.min(0.05, (now - last) / 1000 || 0.016); last = now; if (window.__hold) return; paint(dt);
}
function paint(dt) {
  if (g) { if (playing()) { pace = teach(dt) * (slow > 0 ? 0.25 : 1); slow -= dt; tick(dt); hud(); } else if (wait > 0 && (wait -= dt) <= 0) over(); }
  else if (demo) { demo.t += dt; demo.d = 20 + (demo.t * 3) % 260; demo.from = 0; }
  red = Math.max(0, red - dt); $('flash').style.opacity = red / 0.35; drawView(g || demo, dt);
}
function fit() { const w = innerWidth, h = innerHeight; W = Math.min(w, h * 0.62); H = h; $('box').style.width = W + 'px'; $('box').style.height = H + 'px'; sizeView(W, H, Math.min(2, devicePixelRatio || 1)); }
function boot(data) {
  let kept = data && data.save; if (!kept) try { kept = JSON.parse(localStorage.getItem(KEY)); } catch {} if (kept) save = { ...save, ...kept }; if (!GATES[save.gate]) save.gate = 'D'; if (!WEAPONS[save.weapon]) save.weapon = 'sword';
  const c = $('gl'); startView(c); fit(); addEventListener('resize', fit); c.addEventListener('pointerdown', press); c.addEventListener('pointermove', drag); c.addEventListener('pointerup', release); c.addEventListener('pointercancel', release); addEventListener('keydown', (e) => key(e, true)); addEventListener('keyup', (e) => key(e, false)); addEventListener('blur', () => { keys = {}; });
  makeCards(); $('start').onclick = start; menu(); show('wait', false); requestAnimationFrame(frame);
}
const hot = window.claude && window.claude.hot; window.__game = { get g() { return g; }, set g(v) { g = v; }, get save() { return save; }, begin, paint, menu };
if (window.THREE) { if (hot && hot.snapshot) hot.snapshot(() => ({ save })); if (hot && hot.ready) hot.ready(boot); else boot(hot && hot.data); }
