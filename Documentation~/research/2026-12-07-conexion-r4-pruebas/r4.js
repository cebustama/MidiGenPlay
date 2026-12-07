// r4.js — casos de la página de oído de CONEXION-1, rebanada 4 (2026-12-07), y su cálculo (sin DOM).
// Necesita lo mismo que la página de V7x: planLines, mkChord (WH-1a), hrRender (WH-1b), drMark, bassLead
// (WH-1d), listen (listen.js), bassAnswer (answer.js), PHR, MC.componer, PATTERNS, CARTAS y helpers.js.
//
// Lo que es del MOTOR (portado del C#, no inventado):
//   - accentFollow(): la elección de golpes nuevos de AccentFollowPlanner.PlanEvent para notas tenidas
//     (umbral, carriles, fill = hueco, reclamados, margen de 0,25, orden por peso, tope por compás, stab,
//     +16 de velocidad, −8 fuera del acento con suelo 50, golpes forzados de entrada y cierre del fill).
//   - los niveles 2 y 3 de BandConnectionTable.DefaultSteps().
//   - la respuesta del bajo (answer.js = BassAnswerPlanner) y los turnos de la voz (listen.js).
// Lo que es PROTOTIPO de esta página (no existe en el motor):
//   - el unísono (uni), los fills de la batería que saben del turno (thin, close, bar2, short),
//     el eco con contorno propio (echoArch) y callar solo el final del fill (restFrom).
const BPB = 4;
const PCH = (r, q, b) => mkChord(r, q, b || 1);
const PROG = {
  POP: { n: "C–G–Am–F", ch: [PCH(0, "maj"), PCH(7, "maj"), PCH(9, "min"), PCH(5, "maj")], sc: [0, 2, 4, 5, 7, 9, 11], mel: { tonica: 72, escala: "Mayor (jónico)", progresion: "I–V–vi–IV" } },
  MIN: { n: "Am–F–C–G", ch: [PCH(9, "min"), PCH(5, "maj"), PCH(0, "maj"), PCH(7, "maj")], sc: [0, 2, 4, 5, 7, 9, 11], mel: { tonica: 69, escala: "Menor natural (eólico)", progresion: "i–VI–III–VII" } },
  IIVI: { n: "Dm7–G7–Cmaj7", ch: [PCH(2, "m7"), PCH(7, "dom7"), PCH(0, "maj7", 2)], sc: [0, 2, 4, 5, 7, 9, 11], mel: { tonica: 72, escala: "Mayor (jónico)", progresion: "ii–V–I–I" } },
};
Object.values(PROG).forEach(p => { p.V = planLines(p.ch, { L: 70, cluster: false }).voicings.map(v => v.map(x => x.m).sort((a, b) => a - b)); });
const PAT = { Rock: "FF_Rock8c", Funk: "SP_Funk8c", Disco: "FF_DiscoPulse" };
const ML = { figura: "Zig-zag", rango: 1.2 };
const TURNS = { turns: true };
const EPS = 1e-6;

// ---- BandConnectionTable.DefaultSteps(): niveles 2 y 3 (acordes y bajo)
const CH2 = { lanes: "S", max: 2, stab: .5, avoid: true };
const BS2 = { lanes: "K", max: 4, stab: 0, avoid: true };
const CH3 = { lanes: "SCR", max: 2, stab: .5, avoid: true, entry: true, close: true };
const BS3 = { lanes: "K", max: 4, stab: 0, avoid: true, entry: true, close: true };   // Kick | Toms (los patrones no llevan toms)
const L2 = { ch: CH2, bs: BS2 }, L3 = { ch: CH3, bs: BS3 };
const STD = { fill: "std" };
const ARCH = { phrase: "arch" }, ECHO = { phrase: "echo" };

// ---- melodías de referencia a mano (solo para los dos casos extremos del eco)
function monoMel(rhythm, m) {
  const N = [];
  for (const bar of [0, 1, 4, 5]) rhythm.forEach((r, i) => {
    const next = i + 1 < rhythm.length ? rhythm[i + 1] : 4;
    N.push({ s: bar * BPB + r, d: Math.max(.25, (next - r) * .9), m, v: i === 0 ? 100 : 88, bar, fin: i === rhythm.length - 1, firma: false });
  });
  return N;
}
const MONO8 = () => monoMel([0, .5, 1, 1.5, 2, 2.5, 3, 3.5], 72);
const MONOSYN = () => monoMel([0, .75, 1.5, 2.5, 3, 3.5], 72);

const GROUPS = [
  { id: "R4-1 · Unísono", title: "Quién copia a quién cuando tocan como uno", intro: "En el nivel 3 de hoy los acordes golpean con la <b>caja</b> y el bajo con el <b>bombo</b>: se reparten los golpes y solo coinciden al entrar y al cerrar el fill. Tus notas del 2-dic: «no se nota mucho la diferencia», «no se nota suficiente avance». <b>A</b> es siempre el nivel 3 de hoy. <b>B</b> prueba una forma de unísono: los golpes nuevos (▲) de uno los copia el otro. La batería hace fill en los compases 4 y 8.", cases: [
    { id: "A", p: "MIN", d: "Funk", fill: 1, mel: { semilla: 11 }, fa: L3, fb: { ...L3, uni: "bassCopies" }, ta: "Nivel 3 de hoy", tb: "El bajo copia a los acordes", v: 1, t: "Funk · el bajo copia los golpes de los acordes", w: "Los acordes deciden (golpes con la caja) y el bajo deja sus golpes de bombo para <b>golpear donde golpean los acordes</b>. ¿Se oye por fin a los dos como una sola mano?" },
    { id: "B", p: "MIN", d: "Funk", fill: 1, mel: { semilla: 11 }, fa: L3, fb: { ...L3, uni: "chordsCopy" }, ta: "Nivel 3 de hoy", tb: "Los acordes copian al bajo", v: 1, t: "Funk · los acordes copian los golpes del bajo", w: "Al revés: manda el bajo (golpes con el bombo, hasta cuatro por compás) y los acordes <b>golpean con él</b>. Más golpes y más graves que en A." },
    { id: "C", p: "MIN", d: "Funk", fill: 1, mel: { semilla: 11 }, fa: L3, fb: { ...L3, uni: "sum" }, ta: "Nivel 3 de hoy", tb: "El bajo suma los de los acordes", v: 1, t: "Funk · el bajo conserva lo suyo y suma lo de los acordes", w: "El bajo sigue con sus golpes de bombo y <b>además</b> dobla los de los acordes. ¿Suma, o ya es demasiado bajo?" },
    { id: "D", p: "POP", d: "Rock", fill: 1, mel: { semilla: 7 }, fa: L3, fb: { ...L3, uni: "bassCopies" }, ta: "Nivel 3 de hoy", tb: "El bajo copia a los acordes", v: 1, t: "Rock · el bajo copia los golpes de los acordes", w: "Lo mismo que A sobre el rock: los dos en la caja del 2 y del 4. Compárala con E." },
    { id: "E", p: "POP", d: "Rock", fill: 1, mel: { semilla: 7 }, fa: L3, fb: { ...L3, uni: "chordsCopy" }, ta: "Nivel 3 de hoy", tb: "Los acordes copian al bajo", v: 1, t: "Rock · los acordes copian los golpes del bajo", w: "Lo mismo que B sobre el rock: los dos con el bombo." },
    { id: "F", p: "POP", d: "Disco", fill: 1, mel: { semilla: 3 }, fa: L3, fb: { ...L3, uni: "bar4" }, ta: "Nivel 3 de hoy", tb: "Unísono solo en el compás 4", v: 1, t: "Disco · unísono solo en el último compás de la frase", w: "Tres compases repartidos como hoy y, <b>en el compás 4 y en el 8, todos los golpes juntos</b>: el unísono como remate de la frase, no como estado permanente." },
    { id: "G", p: "MIN", d: "Funk", fill: 1, mel: { semilla: 11 }, fa: L2, fb: L3, ta: "Nivel 2", tb: "Nivel 3 de hoy", ref: 1, t: "Funk · referencia: el peldaño 2 → 3 de hoy", w: "Para recordar el punto de partida: lo que hoy separa el nivel 2 del 3 es el golpe de entrada y cierre del fill y los platos. Es el «no se nota mucho» del 2-dic." },
  ] },
  { id: "R4-2 · El fill en el turno", title: "Qué hace la batería cuando el bajo contesta", intro: "La voz canta los compases 1–2 y calla en los 3–4, donde <b>el bajo contesta</b> (franja verde). Hoy la batería compone antes y no sabe del turno: mete su fill en la segunda mitad del compás 4, <b>encima de la respuesta</b>. <b>A</b> es siempre eso. <b>B</b> prueba qué haría una batería que supiera que el bajo está hablando.", cases: [
    { id: "H", p: "POP", d: "Rock", mel: { semilla: 7 }, la: TURNS, lb: TURNS, aa: ARCH, ab: ARCH, da: STD, db: { fill: "none" }, ta: "Fill encima de la respuesta", tb: "Sin fill en el turno", v: 1, t: "Rock · la batería deja hueco: no hace fill en el turno", w: "La batería sigue con su patrón y deja que <b>el bajo termine su frase solo</b>. Lo más sencillo. ¿Se echa de menos el fill?" },
    { id: "I", p: "POP", d: "Rock", mel: { semilla: 7 }, la: TURNS, lb: TURNS, aa: ARCH, ab: ARCH, da: STD, db: { fill: "thin" }, ta: "Fill encima de la respuesta", tb: "La batería adelgaza", v: 1, t: "Rock · la batería adelgaza durante la respuesta", w: "En los compases 3–4 la batería se queda en <b>charles y bombo en el 1</b>: baja para que el bajo se oiga, y vuelve entera con la voz." },
    { id: "J", p: "POP", d: "Rock", mel: { semilla: 7 }, la: TURNS, lb: TURNS, aa: ARCH, ab: ARCH, da: STD, db: { fill: "close" }, ta: "Fill encima de la respuesta", tb: "El fill cierra con el bajo", v: 1, t: "Rock · el fill toca el ritmo del bajo y cierran juntos", w: "El fill deja de ser semicorcheas fijas: la caja <b>golpea donde el bajo pone sus últimas notas</b>, en crescendo, y los dos caen juntos en el 1 con el crash. Pide que la batería componga después del bajo, o un pase previo." },
    { id: "K", p: "POP", d: "Rock", mel: { semilla: 7 }, la: TURNS, lb: TURNS, aa: ARCH, ab: ARCH, da: STD, db: { fill: "bar2" }, ta: "Fill encima de la respuesta", tb: "El fill da la entrada al bajo", v: 1, t: "Rock · el fill se muda al final del turno de la voz", w: "El fill pasa al <b>compás 2</b>: cierra la frase de la voz y <b>le da la entrada al bajo</b>. En el compás 4 no hay fill." },
    { id: "L", p: "POP", d: "Rock", mel: { semilla: 7 }, la: TURNS, lb: TURNS, aa: ARCH, ab: { phrase: "arch", fill: "rest" }, da: STD, db: { fill: "short" }, ta: "Fill encima de la respuesta", tb: "Fill corto, tras el bajo", v: 1, t: "Rock · relevo: el bajo acaba y la batería remata en el último tiempo", w: "El fill dura <b>un solo tiempo</b> (el 4 del compás 4) y el bajo calla ahí: voz, bajo y batería se pasan el turno sin pisarse." },
    { id: "M", p: "MIN", d: "Funk", mel: { semilla: 11, densidad: .7, sincopa: .6 }, la: TURNS, lb: TURNS, aa: ECHO, ab: ECHO, da: STD, db: { fill: "close" }, ta: "Fill encima del eco", tb: "El fill cierra con el eco", v: 1, t: "Funk · con eco: el fill cierra con el ritmo que cantó la voz", w: "Como J, pero el bajo contesta con el <b>eco</b> de una voz ocupada. La batería termina tocando el ritmo de la voz: los tres han dicho la misma frase." },
  ] },
  { id: "R4-3 · El eco condicionado", title: "Cuándo vale la pena el eco", intro: "El eco copia el <b>ritmo</b> de la voz y sube o baja un peldaño cuando la voz sube o baja. Con una melodía que casi no se mueve, el bajo tampoco se mueve: tu ✗ del 2-dic («siento que baja, porque la melodía es plana»). Aquí van seis melodías, <b>de la más plana a la más variada</b>. En todas, <b>A</b> es el arco (lo que tocaría el bajo sin eco) y <b>B</b> es el eco. ✓ = el eco sube respecto al arco. ✗ = el eco baja. Donde tus ✗ pasen a ✓ está el umbral. Cada caso dice cuántas alturas distintas tiene la voz y cada cuántas notas cambia.", cases: [
    { id: "N", p: "POP", d: "Rock", melNotes: MONO8, la: TURNS, lb: TURNS, aa: ARCH, ab: ECHO, ta: "Arco", tb: "Eco", ref: 1, t: "Referencia · una sola nota en corcheas", w: "El extremo: la voz repite una nota en corcheas. El eco no tiene ni ritmo ni contorno que copiar." },
    { id: "O", p: "POP", d: "Rock", melNotes: MONOSYN, la: TURNS, lb: TURNS, aa: ARCH, ab: ECHO, ta: "Arco", tb: "Eco", ref: 1, t: "Referencia · una sola nota, con síncopa", w: "La misma nota, pero con un ritmo con carácter. <b>¿Basta el ritmo para que el eco valga?</b> Si aquí es ✓, la medida de variedad tiene que mirar también el ritmo." },
    { id: "P", p: "MIN", d: "Funk", carta: "Grito", la: TURNS, lb: TURNS, aa: ARCH, ab: ECHO, ta: "Arco", tb: "Eco", t: "Grito (carta real) · funk · el caso del ✗", w: "La carta de la escalera 6. El Grito tiene cuatro alturas, pero <b>repite nota dos de cada tres veces</b>." },
    { id: "Q", p: "MIN", d: "Rock", bpm: 84, carta: "Balada", la: TURNS, lb: TURNS, aa: ARCH, ab: ECHO, ta: "Arco", tb: "Eco", t: "Balada (carta real) · pocas notas, largas, que se mueven", w: "Pocas notas y lentas, pero casi cada nota cambia de altura." },
    { id: "R", p: "POP", d: "Funk", carta: "Blues", la: TURNS, lb: TURNS, aa: ARCH, ab: ECHO, ta: "Arco", tb: "Eco", t: "Blues (carta real) · la que te gustó", w: "La carta del «sí, funciona como peldaño» (escalera 3): diez alturas y cambia casi siempre." },
    { id: "S", p: "POP", d: "Disco", carta: "Showtime", la: TURNS, lb: TURNS, aa: ARCH, ab: ECHO, ta: "Arco", tb: "Eco", t: "Showtime (carta real) · muchas notas, todas distintas", w: "El otro extremo: voz muy ocupada y muy variada. ¿El eco conversa o se enreda? (tu nota de la escalera 12)." },
    { id: "T", p: "MIN", d: "Funk", carta: "Grito", la: TURNS, lb: TURNS, aa: ECHO, ab: { phrase: "echo", contour: "arch" }, ta: "Eco de hoy", tb: "Eco con contorno propio", v: 1, t: "Grito · variante: el ritmo de la voz con las notas del arco", w: "Otra salida para la melodía plana: en vez de quitar el eco, el bajo conserva <b>el ritmo de la voz</b> y pone <b>su propio dibujo</b> (fundamental, 3.ª, 5.ª, octava y vuelta). Sigue siendo eco, pero no hereda lo plano." },
  ] },
  { id: "R4-4 · Tempo lento", title: "El silencio del fill cuando la canción va despacio", intro: "Tu nota de la Balada (escalera 9): «así de lento es mejor no callar para los fills, o se siente mucho el silencio». El fill dura dos tiempos: a 66 BPM son 1,8 segundos de bajo callado; a 120, uno. <b>A</b> siempre calla en el fill. <b>B</b> prueba una salida. Los tres primeros casos comparan salidas a 66 BPM; los tres últimos buscan <b>a partir de qué tempo</b> deja de molestar el silencio. El selector de BPM de la barra fuerza otro tempo en todos los casos.", cases: [
    { id: "U", p: "POP", d: "Rock", bpm: 66, carta: "Balada", la: TURNS, lb: TURNS, aa: { phrase: "arch", fill: "rest" }, ab: { phrase: "arch", fill: "play" }, da: STD, db: STD, ta: "Calla en el fill", tb: "Sigue tocando", t: "66 BPM · el bajo no calla en el fill", w: "Lo que pediste: en lento, la respuesta sigue entera por debajo del fill." },
    { id: "V", p: "POP", d: "Rock", bpm: 66, carta: "Balada", la: TURNS, lb: TURNS, aa: { phrase: "arch", fill: "rest" }, ab: { phrase: "arch", fill: "pedal" }, da: STD, db: STD, ta: "Calla en el fill", tb: "Nota fija en el fill", t: "66 BPM · una nota fija bajo el fill", w: "El bajo deja su frase y sostiene la fundamental: hay suelo, pero no compite con la batería (tu ✓ de V7x, caso P)." },
    { id: "W", p: "POP", d: "Rock", bpm: 66, carta: "Balada", la: TURNS, lb: TURNS, aa: { phrase: "arch", fill: "rest" }, ab: { phrase: "arch", fill: "rest", restFrom: 1 }, da: STD, db: STD, ta: "Calla en el fill", tb: "Calla solo el último tiempo", v: 1, t: "66 BPM · callar solo la segunda mitad del fill", w: "El bajo toca un tiempo más y calla solo el último: el silencio dura la mitad (0,9 s)." },
    { id: "X", p: "POP", d: "Rock", bpm: 84, carta: "Balada", la: TURNS, lb: TURNS, aa: { phrase: "arch", fill: "rest" }, ab: { phrase: "arch", fill: "play" }, da: STD, db: STD, ta: "Calla en el fill", tb: "Sigue tocando", t: "84 BPM · calla o sigue (el tempo de la Balada)", w: "El mismo par que U, a 84. Silencio de 1,4 s." },
    { id: "Y", p: "POP", d: "Rock", bpm: 100, carta: "Balada", la: TURNS, lb: TURNS, aa: { phrase: "arch", fill: "rest" }, ab: { phrase: "arch", fill: "play" }, da: STD, db: STD, ta: "Calla en el fill", tb: "Sigue tocando", t: "100 BPM · calla o sigue", w: "A 100. Silencio de 1,2 s. ¿Aquí ya prefieres que calle?" },
    { id: "Z", p: "POP", d: "Rock", bpm: 120, carta: "Balada", la: TURNS, lb: TURNS, aa: { phrase: "arch", fill: "rest" }, ab: { phrase: "arch", fill: "play" }, da: STD, db: STD, ta: "Calla en el fill", tb: "Sigue tocando", t: "120 BPM · calla o sigue", w: "A 120, el tempo donde callar te gustó (V7x, caso I). Silencio de 1 s. Si aquí gana A y en U gana B, el umbral está entre medias." },
  ] },
];
const CASES = GROUPS.flatMap(g => g.cases);
const ALLCASES = CASES;
let MELSRC = null;
const CARTA_IDS = ["Balada", "Blues", "Grito", "RiseUp", "Showtime"];

// ---- batería con fills que saben (o no) del turno. dopt.fill:
//   "none"  sin fill                       "std"   2.ª mitad de los compases 4 y 8 (como V7x / WH-1d)
//   "bar2"  2.ª mitad de los compases 2 y 6  "short" solo el último tiempo de los compases 4 y 8
//   "thin"  sin fill; en los compases 3–4 y 7–8 solo charles y el bombo del 1
//   "close" como std, pero la caja golpea en los ataques del bajo dentro de la ventana (2.ª pasada)
function tileDrumsR4(dname, len, dopt, bass) {
  const pat = PATTERNS[PAT[dname]], pl = pat.bars * BPB, out = [], fills = [];
  for (let r = 0; r * pl < len - EPS; r++) pat.hits.forEach(h => { const b = h.b + r * pl; if (b < len - EPS) out.push({ i: h.i, b, v: h.v }); });
  const mode = (dopt && dopt.fill) || "none";
  const crash = e => { const c = e < len - EPS ? e : 0; if (!out.some(x => x.i === "C" && Math.abs(x.b - c) < EPS)) out.push({ i: "C", b: c, v: 112 }); };
  const wipe = (s, e, keepK) => { for (let k = out.length - 1; k >= 0; k--) { const x = out[k]; if (x.b >= s - EPS && x.b < e - EPS && !(keepK && x.i === "K")) out.splice(k, 1); } };
  if (mode === "thin") {
    for (let bar = 2; bar * BPB < len; bar += 4) {
      const s = bar * BPB, e = Math.min(len, s + 2 * BPB);
      for (let k = out.length - 1; k >= 0; k--) { const x = out[k]; if (x.b < s - EPS || x.b >= e - EPS) continue;
        const keep = x.i === "H" || x.i === "P" || (x.i === "K" && Math.abs(x.b % BPB) < EPS); if (!keep) out.splice(k, 1); else if (x.i !== "K") x.v = Math.round(x.v * .8); }
    }
  } else if (mode !== "none") {
    const first = mode === "bar2" ? 1 : 3, off = mode === "short" ? 3 : 2;
    for (let bar = first; bar * BPB < len; bar += 4) {
      const s = bar * BPB + off, e = (bar + 1) * BPB;
      wipe(s, e, true);
      const ons = mode === "close" && bass ? [...new Set(bass.filter(n => !n.dead && n.s >= s - EPS && n.s < e - EPS).map(n => Math.round(n.s * 1e4) / 1e4))].sort((a, b) => a - b) : null;
      if (ons && ons.length >= 2) ons.forEach((b, j) => out.push({ i: "S", b, v: Math.round(78 + 40 * j / (ons.length - 1)), fill: true }));
      else { const n = Math.round((e - s) * 4); for (let j = 0; j < n; j++) out.push({ i: "S", b: s + j * .25, v: Math.round(60 + 50 * j / Math.max(1, n - 1)), fill: true }); }
      crash(e); fills.push({ s, e });
    }
  }
  return { hits: out.sort((a, b) => a.b - b.b), fills };
}

// ---- seguimiento de acentos: port de AccentFollowPlanner.PlanEvent para notas tenidas (Attacks).
// notes: [{ s, d, v, ... }]; S: { lanes, max, stab, avoid, entry, close, thr, only }.
//   only = lista de tiempos: el prototipo del unísono; se golpea exactamente ahí (sin tope ni carril).
// Devuelve { notes, hits } con hits = los instantes de los golpes nuevos (lo que el motor «reclama»).
const AF = { thr: .6, minGap: .25, rearticulate: .9, boost: 16, cut: 8, floor: 50 };
function accentFollow(notesIn, drums, fills, allAcc, S, claimed) {
  const notes = notesIn.map(n => Object.assign({}, n));
  if (!S) return { notes, hits: [] };
  const has = (L, b) => (L || []).some(x => Math.abs(x - b) <= 1e-4);
  const thr = S.thr || AF.thr;
  let acc, forced = [];
  if (S.only) { acc = S.only.map(b => ({ b, w: 1, fill: false })); forced = S.only.slice(); }
  else {
    acc = accents(drums.filter(h => S.lanes.includes(h.i)), fills);          // FilterByLanes
    for (const f of fills) {                                                  // FillEdges sobre lo publicado
      const inF = allAcc.filter(a => a.b >= f.s - EPS && a.b < f.e - EPS);
      if (!inF.length) continue;
      if (S.entry) forced.push(inF[0].b);
      if (S.close) forced.push(inF[inF.length - 1].b);
    }
  }
  const strong = acc.filter(a => a.w >= thr - EPS || has(forced, a.b)).sort((x, y) => x.b - y.b);
  // en el unísono, las notas propias siguen midiéndose contra los acentos del carril de la pista
  const own = S.only && S.lanes ? accents(drums.filter(h => S.lanes.includes(h.i)), fills).filter(a => a.w >= thr - EPS) : [];
  const onStrong = b => strong.concat(own).some(a => Math.abs(a.b - b) <= 1e-4);
  const cands = [];
  for (const a of strong) {
    const f = has(forced, a.b);
    if (!f && a.fill) continue;                                               // fillMode = Gap
    if (!f && S.avoid && has(claimed, a.b)) continue;                         // avoidClaimedAccents
    notes.forEach((n, i) => {
      const end = n.s + n.d;
      if (n.dead) return;
      if (a.b < n.s + AF.minGap - 1e-4 || a.b > end - AF.minGap + 1e-4) return;
      cands.push({ i, b: a.b, w: a.w, f });
    });
  }
  cands.sort((x, y) => (y.f - x.f) || (y.w - x.w) || (x.b - y.b));
  const perBar = {}, instants = [], chosen = [];
  for (const c of cands) {
    if (has(instants, c.b)) { chosen.push(c); continue; }
    const bar = Math.floor(c.b / BPB + 1e-9), used = perBar[bar] || 0;
    if (!c.f) {
      if (used >= S.max) continue;
      if (instants.some(t => Math.abs(t - c.b) < AF.minGap - 1e-4)) continue;
      perBar[bar] = used + 1;
    }
    instants.push(c.b); chosen.push(c);
  }
  const out = [];
  notes.forEach((n, i) => {
    const on = onStrong(n.s);
    const v0 = on ? Math.min(127, n.v + AF.boost) : Math.max(n.v - AF.cut, Math.min(n.v, AF.floor));
    const cuts = [...new Set(chosen.filter(c => c.i === i).map(c => c.b))].sort((a, b) => a - b);
    if (!cuts.length) { out.push(Object.assign(n, { v: v0 })); return; }
    const starts = [n.s, ...cuts], end = n.s + n.d;
    starts.forEach((ps, k) => {
      const pe = k + 1 < starts.length ? starts[k + 1] : end;
      let d = k + 1 < starts.length ? (pe - ps) * AF.rearticulate : pe - ps;
      if (k > 0 && S.stab > 0) d = Math.min(d, S.stab);
      out.push(Object.assign({}, n, { s: ps, d, v: k === 0 ? v0 : Math.min(127, n.v + AF.boost), af: k > 0, push: k === 0 && n.push }));
    });
  });
  return { notes: out.sort((a, b) => a.s - b.s), hits: instants.slice().sort((a, b) => a - b) };
}

// ---- acordes y bajo con el nivel (y, en B, el prototipo del unísono)
function followBand(F, chords0, bass0, drums, fills, acc) {
  if (!F) return { chords: chords0, bass: bass0, chHits: [], bsHits: [] };
  const run = (notes, S, claimed) => accentFollow(notes, drums, fills, acc, S, claimed);
  const union = (a, b) => [...new Set(a.concat(b).map(x => Math.round(x * 1e4) / 1e4))].sort((x, y) => x - y);
  let C = run(chords0, F.ch, []), B;                                 // el motor: acordes primero, el bajo evita lo reclamado
  if (F.uni === "bassCopies") B = run(bass0, { only: C.hits, stab: 0, lanes: F.bs.lanes }, []);
  else if (F.uni === "chordsCopy") {
    B = run(bass0, Object.assign({}, F.bs, { avoid: false }), []);
    C = run(chords0, { only: B.hits, stab: F.ch.stab, lanes: F.ch.lanes }, []);
  } else if (F.uni === "sum") {
    const own = run(bass0, F.bs, C.hits);
    B = run(bass0, { only: union(own.hits, C.hits), stab: 0, lanes: F.bs.lanes }, []);
  } else if (F.uni === "bar4") {
    const own = run(bass0, F.bs, C.hits);
    const last = b => Math.floor(b / BPB + 1e-9) % 4 === 3;
    const all = union(own.hits, C.hits).filter(last);
    B = run(bass0, { only: union(own.hits, all), stab: 0, lanes: F.bs.lanes }, []);
    C = run(chords0, { only: union(C.hits, all), stab: F.ch.stab, lanes: F.ch.lanes }, []);
  } else B = run(bass0, F.bs, C.hits);
  return { chords: C.notes, bass: B.notes, chHits: C.hits, bsHits: B.hits };
}

// ---- eco con contorno propio: el ritmo del eco y las notas del arco (fundamental, 3.ª, 5.ª, 8.ª y vuelta)
function echoArch(bass, chords) {
  const chordAt = b => { let c = chords[0]; for (const x of chords) if (x.start <= b + EPS) c = x; return c; };
  const ans = bass.filter(n => n.ans && !n.pedal);
  let j = 0, prevBar = -1;
  ans.forEach((n, i) => {
    const bar = Math.floor(n.s / BPB + 1e-9); if (bar !== prevBar) { j = 0; prevBar = bar; }
    const c = chordAt(n.s), L = [0, c.third, c.fifth, 12, c.fifth, c.third, 0, -5];
    const lastOfWin = i === ans.length - 1 || ans[i + 1].s - n.s > BPB;
    n.m = c.root + (lastOfWin ? 0 : L[j % L.length]); j++;
  });
  return bass;
}

// ---- medida de variedad de la llamada (los compases que canta la voz): candidatas para R4-3
function variety(mel) {
  const ps = mel.map(n => n.m); if (!ps.length) return { n: 0, pitches: 0, range: 0, change: 0, rhythm: 0 };
  let mv = 0; for (let i = 1; i < ps.length; i++) if (ps[i] !== ps[i - 1]) mv++;
  const iois = []; for (let i = 1; i < mel.length; i++) { const d = Math.round((mel[i].s - mel[i - 1].s) * 4) / 4; if (d < BPB) iois.push(d); }
  return { n: ps.length, pitches: new Set(ps).size, range: Math.max(...ps) - Math.min(...ps), change: ps.length > 1 ? mv / (ps.length - 1) : 0, rhythm: new Set(iois).size };
}

function melodyR4(cs) { return cs.melNotes ? cs.melNotes() : melody(cs); }

function compute(cs, mode) {
  const on = mode === "on", pr = PROG[cs.p];
  const R = hrRender(pr.ch, { bpb: BPB, fig: "Block", plan: cs.hr || null, bassFollow: true, nNotes: k => pr.V[k].length });
  const dopt = (on ? cs.db : cs.da) || { fill: cs.fill ? "std" : "none" };
  const lo = on ? cs.lb : cs.la, ao = on ? cs.ab : cs.aa, F = on ? cs.fb : cs.fa;
  let T = tileDrumsR4(cs.d, R.len, dopt, null);
  let acc = accents(T.hits, T.fills);
  const mel0 = melodyR4(cs);
  const bass00 = baseBass(cs, R, pr);
  const fb = followBand(F, R.chords, bass00, T.hits, T.fills, acc);
  const band = { acc, fills: T.fills, plan: R.plan, claims: fb.chHits, pcsAt: pcsAtFn(R, pr), bpb: BPB };
  const mel = lo ? listen(mel0, band, lo) : mel0.map(n => Object.assign({}, n));
  let bass = fb.bass;
  if (ao) {
    const fills = ao.restFrom ? T.fills.map(f => ({ s: Math.min(f.e, f.s + ao.restFrom), e: f.e })) : T.fills;
    const actx = answerCtx(cs, R, pr, { fills }, T.hits, acc, mel, ao);
    bass = bassAnswer(bass, actx, ao);
    if (ao.contour === "arch") bass = echoArch(bass, actx.chords);
  }
  if (dopt.fill === "close") { T = tileDrumsR4(cs.d, R.len, dopt, bass); acc = accents(T.hits, T.fills); }
  return { R, drums: T.hits, acc, fills: T.fills, chords: fb.chords, bass, bass0: bass00, mel, mel0, claims: fb.chHits, chHits: fb.chHits, bsHits: fb.bsHits, len: R.len, plan: R.plan, vary: variety(mel) };
}

// ---- la línea de datos de cada caso (la usa la página)
function r4Stat(cs, bpm) {
  const a = compute(cs, "off"), b = compute(cs, "on"), out = [];
  out.push(`<span>${PAT[cs.d]} · <b>${bpm}</b> BPM</span><span>${PROG[cs.p].n}</span>`);
  const both = c => c.chHits.filter(x => c.bsHits.some(y => Math.abs(x - y) < 1e-4)).length;
  if (cs.fa || cs.fb) out.push(`<span>golpes nuevos · A: acordes <b>${a.chHits.length}</b>, bajo <b>${a.bsHits.length}</b>, juntos <b>${both(a)}</b></span><span>B: acordes <b>${b.chHits.length}</b>, bajo <b>${b.bsHits.length}</b>, juntos <b>${both(b)}</b></span>`);
  if (cs.da || cs.db) { const f = b.fills.concat(a.fills)[0]; if (f) out.push(`<span>fill de <b>${((f.e - f.s) * 60 / bpm).toFixed(1)} s</b></span>`); }
  if (cs.la && cs.la.turns) { const v = b.vary; out.push(`<span>voz: <b>${v.n}</b> notas, <b>${v.pitches}</b> alturas, rango de <b>${v.range}</b> semitonos, cambia de nota <b>${Math.round(v.change * 100)} %</b> de las veces, <b>${v.rhythm}</b> duraciones distintas</span>`); }
  const ans = c => c.bass.filter(n => n.ans).length;
  if (cs.aa || cs.ab) out.push(`<span>respuesta del bajo: <b>${ans(a)}</b> notas en A, <b>${ans(b)}</b> en B</span>`);
  return out.join("");
}
if (typeof module !== "undefined") module.exports = { GROUPS, CASES, ALLCASES, PROG, PAT, compute, r4Stat };
