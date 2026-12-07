// helpers.js — copia literal de 2026-12-01-v7x-pruebas/cases.js (batería, acentos, melodía, bajo de la carta, contexto de la respuesta).
// ---- batería: patrón real en bucle; fill de caja en la 2.ª mitad de los compases 4 y 8 (como en WH-1d)
function tileDrums(cs, len) {
  const pat = PATTERNS[PAT[cs.d]], pl = pat.bars * BPB, out = [], fills = [];
  for (let r = 0; r * pl < len - 1e-6; r++) pat.hits.forEach(h => { const b = h.b + r * pl; if (b < len - 1e-6) out.push({ i: h.i, b, v: h.v }); });
  if (cs.fill) for (let bar = 3; bar * BPB < len; bar += 4) {
    const s = bar * BPB + 2, e = s + 2;
    for (let k = out.length - 1; k >= 0; k--) { const x = out[k]; if (x.b >= s - 1e-6 && x.b < e - 1e-6 && x.i !== "K") out.splice(k, 1); }
    for (let j = 0; j < 8; j++) out.push({ i: "S", b: s + j * .25, v: Math.round(60 + 50 * j / 7), fill: true });
    const c = (e < len - 1e-6) ? e : 0; if (!out.some(x => x.i === "C" && Math.abs(x.b - c) < 1e-6)) out.push({ i: "C", b: c, v: 112 });
    fills.push({ s, e });
  }
  return { hits: out.sort((a, b) => a.b - b.b), fills };
}
// ---- acentos (AccentDeriver): peso = máx. de InstrumentWeight × (vel/127)² en el instante
const IW = { K: 1, S: 1, C: 1, R: .5, O: .5, H: .3, P: .3 };
function accents(hits, fills) {
  const by = new Map();
  for (const h of hits) {
    const key = Math.round(h.b * 1e4) / 1e4;
    const w = Math.min(1, IW[h.i] * (h.v / 127) ** 2);
    const a = by.get(key) || { b: h.b, w: 0, k: false, sn: false, cr: false };
    a.w = Math.max(a.w, w);
    if (h.i === "K" && w >= .36) a.k = true;
    if (h.i === "S" && w >= .36) a.sn = true;
    if (h.i === "C") a.cr = true;
    by.set(key, a);
  }
  const acc = [...by.values()].sort((a, b) => a.b - b.b);
  acc.forEach(a => { a.fill = fills.some(f => a.b >= f.s - 1e-6 && a.b < f.e - 1e-6); });
  return acc;
}
// ---- acordes con stabs (V4 Attacks + Gaps, stab de corchea, máx. 4 por compás, sin tocar dentro del fill)
function chordStabs(chords, acc, ev, thr) {
  const out = chords.map(x => Object.assign({}, x)), claims = [];
  const perBar = {};
  for (const a of acc) {
    if (a.w < thr || a.fill || Math.abs(a.b % BPB) < 1e-6) continue;
    const bar = Math.floor(a.b / BPB); if ((perBar[bar] = (perBar[bar] || 0) + 1) > 4) continue;
    const e = ev.filter(x => x.start <= a.b + 1e-6).pop();
    for (const h of out) if (h.s < a.b - 1e-6 && h.s + h.d > a.b + 1e-6) h.d = a.b - h.s;
    out.push({ s: a.b, d: .5, v: 100, ni: -1, k: e.k, stab: true });
    claims.push(a.b);
  }
  return { chords: out.sort((a, b) => a.s - b.s), claims };
}
// ---- el acorde que suena en un instante (con el empuje): pcs del acorde
function pcsAtFn(R, pr) {
  const starts = R.ev.map((e, i) => ({ t: R.plan ? R.plan[i].at : e.start, k: e.k }));
  return b => { let k = starts[0].k; for (const s of starts) if (s.t <= b + 1e-6) k = s.k; return pr.ch[k].pcs; };
}
const MELCACHE = new Map();
function melody(cs) {
  const src = cs.carta || MELSRC, key = cs.id + "|" + src; if (MELCACHE.has(key)) return MELCACHE.get(key);
  if (src) {   // la carta tal como la compone el juego (volcado del C# real, cartas/cartas-notas.json de V7)
    const N = CARTAS[src + "|" + cs.p].notes.map(n => ({ s: n.s, d: n.d, m: n.m, v: n.v, bar: n.bar, fin: n.fin, firma: n.firma, slur: n.slur, blue: n.blue }));
    MELCACHE.set(key, N); return N;
  }
  const p = Object.assign({}, MC_REF(), PROG[cs.p].mel, ML, cs.mel, { compases: 8 });
  const r = MC.componer(p);
  const N = r.notas.map(n => ({ s: n.beat, d: n.dur, m: n.midi, v: n.vel, bar: n.bar, fin: !!n.finFrase, firma: !!n.firma }));
  MELCACHE.set(key, N); return N;
}
function MC_REF() { return { tonica: 60, escala: "Mayor (jónico)", progresion: "I–V–vi–IV", bpm: 100, compases: 8, frase: 4, figura: "Zig-zag", sube: 2, baja: 1, rango: 1.5, direccion: "sube", alTope: "rebota", ritmo: "celdas", densidad: 0.45, sincopa: 0.3, silencios: 0.1, swing: 0, variacion: 0.1, postSalto: true, acordeFuerte: true, cadencia: true, repetir: 0.05, crescendo: 0.5, firma: false, semilla: 7, periodo: 8, pedal: "tonica" }; }

// ---- el bajo de la carta en MIDI (do2 = 36 + pc); pulse = la carta toca corcheas (ArpeggioUp, Repeated Note)
const BASS_OCT = 36;
const QORD = { maj: 0, min: 1, maj7: 4, m7: 5, dom7: 6 };
const GM = { K: 36, S: 38, C: 49, H: 42, O: 46, R: 51, P: 44 };
function baseBass(cs, R, pr) {
  let b = R.bass;
  if (R.plan && cs.bassLead) b = bassLead(b, R.plan, cs.bassLead);
  b = b.map(h => ({ s: h.s, d: h.d, v: h.v, m: BASS_OCT + pr.ch[h.k].root, dead: !!h.dead, push: !!h.push }));
  if (!cs.pulse) return b;
  const out = [];
  for (const h of b) {
    if (h.dead) { out.push(h); continue; }
    for (let t = h.s; t < h.s + h.d - 1e-6; t += .5) {
      const on = Math.abs(t - Math.round(t)) < 1e-6, f = on ? (Math.round(t) % BPB === 0 ? 1 : .85) : .8;
      out.push({ s: t, d: Math.min(.45, h.s + h.d - t), v: Math.round(h.v * f), m: h.m, push: h.push && t === h.s });
    }
  }
  return out;
}
function answerCtx(cs, R, pr, T, drums, acc, mel0, o) {
  const chords = R.ev.map(e => { const c = pr.ch[e.k]; return { start: e.start, root: BASS_OCT + c.root, third: c.ivs[1], fifth: c.ivs[2], pc: c.root }; });
  const ctx = { bpb: BPB, len: R.len, chords, plan: R.plan, fills: T.fills, call: mel0 };
  if (o.phrase === "phrases") {
    const onsets = drums.map(h => ({ b: h.b, gm: GM[h.i], vel: h.v }));
    const events = R.ev.map(e => { const c = pr.ch[e.k]; return { start: e.start, vel: 96, midi: BASS_OCT + c.root, q: QORD[c.q], pc: c.root, scale: pr.sc }; });
    const S = { style: o.style || "rock", seed: (o.seed || 7) >>> 0, threshold: .6, fill: "gap", followSnare: false, deadNotes: false, anticipation: false };
    ctx.phr = PHR.render(onsets, acc.map(a => ({ b: a.b, f: a.fill })), events, S, BPB, R.len).notes.map(n => ({ s: n.s, d: n.d, v: n.v, m: n.midi, dead: n.dead }));
  }
  return ctx;
}

