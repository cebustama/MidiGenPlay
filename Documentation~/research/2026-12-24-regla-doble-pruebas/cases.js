// REGLA-VOZ-1 · al doble de velocidad, niveles de la segunda voz y ensayo en la nave.
// Una figura recorre la escala dando siempre el mismo salto (en grados); el ritmo es 3-3-4-3-3.
const IV = { M: [0, 4, 7], m: [0, 3, 7], "5": [0, 7], c: [0, 5, 10] }, MAY = [0, 2, 4, 5, 7, 9, 11], RIT = [.75, .75, 1, .75, .75];
const gr = g => 12 * Math.floor(g / 7) + MAY[((g % 7) + 7) % 7], SIL = ["da", "di", "du", "ba", "wi"];
const suelo = [[0, "5", 16], [9, "m", 16]], par = [[0, "M", 4], [2, "m", 4]], ida = [...par, ...par, [5, "M", 4], [0, "M", 4], [0, "M", 4], [7, "M", 1], [0, "M", 3]];
// notas = [[grado, tiempos]]; la sílaba va con la posición en la figura
const regla = (salto, n, rit = RIT, d0 = 0) => Array.from({ length: n }, (_, i) => [(d0 + i * salto) % 7, rit[i % rit.length]]);
const pon = (L, t0 = 0, f = gr, sil) => { let t = t0; const out = L.map(([g, d], i) => { const n = { t, d: d * (d >= 1.5 ? .92 : .9), m: g === null ? null : f(g), sil: sil || SIL[i % 5] }; t += d; return n }).filter(n => n.m !== null); out.fin = t; return out };
const vel = (L, k) => L.map(([g, d]) => [g, d / k]);   // la misma figura, k veces más rápida
// frase de cuatro compases: tres de regla y uno para parar en una nota del acorde y respirar
const frases = (salto, n) => Array.from({ length: n }, (_, f) => [...regla(salto, 15), [f % 2 ? 0 : 4, 2.5], [null, 1.5]]).flat();
const ejer = [0, 1, 2, 3].flatMap(k => [[null, 1], [k, 1], [k + 5, 1], [k + 10, 1], [k + 5, 1], [k, 2.5], [null, .5]]);
const T3 = regla(2, 40), RAPIDA = { scoop: 0, pitchLead: .03 }, une = (...P) => P.flat();
const compases = (a, b, mas = 0) => T3.slice(a * 5, b * 5).map(([g, d]) => [g + mas, d]), recto = Array.from({ length: 8 }, (_, i) => [(i * 2) % 7, 1]), cinco = Array.from({ length: 11 }, (_, i) => [[4, 5, 7, 8, 9][i % 5], .75]);
const ensayo = { ch: [0, 1, 2, 3].map(k => [k, "c", 8]), v1: pon(ejer, 0, g => g, "ma"), seco: 1 };
const GROUPS = [
  { t: "¿Ziggy se la puede?", q: "Medido con su motor: al doble y al triple llega a tono a todas las notas. Al cuádruple, solo si entra directo, sin resbalar desde abajo. Falta saber si gusta.", cs: [
    { t: "Terceras, al doble", k: -2, bpm: 105, ta: "Como la oíste", tb: "Al doble", a: { ch: suelo, v1: pon(T3) }, b: { ch: suelo, v1: pon(vel(regla(2, 80), 2)) }, w: "Lo que pediste. En B caben 80 notas donde antes había 40, así que la secuencia también da el doble de vueltas.", c: "La misma carta de Ziggy, un nivel más arriba." },
    { t: "Las cuartas que respiran, al doble", k: -2, bpm: 105, ta: "Como la oíste", tb: "Al doble", a: { ch: suelo, v1: pon(frases(3, 2)) }, b: { ch: suelo, v1: pon(vel(frases(3, 4), 2)) }, w: "La frase dura la mitad y las pausas llegan cada dos compases. ¿Sigue respirando?", c: "La misma carta de Ziggy, un nivel más arriba." },
    { t: "El límite", k: -2, bpm: 105, ta: "Al triple", tb: "Al cuádruple", voz: RAPIDA, a: { ch: suelo, v1: pon(vel(regla(2, 120), 3)) }, b: { ch: suelo, v1: pon(vel(regla(2, 160), 4)) }, w: "Más de seis y más de ocho notas por segundo. ¿Virtuoso, gracioso o ruido?", c: "Un Finisher de Ziggy: una vez y se agota." } ] },
  { t: "Dos voces, un paso más", q: "El canon era lo mejor que habías escuchado. Aquí respira y corre, y al final Ziggy sube de nivel.", cs: [
    { t: "Un canon que respira", k: -3, bpm: 105, ta: "El canon que te gustó", tb: "Con pausas", a: { ch: suelo, v1: pon(T3), v2: pon(regla(2, 35), 4) }, b: { ch: suelo, v1: pon(frases(2, 2)), v2: pon(frases(2, 2), 4) }, w: "En B, cuando la primera voz se para, la segunda termina la frase en ese hueco.", c: "Ziggy juega «canto matemático» y, un loop después, Doble Armonía: al caer sobre una regla, hace canon." },
    { t: "El canon, al doble", k: -3, bpm: 105, ta: "Canon normal", tb: "Al doble", a: { ch: suelo, v1: pon(T3), v2: pon(regla(2, 35), 4) }, b: { ch: suelo, v1: pon(vel(regla(2, 80), 2)), v2: pon(vel(regla(2, 75), 2), 2) }, w: "La segunda entra medio compás después y las dos corren. Mejor con auriculares.", c: "Las dos cartas anteriores, con Ziggy en un nivel alto." },
    { t: "Ziggy sube de nivel", k: -3, bpm: 105, ta: "Directo al máximo", tb: "Un nivel cada dos compases", a: { ch: suelo, v1: pon(une(recto, recto, recto, recto)), v2: pon(une(cinco, cinco, cinco, cinco).slice(0, 42)) }, b: { ch: suelo, v1: pon(une(compases(0, 6), recto)), v2: [...pon(compases(2, 4, 2), 8), ...pon(compases(3, 5), 16), ...pon(cinco, 24)] }, w: "Tu idea. En B se oyen los cuatro niveles seguidos: una voz, dos en paralelo, canon y tres contra cuatro.", c: "La misma pareja de cartas; el nivel de Ziggy decide qué hace la segunda voz." } ] },
  { t: "En la nave", q: "El ejercicio de voz como parte del mundo, fuera del concierto.", cs: [
    { t: "Ziggy ensaya al fondo del pasillo", k: -3, bpm: 84, ta: "A tu lado", tb: "Detrás de la puerta", a: ensayo, b: { ...ensayo, lejos: 1 }, w: "El mismo ejercicio. En B suena apagado, como si entraras en la nave y lo oyeras antes de verlo.", c: "Ninguna: sonaría en la sala de ensayo o antes del concierto." } ] },
];
const CASES = GROUPS.flatMap(g => g.cs); CASES.forEach((c, i) => { c.id = String.fromCharCode(65 + i); c.todo = 1 });
const lenOf = ch => { const x = ch[ch.length - 1]; return x.beat + x.dur };
function version(c, o) {
  let t = 0; const V = 60, ch = o.ch.map(([r, q, d]) => { const x = { r: pcOf(r + c.k), q, iv: IV[q], beat: t, dur: d }; t += d; return x }), bajo = [];
  const sube = (L, z2) => (L || []).filter(n => n.t < t - 1e-6).map(n => ({ ...n, d: Math.min(n.d, t - n.t - .05), m: n.m + V + c.k, z2 }));
  ch.forEach(x => { for (let b = 0; b < x.dur; b += 4) bajo.push({ t: x.beat + b, d: Math.min(4, x.dur - b) - .12, m: 31 + pcOf(x.r - 7), v: b ? .75 : .9 }) });
  return { ch, mel: sube(o.v1), robo: sube(o.v2, 1), bajo, pn: piano(ch), seco: o.seco, lejos: o.lejos };
}
function piano(ch) {
  let prev = [60, 64, 67];
  return ch.map(x => { const pcs = x.iv.map(v => pcOf(x.r + v)), all = [];
    for (let b = 55; b < 67; b++) if (pcs.includes(pcOf(b))) { const v = [b]; for (let m = b + 1; v.length < pcs.length; m++) if (pcs.includes(pcOf(m))) v.push(m); all.push(v) }
    const d = v => v.reduce((s, m) => s + Math.min(...prev.map(q => Math.abs(q - m))), 0) + .05 * Math.abs(v[0] - 60); all.sort((a, b) => d(a) - d(b)); return prev = all[0] });
}
