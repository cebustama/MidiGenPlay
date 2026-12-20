// Progresiones: [semitonos sobre la tónica, calidad, compases]. Las de standards salen de las fichas de Music Lab/Biblioteca/jazz;
// los colores (9, #5, #9…) van reducidos a la familia del acorde, como hace el importador. ✦ = propuesta de la IA.
const P = {
  blues3: { n: "Blues de tres acordes", modo: "jonico", c: [[0, "7", 4], [5, "7", 2], [0, "7", 2], [7, "7", 1], [5, "7", 1], [0, "7", 1], [7, "7", 1]] },
  bebop: { n: "Blues de bebop", modo: "jonico", c: [[0, "7", 1], [5, "7", 1], [0, "7", 1], [7, "m7", .5], [0, "7", .5], [5, "7", 1], [6, "dim7", 1], [0, "7", 1], [4, "m7", .5], [9, "7", .5], [2, "m7", 1], [7, "7", 1], [0, "7", .5], [9, "7", .5], [2, "m7", .5], [7, "7", .5]] },
  bebop8: { n: "Blues de bebop en 8 ✦", modo: "jonico", c: [[0, "7", 1], [7, "m7", .5], [0, "7", .5], [5, "7", 1], [6, "dim7", 1], [0, "7", .5], [9, "7", .5], [2, "m7", .5], [7, "7", .5], [0, "7", .5], [9, "7", .5], [2, "m7", .5], [7, "7", .5]] },
  menor: { n: "Blues menor", modo: "dorico", c: [[0, "m7", 4], [5, "m7", 2], [0, "m7", 2], [8, "7", 1], [7, "7", 1], [0, "m7", 2]] },
  footprints: { n: "blues menor, final de Footprints", modo: "dorico", c: [[0, "m7", 4], [5, "m7", 2], [0, "m7", 2], [6, "m7b5", .5], [5, "7", .5], [4, "7", .5], [9, "7", .5], [0, "m7", 2]] },
  oleo: { n: "Rhythm changes", modo: "jonico", c: [[0, "maj7", .5], [9, "7", .5], [2, "m7", .5], [7, "7", .5], [4, "m7", .5], [9, "7", .5], [2, "m7", .5], [7, "7", .5], [7, "m7", .5], [0, "7", .5], [5, "7", .5], [10, "7", .5], [4, "m7", .5], [9, "7", .5], [2, "m7", .5], [7, "7", .5]] },
  misty: { n: "Balada tipo Misty", modo: "jonico", c: [[0, "maj7", 1], [7, "m7", .5], [0, "7", .5], [5, "maj7", 1], [5, "m7", .5], [10, "7", .5], [0, "maj7", .5], [9, "m7", .5], [2, "m7", .5], [7, "7", .5], [4, "m7", .5], [9, "7", .5], [2, "m7", .5], [7, "7", .5]] },
  green: { n: "Balada tipo Blue in Green", modo: "dorico", c: [[5, "m6", 1], [7, "7", 1], [0, "m7", .5], [11, "7", .5], [10, "m7", .5], [3, "7", .5], [8, "maj7", 1], [7, "7", 1], [0, "m6", 1], [2, "7", 1], [7, "m7", 1], [0, "m7", 1]] },
  soul: { n: "Vamp de soul jazz ✦", modo: "jonico", c: [[0, "7", 2], [10, "7", 2], [5, "7", 2], [0, "7", 2]] },
  cantaloupe: { n: "tipo Cantaloupe", modo: "dorico", c: [[0, "m7", 2], [8, "7", 2], [9, "m7", 2], [0, "m7", 2]] },
};
const STABS = "X . . x . . X . . . x . . X . .", RIFF = "X . . x . . x . . . X . . . . . . . x . X . . x . . . . x . x .";
const GROUPS = [
  { t: "Blues de jazz", band: "swing", bpm: 132, q: "Dominantes que no resuelven. En los tres casos el piano va en cuartas de 4 notas, lo que ya aprobaste. A y C duran 12 compases: cómo entran en el juego lo decide el caso B.", cs: [
    { n: "Blues mayor", k: 5, a: { p: "blues3", v: 4 }, b: { p: "bebop", v: 4 }, ta: "Tres acordes", tb: "Bebop", tag: "motor", w: "El blues de siempre frente al de «Billie's Bounce», relleno de ii–V. ¿Cuál quieres en el juego? Si valen los dos, ✓ y lo dices en la nota." },
    { n: "Blues de bebop", k: 7, a: { p: "bebop", v: 4 }, b: { p: "bebop8", v: 4 }, ta: "12 compases", tb: "Comprimido en 8", tag: "motor", w: "Las partes del juego duran 8 compases: un blues de 12 se cortaría antes del final. B quita cuatro compases y guarda el disminuido y la vuelta. ¿Sigue sonando a blues?" },
    { n: "Blues menor", k: 0, a: { p: "menor", v: 4 }, b: { p: "footprints", v: 4 }, ta: "Final clásico", tb: "Final de «Footprints»", tag: "motor", w: "Blues menor en 4/4. Solo cambian los compases 9 y 10: ♭VI–V frente a cuatro acordes que resbalan y llegan a casa por donde no se espera." } ] },
  { t: "Rhythm changes", band: "swing", bpm: 200, q: "Bebop rápido, dos acordes por compás: la parte A de «Oleo».", cs: [
    { k: 2, a: { p: "oleo", v: 0 }, b: { p: "oleo", v: 4 }, ta: "Hoy", tb: "Cuartas", tag: "motor", w: "Con cambios tan seguidos, ¿las cuartas se entienden o se vuelven una nube?" },
    { k: 8, a: { p: "oleo", v: 4 }, b: { p: "oleo", v: 4, fig: "charleston" }, ta: "Un golpe por tiempo", tb: "Charleston", tag: "variante", w: "B toca dos golpes por compás, a contratiempo, y adelanta el acorde siguiente. Deja sitio al bajo. Pide código: hoy los patrones de pasos no hacen swing de corchea." } ] },
  { t: "Balada", band: "balada", bpm: 66, q: "Acordes largos, bajo a dos y escobillas.", cs: [
    { k: 3, a: { p: "misty", v: 0 }, b: { p: "misty", v: 4 }, ta: "Hoy", tb: "Cuartas", tag: "motor", w: "Escucha los compases 3 a 5: el IV se apaga en menor y vuelve a casa sin empujar. ¿En qué versión emociona más?" },
    { k: 2, a: { p: "green", v: 0 }, b: { p: "green", v: 4 }, ta: "Hoy", tb: "Cuartas", tag: "motor", w: "Son 10 compases y la vuelta no se nota. Dos preguntas: ¿cuartas sí o no?, ¿y te gusta tanto como para pedir partes de 10?" } ] },
  { t: "Soul jazz", band: "soul", bpm: 108, q: "Ritmo recto, sin swing, y el piano como motor.", cs: [
    { k: 5, a: { p: "soul", v: 4, fig: "pasos", steps: STABS }, b: { p: "soul", v: 4, fig: "pasos", steps: RIFF }, ta: "Patrón de un compás", tb: "Riff de dos", tag: "motor", w: "Un vamp nuevo, todo dominantes, que no sale de ningún tema. A es un patrón corto; B, un riff que pregunta y responde. ¿Cuál se te queda?" },
    { k: 7, a: { p: "cantaloupe", v: 4, des: 4, fig: "pasos", steps: RIFF }, b: { p: "cantaloupe", v: 4, des: 4, fig: "pasos", steps: RIFF, resp: true }, ta: "Sube solo el piano", tb: "Bajo y batería responden", tag: "variante", w: "Tu idea del caso K. Los acordes menores suben un grado un compás sí y otro no; en B el bajo sube con ellos y la batería marca la entrada." } ] },
];
let ci = 0;
for (const g of GROUPS) for (const c of g.cs) { c.id = String.fromCharCode(65 + ci++); c.band = g.band; c.bpm = g.bpm; c.t = `${c.n || P[c.b.p].n} · ${c.ta.toLowerCase()} o ${c.tb[0].toLowerCase() + c.tb.slice(1)}`; }
const CASES = GROUPS.flatMap(g => g.cs);
const chordsOf = (c, o) => { let t = 0; return P[o.p].c.map(([r, q, n]) => { const x = { r: mod(r + c.k), q, beat: t, dur: n * 4 }; t += n * 4; return x }) };
const lenOf = o => P[o.p].c.reduce((a, x) => a + x[2] * 4, 0);
// Tramos [{beat, dur, v, ci, up}]: un voicing por tramo.
function plan(c, o) {
  const ch = chordsOf(c, o), es = MODOS[P[o.p].modo].map(x => mod(x + c.k)), V = o.v ? cuartas(ch, es, o.v) : hoy(ch), out = [];
  ch.forEach((x, i) => {
    if (o.des && x.q === "m7" && x.dur >= 8) for (let b = 0; b < x.dur; b += o.des) { const up = (b / o.des) % 2 === 1; out.push({ beat: x.beat + b, dur: o.des, v: up ? arriba(V[i], x.r) : V[i], ci: i, up }) }
    else out.push({ beat: x.beat, dur: x.dur, v: V[i], ci: i });
  });
  return out;
}
// Golpes de piano de un lado entero: [{t, d, v, g, i}] en tiempos, con el swing ya puesto.
function golpes(c, o, p) {
  const L = lenOf(o), seg = z => p.findIndex(x => z >= x.beat - 1e-9 && z < x.beat + x.dur - 1e-9), out = [];
  const put = (t, d, at, g) => { const i = seg(at % L); out.push({ t, d, v: p[i].v, g, i }) };
  if (c.band === "balada") p.forEach((h, i) => out.push({ t: h.beat, d: h.dur * .97, v: h.v, g: .9, i }));
  else if (o.fig === "pasos") { const s = o.steps.split(" "); for (let k = 0; k < L * 4; k++) { const x = s[k % s.length]; if (x !== ".") put(k / 4, .25 * (x === "X" ? .9 : .55), k / 4, x === "X" ? 1.15 : .85) } } // valores del motor (ChordStepPattern)
  else if (o.fig === "charleston") for (let b = 0; b < L; b += 4) { if (b / 4 % 2 === 0) { put(b, .9, b, 1); put(b + 5 / 3, .45, b + 2, .9) } else { put(b + 2 / 3, .45, b, .85); put(b + 2, .9, b + 2, 1) } }
  else for (let b = 0; b < L; b++) put(b, .5, b, b % 4 ? .85 : 1); // Staccato del motor
  return out;
}
