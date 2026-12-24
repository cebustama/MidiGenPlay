// ESPEJO-0 · la canción y su reflejo. Reflejo: x → k − x en semitonos desde la tónica; batería: paso s → (k − s) mod 16.
// Acordes: [semitonos sobre la tónica, calidad, tiempos]. Melodía: grado mayor con b/#, ' octava arriba, , octava abajo, :tiempos.
const IV = { M: [0, 4, 7], m: [0, 3, 7], "5": [0, 7] }, GR = { 1: 0, 2: 2, 3: 4, 4: 5, 5: 7, 6: 9, 7: 11 };
const b4 = L => L.map(([r, q]) => [r, q, 4]), espCh = (L, k) => L.map(([r, q, d]) => [pcOf(k - r - 7), q === "M" ? "m" : q === "m" ? "M" : q, d]);
const cancion = b4([[0, "M"], [9, "m"], [5, "M"], [7, "M"]]), mel = "5 3:.5 4:.5 5 1' 1':1.5 7:.5 6:2 6 4:.5 5:.5 6 1' 7:1.5 6:.5 5:2";
const paralelo = b4([[0, "m"], [8, "M"], [5, "m"], [7, "m"]]), melPar = "5 b3:.5 4:.5 5 1' 1':1.5 b7:.5 b6:2 b6 4:.5 5:.5 b6 1' b7:1.5 b6:.5 5:2";
const melNueva = "5 b3:.5 4:.5 5 1' b7:1.5 1':.5 5:2 5 4:.5 5:.5 b7 2' 1':1.5 b7:.5 b6:2";
const igual = { ch: [...cancion, ...cancion], mel: mel + " " + mel }, reflejo = k => ({ ch: [...cancion, ...espCh(cancion, k)], mel, esp: { k, mel } });
const compas = [[0, "M", 1], [7, "M", 1], [9, "m", 1], [5, "M", 1]], preg = "5 3:.5 4:.5 5 1' 1':1.5 7:.5 6:2";
const POP = { k: [0, 8], s: [4, 12], h: [0, 2, 4, 6, 8, 10, 12, 14] }, FUNK = { k: [0, 3, 10], s: [4, 12], h: [0, 2, 4, 6, 8, 10, 12, 14] };
const espDr = (p, k) => Object.fromEntries(Object.entries(p).map(([z, L]) => [z, L.map(s => (((k - s) % 16) + 16) % 16).sort((a, b) => a - b)]));
// figura que recorre una escala a saltos fijos, con el reparto 3-3-4-3-3
const RIT = [.75, .75, 1, .75, .75], recorre = (escala, salto, n) => Array.from({ length: n }, (_, i) => [escala[(i * salto) % escala.length], RIT[i % 5]]);
const MAY = [0, 2, 4, 5, 7, 9, 11], DOCE = [...Array(12).keys()], suelo = [[0, "5", 16], [9, "m", 16]];
const GROUPS = [
  { t: "Tres espejos", q: "Los cuatro primeros compases son la canción. En B, los cuatro siguientes son su reflejo, con la melodía boca abajo.", cs: [
    { t: "Espejo suave", k: 0, bpm: 105, ta: "Sin espejo", tb: "Reflejo suave", a: igual, b: reflejo(4), w: "Usa las mismas siete notas; cambia el orden de los acordes. ¿Notas que pasa algo?" },
    { t: "Espejo oscuro", k: 0, bpm: 105, ta: "Sin espejo", tb: "Reflejo oscuro", a: igual, b: reflejo(7), w: "Es la armonía negativa: lo mayor pasa a menor, pero la casa sigue en su sitio." },
    { t: "Espejo extraño", k: 0, bpm: 105, ta: "Sin espejo", tb: "Reflejo extraño", a: igual, b: reflejo(0), w: "El reflejo gira sobre la propia tónica y la casa se pierde. ¿Psíquico o simplemente roto?" } ] },
  { t: "¿Vale la pena?", q: "El caso D decide si el espejo oscuro merece una carta, porque ya hay cartas que pasan a menor.", cs: [
    { t: "Espejo oscuro o menor de siempre", k: 0, bpm: 105, ta: "Reflejo oscuro", tb: "Pasar a menor", a: reflejo(7), b: { ch: [...cancion, ...paralelo], mel: mel + " " + melPar }, w: "Los dos se oscurecen a mitad. ¿Los distinguirías en un gig? ✓ = sí, claramente. ✗ = me da igual uno que otro." },
    { t: "¿Qué canta la voz al otro lado?", k: 0, bpm: 105, ta: "Melodía boca abajo", tb: "Melodía nueva", a: reflejo(7), b: { ch: [...cancion, ...espCh(cancion, 7)], mel: mel + " " + melNueva }, w: "Mismos acordes reflejados. A da la vuelta a cada nota; B canta otra melodía sobre esos acordes." } ] },
  { t: "Compás y reflejo", q: "El primer compás es normal y el segundo, su reflejo. También en una conversación.", cs: [
    { t: "Un compás y su reflejo", k: 0, bpm: 84, al: "raiz", todo: 1, ta: "El compás repetido", tb: "Compás y reflejo", a: { ch: Array(8).fill(compas).flat() }, b: { ch: Array(4).fill([...compas, ...espCh(compas, 7)]).flat() }, w: "Cuatro acordes por compás. En B, los compases pares son el reflejo oscuro de los impares." },
    { t: "Ziggy pregunta, Conito contesta", k: 0, bpm: 105, ta: "Contesta igual", tb: "Contesta boca abajo", a: { ch: Array(2).fill(b4([[0, "M"], [9, "m"]])).flat(), mel: preg + " 0:8", robo: { t: 8, mel: preg } }, b: { ch: [...b4([[0, "M"], [9, "m"]]), ...espCh(b4([[0, "M"], [9, "m"]]), 4)], mel: preg + " 0:8", robo: { t: 8, mel: preg, esp: 4 } }, w: "La voz canta dos compases y el bajo responde con los otros dos. En B responde con la pregunta reflejada." } ] },
  { t: "La rutina reversa de C2", q: "Aquí solo cambia la batería. En el dibujo: bombo abajo, caja en medio y platillo arriba.", cs: [
    { t: "Patrón funk al revés", k: 0, bpm: 105, ta: "Sin espejo", tb: "Reflejo en el 1", a: { ...igual, dr: [FUNK, FUNK] }, b: { ...igual, dr: [FUNK, espDr(FUNK, 0)] }, w: "El compás leído hacia atrás, conservando el golpe del 1. Solo se mueven los otros bombos." },
    { t: "Bombo y caja se cambian", k: 0, bpm: 105, ta: "Sin espejo", tb: "Papeles cambiados", a: { ...igual, dr: [POP, POP] }, b: { ...igual, dr: [POP, espDr(POP, 4)] }, w: "Con otro eje, el bombo ocupa el sitio de la caja y al revés. ¿Truco de C2 o error?" } ] },
  { t: "Melodías con regla", q: "Una figura recorre la escala dando siempre el mismo salto. El ritmo es 3-3-4-3-3, así que tarda siete compases en repetirse.", cs: [
    { t: "Terceras o cuartas", k: 0, bpm: 105, todo: 1, ta: "Saltos de tercera", tb: "Saltos de cuarta", a: { ch: suelo, serie: recorre(MAY, 2, 40) }, b: { ch: suelo, serie: recorre(MAY, 3, 40) }, w: "Las dos usan solo notas de la escala. ¿Cuál suena a melodía y cuál a ejercicio?" },
    { t: "Siete notas o doce", k: 0, bpm: 105, todo: 1, ta: "Dentro de la escala", tb: "Las doce notas", a: { ch: suelo, serie: recorre(MAY, 3, 40) }, b: { ch: suelo, serie: recorre(DOCE, 5, 40) }, w: "El mismo salto de cuarta. B pasa por las doce notas y se sale del tono: podría valer para algo industrial." } ] },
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
// nota a nota, k − x, y la frase entera a la octava más cercana a la original: conserva todos los intervalos, boca abajo
function espejo(c, L, k, base) { const T = base + c.k, med = A => A.reduce((s, n) => s + n.m, 0) / A.length, R = L.map(n => ({ ...n, m: 2 * T + k - n.m })), o = Math.round((med(L) - med(R)) / 12) * 12; const out = R.map(n => ({ ...n, m: n.m + o })); out.fin = L.fin; return out }
function version(c, o) {
  const ch = chordsOf(c, o), bajo = [], V = 72, B = 36;
  let mel = melodia(c, o.mel, 0, V); const fin1 = mel.fin;
  if (o.esp) { const e = espejo(c, melodia(c, o.esp.mel, fin1, V), o.esp.k, V); mel = [...mel, ...e]; mel.fin = e.fin }
  if (o.serie) { let t = 0; mel = o.serie.map(([x, d]) => { const n = { t, d: d * .85, m: V + c.k + x, v: .9 }; t += d; return n }); mel.fin = t }
  let robo = o.robo ? melodia(c, o.robo.mel, o.robo.t, B) : []; if (o.robo && o.robo.esp !== undefined) robo = espejo(c, robo, o.robo.esp, B);
  ch.forEach(x => { for (let t = 0; t < x.dur; t += 4) { const at = x.beat + t; if (o.robo && at >= o.robo.t) continue; bajo.push({ t: at, d: Math.min(4, x.dur - t) - .12, m: 31 + pcOf(x.r - 7), v: t ? .75 : .9 }) } });
  const L = lenOf(ch), dib = o.dr && Array.from({ length: L / 4 }, (_, b) => { const p = o.dr[b * 4 < L / 2 ? 0 : 1]; return [["k", 36], ["s", 38], ["h", 40]].flatMap(([z, m]) => p[z].map(s => ({ t: b * 4 + s / 4, d: .22, m }))) }).flat();
  return { ch, mel, bajo: [...bajo, ...robo].sort((a, b) => a.t - b.t), robo, pn: piano(ch), fin: mel.fin, dr: o.dr, dib };
}
function piano(ch) {
  let prev = [60, 64, 67];
  return ch.map(x => { const pcs = x.iv.map(v => pcOf(x.r + v)), all = [];
    for (let b = 55; b < 67; b++) if (pcs.includes(pcOf(b))) { const v = [b]; for (let m = b + 1; v.length < pcs.length; m++) if (pcs.includes(pcOf(m))) v.push(m); all.push(v) }
    const d = v => v.reduce((s, m) => s + Math.min(...prev.map(q => Math.abs(q - m))), 0) + .05 * Math.abs(v[0] - 60); all.sort((a, b) => d(a) - d(b)); return prev = all[0] });
}
