// Acordes: [semitonos sobre la tónica, calidad, tiempos, puesto por el nivel]
const IV = { M: [0, 4, 7], m: [0, 3, 7], "7": [0, 4, 7, 10], m6: [0, 3, 7, 9], m7: [0, 3, 7, 10], "ø7": [0, 3, 6, 10] };
const P = {
  eje: [[0, "M", 4], [7, "M", 4], [9, "m", 4], [5, "M", 4], [0, "M", 4], [7, "M", 4], [5, "M", 2], [5, "m6", 2], [0, "M", 4]],
  canon: [[0, "M", 4], [7, "M", 4], [9, "m", 4], [4, "m", 4], [5, "M", 4], [0, "M", 4], [5, "M", 4], [7, "M", 4]],
  menor: [[0, "m", 4], [7, "M", 4], [10, "M", 4], [5, "M", 4], [8, "M", 4], [3, "M", 4], [5, "m", 4], [7, "M", 4]],
  suspiro: [[0, "M", 8], [5, "M", 8], [5, "m6", 8], [0, "M", 8]],
  septima: [[0, "M", 4], [0, "7", 4], [5, "M", 4], [5, "m", 4]],
  nivel: [[0, "M", 8], [5, "M", 8], [5, "m6", 4], [2, "ø7", 2, 1], [7, "7", 2, 1], [0, "M", 8]],
};
// o: alcance, casa ("queda" = la nota de llegada se queda | "cae" = a mitad del acorde baja a la fundamental), vueltas, sigue, nivel, ritmo
const GROUPS = [
  { t: "¿Cuánta línea?", q: "En la primera, elige entre poca y mucha. En las otras dos, entre el bajo de hoy y la línea.", cs: [
    { t: "El eje que se rompe", p: "eje", k: 7, ta: "Solo en el suspiro", tb: "Toda la vuelta", a: { alcance: "suspiro" }, b: { alcance: "toda" }, w: "I–V–vi–IV, y la segunda vuelta acaba en IV–iv–I. En A el bajo va en fundamentales y solo canta la caída del final. En B busca siempre la nota de al lado. ¿Cuál es más canción?" },
    { t: "Bajada por la escala", p: "canon", k: 2, ta: "Fundamentales", tb: "Línea", a: { alcance: "raiz" }, b: { alcance: "toda" }, w: "La rueda del canon de Pachelbel. Aquí no hay notas prestadas: la línea baja por la escala. ¿Vale también sin cromatismo?" },
    { t: "Menor, por semitonos", p: "menor", k: 9, ta: "Fundamentales", tb: "Línea", a: { alcance: "raiz" }, b: { alcance: "toda" }, w: "Rueda menor en la que el bajo puede bajar una quinta entera, semitono a semitono. ¿Emociona o se vuelve pesada?" } ] },
  { t: "¿Cómo llega a casa?", q: "La línea acaba en la quinta del acorde final. Suena a llegada, pero sin apoyar del todo.", cs: [
    { t: "El último acorde", p: "suspiro", k: 5, ta: "Se queda en la quinta", tb: "Quinta y luego fundamental", a: { alcance: "suspiro", casa: "queda" }, b: { alcance: "suspiro", casa: "cae" }, w: "A es el final que ya te gustó en el wrapped. En B, a mitad del último acorde el bajo baja a la fundamental y descansa. Escucha los compases 7 y 8." },
    { t: "Cuando vuelve a empezar", p: "septima", k: 0, ta: "Empieza en la fundamental", tb: "Sigue la línea", a: { alcance: "suspiro", vueltas: 2 }, b: { alcance: "suspiro", vueltas: 2, sigue: 1 }, w: "Cuatro compases, dos vueltas. En A cada vuelta arranca en la fundamental. En B la segunda recoge la línea donde iba. Escucha el paso del compás 4 al 5." } ] },
  { t: "En el juego", q: "Dos situaciones que se darán en un gig con Ballad Hold.", cs: [
    { t: "Acordes que añade el nivel", p: "nivel", k: 10, ta: "La línea los salta", tb: "La línea pasa por ellos", a: { alcance: "suspiro", casa: "cae", nivel: "fuera" }, b: { alcance: "suspiro", casa: "cae", nivel: "dentro" }, w: "Con armonía alta, el juego mete dos acordes antes de volver (compás 6). En A el bajo les da su fundamental. En B aguanta la línea por debajo." },
    { t: "Con el ritmo de Ballad Hold", p: "eje", k: 3, ta: "Hoy", tb: "Línea", a: { alcance: "raiz", ritmo: "balada" }, b: { alcance: "suspiro", ritmo: "balada", casa: "cae" }, w: "El bajo de la carta, con sus adornos al final del compás. En B los adornos se callan donde la línea baja pegada, para no taparla." } ] },
];
const CASES = GROUPS.flatMap(g => g.cs); CASES.forEach((c, i) => c.id = String.fromCharCode(65 + i));
function chordsOf(c, o) {
  const one = P[c.p], L = one.reduce((s, x) => s + x[2], 0), out = [];
  for (let v = 0; v < (o.vueltas || 1); v++) { let t = 0; for (const [r, q, d, n] of one) { out.push({ r: pcOf(r + c.k), q, iv: IV[q], beat: v * L + t, dur: d, added: !!n, vuelta: v }); t += d } }
  return out;
}
const lenOf = ch => { const x = ch[ch.length - 1]; return x.beat + x.dur };
function bajo(c, o) {
  const ch = chordsOf(c, o); let L;
  if (o.vueltas && !o.sigue) { L = []; for (let v = 0; v < o.vueltas; v++) L.push(...linea(ch.filter(x => x.vuelta === v), o)) } else L = linea(ch, o);
  const out = [];
  ch.forEach((x, i) => {
    const m = L[i].m, nx = L[(i + 1) % ch.length].m, quinta = pcOf(m - x.r) === 7, add = (t, d, m, v) => out.push({ t: x.beat + t, d, m, v });
    if (o.casa === "cae" && quinta && i === ch.length - 1) { const raiz = m - 7 >= LO ? m - 7 : m + 5; add(0, x.dur / 2 - .1, m, .9); add(x.dur / 2, x.dur / 2 - .1, raiz, .85); return }
    if (o.ritmo === "balada" && x.dur >= 4) {
      const pegada = L[i].line || Math.abs(nx - m) <= 2;
      if (o.alcance !== "raiz" && pegada) add(0, x.dur - .15, m, .9);
      else { add(0, 3, m, .9); add(3, .5, m + 7 <= HI + 5 ? m + 7 : m - 5, .7); add(3.5, .35, nx - 1 < LO ? nx + 1 : nx - 1, .65) }
      return;
    }
    for (let t = 0; t < x.dur; t += 4) add(t, Math.min(4, x.dur - t) - .12, m, t ? .75 : .9);
  });
  return { ch, notes: out };
}
// acordes del piano: la posición más cercana a la anterior, entre 57 y 76
function piano(ch) {
  let prev = [60, 64, 67];
  return ch.map(x => { const pcs = x.iv.map(v => pcOf(x.r + v)), all = [];
    for (let b = 57; b < 69; b++) if (pcs.includes(pcOf(b))) { const v = [b]; for (let m = b + 1; v.length < pcs.length; m++) if (pcs.includes(pcOf(m))) v.push(m); all.push(v) }
    const d = v => v.reduce((s, m) => s + Math.min(...prev.map(q => Math.abs(q - m))), 0) + .05 * Math.abs(v[0] - 60); all.sort((a, b) => d(a) - d(b)); return prev = all[0] });
}
