// WH-1a · planificador de líneas (prototipo en JS para la página de oído).
// Es el diseño que se porta a C#: función pura, sin sorteos; la semilla solo
// desempata por hash (FNV-1a), como ModulationPlanner.
// También trae el voicer actual (BasicVoiceLeadingVoicer) portado tal cual,
// para el «Apagado».

// ---------------- teoría ----------------
const QUAL = {
  maj: [0, 4, 7], min: [0, 3, 7], dim: [0, 3, 6],
  maj7: [0, 4, 7, 11], m7: [0, 3, 7, 10], dom7: [0, 4, 7, 10], m7b5: [0, 3, 6, 10],
  m9: [0, 3, 7, 10, 14], maj9: [0, 4, 7, 11, 14], dom9: [0, 4, 7, 10, 14],
  m11: [0, 3, 7, 10, 14, 17] // variante D5: no existe en MusicTheory.ChordQuality
};
const QSYM = { maj: "", min: "m", dim: "°", maj7: "maj7", m7: "m7", dom7: "7", m7b5: "m7♭5", m9: "m9", maj9: "maj9", dom9: "9", m11: "m11" };
const PCN = ["C", "D♭", "D", "E♭", "E", "F", "F♯", "G", "A♭", "A", "B♭", "B"];
const PCES = ["do", "re♭", "re", "mi♭", "mi", "fa", "fa♯", "sol", "la♭", "la", "si♭", "si"];
function mkChord(root, q, bars) {
  const ivs = QUAL[q];
  return { root, q, bars, ivs, pcs: ivs.map(i => (root + i) % 12), name: PCN[root] + QSYM[q] };
}
const pcOf = m => ((m % 12) + 12) % 12;
const octOf = m => Math.floor(m / 12) - 1;           // DryWetMidi: C4 = 60
const midiOf = (pc, oct) => 12 * (oct + 1) + pc;
const noteEs = m => PCES[pcOf(m)] + octOf(m);
const clamp = (v, a, b) => Math.max(a, Math.min(b, v));
const sign = v => (v > 0) - (v < 0);

// FNV-1a 32 bits → [0,1). Solo desempata.
function hash01(...xs) {
  let h = 0x811c9dc5;
  for (const x of xs) { let v = (x | 0) >>> 0; for (let k = 0; k < 4; k++) { h ^= v & 255; h = Math.imul(h, 0x01000193) >>> 0; v >>>= 8; } }
  return h / 4294967296;
}

// ---------------- APAGADO: BasicVoiceLeadingVoicer (VoiceLeading.cs) ----------------
const VL = { useInv: true, useDrop2: true, wMove: 1, wCommon: .25, wSpace: .10, minGap: 3, maxGap: 12, maxShift: 1, wShift: 1.5 };
const INST = { omin: 3, omax: 7 }; // Piano 1.asset
// Mathf.RoundToInt = Math.Round (mitades al par)
function roundEven(x) { const f = Math.floor(x), d = x - f; if (d > .5) return f + 1; if (d < .5) return f; return f % 2 === 0 ? f : f + 1; }
function vlCands(pcs) {
  const out = [pcs.slice()];
  if (!VL.useInv) return out;
  for (let i = 1; i < pcs.length; i++) out.push(pcs.map((_, k) => pcs[(k + i) % pcs.length]));
  if (VL.useDrop2 && pcs.length >= 3) { const b = pcs.slice();[b[0], b[1]] = [b[1], b[0]]; out.push(b); }
  return out;
}
function vlTargetOct(last) {
  if (last && last.length) { const avg = last.reduce((s, m) => s + octOf(m), 0) / last.length; return clamp(roundEven(avg), INST.omin, INST.omax); }
  return Math.trunc((INST.omin + INST.omax) / 2);
}
function vlRealize(pcs, near) {
  const minO = INST.omin - 1, maxO = INST.omax - 1; let oct = near, prev = null; const out = [];
  for (const pc of pcs) {
    let n = midiOf(pc, oct);
    if (prev != null && n <= prev) { while (n <= prev) n = midiOf(pc, ++oct); }
    n = midiOf(pc, clamp(octOf(n), minO, maxO));
    out.push(n); prev = n;
  }
  return out;
}
function vlScore(last, next) {
  let s = 0, move = 0, common = 0;
  if (last && last.length) {
    const pairs = Math.min(last.length, next.length);
    for (let i = 0; i < pairs; i++) { move += Math.abs(last[i] - next[i]); if (last[i] === next[i]) common++; }
    s += VL.wMove * move; s -= VL.wCommon * common;
  }
  for (let i = 1; i < next.length; i++) {
    const gap = next[i] - next[i - 1];
    if (gap < VL.minGap) s += VL.wSpace * (VL.minGap - gap);
    if (gap > VL.maxGap) s += VL.wSpace * (gap - VL.maxGap);
  }
  if (last && last.length) {
    const la = last.reduce((a, m) => a + octOf(m), 0) / last.length, na = next.reduce((a, m) => a + octOf(m), 0) / next.length;
    const ex = Math.max(0, Math.abs(na - la) - VL.maxShift);
    if (ex > 0) s += VL.wShift * ex * 12;
  }
  return s;
}
function voiceOff(chords) {
  let last = null; const out = [];
  for (const c of chords) {
    const t = vlTargetOct(last);
    const reals = vlCands(c.pcs).map(p => vlRealize(p, t));
    let bi = 0, bs = Infinity;
    reals.forEach((r, i) => { const s = vlScore(last, r); if (s < bs) { bs = s; bi = i; } });
    last = reals[bi];
    out.push(last.map(m => ({ m, role: "off" })));
  }
  return out;
}

// ---------------- ENCENDIDO: el planificador de líneas ----------------
// Constantes (las mismas irán al C#).
const PL = {
  bandBelowC: 2,      // franja: L = do de la octava central − 2 (si♭4 con el piano)
  anchorLo: 3, anchorHi: 14, // el ancla vive en [L+3, L+14] (una sola altura por clase)
  topClear: 3,        // la voz de arriba queda ≥ 3 semitonos sobre el ancla (y la contramelodía ≥ 3 debajo)
  fillClear: 3,       // ninguna nota de relleno a 2 semitonos o menos bajo la voz de arriba (que respire, ep. 2)…
  //                     …salvo la vecina del ancla a un semitono: es la tensión «igual y opuesta» (ep. 3)
  guideDrop: 7,       // la 3.ª, la 7.ª o la extensión que no cabe en la franja puede bajar hasta 7 semitonos más
  counterHold: .25,   // castigo (× Wk × intensidad) por contramelodía quieta: que camine
  topHi: 16,          // techo de la voz de arriba: L+16
  topPref: 12,        // centro preferido de la voz de arriba: L+12
  counterLo: -3,      // suelo de la contramelodía y el relleno: L−3
  counterPref: 2,     // centro preferido de la contramelodía: L+2
  Wc: 4,              // castigo por ir en paralelo con las fundamentales (× intensidad)
  hold: .4,           // fracción del castigo si la voz de arriba se queda quieta
  Wk: 3,              // castigo por contramelodía en paralelo con la voz de arriba
  rootPen: .5,        // la fundamental como nota de arriba o de la contramelodía
  homeEnd: 2,         // el último acorde no cierra arriba en una nota del acorde casa
  regW: .05,          // tirón hacia el centro preferido
  maxUpper: 5,        // máximo de notas por encima de la fundamental opcional
  clusterBonus: .8,   // premio por una segunda junto al ancla
  semiPen: 1.5        // castigo por un semitono entre dos notas que no son el ancla
};

function stepCost(a) { return a <= 2 ? a * .5 : 1 + (a - 2) * 1.5; }

// opts: { L, seed, anchor, contrary, counter, dropRoot, anchorDouble, anchorTop, cluster, fixedIntensity }
function planLines(chords, opts) {
  const o = Object.assign({ seed: 12345, anchor: true, contrary: true, counter: true, dropRoot: true, anchorDouble: false, anchorTop: false, cluster: true, fixedIntensity: null }, opts);
  const L = o.L, n = chords.length, home = chords[0];
  // La fundamental se suelta (la toca el bajo) solo en acordes de 4+ notas: una tríada sin fundamental se queda en dos.
  const drops = c => o.dropRoot && new Set(c.pcs).size >= 4;
  const has = (c, pc) => c.pcs.includes(pc);

  // 1 · la brújula: intensidad por transición (i → i+1, en bucle)
  const inten = [], dir = [], ic = [];
  for (let i = 0; i < n; i++) {
    const a = chords[i], b = chords[(i + 1) % n];
    const common = new Set(a.pcs.filter(p => has(b, p))).size;
    inten.push(o.fixedIntensity != null ? o.fixedIntensity : 1 - common / Math.min(new Set(a.pcs).size, new Set(b.pcs).size));
    const d = (b.root - a.root + 12) % 12;
    dir.push(d === 0 ? 0 : d <= 6 ? 1 : -1);
    ic.push(Math.min(d, 12 - d));
  }

  // 2 · el ancla: la nota común que dura más acordes seguidos
  const anchorPc = new Array(n).fill(null);
  if (o.anchor) {
    const pref = p => {
      if (!has(home, p)) return 0;
      const iv = (p - home.root + 12) % 12;
      if (iv === 0) return 1;
      const k = home.ivs.find(x => x % 12 === iv);
      if (k === 10 || k === 11) return 3.3;   // 7.ª
      if (k === 14) return 3.2;               // 9.ª
      if (k === 17) return 3.1;               // 11.ª
      return 2;                               // resto del acorde casa > su fundamental
    };
    let i = 0;
    while (i < n) {
      let best = null;
      for (const p of new Set(chords[i].pcs)) {
        let run = 1; while (i + run < n && has(chords[i + run], p)) run++;
        const sc = run * 10 + pref(p) + hash01(o.seed, 11, i, p) * 1e-3;
        if (!best || sc > best.sc) best = { p, run, sc };
      }
      if (best.run >= 2) { for (let k = 0; k < best.run; k++) anchorPc[i + k] = best.p; i += best.run; }
      else i++;
    }
  }
  const anchorM = anchorPc.map(p => p == null ? null : (() => { for (let m = L + PL.anchorLo; m <= L + PL.anchorHi; m++) if (pcOf(m) === p) return m; })());

  // 3 · la voz de arriba (programación dinámica sobre toda la progresión, en bucle)
  const topCands = chords.map((c, i) => {
    const a = anchorM[i];
    if (o.anchorTop && a != null) return [a];
    const lo = a != null ? a + PL.topClear : L + 5, hi = L + PL.topHi;
    let cs = []; for (let m = lo; m <= hi; m++) if (has(c, pcOf(m))) cs.push(m);
    if (!cs.length && a != null) cs = [a];
    if (!cs.length) for (let m = L + 2; m <= hi + 2; m++) if (has(c, pcOf(m))) cs.push(m);
    return cs;
  });
  const topUnary = (i, m) => PL.regW * Math.abs(m - (L + PL.topPref)) + (pcOf(m) === chords[i].root ? PL.rootPen : 0)
    + (i === n - 1 && !has(home, pcOf(m)) ? PL.homeEnd : 0) + hash01(o.seed, 21, i, m) * 1e-3;
  const topTrans = (t, x, y) => {
    const d = y - x; let c = stepCost(Math.abs(d));
    if (o.contrary && dir[t] !== 0) {
      if (d !== 0 && sign(d) === dir[t]) c += PL.Wc * inten[t];
      if (d === 0) c += PL.Wc * inten[t] * PL.hold;
    }
    return c;
  };
  const top = cyclicDP(topCands, topUnary, topTrans);

  // 4 · la contramelodía interior (en contra de la voz de arriba)
  let counter = new Array(n).fill(null);
  if (o.counter) {
    const cc = chords.map((c, i) => {
      const ref = anchorM[i] != null ? Math.min(anchorM[i], top[i]) : top[i];
      const hi = ref - PL.topClear, lo = L + PL.counterLo, out = [];
      for (let m = lo; m <= hi; m++) {
        const p = pcOf(m);
        if (!has(c, p) || p === pcOf(top[i]) || (anchorPc[i] != null && p === anchorPc[i])) continue;
        if (drops(c) && p === c.root) continue;
        out.push(m);
      }
      return out.length ? out : [null];
    });
    const cu = (i, m) => m == null ? 3 : PL.regW * Math.abs(m - (L + PL.counterPref)) + (pcOf(m) === chords[i].root ? PL.rootPen : 0) + hash01(o.seed, 31, i, m) * 1e-3;
    const ct = (t, x, y) => {
      if (x == null || y == null) return 0;
      const d = y - x, dTop = top[(t + 1) % n] - top[t]; let c = stepCost(Math.abs(d));
      if (dTop !== 0 && d !== 0 && sign(d) === sign(dTop)) c += PL.Wk * (.5 + inten[t]);
      if (dTop === 0 && d === 0) c += PL.Wk * .5 * inten[t];
      if (d === 0) c += PL.Wk * PL.counterHold * inten[t];
      return c;
    };
    counter = cyclicDP(cc, cu, ct);
  }

  // 5 · el relleno, acorde por acorde, dentro de la franja
  const out = []; let prev = null;
  for (let i = 0; i < n; i++) {
    const c = chords[i], notes = [{ m: top[i], role: "top" }];
    if (anchorM[i] != null && anchorM[i] !== top[i]) notes.push({ m: anchorM[i], role: "anchor" });
    if (anchorM[i] != null && anchorM[i] === top[i]) notes[0].role = "anchor";
    if (counter[i] != null) notes.push({ m: counter[i], role: "counter" });
    const usedPc = new Set(notes.map(x => pcOf(x.m)));
    const rank = iv => { const v = iv % 12; return (v === 3 || v === 4) ? 0 : (v === 10 || v === 11 || v === 9) ? 1 : (v === 2 || v === 5) ? 2 : (v === 6 || v === 7 || v === 8) ? 3 : 4; };
    const miss = c.ivs.filter(iv => !(iv % 12 === 0 && (drops(c) || !o.dropRoot)) && !usedPc.has((c.root + iv) % 12)).sort((a, b) => rank(a) - rank(b) || a - b);
    const topM = top[i];
    for (const iv of miss) {
      if (notes.length >= PL.maxUpper && rank(iv) >= 2) continue;
      const p = (c.root + iv) % 12; let best = null;
      const floor = L + PL.counterLo - (rank(iv) <= 2 ? PL.guideDrop : 0);
      const tension = m => o.cluster && anchorM[i] != null && Math.abs(m - anchorM[i]) === 1;
      for (let m = floor; m <= topM - 1; m++) {
        if (m > topM - PL.fillClear && !tension(m)) continue;
        if (!o.cluster && notes.some(x => Math.abs(x.m - m) < 3)) continue; // sin segundas: como minTopInterval = 3 de hoy
        if (pcOf(m) !== p || notes.some(x => x.m === m)) continue;
        let s = m < L + PL.counterLo ? 2 : 0; // fuera de la franja solo si no hay otro sitio
        if (prev) s += .3 * Math.min(...prev.map(x => Math.abs(x.m - m)));
        for (const x of notes) {
          const g = Math.abs(x.m - m);
          if (x.role === "anchor" && g <= 2) s -= o.cluster ? PL.clusterBonus : 0;
          else if (g === 1) s += PL.semiPen;
        }
        s += hash01(o.seed, 41, i, m) * 1e-3;
        if (!best || s < best.s) best = { m, s };
      }
      if (best) notes.push({ m: best.m, role: "fill" });
    }
    if (o.anchorDouble && anchorM[i] != null) {
      const d = anchorM[i] - 12; if (!notes.some(x => x.m === d)) notes.push({ m: d, role: "anchor2" });
    }
    if (!o.dropRoot && !notes.some(x => pcOf(x.m) === c.root && x.role !== "top")) {
      const lowest = Math.min(...notes.map(x => x.m));
      let r = lowest - 3; while (pcOf(r) !== c.root) r--;
      notes.push({ m: r, role: "root" });
    }
    notes.sort((a, b) => a.m - b.m);
    out.push(notes); prev = notes;
  }
  return { voicings: out, top, anchorM, counter, inten, dir, ic };
}

// Programación dinámica en bucle: prueba cada candidato del primer acorde,
// recorre la progresión y suma el regreso al primero. Gana el coste menor;
// en empate, el primero en orden (candidatos ascendentes).
function cyclicDP(cands, unary, trans) {
  const n = cands.length; let best = null;
  for (const s of cands[0]) {
    let cost = [unary(0, s)], back = [];
    let prevC = [s];
    for (let i = 1; i < n; i++) {
      const nc = [], nb = [];
      for (const y of cands[i]) {
        let bc = Infinity, bk = 0;
        prevC.forEach((x, k) => { const v = cost[k] + trans(i - 1, x, y); if (v < bc) { bc = v; bk = k; } });
        nc.push(bc + unary(i, y)); nb.push(bk);
      }
      cost = nc; back.push(nb); prevC = cands[i];
    }
    let fk = 0, fc = Infinity;
    prevC.forEach((y, k) => { const v = cost[k] + (n > 1 ? trans(n - 1, y, s) : 0); if (v < fc) { fc = v; fk = k; } });
    if (!best || fc < best.c - 1e-9) {
      const path = new Array(n); let k = fk;
      for (let i = n - 1; i >= 1; i--) { path[i] = cands[i][k]; k = back[i - 1][k]; }
      path[0] = s; best = { c: fc, path };
    }
  }
  return best.path;
}

if (typeof module !== "undefined") module.exports = { QUAL, mkChord, voiceOff, planLines, noteEs, pcOf, PL, VL, INST };
