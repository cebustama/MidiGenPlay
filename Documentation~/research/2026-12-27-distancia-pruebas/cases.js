// DISTANCIA-0 · cuánto se puede cambiar antes de que sea otra. A: tal cual. B: la segunda mitad, cambiada.
// Acordes: [semitonos sobre la tónica, calidad, tiempos]. Melodía: grado mayor con b/#, ' octava arriba, , octava abajo, :tiempos (1 si falta).
const IV = { M: [0, 4, 7], m: [0, 3, 7], "7": [0, 4, 7, 10], d: [0, 3, 6], "5": [0, 7] };
const GR = { 1: 0, 2: 2, 3: 4, 4: 5, 5: 7, 6: 9, 7: 11 };
const s2 = L => L.map(([r, q]) => [r, q, 2]), s3 = L => L.map(([r, q]) => [r, q, 3]);
const canon = s2([[0, "M"], [7, "M"], [9, "m"], [4, "m"], [5, "M"], [0, "M"], [5, "M"], [7, "M"]]), canonM = "3:2 2:2 1:2 7,:2 6,:2 5,:2 6,:2 7,:2";
const od1 = "3 3 4 5 5 4 3 2 1 1 2 3 3:1.5 2:.5 2:2", od2 = "3 3 4 5 5 4 3 2 1 1 2 3 2:1.5 1:.5 1:2";
const odA = [[0, "M", 4], [7, "M", 4], [0, "M", 4], [7, "M", 4]], odB = [[0, "M", 4], [7, "M", 4], [0, "M", 4], [7, "M", 2], [0, "M", 2]];
// Sustitutos del canon: cada uno contiene la nota que canta la melodía en ese sitio.
const SUS = [[9, "m"], [2, "m"], [5, "M"], [7, "M"], [2, "m"], [4, "m"], [2, "m"], [4, "m"]];
const cambia = P => canon.map((x, i) => P.includes(i + 1) ? [...SUS[i], 2] : x);
const rueda = (P, mel) => ({ k: 2, bpm: 84, al: "raiz", P, ta: "La de siempre", a: { ch: [...canon, ...canon], mel: mel && canonM + " " + canonM }, b: { ch: [...canon, ...cambia(P)], mel: mel && canonM + " " + canonM } });
const himno = b2 => ({ k: 2, bpm: 105, al: "raiz", P: [], ta: "La de siempre", a: { ch: [...odA, ...odB], mel: od1 + " " + od2 }, b: { ch: [...odA, ...odB], mel: od1 + " " + b2 } });
const GROUPS = [
  { t: "¿Dónde se nota más?", q: "El canon de Pachelbel, solo acordes. Siempre cambian dos de ocho; lo que cambia es el sitio. En el juego sería una carta de Sibi, y el cambio entraría solo en la segunda vuelta.", cs: [
    { ...rueda([1, 2]), t: "Dos acordes, al principio", tb: "Cambian el 1 y el 2", w: "La segunda vuelta no empieza en casa." },
    { ...rueda([4, 5]), t: "Dos acordes, en medio", tb: "Cambian el 4 y el 5", w: "Empieza y acaba como siempre; el desvío está dentro." },
    { ...rueda([7, 8]), t: "Dos acordes, al final", tb: "Cambian el 7 y el 8", w: "Todo igual hasta los dos últimos." } ] },
  { t: "¿Cuántos aguanta?", q: "El mismo canon, cambiando cada vez más desde el centro hacia fuera. El caso B, con dos, es el primer escalón.", cs: [
    { ...rueda([3, 4, 5, 6]), t: "Cuatro acordes", tb: "Cambian del 3 al 6", w: "La mitad de la rueda es nueva." },
    { ...rueda([2, 3, 4, 5, 6, 7]), t: "Seis acordes", tb: "Cambian del 2 al 7", w: "Solo quedan el primero y el último." },
    { ...rueda([2, 3, 4, 5, 6, 7], true), t: "Seis acordes, con la melodía", tb: "Cambian del 2 al 7", w: "Los mismos acordes que en E, pero la melodía sigue intacta. ¿Basta para reconocerla? Serían dos cartas: el Tema de Ziggy y después Rearmonizar, de Sibi." } ] },
  { t: "¿Qué la hace ella?", q: "El Himno de la alegría, con sus acordes. En B, la segunda frase conserva solo el ritmo o solo las notas. Sería el Tema de Ziggy, que vuelve cambiado la segunda vez.", cs: [
    { ...himno("5 5 3 1 2 2 7, 5, 1 1 3 5 4:1.5 2:.5 1:2"), t: "Mismo ritmo, otras notas", tb: "Conserva el ritmo", w: "Las notas duran lo mismo que en la original, pero van por otro camino." },
    { ...himno("3:1.5 3:.5 4:.5 5:1.5 5:.5 4:.5 3 2:2 1:.5 1 2:.5 3:2 2 1 1:2"), t: "Mismas notas, otro ritmo", tb: "Conserva las notas", w: "Las quince notas en el mismo orden, con otras duraciones." } ] },
];
const CASES = GROUPS.flatMap(g => g.cs); CASES.forEach((c, i) => c.id = String.fromCharCode(65 + i));
const lenOf = ch => { const x = ch[ch.length - 1]; return x.beat + x.dur };
function chordsOf(c, o) { let t = 0; return o.ch.map(([r, q, d]) => { const x = { r: pcOf(r + c.k), q, iv: IV[q], beat: t, dur: d }; t += d; return x }) }
function melodia(c, s, t0, base) {
  let t = t0; const out = [];
  for (const w of (s || "").split(" ").filter(Boolean)) { const m = /^([b#]?)([0-7])([',]?)(?::([\d.]+))?$/.exec(w); if (!m) throw Error("nota mal escrita: " + w); const d = +(m[4] || 1);
    if (m[2] !== "0") out.push({ t, d: d - Math.min(.12, d * .15), m: base + c.k + GR[m[2]] + (m[1] === "b" ? -1 : m[1] === "#" ? 1 : 0) + (m[3] === "'" ? 12 : m[3] === "," ? -12 : 0), v: .9 }); t += d }
  out.fin = t; return out;
}
function version(c, o) {
  const ch = chordsOf(c, o), L = c.al === "raiz" ? ch.map(x => ({ m: 31 + pcOf(x.r - 7) })) : linea(ch, { alcance: c.al }), bar = c.bar || 4, bajo = [];
  const mel = melodia(c, o.mel, 0, c.k > 7 ? 60 : 72), robo = o.robo ? melodia(c, o.robo.mel, o.robo.t, c.k > 7 ? 24 : 36) : [];
  ch.forEach((x, i) => { for (let t = 0; t < x.dur; t += bar) { const at = x.beat + t; if (o.robo && at >= o.robo.t && at < robo.fin) continue; bajo.push({ t: at, d: Math.min(bar, x.dur - t) - .12, m: L[i].m, v: t ? .75 : .9 }) } });
  return { ch, mel, bajo: [...bajo, ...robo].sort((a, b) => a.t - b.t), robo, pn: piano(ch), fin: mel.fin };
}
// acordes del piano: la posición más cercana a la anterior, entre 57 y 76
function piano(ch) {
  let prev = [60, 64, 67];
  return ch.map(x => { const pcs = x.iv.map(v => pcOf(x.r + v)), all = [];
    for (let b = 55; b < 67; b++) if (pcs.includes(pcOf(b))) { const v = [b]; for (let m = b + 1; v.length < pcs.length; m++) if (pcs.includes(pcOf(m))) v.push(m); all.push(v) }
    const d = v => v.reduce((s, m) => s + Math.min(...prev.map(q => Math.abs(q - m))), 0) + .05 * Math.abs(v[0] - 60); all.sort((a, b) => d(a) - d(b)); return prev = all[0] });
}
