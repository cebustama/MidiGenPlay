// Progresiones: [fundamental sobre la tónica, calidad, compases]
const P = {
  sowhat: { n: "So What", modo: "dorico", c: [[0, "m7", 4], [1, "m7", 2], [0, "m7", 2]] },
  cantaloupe: { n: "tipo Cantaloupe", modo: "dorico", c: [[0, "m7", 2], [8, "7", 2], [9, "m7", 2], [0, "m7", 2]] },
  dorico: { n: "vamp dórico", modo: "dorico", c: [[0, "m7", 2], [5, "9", 2], [0, "m7", 2], [2, "m7", 1], [5, "7", 1]] },
  mayor: { n: "ii–V–I mayor", modo: "jonico", c: [[2, "m7", 1], [7, "7", 1], [0, "maj7", 2], [2, "m7", 1], [7, "7", 1], [0, "maj7", 1], [9, "7", 1]] },
  menor: { n: "ii–V–i menor", modo: "eolico", c: [[2, "m7b5", 1], [7, "7", 1], [0, "m7", 2], [2, "m7b5", 1], [7, "7", 1], [0, "m7", 2]] },
  bossaMayor: { n: "Bossa luminosa", modo: "jonico", bossa: true, c: [[0, "maj7", 1], [8, "dim7", 1], [7, "m7", 1], [0, "7", 1], [5, "maj7", 1], [5, "m6", 1], [4, "m7", .5], [9, "7", .5], [2, "m7", .5], [7, "7", .5]] },
  bossaMenor: { n: "Bossa del medio tono", modo: "eolico", bossa: true, c: [[0, "m7", 2], [1, "maj7", 2], [0, "m7", 2], [2, "m7b5", 1], [7, "7", 1]] },
};
const HOY = { v: 0 }, T3 = { v: 3 }, T4 = { v: 4 }, T5 = { v: 5 }, DES1 = { v: 4, des: 4 }, DES2 = { v: 5, des: 2 }, MIX = { v: 4, solo: "m7" };
const GROUPS = [
  { t: "Cuántas notas", q: "CUARTAS-1. El mismo vamp tipo So What con tres tamaños de pila, siempre frente a lo de hoy. ¿Cuál es la buena: 3, 4 o 5?", cs: [
    { p: "sowhat", k: 2, a: HOY, b: T3, ta: "Hoy", tb: "3 notas", w: "La más abierta y seca: 11, ♭7 y ♭3, sin más." },
    { p: "sowhat", k: 2, a: HOY, b: T4, ta: "Hoy", tb: "4 notas", w: "Una nota más arriba, la 5.ª. ¿Más cuerpo sin perder el aire?" },
    { p: "sowhat", k: 2, a: HOY, b: T5, ta: "Hoy", tb: "5 notas", w: "El «acorde So What»: tres cuartas y una tercera mayor encima." } ] },
  { t: "Con las demás progresiones", q: "CUARTAS-2. Cuatro notas en el resto de la paleta de jazz. Aquí las cuartas tienen que pasar por dominantes, que llevan un tritono dentro. ¿Se sigue entendiendo el acorde?", cs: [
    { p: "cantaloupe", k: 5, a: HOY, b: T4, ta: "Hoy", tb: "Cuartas", w: "Tipo Cantaloupe, la que más te gustó. ¿Conserva el momento oscuro del segundo acorde?" },
    { p: "dorico", k: 0, a: HOY, b: T4, ta: "Hoy", tb: "Cuartas", w: "Vamp dórico, con su IV mayor." },
    { p: "mayor", k: 0, a: HOY, b: T4, ta: "Hoy", tb: "Cuartas", w: "La cadencia mayor. Las voces casi no se mueven de un acorde a otro." },
    { p: "menor", k: 0, a: HOY, b: T4, ta: "Hoy", tb: "Cuartas", w: "La cadencia menor. El V lleva ♭13 y ♭9, más tenso que el de hoy." } ] },
  { t: "Todo o solo los menores", q: "CUARTAS-3. ¿Cuartas en todos los acordes, o solo en los m7 y lo de hoy en el resto?", cs: [
    { p: "cantaloupe", k: 3, a: T4, b: MIX, ta: "Todo en cuartas", tb: "Solo los m7", w: "El segundo acorde vuelve a terceras: ¿más contraste, o se nota el parche?" },
    { p: "mayor", k: 5, a: T4, b: MIX, ta: "Todo en cuartas", tb: "Solo los m7", w: "En la cadencia mayor: el ii en cuartas, y V y I como hoy." } ] },
  { t: "Que se deslicen", q: "CUARTAS-4. En un acorde largo, la pila sube un grado de la escala y vuelve. Es el gesto del riff de «So What» y del piano de McCoy Tyner.", cs: [
    { p: "sowhat", k: 2, a: T4, b: DES1, ta: "Quieta", tb: "Un compás sí, otro no", w: "Cuatro notas: un compás en casa y otro un grado arriba." },
    { p: "sowhat", k: 2, a: T5, b: DES2, ta: "Quieta", tb: "Medio compás arriba", w: "Cinco notas, más movido: los dos primeros tiempos arriba y la caída a casa en el tercero." },
    { p: "cantaloupe", k: 7, a: T4, b: DES1, ta: "Quieta", tb: "Un compás sí, otro no", w: "En Cantaloupe solo se deslizan los acordes menores." } ] },
  { t: "Dos progresiones de bossa", q: "BOSSA-1. Las dos que propongo. A son los acordes como suenan hoy y B, en cuartas. Dos preguntas: ¿te gusta la progresión?, ¿y las cuartas en bossa?", cs: [
    { p: "bossaMayor", k: 2, a: HOY, b: T4, ta: "Hoy", tb: "Cuartas", w: "Mayor: un disminuido que cae medio tono, luego IV que se apaga en iv menor, y vuelta con dos acordes por compás. Los seis primeros compases siguen de cerca a «Wave»." },
    { p: "bossaMenor", k: 5, a: HOY, b: T4, ta: "Hoy", tb: "Cuartas", w: "Menor y quieta: todo se mueve medio tono hacia arriba, a un mayor séptima, y vuelve. La cadencia llega solo al final." } ] },
];
let ci = 0;
for (const g of GROUPS) for (const c of g.cs) { c.id = String.fromCharCode(65 + ci++); c.t = `${P[c.p].n} · ${c.ta.toLowerCase()} o ${c.tb.toLowerCase()}`; }
const CASES = GROUPS.flatMap(g => g.cs);
// Devuelve tramos [{beat, dur, v, ci}]: un voicing por tramo.
function plan(c, o) {
  const pr = P[c.p], ch = pr.c.map(([r, q, n]) => ({ r: mod(r + c.k), q, d: n * 4 })), esc = MODOS[pr.modo].map(x => mod(x + c.k));
  const H = hoy(ch), Q = o.v ? cuartas(ch, esc, o.v) : H, out = []; let t = 0;
  ch.forEach((x, i) => {
    const v = o.solo && x.q !== o.solo ? H[i] : Q[i];
    if (o.des && x.q === "m7" && x.d >= 8) for (let b = 0; b < x.d; b += o.des) { const up = o.des === 4 ? (b / 4) % 2 === 1 : (b / 2) % 2 === 0; out.push({ beat: t + b, dur: o.des, v: up ? arriba(v, x.r) : v, ci: i, up }) }
    else out.push({ beat: t, dur: x.d, v, ci: i });
    t += x.d;
  });
  return out;
}
