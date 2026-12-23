// Casos A–J. Cada lado: { car: opciones de carreras | null, sil: "hoy" | "scat", dic: 0 | .6 }
const TON = 60, DIC = .6, C8 = { cada: 2, rejilla: "8", forma: "alterna" }, HOYV = { car: null, sil: "hoy", dic: 0 }, BASE_N = { car: null, sil: "scat", dic: DIC };
const con = car => ({ car, sil: "scat", dic: DIC });
const GROUPS = [
  { t: "Que se entienda", q: "Las mismas notas de hoy. Solo cambia cómo las dice Ziggy.", cs: [
    { v: "clara", m: "mayor15", a: HOYV, b: { car: null, sil: "scat", dic: 0 }, ta: "Sílabas de hoy", tb: "Sílabas por ritmo", t: "Qué sílaba va en cada nota", w: "Hoy las sílabas van en fila, sin mirar el ritmo: un «dip» puede caer en una nota larga. En B, las largas llevan vocal abierta («wa», «ba») y los finales cortos, remate («bap», «dit»)." },
    { v: "clara", m: "mayor15", a: { car: null, sil: "scat", dic: 0 }, b: BASE_N, ta: "Dicción de hoy", tb: "Consonantes marcadas", t: "Cuánto golpea la consonante", w: "Mismas notas y mismas sílabas. En B la consonante estalla al soltarse y las finales cortan la nota de verdad. ¿Lees mejor las sílabas o suena duro?" },
    { v: "rasposa", m: "menor7", a: HOYV, b: BASE_N, ta: "Hoy", tb: "Las dos cosas", t: "Las dos cosas, con la voz rasposa", w: "La voz tipo Armstrong, que es la más oscura y la que más tapa las consonantes." } ] },
  { t: "Carreras", q: "A es siempre la melodía de hoy, ya con las sílabas y la dicción nuevas. B le añade carreras que llegan por grados al final de cada frase.", cs: [
    { v: "clara", m: "mayor32", a: BASE_N, b: con(C8), ta: "Sin carreras", tb: "Corcheas, sube y baja", t: "Corcheas con swing", w: "La pregunta sube y la respuesta baja. ¿Ya suena a scat?" },
    { v: "crooner", m: "mayor23", a: BASE_N, b: con({ ...C8, rejilla: "3" }), ta: "Sin carreras", tb: "Tresillos", t: "Tresillos", w: "Tres notas por tiempo: nueve seguidas antes de cada final. ¿Impresiona o atropella?" },
    { v: "clara", m: "menor15", a: BASE_N, b: con({ ...C8, forma: "baja" }), ta: "Sin carreras", tb: "Solo bajan", t: "Solo hacia abajo", w: "La figura que baja que pediste el 1 de diciembre (Rise Up al revés). Si no cabe en el registro, hace un arco." } ] },
  { t: "Ajustes", q: "Aquí A y B llevan carreras las dos.", cs: [
    { v: "clara", m: "mayor31", a: con(C8), b: con({ ...C8, rejilla: "mix" }), ta: "Solo corcheas", tb: "Corcheas y tresillo final", t: "Un tresillo para rematar", w: "En B el último tiempo antes de llegar se acelera." },
    { v: "crooner", m: "menor39", a: con({ ...C8, cada: 4 }), b: con(C8), ta: "Una cada 4 compases", tb: "Una cada 2", t: "Cuántas carreras", w: "¿Cuándo empieza a cansar? En el juego sería un ajuste de la carta." },
    { v: "clara", m: "mayor44", a: con(C8), b: con({ ...C8, cromatica: true }), ta: "Notas de la escala", tb: "Con nota de paso", t: "Llegar por semitono", w: "En B la última nota de cada carrera entra a medio tono, como en el bebop. La diferencia es de una nota por carrera." } ] },
  { t: "Todo junto", q: "Lo que oirías en un gig, frente a lo de hoy.", cs: [
    { v: "rasposa", m: "mayor52", a: HOYV, b: con({ ...C8, rejilla: "mix", cromatica: true }), ta: "Hoy", tb: "Todo", t: "Scat Cat, hoy y mañana", w: "Sílabas por ritmo, consonantes marcadas y carreras con tresillo final." } ] },
];
let ci = 0; for (const g of GROUPS) for (const c of g.cs) { c.id = String.fromCharCode(65 + ci++); c.modo = c.m.replace(/\d+/, ""); }
const CASES = GROUPS.flatMap(g => g.cs);
function lado(c, o) { const esc = ESC[c.modo]; let ns = MELODIAS[c.m].map(n => ({ ...n }));
  ns.forEach((n, i) => { const y = ns[i + 1]; if (y && n.b + n.d > y.b) n.d = y.b - n.b; });   // el planificador real solapa alguna nota con swing
  if (o.car) ns = carreras(ns, esc, o.car);
  o.sil === "hoy" ? silabasHoy(ns) : silabasScat(ns, +c.m.replace(/\D/g, ""));
  const V = VOCES[c.v]; ns.forEach(n => n.midi = TON + semis(esc, n)); const med = ns.map(n => n.midi).sort((a, b) => a - b)[ns.length >> 1]; let k = 0;
  while (med + 12 * k > V.tes[1]) k--; while (med + 12 * k < V.tes[0]) k++; ns.forEach(n => n.midi += 12 * k); return ns; }
