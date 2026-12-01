// cases.js — casos de la página de oído de V7x y su cálculo (sin DOM; lo usan la página y dump.js).
// Necesita: planLines, mkChord (WH-1a), hrRender (WH-1b), drMark, bassLead (WH-1d), listen (listen.js),
// bassAnswer (answer.js), PHR (Taller de bajo = BassPhrasePlanner), MC.componer (Taller de melodías),
// PATTERNS (patrones reales) y CARTAS (las cartas de Zig compuestas por el C# real).
// Cada caso: la / lb = opciones de escucha de la voz en A y en B (null = la carta sin escucha);
// aa / ab = opciones de la respuesta del bajo en A y en B (null = el bajo de la carta).
const BPB = 4;
const PCH = (r, q, b) => mkChord(r, q, b || 1);
const PROG = {
  POP: { n: "C–G–Am–F", ch: [PCH(0, "maj"), PCH(7, "maj"), PCH(9, "min"), PCH(5, "maj")], sc: [0, 2, 4, 5, 7, 9, 11], mel: { tonica: 72, escala: "Mayor (jónico)", progresion: "I–V–vi–IV" } },
  MIN: { n: "Am–F–C–G", ch: [PCH(9, "min"), PCH(5, "maj"), PCH(0, "maj"), PCH(7, "maj")], sc: [0, 2, 4, 5, 7, 9, 11], mel: { tonica: 69, escala: "Menor natural (eólico)", progresion: "i–VI–III–VII" } },
  IIVI: { n: "Dm7–G7–Cmaj7", ch: [PCH(2, "m7"), PCH(7, "dom7"), PCH(0, "maj7", 2)], sc: [0, 2, 4, 5, 7, 9, 11], mel: { tonica: 72, escala: "Mayor (jónico)", progresion: "ii–V–I–I" } },
};
Object.values(PROG).forEach(p => { p.V = planLines(p.ch, { L: 70, cluster: false }).voicings.map(v => v.map(x => x.m).sort((a, b) => a - b)); });
const PAT = { Rock: "FF_Rock8c", Funk: "SP_Funk8c", Disco: "FF_DiscoPulse" };
const E8 = { anticipation: .5 };
const ML = { figura: "Zig-zag", rango: 1.2 };
const BUSY = { densidad: .7, sincopa: .6 };
const TURNS = { turns: true };
const PUSH = { push: true, fit: true };
// D6 · la propuesta de escucha de cada carta de Zig (de la batería en el juego del 2026-12-01)
const ZIG = {
  Balada: { breatheFill: true, push: true, fit: true, pushAttack: 12 },
  Blues: { breatheFill: true, breatheChance: .5, seed: 7, push: true, fit: true, band: "avoid", turns: true },
  Grito: { breatheFill: true, magnet: true, band: "avoid" },
  RiseUp: { breatheFill: true, land: true, antKick: "half", push: true, fit: true, pushAttack: 12, band: "avoid" },
  Showtime: { breatheFill: true, push: true, fit: true, band: "avoid" },
};
const GROUPS1 = [
  { id: "D3 · La frase", title: "Con qué frase contesta el bajo", intro: "La voz canta los compases 1–2 de cada frase y calla en los 3–4 (la prueba 14 de la batería: «invita a la respuesta»). <b>Hoy:</b> el bajo sigue con su nota larga. <b>Responde:</b> en los compases 3–4 el bajo deja su nota y contesta. La voz y la batería son las mismas en los dos botones. A, B, C y F comparten todo salvo la frase.", cases: [
    { id: "A", p: "POP", d: "Rock", mel: { semilla: 7 }, la: TURNS, lb: TURNS, ab: { phrase: "arch" }, t: "Rock · arco en corcheas (la referencia X)", w: "Fundamental, 3.ª, 5.ª, octava y vuelta, en corcheas, sobre el acorde de cada compás. Es la que ya oíste en la X de V7." },
    { id: "B", p: "POP", d: "Rock", mel: { semilla: 7 }, la: TURNS, lb: TURNS, ab: { phrase: "walk" }, t: "Rock · walking en negras", w: "Fundamental, 3.ª, 5.ª y una nota de paso a medio tono de la fundamental siguiente. Más tranquila que A: ¿contesta o solo acompaña?" },
    { id: "C", p: "POP", d: "Rock", mel: { semilla: 7 }, la: TURNS, lb: TURNS, ab: { phrase: "phrases", style: "rock", seed: 7 }, t: "Rock · frases de Music Lab (el modo Phrases que ya existe)", w: "En la ventana el bajo pasa al modo Phrases de las cartas (las 12 frases de Music Lab, ancladas al bombo y al crash, estilo rock). Más variedad sin código nuevo de frases: ¿se oye como respuesta?" },
    { id: "D", p: "MIN", d: "Funk", mel: { semilla: 11, ...BUSY }, la: TURNS, lb: TURNS, ab: { phrase: "phrases", style: "funk", seed: 11 }, t: "Funk · menor · frases de Music Lab, estilo funk", w: "Lo mismo que C con el patrón de funk y las frases de funk (cortas, con octava y séptima)." },
    { id: "E", p: "MIN", d: "Funk", mel: { semilla: 11, ...BUSY }, la: TURNS, lb: TURNS, ab: { phrase: "arch" }, t: "Funk · menor · arco en corcheas", w: "El arco de A sobre el funk. Compárala con D: ¿cuál contesta mejor a una voz ocupada?" },
    { id: "F", p: "POP", d: "Rock", v: 1, mel: { semilla: 7 }, la: TURNS, lb: TURNS, ab: { phrase: "echo" }, t: "Rock · eco: el bajo repite el ritmo de la voz", w: "<b>Variante</b> (pide planear la melodía antes que el bajo): el bajo contesta con el ritmo que la voz acaba de cantar en los compases 1–2, con notas del acorde, y cierra en la fundamental. ¿Vale el trabajo extra?" },
  ] },
  { id: "D3 · Cómo contesta", title: "Registro, largo, fills y empuje", intro: "Con el arco de A como frase, cuatro ajustes. En G, H e I los dos botones llevan respuesta: lo que cambia es el ajuste.", cases: [
    { id: "G", p: "MIN", d: "Disco", mel: { semilla: 3 }, la: TURNS, lb: TURNS, aa: { phrase: "arch" }, ab: { phrase: "arch", octave: 12 }, ta: "En su registro", tb: "Octava arriba", t: "Disco · la respuesta una octava arriba", w: "El bajo sale de su registro para «cantar» la respuesta y vuelve abajo en el compás 1. ¿Se distingue mejor como voz que contesta, o pierde el suelo?" },
    { id: "H", p: "POP", d: "Rock", mel: { semilla: 9, densidad: .6 }, la: TURNS, lb: TURNS, aa: { phrase: "arch" }, ab: { phrase: "arch", bars: 1 }, ta: "Compases 3 y 4", tb: "Solo el 3", t: "Rock · contestar solo en el compás 3", w: "La respuesta dura un compás y en el 4 el bajo vuelve a su nota larga: queda un compás de aire antes de que la voz entre otra vez." },
    { id: "I", p: "POP", d: "Rock", fill: 1, mel: { semilla: 7 }, la: TURNS, lb: TURNS, aa: { phrase: "arch" }, ab: { phrase: "arch", fill: "rest" }, ta: "Toca en el fill", tb: "Calla en el fill", t: "Rock · la respuesta deja el fill a la batería", w: "La batería hace su fill en la segunda mitad del compás 4. <b>A:</b> el bajo sigue contestando encima. <b>B:</b> el bajo calla ahí: voz, bajo y batería se turnan." },
    { id: "K", p: "POP", d: "Rock", hr: E8, mel: { semilla: 7 }, la: { ...TURNS, ...PUSH }, lb: { ...TURNS, ...PUSH }, ab: { phrase: "arch" }, t: "Rock · con empuje: la respuesta empuja con la banda", w: "Acordes y bajo empujan una corchea (WH-1b). La respuesta respeta el plan: la nota del 1 de cada cambio se adelanta al «y» del 4, y el compás 1 siguiente entra empujado, como siempre." },
  ] },
  { id: "D4 · Ataque", title: "Que el empuje se oiga con la voz", intro: "Tu nota de la prueba 15: con la voz de Zig el empuje se nota menos. <b>Escucha estos casos con una voz de Zig</b> (selector «Voz»). <b>A:</b> el empuje de V7. <b>B:</b> la nota empujada con más ataque. En la voz de Zig la velocidad sube el volumen y la tensión de la nota.", cases: [
    { id: "L", p: "POP", d: "Disco", hr: E8, carta: "RiseUp", la: PUSH, lb: { ...PUSH, pushAttack: 12 }, ta: "Empuje de V7", tb: "+12 de velocidad", t: "RiseUp · +12 en la nota empujada", w: "La propuesta del arranque: +12 de velocidad solo en la nota que empuja." },
    { id: "M", p: "POP", d: "Disco", hr: E8, carta: "RiseUp", la: PUSH, lb: { ...PUSH, pushAttack: 24 }, ta: "Empuje de V7", tb: "+24 de velocidad", t: "RiseUp · +24 en la nota empujada", w: "El doble. ¿Se oye el empuje o ya suena a grito?" },
    { id: "N", p: "POP", d: "Disco", hr: E8, carta: "RiseUp", la: PUSH, lb: { ...PUSH, pushAttack: 12, pushGap: .25 }, ta: "Empuje de V7", tb: "+12 y un respiro antes", t: "RiseUp · +12 y una semicorchea de silencio antes", w: "Además del +12, la nota anterior se corta una semicorchea antes: la nota empujada entra desde el silencio y su ataque queda limpio." },
    { id: "O", p: "POP", d: "Rock", bpm: 84, hr: E8, carta: "Balada", la: PUSH, lb: { ...PUSH, pushAttack: 12, pushGap: .25 }, ta: "Empuje de V7", tb: "+12 y un respiro antes", t: "Balada · +12 y el respiro, a 84 BPM", w: "Lo mismo que N con la Balada, lenta y con notas largas. Compárala con la prueba 9 de la batería (empujar, ✓)." },
  ] },
  { id: "D6 · Cartas", title: "Las cartas de Zig con su propuesta de escucha", intro: "Qué encendería cada carta según la batería del 2026-12-01. <b>A:</b> la carta como está hoy (no escucha). <b>B:</b> la propuesta. La banda empuja, hace fills cada cuatro compases y los acordes golpean en los acentos, para que todo tenga algo que oír. Solo el Blues lleva turnos, y ahí el bajo contesta.", cases: [
    { id: "Ba", p: "POP", d: "Rock", bpm: 84, fill: 1, hr: E8, stabs: 1, carta: "Balada", la: null, lb: ZIG.Balada, ta: "Hoy", tb: "Propuesta", t: "Balada · respirar y empujar con ataque", w: "Respira en el fill y empuja con la banda (+12). Sin hueco ni turnos: la balada conserva sus notas largas." },
    { id: "Bl", p: "POP", d: "Funk", fill: 1, hr: E8, stabs: 1, carta: "Blues", la: null, lb: ZIG.Blues, ab: { phrase: "arch", fill: "rest" }, ta: "Hoy", tb: "Propuesta", t: "Blues · turnos con el bajo (arco), respirar al 50 % y hueco", w: "La carta de la pregunta y respuesta: la voz canta 1–2, el bajo contesta 3–4 con el arco y deja el fill a la batería." },
    { id: "Bw", p: "POP", d: "Funk", fill: 1, hr: E8, stabs: 1, carta: "Blues", la: null, lb: ZIG.Blues, ab: { phrase: "walk", fill: "rest" }, ta: "Hoy", tb: "Propuesta", t: "Blues · lo mismo con el walking", w: "Como Bl, con la respuesta en negras (B). En un blues, ¿el walking es más de la casa?" },
    { id: "Gr", p: "MIN", d: "Rock", fill: 1, stabs: 1, carta: "Grito", la: null, lb: ZIG.Grito, ta: "Hoy", tb: "Propuesta", t: "Grito · respirar, imantar y hueco", w: "Tus tres ✓ del Grito juntos: se pega al bombo y a la caja (3), deja hueco a los acordes (11) y respira en el fill." },
    { id: "Ru", p: "POP", d: "Disco", fill: 1, hr: E8, stabs: 1, carta: "RiseUp", la: null, lb: ZIG.RiseUp, ta: "Hoy", tb: "Propuesta", t: "RiseUp · respirar, aterrizar, anticipar, empujar con ataque y hueco", w: "La carta que más escucha: la combinación de la prueba 15, más anticipar el bombo en la mitad de los compases (5) y aterrizar tras el fill (8)." },
    { id: "Sh", p: "MIN", d: "Funk", fill: 1, hr: E8, stabs: 1, carta: "Showtime", la: null, lb: ZIG.Showtime, ta: "Hoy", tb: "Propuesta", t: "Showtime · los valores por defecto", w: "Respirar, empujar y hueco, sin nada más (esquivar la caja no se oyó con la voz)." },
  ] },
];
const GROUPS2 = [
  { id: "Tanda 2 · Ideas tuyas", title: "La nota fija en el fill, la octava partida y el volumen", intro: "Tres ideas de tus notas de la primera tanda. En los tres casos los dos botones llevan respuesta del bajo: lo que cambia es el ajuste.", cases: [
    { id: "P", p: "POP", d: "Rock", fill: 1, mel: { semilla: 7 }, la: TURNS, lb: TURNS, aa: { phrase: "arch", fill: "rest" }, ab: { phrase: "arch", fill: "pedal" }, ta: "Calla en el fill", tb: "Nota fija en el fill", t: "Rock · una nota fija del bajo durante el fill", w: "Tu nota del caso I. <b>A:</b> el bajo calla en el fill (lo que te gustó). <b>B:</b> en el fill el bajo deja su frase y sostiene la fundamental: la batería tiene suelo." },
    { id: "Q", p: "MIN", d: "Disco", mel: { semilla: 3 }, la: TURNS, lb: TURNS, aa: { phrase: "arch" }, ab: { phrase: "arch", octave: 12, octaveFrom: 1 }, ta: "En su registro", tb: "Compás 3 abajo, 4 arriba", t: "Disco · la octava partida", w: "Tu nota del caso G: el primer compás de la respuesta en el registro del bajo y el segundo una octava arriba." },
    { id: "R", p: "MIN", d: "Funk", mel: { semilla: 11, ...BUSY }, la: TURNS, lb: TURNS, aa: { phrase: "phrases", style: "funk", seed: 11, vel: 100 }, ab: { phrase: "phrases", style: "funk", seed: 11, vel: 115 }, ta: "Como en la tanda 1", tb: "El bajo más fuerte", t: "Funk · el bajo sube en su parte", w: "Tu nota del caso D. <b>B:</b> las notas de la respuesta suben 15 de velocidad (el valor nuevo por defecto sube 10). El slap se prueba en el juego: en el sinte del navegador no se distingue." },
  ] },
  { id: "Tanda 2 · Eco", title: "El eco, que entra", intro: "El bajo contesta con el ritmo que la voz acaba de cantar en los compases 1–2. Ahora oye la voz <b>tal como suena</b> (con sus empujes y respiros), no el plan. <b>A:</b> el arco. <b>B:</b> el eco.", cases: [
    { id: "S", p: "MIN", d: "Funk", mel: { semilla: 11, ...BUSY }, la: TURNS, lb: TURNS, aa: { phrase: "arch" }, ab: { phrase: "echo" }, ta: "Arco", tb: "Eco", t: "Funk · menor · eco de una voz ocupada", w: "La voz canta muchas notas y con síncopa: el eco hereda ese ritmo. ¿Sigue sonando a conversación o se enreda?" },
    { id: "T", p: "POP", d: "Rock", hr: E8, mel: { semilla: 7 }, la: { ...TURNS, ...PUSH }, lb: { ...TURNS, ...PUSH }, aa: { phrase: "arch" }, ab: { phrase: "echo" }, ta: "Arco", tb: "Eco", t: "Rock · eco con empuje", w: "La banda empuja una corchea y la voz empuja con ella. El eco repite el ritmo ya empujado." },
    { id: "U", p: "POP", d: "Funk", fill: 1, hr: E8, stabs: 1, carta: "Blues", la: ZIG.Blues, lb: ZIG.Blues, aa: { phrase: "walk", fill: "rest" }, ab: { phrase: "echo", fill: "rest" }, ta: "Walking", tb: "Eco", t: "Blues (la carta real) · walking o eco", w: "La carta de Blues con su propuesta de escucha. <b>A:</b> la respuesta en walking (tu Bw). <b>B:</b> el eco de lo que Zig cantó. ¿Cuál se queda en la carta?" },
    { id: "W", p: "POP", d: "Rock", fill: 1, mel: { semilla: 7 }, la: TURNS, lb: TURNS, aa: { phrase: "arch", fill: "rest" }, ab: { phrase: "echo", fill: "pedal", octave: 12, octaveFrom: 1 }, ta: "Tanda 1: arco, calla en el fill", tb: "Todo junto", t: "Rock · todo junto: eco, octava partida y nota fija", w: "Las tres ideas a la vez sobre el caso I: el eco en el compás 3, una octava arriba en el 4 y la nota fija bajo el fill. ¿Suma o es demasiado?" },
  ] },
];
// la página muestra la tanda 2; la tanda 1 (ya juzgada) sigue para el volcado y la paridad
const GROUPS = GROUPS2;
const CASES = GROUPS.flatMap(g => g.cases);
const ALLCASES = GROUPS2.concat(GROUPS1).flatMap(g => g.cases);
// Fuente de la melodía de los casos sin carta: null = el Taller (Zig-zag); o el nombre de una carta.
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

function compute(cs, mode) {
  const pr = PROG[cs.p];
  const R = hrRender(pr.ch, { bpb: BPB, fig: "Block", plan: cs.hr || null, bassFollow: true, nNotes: k => pr.V[k].length });
  const T = tileDrums(cs, R.len);
  let drums = T.hits;
  if (R.plan) drums = drMark(drums, R.plan, cs.m || { kick: "move" });
  const acc = accents(drums, T.fills);
  let chords = R.chords, claims = [];
  if (cs.stabs) ({ chords, claims } = chordStabs(chords, acc, R.ev, .6));
  const mel0 = melody(cs);
  const band = { acc, fills: T.fills, plan: R.plan, claims, pcsAt: pcsAtFn(R, pr), bpb: BPB };
  const lo = mode === "on" ? cs.lb : cs.la, ao = mode === "on" ? cs.ab : cs.aa;
  const mel = lo ? listen(mel0, band, lo) : mel0.map(n => Object.assign({}, n));
  const bass0 = baseBass(cs, R, pr);
  const bass = ao ? bassAnswer(bass0, answerCtx(cs, R, pr, T, drums, acc, mel, ao), ao) : bass0;
  return { R, drums, acc, fills: T.fills, chords, bass, bass0, mel, mel0, claims, len: R.len, plan: R.plan };
}
if (typeof module !== "undefined") module.exports = { GROUPS, CASES, ALLCASES, PROG, PAT, compute, setMelSrc: v => { MELSRC = v; } };
