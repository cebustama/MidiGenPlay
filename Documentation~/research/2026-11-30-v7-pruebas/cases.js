// cases.js — casos de la página de oído de V7 y su cálculo (sin DOM; lo usan la página y dump.js).
// Necesita: planLines, mkChord (WH-1a), hrRender (WH-1b), drMark (WH-1d), listen (listen.js),
// MC.componer (Taller de melodías) y PATTERNS (patrones reales del taller de batería).
const BPB = 4;
const PCH = (r, q, b) => mkChord(r, q, b || 1);
const PROG = {
  POP: { n: "C–G–Am–F", ch: [PCH(0, "maj"), PCH(7, "maj"), PCH(9, "min"), PCH(5, "maj")], mel: { tonica: 72, escala: "Mayor (jónico)", progresion: "I–V–vi–IV" } },
  MIN: { n: "Am–F–C–G", ch: [PCH(9, "min"), PCH(5, "maj"), PCH(0, "maj"), PCH(7, "maj")], mel: { tonica: 69, escala: "Menor natural (eólico)", progresion: "i–VI–III–VII" } },
  IIVI: { n: "Dm7–G7–Cmaj7", ch: [PCH(2, "m7"), PCH(7, "dom7"), PCH(0, "maj7", 2)], mel: { tonica: 72, escala: "Mayor (jónico)", progresion: "ii–V–I–I" } },
};
Object.values(PROG).forEach(p => { p.V = planLines(p.ch, { L: 70, cluster: false }).voicings.map(v => v.map(x => x.m).sort((a, b) => a - b)); });
const PAT = { Rock: "FF_Rock8c", Funk: "SP_Funk8c", Disco: "FF_DiscoPulse" };
const E8 = { anticipation: .5 }, E8B = { anticipation: .5, breath: .5 };
// Melodías: el taller con sus valores por defecto (Zig-zag, densidad 0,45…) salvo lo que dice cada caso.
const ML = { figura: "Zig-zag", rango: 1.2 };
const BUSY = { densidad: .7, sincopa: .6 };
const GROUPS = [
  { id: "D2 d · Fills", title: "Respirar en el fill", intro: "La regla con más respaldo (Music Lab): el fill de la batería va en el respiro de la voz. La batería hace un fill de caja en la segunda mitad de los compases 4 y 8 (como MGP-DRUM-FILL-1) y la cadencia de la frase cae justo ahí. <b>Encendido:</b> ninguna nota empieza dentro del fill y la que lo cruza se corta en su entrada.", cases: [
    { id: "A", p: "POP", d: "Rock", fill: 1, mel: { semilla: 7 }, o: { breatheFill: true }, t: "Rock · respirar en el fill", w: "¿Se oye la batería «contestando» en el hueco? ¿La frase queda cortada o cerrada?" },
    { id: "B", p: "MIN", d: "Funk", fill: 1, mel: { semilla: 11, ...BUSY }, o: { breatheFill: true }, t: "Funk · menor · respirar en el fill", w: "Melodía más ocupada (densidad 0,7). Compárala con A." },
    { id: "C", p: "MIN", d: "Disco", fill: 1, mel: { semilla: 3 }, o: { breatheFill: true, land: true }, t: "Disco · respirar + aterrizar con el crash (e)", w: "Además, la nota que cae con el crash de después del fill suena más fuerte y se sostiene dos tiempos: la voz «aterriza» con la batería." },
  ] },
  { id: "D2 a–c · Acentos", title: "Qué hace la voz con un acento", intro: "Sin fills ni empuje: solo los acentos del patrón. Fuerte = peso ≥ 0,6 (bombo, caja y crash a velocidad normal; el charles pesa 0,3).", cases: [
    { id: "D", p: "POP", d: "Rock", mel: { semilla: 7 }, o: { reinforce: true }, t: "Rock · reforzar (a)", w: "+16 de velocidad en las notas que caen con bombo o caja, −8 en las demás. Con la voz de Zig se notaría poco: ¿se oye aquí?" },
    { id: "E", p: "MIN", d: "Funk", mel: { semilla: 5, ...BUSY }, o: { magnet: true }, t: "Funk · imantar (b)", w: "Un ataque a una semicorchea de un bombo o caja fuerte salta encima. SP_Funk8c tiene bombo en el «a» del 2 y en el «y» del 3: ¿la voz se pega al groove o pierde su síncopa?" },
    { id: "F", p: "POP", d: "Rock", mel: { semilla: 9, densidad: .6 }, o: { hold: true }, t: "Rock · nota larga en el crash (c)", w: "FF_Rock8c trae crash en los compases 1 y 5: la nota de ahí se sostiene hasta el 3. Music Lab: solo inferencia." },
    { id: "G", p: "MIN", d: "Disco", fill: 1, mel: { semilla: 9, densidad: .6 }, o: { hold: true, land: true, breatheFill: true }, t: "Disco · nota larga en cada crash (c + d + e)", w: "Con los fills, cada crash de después del fill también sostiene. Compáralo con C." },
  ] },
  { id: "D2 f · Síncopa", title: "La voz entre los golpes", intro: "Music Lab (Tan, Lustig y Temperley, 2019): en rock, una síncopa es una anticipación. Se anticipan sobre todo el 1 y el 3 (los tiempos del bombo), unas 23 de cada 100 sílabas fuertes, y la nota que se adelanta deja vacío el tiempo. El 2 y el 4 (la caja) casi nunca.", cases: [
    { id: "H", p: "POP", d: "Rock", mel: { semilla: 4, densidad: .55 }, o: { antKick: "all" }, t: "Rock · anticipar el bombo del 3 (f)", w: "La nota del 3 pasa al «y» del 2. En todos los compases donde hay nota en el 3." },
    { id: "I", p: "POP", d: "Rock", mel: { semilla: 4, densidad: .55 }, o: { antKick: "half" }, t: "Rock · anticipar solo en los compases pares (f, la mitad)", w: "La misma idea en uno de cada dos compases, más cerca de la dosis del corpus. Compárala con H." },
    { id: "J", p: "POP", d: "Rock", v: 1, mel: { semilla: 4, densidad: .55 }, o: { dodgeSnare: true }, t: "Rock · esquivar la caja (f′)", w: "<b>Variante</b> que Music Lab desaconseja: la nota que cae con la caja del 2 o el 4 se retrasa al «y». ¿Suena a funk o a desfase?" },
  ] },
  { id: "D2 g–h · Plan", title: "La voz empuja con la banda", intro: "Acordes y bajo empujan una corchea (WH-1b) y la batería lo marca con el bombo (WH-1d). <b>Apagado:</b> la voz se queda en el 1. <b>Encendido:</b> la nota del 1 de cada cambio se adelanta al «y» del 4, y lo que había ahí se quita (Music Lab: si también suena el 1, se anula el empuje).", cases: [
    { id: "K", p: "POP", d: "Rock", hr: E8, mel: { semilla: 7 }, o: { push: true, fit: true }, t: "Rock · empujar (g)", w: "¿La voz «tira» con la banda o se adelanta sola?" },
    { id: "L", p: "MIN", d: "Funk", hr: E8, mel: { semilla: 11, ...BUSY }, o: { push: true, fit: true }, t: "Funk · empujar", w: "Con una melodía ocupada. Compárala con K." },
    { id: "M", p: "POP", d: "Rock", hr: E8, mel: { semilla: 7 }, o: { push: true, fit: true, lead: true }, t: "Rock · empujar + callar en la preparación", w: "Además, la voz calla en el 4 (donde el bajo pone la nota muerta y el bombo su fantasma) y entra en el «y». ¿Más claro el empuje?", m: { kick: "move", lead: "A" }, bassLead: "A" },
    { id: "N", p: "IIVI", d: "Rock", hr: E8B, mel: { semilla: 4, densidad: .55 }, o: { push: true, fit: true, breath: true }, t: "ii–V–I · empujar + respirar con la banda (h)", w: "Acordes y bajo respiran una corchea antes del empuje (breath); la voz también corta ahí." },
    { id: "O", p: "POP", d: "Funk", hr: E8, mel: { semilla: 32, densidad: .75, sincopa: .7 }, o: { fit: true }, t: "D0 · la nota del «y» del 4 en el acorde que ya suena", w: "La voz no empuja; la banda sí. <b>Apagado:</b> una nota en el «y» del 4 se elige con el acorde viejo. <b>Encendido:</b> si no es nota del acorde nuevo, se va a la más cercana (solo las de esa media corchea). Es el arreglo D0, siempre encendido con plan. Busca el choque en el apagado." },
  ] },
  { id: "D3 · Bajo y acordes", title: "Hueco o unísono", intro: "Los acordes tocan, además del acorde del 1, un golpe corto en cada bombo o caja fuerte (Accent Follow de V4, Attacks + Gaps con stab de corchea, como TEST_Chords): esos son sus reclamos. <b>Hueco:</b> la voz no ataca donde atacan los acordes (se corre una corchea o calla). <b>Unísono:</b> un ataque cercano se pega al golpe. En el 1 todos tocan juntos: eso no se toca.", cases: [
    { id: "P", p: "MIN", d: "Funk", stabs: 1, mel: { semilla: 11, ...BUSY }, o: { band: "avoid" }, t: "Funk · dejar hueco (D3 A)", w: "¿Se oye a la voz y a los acordes repartiéndose el compás?" },
    { id: "Q", p: "MIN", d: "Funk", stabs: 1, mel: { semilla: 11, ...BUSY }, o: { band: "double" }, t: "Funk · unísono (D3 B)", w: "Lo contrario: la voz golpea con los acordes. Music Lab: en el stop-time la voz no dobla; el unísono es un momento especial." },
    { id: "R", p: "MIN", d: "Funk", stabs: 1, mel: { semilla: 11, ...BUSY }, o: { band: "double", stab: true }, t: "Funk · unísono corto, como un hit", w: "Como Q, pero la nota del unísono dura una corchea, igual que el golpe de los acordes." },
    { id: "S", p: "POP", d: "Rock", stabs: 1, mel: { semilla: 7, densidad: .6 }, o: { band: "avoid" }, t: "Rock · dejar hueco", w: "Con bombo y caja en cada tiempo, los acordes golpean mucho: ¿la voz queda demasiado vacía?" },
    { id: "T", p: "POP", d: "Rock", stabs: 1, mel: { semilla: 7, densidad: .6 }, o: { band: "doubleTurn", stab: true }, t: "Rock · unísono solo en el compás de giro", w: "El unísono como momento: solo en el compás 4 de cada frase. ¿Así se oye como golpe de banda y no como costumbre?" },
  ] },
  { id: "Juntos", title: "Combinaciones", intro: "Lo que podría ser el modo por defecto.", cases: [
    { id: "U", p: "POP", d: "Rock", fill: 1, hr: E8, mel: { semilla: 7 }, o: { breatheFill: true, push: true, fit: true }, t: "Rock · respirar en el fill + empujar", w: "d + g: la voz deja el fill a la batería y empuja con la banda en los cambios." },
    { id: "V", p: "MIN", d: "Funk", fill: 1, hr: E8, stabs: 1, mel: { semilla: 11, ...BUSY }, o: { breatheFill: true, push: true, fit: true, band: "avoid", antKick: "half" }, t: "Funk · todo: fill, empuje, hueco y síncopa", w: "d + g + D3 hueco + f a medias. ¿La banda suena tocando junta o la voz queda deshecha?" },
    { id: "W", p: "MIN", d: "Disco", fill: 1, hr: E8, stabs: 1, mel: { semilla: 3 }, o: { breatheFill: true, land: true, push: true, fit: true, band: "doubleTurn", stab: true }, t: "Disco · fill, aterrizar, empujar y unísono de giro", w: "d + e + g + unísono solo en el compás de giro." },
  ] },
  { id: "Referencia", title: "Pregunta y respuesta por turnos (V8)", intro: "No es de V7: necesita que el bajo escuche a la melodía. Es la idea de la reunión del 23-oct (pregunta y respuesta bajo → voz). La voz canta los compases 1–2 de cada frase y el bajo responde en los 3–4 con una frase en corcheas.", cases: [
    { id: "X", p: "POP", d: "Rock", ref: 1, mel: { semilla: 7 }, o: { turns: true }, t: "Turnos · voz 2 compases, bajo 2", w: "<b>Referencia:</b> ¿vale la pena llevarlo a V8?" },
  ] },
  { id: "Cartas", title: "Las cartas del juego", intro: "La melodía de cada caso es la de una <b>carta real</b> (Balada, Blues, Grito, RiseUp, Showtime) tal como la compone hoy el juego: el <code>MelodyFigurePlanner.cs</code> del paquete, ejecutado con dotnet con los ajustes de la carta (forma, holds, slides, blue notes, rise, riff) y el ajuste al acorde. En el juego las cinco varían la semilla por canción; aquí va la semilla de la carta. Cada una con el comportamiento de escucha que mejor le iría.", cases: [
    { id: "Ba", p: "POP", d: "Rock", bpm: 84, fill: 1, hr: E8, carta: "Balada", o: { breatheFill: true, push: true, fit: true, lead: true }, t: "Balada · respirar, empujar y callar en la preparación", w: "Como M, con la Balada (Ola, forma pregunta–respuesta, holds y slides) a 84 BPM." },
    { id: "Bl", p: "POP", d: "Funk", fill: 1, hr: E8, stabs: 1, carta: "Blues", o: { breatheFill: true, push: true, fit: true, band: "avoid", antKick: "half" }, t: "Blues · todo con hueco", w: "Como V, con el Blues (Secuencia, forma AAB, swing, blue notes). Las blue notes solo salen en escalas mayores: por eso va en C–G–Am–F." },
    { id: "Gr", p: "MIN", d: "Rock", fill: 1, stabs: 1, carta: "Grito", o: { breatheFill: true, band: "doubleTurn", stab: true }, t: "Grito · respirar y unísono de giro", w: "Como T con fills, con el Grito (Riff, densidad 0,75)." },
    { id: "Ru", p: "POP", d: "Disco", fill: 1, hr: E8, stabs: 1, carta: "RiseUp", o: { breatheFill: true, land: true, push: true, fit: true, band: "doubleTurn", stab: true }, t: "RiseUp · fill, aterrizar, empujar y unísono de giro", w: "Como W, con RiseUp (Ola que sube 7 grados)." },
    { id: "Sh", p: "MIN", d: "Funk", stabs: 1, carta: "Showtime", o: { band: "double", stab: true }, t: "Showtime · unísono corto", w: "Como R, con Showtime (Secuencia, swing)." },
    { id: "Tu", p: "POP", d: "Rock", ref: 1, carta: "Blues", o: { turns: true }, t: "Blues · turnos voz–bajo", w: "La X con una carta real: la voz canta los compases 1–2 de cada frase y el bajo contesta en 3–4." },
  ] },
];
const CASES = GROUPS.flatMap(g => g.cases);
// Fuente de la melodía de todos los casos sin carta: null = el Taller (Zig-zag); o el nombre de una carta.
let MELSRC = null;
const CARTA_IDS = ["Balada", "Blues", "Grito", "RiseUp", "Showtime"];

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
    // el acorde sostenido se corta y suena un golpe corto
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
// ---- bajo que responde (referencia X): corcheas por el acorde en los compases 3–4 de la frase
function bassTurns(R, pr) {
  const out = [];
  for (let bar = 0; bar * BPB < R.len; bar++) {
    const e = R.ev.filter(x => x.start <= bar * BPB + 1e-6).pop(), c = pr.ch[e.k];
    if (bar % 4 < 2) { out.push({ s: bar * BPB, d: 4, v: 96, k: e.k }); continue; }
    const iv = [0, c.ivs[1], c.ivs[2], 12, c.ivs[2], c.ivs[1], 0, -5];
    iv.forEach((x, j) => out.push({ s: bar * BPB + j * .5, d: .45, v: j % 2 ? 84 : 100, k: e.k, off: x }));
  }
  return out;
}
const MELCACHE = new Map();
function melody(cs) {
  const src = cs.carta || MELSRC, key = cs.id + "|" + src; if (MELCACHE.has(key)) return MELCACHE.get(key);
  if (src) {   // la carta tal como la compone el juego (volcado del C# real, cartas/cartas-notas.json)
    const N = CARTAS[src + "|" + cs.p].notes.map(n => ({ s: n.s, d: n.d, m: n.m, v: n.v, bar: n.bar, fin: n.fin, firma: n.firma, slur: n.slur, blue: n.blue }));
    MELCACHE.set(key, N); return N;
  }
  const p = Object.assign({}, MC_REF(), PROG[cs.p].mel, ML, cs.mel, { compases: 8 });
  const r = MC.componer(p);
  const N = r.notas.map(n => ({ s: n.beat, d: n.dur, m: n.midi, v: n.vel, bar: n.bar, fin: !!n.finFrase, firma: !!n.firma }));
  MELCACHE.set(key, N); return N;
}
function MC_REF() { return { tonica: 60, escala: "Mayor (jónico)", progresion: "I–V–vi–IV", bpm: 100, compases: 8, frase: 4, figura: "Zig-zag", sube: 2, baja: 1, rango: 1.5, direccion: "sube", alTope: "rebota", ritmo: "celdas", densidad: 0.45, sincopa: 0.3, silencios: 0.1, swing: 0, variacion: 0.1, postSalto: true, acordeFuerte: true, cadencia: true, repetir: 0.05, crescendo: 0.5, firma: false, semilla: 7, periodo: 8, pedal: "tonica" }; }

function compute(cs, mode) {
  const pr = PROG[cs.p];
  const R = hrRender(pr.ch, { bpb: BPB, fig: "Block", plan: cs.hr || null, bassFollow: true, nNotes: k => pr.V[k].length });
  const T = tileDrums(cs, R.len);
  let drums = T.hits;
  if (R.plan) drums = drMark(drums, R.plan, cs.m || { kick: "move" });
  const acc = accents(drums, T.fills);
  let chords = R.chords, claims = [];
  if (cs.stabs) ({ chords, claims } = chordStabs(chords, acc, R.ev, .6));
  let bass = R.bass;
  if (R.plan && cs.bassLead) bass = bassLead(bass, R.plan, cs.bassLead);
  const mel0 = melody(cs);
  const band = { acc, fills: T.fills, plan: R.plan, claims, pcsAt: pcsAtFn(R, pr), bpb: BPB };
  const mel = mode === "on" ? listen(mel0, band, cs.o) : mel0.map(n => Object.assign({}, n));
  if (cs.ref && mode === "on") bass = bassTurns(R, pr);
  return { R, drums, acc, fills: T.fills, chords, bass, mel, mel0, claims, len: R.len, plan: R.plan };
}
if (typeof module !== "undefined") module.exports = { GROUPS, CASES, PROG, PAT, compute, setMelSrc: v => { MELSRC = v; } };
