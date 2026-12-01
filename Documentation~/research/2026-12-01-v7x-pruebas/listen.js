// listen.js — referencia de MelodyListenPlanner (V7, 2026-11-30; V7x, 2026-12-01). Pura, sin azar.
// V7x: fuera `reinforce` (a; ✗ en la página y ~ con la voz) y dentro el ataque en los empujes
// (`pushAttack`, `pushGap`). La copia de 2026-11-30-v7-pruebas/ queda como historia de V7.
// Recibe las notas del planificador de figuras (en tiempos) y lo que la banda publica,
// y devuelve las notas movidas, cortadas, alargadas o quitadas. Es la referencia del C#.
//
// notes: [{ s, d, m, v, bar, fin, firma }]   (s = inicio en tiempos, d = duración, m = midi)
// band:  { acc: [{ b, w, fill }], fills: [{ s, e }], plan: [...] | null,
//          claims: [beats], pcsAt: beat -> pcs del acorde que SUENA (con el empuje), bpb }
// o:     opciones (ver LISTEN_DEF). Marca en cada nota: mv (movida), hl (alargada), push, uni (unísono), atk (ataque).
const LS_EPS = 1e-6;
const LISTEN_DEF = {
  thr: 0.6,          // umbral de acento fuerte (como AccentFollowSettings)
  breatheFill: false,// d · ninguna nota empieza dentro de un fill; la que lo cruza se corta
  breatheChance: 1,  // d · probabilidad de respirar en cada fill (sembrada: FNV-1a de "seed|lis|i")
  seed: 0,           // semilla de breatheChance (en el juego, la de la figura)
  land: false,       // e · la nota del crash que cierra el fill: más fuerte y sostenida 2 tiempos
  magnet: false,     // b · un ataque a ≤ 1 semicorchea de un acento fuerte salta al acento
  hold: false,       // c · la nota sobre un crash se sostiene hasta el siguiente tiempo fuerte
  antKick: null,     // f · "all" | "half": la nota del 3 con bombo fuerte se anticipa al & del 2
  dodgeSnare: false, // f′ · la nota que cae con la caja fuerte (2 y 4) se corre al &
  push: false,       // g · la nota del 1 de un cambio empujado se adelanta a `at`
  pushAttack: 0,     // g · velocidad extra de la nota empujada (máx. 127)
  pushGap: 0,        // g · silencio (en tiempos) justo antes de la nota empujada, para que su ataque se oiga
  lead: false,       // g′ · silencio en la preparación (el tiempo anterior a `at`)
  breath: false,     // h · corte en at − breath
  fit: false,        // D0 · la nota en [at, nominal) se ajusta al acorde que ya suena
  band: null,        // D3 · "avoid" | "double" | "doubleTurn"
  stab: false,       // D3 · con double: la nota del unísono dura una corchea
  turns: false,      // referencia · la voz canta los compases 1–2 de cada frase y calla 3–4
};
const lsNear = (a, b) => Math.abs(a - b) < LS_EPS;
// uniforme [0, 1) sembrada, igual que MelodyListenPlanner.Chance (FNV-1a UTF-16 + fmix32)
function lsU(seed, i) {
  const str = seed + "|lis|" + i; let h = 2166136261;
  for (let k = 0; k < str.length; k++) h = Math.imul(h ^ str.charCodeAt(k), 16777619) >>> 0;
  // fmix32 (murmur3): FNV-1a apenas mueve los bits altos cuando solo cambia el último carácter
  h ^= h >>> 16; h = Math.imul(h, 0x85ebca6b) >>> 0; h ^= h >>> 13; h = Math.imul(h, 0xc2b2ae35) >>> 0; h = (h ^ (h >>> 16)) >>> 0;
  return h / 4294967296;
}

function listen(notesIn, band, opt) {
  const o = Object.assign({}, LISTEN_DEF, opt);
  const bpb = band.bpb || 4;
  let N = notesIn.map(n => Object.assign({}, n));
  const sort = () => N.sort((a, b) => a.s - b.s);
  const at = b => N.find(n => lsNear(n.s, b));
  const strong = (b, f) => band.acc.find(a => lsNear(a.b, b) && a.w >= o.thr - LS_EPS && (!f || f(a)));
  const inFill = b => (band.fills || []).some(f => b >= f.s - LS_EPS && b < f.e - LS_EPS);
  // corta lo que suena en `b` (la nota que empezó antes) y quita lo que empieza en [b, e)
  const clear = (b, e, keep) => {
    N = N.filter(n => n === keep || !(n.s >= b - LS_EPS && n.s < e - LS_EPS));
    for (const n of N) if (n !== keep && n.s < b - LS_EPS && n.s + n.d > b + LS_EPS) n.d = b - n.s;
    N = N.filter(n => n.d >= 0.125 - LS_EPS);
  };
  // mueve el ataque a `to` y conserva el final; antes = corta la anterior
  const moveTo = (n, to) => {
    const end = n.s + n.d;
    if (to < n.s) { clear(to, n.s, n); n.s = to; n.d = end - to; }
    else { n.s = to; n.d = end - to; }
    n.mv = true;
    if (n.d < 0.25 - LS_EPS) N = N.filter(x => x !== n);
  };
  const plan = band.plan || [];
  const pushed = plan.filter(p => p.ant > 0);

  // referencia: turnos voz–bajo
  if (o.turns) N = N.filter(n => (n.bar % 4) < 2);

  // d · respirar en el fill
  if (o.breatheFill) (band.fills || []).forEach((f, i) => { if (o.breatheChance >= 1 || lsU(o.seed, i) < o.breatheChance) clear(f.s, f.e); });

  // g · empujar con la banda (y g′ preparación, h respiro)
  if (o.push) for (const p of pushed) {
    const n = N.find(x => lsNear(x.s, p.nominal) && !x.firma);
    if (!n) continue;
    moveTo(n, p.at); n.push = true;
    if (!N.includes(n)) continue;
    if (o.pushAttack) { n.v = Math.min(127, n.v + o.pushAttack); n.atk = true; }
    if (o.pushGap > 0) clear(p.at - o.pushGap, p.at, n);
  }
  if (o.lead) for (const p of pushed) {
    let t = Math.floor(p.at + LS_EPS); if (lsNear(t, p.at)) t -= 1;   // drLeadBeat "A"
    clear(t, p.at, N.find(x => lsNear(x.s, p.at)));
  }
  if (o.breath) for (const p of plan) if (p.breath > 0) clear(p.at - p.breath, p.at, N.find(x => lsNear(x.s, p.at)));

  // f · anticipar el bombo del 3 / f′ esquivar la caja
  if (o.antKick) for (const n of [...N]) {
    const ib = n.s - n.bar * bpb;
    if (!lsNear(ib, 2) || n.fin || n.firma) continue;
    if (o.antKick === "half" && n.bar % 2 === 0) continue;
    if (!strong(n.s, a => a.k)) continue;
    if (at(n.s - 0.5)) continue;
    const prev = N.filter(x => x.s < n.s - LS_EPS).pop();
    if (prev && n.s - 0.5 - prev.s < 0.25 - LS_EPS) continue;     // la anterior conserva una semicorchea
    moveTo(n, n.s - 0.5);
  }
  if (o.dodgeSnare) for (const n of [...N]) {
    const ib = n.s - n.bar * bpb;
    if (!(lsNear(ib, 1) || lsNear(ib, 3)) || n.fin || n.d <= 0.5 + LS_EPS) continue;
    if (!strong(n.s, a => a.sn)) continue;
    if (at(n.s + 0.5)) continue;
    moveTo(n, n.s + 0.5);
  }

  // b · imantar
  if (o.magnet) for (const n of [...N]) {
    if (n.fin || n.firma || lsNear(n.s, Math.round(n.s))) continue;
    const a = band.acc.filter(a => a.w >= o.thr - LS_EPS && !a.fill && Math.abs(a.b - n.s) <= 0.25 + LS_EPS && !lsNear(a.b, n.s))
      .sort((x, y) => y.w - x.w || x.b - y.b)[0];
    if (!a || at(a.b)) continue;
    moveTo(n, a.b);
  }

  // D3 · bajo y acordes
  if (o.band) for (const c of band.claims || []) {
    if (lsNear(c % bpb, 0)) continue;                                 // en el 1 tocan todos: es lo normal
    const bar = Math.floor(c / bpb + LS_EPS);
    if (o.band === "avoid") {
      const n = at(c); if (!n || n.fin) continue;
      if (n.d > 0.5 + LS_EPS && !at(c + 0.5)) moveTo(n, c + 0.5);
      else N = N.filter(x => x !== n);
    } else {
      if (o.band === "doubleTurn" && bar % 4 !== 3) continue;
      let n = at(c);
      if (!n) {
        n = N.filter(x => !x.fin && !x.firma && Math.abs(x.s - c) <= 0.5 + LS_EPS).sort((x, y) => Math.abs(x.s - c) - Math.abs(y.s - c) || x.s - y.s)[0];
        if (!n) continue;
        moveTo(n, c);
        if (!N.includes(n)) continue;
      }
      n.uni = true;
      if (o.stab) n.d = Math.min(n.d, 0.5);
    }
    sort();
  }

  // c · nota larga en el crash
  if (o.hold) for (const a of band.acc) {
    if (!a.cr || a.w < o.thr - LS_EPS || !lsNear(a.b % 2, 0)) continue;
    const n = at(a.b); if (!n || n.fin) continue;
    const until = a.b + 2;
    clear(a.b + LS_EPS * 10, until, n);
    n.d = Math.max(n.d, until - n.s); n.hl = true;
  }
  // e · aterrizar con el crash del cierre del fill
  if (o.land) for (const f of band.fills || []) {
    const n = at(f.e); if (!n) continue;
    clear(f.e + LS_EPS * 10, f.e + 2, n);
    n.d = Math.max(n.d, 2); n.v = Math.min(127, n.v + 20); n.hl = true;
  }

  // D0 · el acorde que ya suena
  if (o.fit && band.pcsAt) for (const n of N) {
    if (!pushed.some(p => n.s >= p.at - LS_EPS && n.s < p.nominal - LS_EPS)) continue;
    const pcs = band.pcsAt(n.s), pc = ((n.m % 12) + 12) % 12;
    if (pcs.includes(pc)) continue;
    let best = n.m, bd = 99;
    for (const c of pcs) for (const k of [-12, 0, 12]) { const cand = n.m - pc + c + k, d = Math.abs(cand - n.m); if (d < bd || (d === bd && cand < best)) { bd = d; best = cand; } }
    if (bd <= 2) { n.m = best; n.fit = true; }
  }

  return sort();
}
if (typeof module !== "undefined") module.exports = { listen, LISTEN_DEF };
