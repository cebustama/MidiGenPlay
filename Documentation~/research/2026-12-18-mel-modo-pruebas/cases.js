// Casos A–V. a / b = opciones de modoColor (null = la melodía de hoy).
const P0 = { sube: 2, baja: 1, rango: 1.3, direccion: "arco", alTope: "rebota", ritmo: "celdas", densidad: .55, sincopa: .15, silencios: .05, swing: 0,
  variacion: .1, postSalto: true, acordeFuerte: true, cadencia: true, repetir: .05, crescendo: .5, firma: true, frase: 4, periodo: 8, pedal: "tonica", compases: 8 };
const VAMP = [0, 0, 0, 0, 0, 0, 0, 0];
const REAL = { "Dórico": [0, 0, 3, 3, 0, 0, 1, 3], "Frigio": [0, 0, 1, 1, 3, 2, 1, 1], "Lidio": [0, 0, 1, 1, 6, 6, 1, 1], "Mixolidio": [0, 0, 6, 3, 4, 3, 6, 6] };
const BASE_M = {
  "Frigio":    { figura: "Zig-zag", semilla: 11, tonica: 64 },
  "Dórico":    { figura: "Paseo", semilla: 7, tonica: 62, sube: 1 },
  "Lidio":     { figura: "Ola", semilla: 5, tonica: 65 },
  "Mixolidio": { figura: "Secuencia", semilla: 3, tonica: 67, sube: 1 },
};
const LEAN = { how: "lean", every: 2 }, RES = { how: "resolve", every: 2 }, CLO = { how: "close" }, BOTH = { how: "both", every: 2 };
const GROUPS = [
  { t: "Cómo se destaca", q: "MODO-1. La banda solo toca el acorde de tónica: el modo lo tiene que contar la voz. En cada modo, la misma melodía de hoy frente a tres formas de apoyarla. ¿Cuál te gusta más en cada uno?", cs: [] },
  { t: "Cuánto", q: "MODO-2. La misma apoyatura, una vez cada dos compases o en cada compás. ¿Cuándo empieza a cansar?", cs: [
    { m: "Dórico", s: 1, a: RES, b: { how: "resolve", every: 1 }, ta: "Cada 2 compases", tb: "Cada compás", w: "Dórico: más apariciones de la 6.ª mayor. ¿Más claro o insistente?" },
    { m: "Frigio", s: 2, a: RES, b: { how: "resolve", every: 1 }, ta: "Cada 2 compases", tb: "Cada compás", w: "Frigio: el ♭2 pesa más que las otras notas. ¿Cuánto aguanta?" } ] },
  { t: "Nota larga", q: "MODO-3. El mismo apoyo, corto o sostenido sobre la nota siguiente.", cs: [
    { m: "Lidio", s: 0, a: LEAN, b: { how: "lean", every: 2, hold: true }, ta: "Corta", tb: "Sostenida", w: "Lidio: la ♯4 se queda flotando en vez de pasar." },
    { m: "Mixolidio", s: 0, a: LEAN, b: { how: "lean", every: 2, hold: true }, ta: "Corta", tb: "Sostenida", w: "Mixolidio: la ♭7 sostenida sobre el acorde mayor. ¿Suena a rock o a blues?" } ] },
  { t: "Juntas, en escalera", q: "MODO-4. Apoyatura y cierre a la vez, en la figura que oíste en la batería de modos: Ziggy sube y baja la escala.", cs: [
    { m: "Dórico", s: 3, fig: { figura: "Escalera", sube: 1, rango: 1.5 }, b: BOTH, w: "Dórico en escalera. ¿Ya no se confunde con un menor normal?" },
    { m: "Frigio", s: 4, fig: { figura: "Escalera", sube: 1, rango: 1.5 }, b: BOTH, w: "Frigio en escalera: el caso de tu nota, «la melodía por sí sola tendría que asegurarse de destacarlo»." } ] },
  { t: "Sin acordes, y con los de verdad", q: "MODO-5. Los dos extremos: solo voz y bajo en la tónica, y la progresión modal del juego, con su acorde característico.", cs: [
    { m: "Lidio", s: 3, solo: true, b: BOTH, w: "Solo voz, bajo y batería. ¿Se reconoce el lidio sin ningún acorde?" },
    { m: "Mixolidio", s: 3, solo: true, b: BOTH, w: "Solo voz, bajo y batería. ¿Se reconoce el mixolidio?" },
    { m: "Dórico", s: 5, real: true, b: BOTH, w: "Con im7 – IV – im7 – iim7 – IV (Prog_Modal_Dorico_Vamp). ¿Suma o sobra cuando los acordes ya lo cuentan?" },
    { m: "Frigio", s: 5, real: true, b: BOTH, w: "Con im7 – ♭II – iv – ♭III – ♭II (Prog_Modal_Frigio_Descenso). ¿Suma o sobra?" } ] },
];
for (const m of ["Frigio", "Dórico", "Lidio", "Mixolidio"]) {
  const n = MODO[m].name;
  GROUPS[0].cs.push(
    { m, s: 0, b: LEAN, tb: "Apoyo", w: `La ${n} cae en un tiempo fuerte cada dos compases y la línea sigue como iba.` },
    { m, s: 0, b: RES, tb: "Apoyatura", w: `La ${n} cae en un tiempo fuerte y la nota siguiente resuelve al lado, en una nota del acorde.` },
    { m, s: 0, b: CLO, tb: "Cierre", w: `La ${n} solo aparece al cerrar cada frase, justo antes de la nota final.` });
}
let ci = 0;
for (const g of GROUPS) for (const c of g.cs) {
  c.id = String.fromCharCode(65 + ci++); c.a = c.a || null; c.ta = c.ta || "Hoy"; c.tb = c.tb || "Apoyatura y cierre";
  c.t = `${c.m} · ${c.ta.toLowerCase()} o ${c.tb.toLowerCase()}`;
  c.prog = c.real ? REAL[c.m] : VAMP;
}
const CASES = GROUPS.flatMap(g => g.cs);
function melodia(c, o) {
  const p = Object.assign({}, P0, BASE_M[c.m], c.fig, { escala: c.m, progresion: "modo-" + c.id });
  p.semilla += c.s; p.tonica += (c.s * 2) % 5; MC.PROGRESIONES[p.progresion] = c.prog;
  const ns = MC.componer(p).notas;
  return { notas: o ? modoColor(ns, c.m, c.prog, o) : modoHoy(ns, c.m), tonica: p.tonica };
}
// en la melodía de hoy, las veces que la nota del modo ya cae en tiempo fuerte
function modoHoy(ns, m) { return ns.map(n => Object.assign({}, n, { color: !n.firma && ((n.grado % 7) + 7) % 7 === MODO[m].deg && Math.abs(n.beat % 2) < 1e-6 })); }
