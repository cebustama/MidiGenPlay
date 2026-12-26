// BANDA-REGLA-2 · todo junto: sin choques entre Conito y Sibi, tres entradas con suelo y espejo, y Ziggy en bati mayor.
// La regla es la de BANDA-REGLA-0: terceras sobre 3-3-4-3-3; tres compases y uno para parar y respirar.
const IV = { M: [0, 4, 7], m: [0, 3, 7], "5": [0, 7], maj7: [0, 4, 7, 11], "7": [0, 4, 7, 10] }, MAY = [0, 2, 4, 5, 7, 9, 11], RIT = [.75, .75, 1, .75, .75];
const gr = g => 12 * Math.floor(g / 7) + MAY[((g % 7) + 7) % 7], SIL = ["da", "di", "du", "ba", "wi"], SIL2 = ["no", "na", "lu", "la", "nu"];
const suelo = [[0, "5", 16], [9, "m", 16]];
const regla = (n, d0 = 0) => Array.from({ length: n }, (_, i) => [(d0 + i * 2) % 7, RIT[i % 5]]);
// notas = [[grado, tiempos]]; null = silencio
const pon = (L, t0 = 0, S = SIL) => { let t = t0; return L.map(([g, d], i) => { const n = { t, d: d * (d >= 1.5 ? .92 : .9), m: g === null ? null : gr(g), sil: S[i % 5] }; t += d; return n }).filter(n => n.m !== null) };
const frase = f => [...regla(15), [f ? 0 : 4, 2.5], [null, 1.5]], canto = [...frase(0), ...frase(1)], voz1 = pon(canto);
const patron = (p, a, b) => Array.from({ length: b - a }, (_, i) => Object.entries(p).flatMap(([z, L]) => L.map(s => ({ t: (a + i) * 4 + s / 4, z })))).flat();
const CUENTA = patron({ k: [0, 3, 6, 10, 13], s: [4, 12], h: [0, 2, 4, 6, 8, 10, 12, 14] }, 0, 8);
const espejo = pon(canto.map(([g, d]) => [g === null ? null : 11 - g, d]));
// mientras el canon no ha entrado, Conito aguanta la fundamental, compás a compás
const canon = (tarde, S) => pon(canto, tarde, S), conito = tarde => [...Array.from({ length: tarde / 4 }, (_, i) => ({ t: i * 4, d: 3.8, m: 0 })), ...canon(tarde)];
const base = { ch: suelo, v1: voz1, dr: CUENTA }, trio = { ...base, v2: canon(4), bj: conito(8), alto: 1, piso: 1 };
// bati mayor (Do Mi Fa Sol Si) sobre la progresión de «Cinco de doce»
const BATI = [0, 4, 5, 7, 11], en = (E, g) => 12 * Math.floor(g / E.length) + E[((g % E.length) + E.length) % E.length];
const quieta = [[0, "maj7", 8], [5, "maj7", 8], [0, "maj7", 8], [7, "7", 4], [0, "maj7", 4]];
// melodía nueva con semilla: en los tiempos fuertes, la nota del acorde más cercana; entre medias, pasos y algún salto
function improvisa(E, semilla) {
  let x = semilla; const az = () => (x = (x * 1103515245 + 12345) % 2147483648) / 2147483648, F = [[1.5, .5, 1, 1], [1, .5, .5, 2], [.5, .5, 1, 2], [1, 1, .5, .5, 1]], fig = [0, 1, 0, 9, 0, 2, 3, 9], L = [];
  const todas = Array.from({ length: 24 }, (_, i) => en(E, i - 2)).filter(m => m >= 0 && m <= 16); let m = 4;
  for (let b = 0; b < 8; b++) { let t = b * 4; const ds = fig[b] === 9 ? [2.5] : F[fig[b]], meta = b < 4 ? 9 : 7;
    let ac = 0; const ch = quieta.find(z => (ac += z[2]) > t), pcs = IV[ch[1]].map(v => (v + ch[0]) % 12);
    ds.forEach((d, i) => { const r = az(), u = az(), fuerte = t % 2 === 0, dir = m > 12 ? -1 : m < 3 ? 1 : u < .5 + (meta - m) * .06 ? 1 : -1;
      if (b === 7) m = 0; else if (fuerte) { const q = todas.filter(n => pcs.includes(n % 12) && (n !== m || r < .15)).sort((a, z) => Math.abs(a - m - dir * 2) - Math.abs(z - m - dir * 2)); m = q[0] }
      else { const k = todas.indexOf(m) + dir * (r < .2 ? 2 : 1); m = todas[Math.max(0, Math.min(todas.length - 1, k))] }
      L.push({ t, d: d * .92, m, sil: SIL[(b * 3 + i) % 5] }); t += d }) }
  return L }
const POP = patron({ k: [0, 6, 8], s: [4, 12], h: [0, 2, 4, 6, 8, 10, 12, 14] }, 0, 8), cancion = { ch: quieta, dr: POP };
// en bati la cuenta (cinco golpes) y la escala (cinco notas) miden lo mismo: sin girar, todos los compases son iguales
const cuentaBati = gira => pon(canto.map(([g, d]) => [g, d])).map((n, i) => { const f = i < 16 ? 0 : 1, k = i % 16, b = Math.floor(k / 5); return { ...n, m: k === 15 ? 0 : en(BATI, ((k % 5) * 2 + (gira ? b + f * 2 : 0)) % 5) } });
const GROUPS = [
  { t: "Que Conito y Sibi no choquen", q: "Ziggy canta, Conito lo repite un compás después y Sibi sostiene los graves. La vez pasada, los dos sonaban en la misma zona y chocaban.", cs: [
    { t: "Conito cambia de sitio", ta: "Abajo, como la otra vez", tb: "Una octava más arriba", a: { ...base, bj: conito(4), piso: 1 }, b: { ...base, bj: conito(4), piso: 1, alto: 1 }, w: "Conito toca las mismas notas. En B sube una octava y le deja los graves a Sibi.", p: "¿Se limpia, o Conito deja de sonar a bajo?" },
    { t: "Conito cambia de notas", ta: "Repite a Ziggy tal cual", tb: "Corrige las que chocan", a: { ...base, bj: conito(4), piso: 1 }, b: { ...base, bj: conito(4), piso: 1, corrige: 1 }, w: "En B, Conito sigue abajo. Cuando una nota choca con la de Sibi, toca la nota del acorde más cercana.", p: "¿Se sigue oyendo que Conito copia a Ziggy? ¿Mejor esto o la octava de A?" } ] },
  { t: "Todo junto", q: "Lo que elegiste, a la vez: Ziggy, su segunda voz y Conito entran uno tras otro, y Sibi sostiene los graves. Aquí Conito va una octava arriba.", cs: [
    { t: "¿Cabe el espejo?", ta: "Tres entradas y el suelo", tb: "También el espejo de Sibi", a: trio, b: { ...trio, sb: espejo }, w: "En B, la mano derecha de Sibi añade la melodía al revés. Son cuatro melodías a la vez.", p: "¿Es rico o es demasiado?" },
    { t: "¿Cuándo entra el espejo?", ta: "Desde el principio", tb: "En la segunda mitad", a: { ...trio, sb: espejo }, b: { ...trio, sb: espejo.filter(n => n.t >= 16) }, w: "En B, Sibi espera al compás 5, cuando los demás ya han entrado.", p: "¿Se entiende mejor si espera?" },
    { t: "¿Cada cuánto entran?", ta: "Cada compás", tb: "Cada medio compás", a: trio, b: { ...trio, v2: canon(2), bj: conito(4) }, w: "En B, la segunda voz entra a medio compás y Conito, al compás. Sin espejo, para oírlo bien.", p: "¿B da emoción o se embarulla?" } ] },
  { t: "Ziggy en bati mayor", q: "La escala de cinco notas que te gustó: Do, Mi, Fa, Sol y Si. Con los acordes de aquella página.", cs: [
    { t: "Una melodía nueva", ta: "Con las siete notas", tb: "Solo con las cinco de bati", a: { ...cancion, v1: improvisa(MAY, 2300) }, b: { ...cancion, v1: improvisa(BATI, 2300) }, w: "Las dos melodías las inventa el mismo programa, con el mismo ritmo. No es la que ya oíste.", p: "¿B tiene el color que te gustó?" },
    { t: "El canto matemático, en bati", ta: "Igual en cada compás", tb: "Cada compás empieza una nota más arriba", a: { ...cancion, dr: CUENTA, v1: cuentaBati(0) }, b: { ...cancion, dr: CUENTA, v1: cuentaBati(1) }, w: "La regla de siempre con cinco notas. Como el ritmo también tiene cinco golpes, la melodía se repite idéntica en cada compás. En B gira.", p: "¿A hipnotiza o cansa? ¿Merece B ser una opción de «Canto matemático»?" } ] },
];
const CASES = GROUPS.flatMap(g => g.cs); CASES.forEach((c, i) => { c.id = String.fromCharCode(65 + i); c.todo = 1; c.k = -2; c.bpm = 105 });
const lenOf = ch => { const x = ch[ch.length - 1]; return x.beat + x.dur };
function version(c, o) {
  let t = 0; const V = 60 + c.k, ch = o.ch.map(([r, q, d]) => { const x = { r: pcOf(r + c.k), q, iv: IV[q], beat: t, dur: d }; t += d; return x });
  const sube = (L, base, cl) => (L || []).filter(n => n.t < t - 1e-6).map(n => ({ ...n, d: Math.min(n.d, t - n.t - .05), m: n.m + base, cl }));
  const raiz = (cl, v1, v2) => ch.flatMap(x => Array.from({ length: x.dur / 4 }, (_, i) => ({ t: x.beat + i * 4, d: 3.88, m: 31 + pcOf(x.r - 7), v: i ? v2 : v1, cl })));
  // corrige: si la nota queda a segunda o séptima de la fundamental, pasa a la nota del acorde más cercana
  const limpia = n => { if (!o.corrige) return n; const x = ch.find(z => n.t < z.beat + z.dur - 1e-6), i = pcOf(n.m - x.r); if (![1, 2, 10, 11].includes(i)) return n; const iv = x.q === "5" ? [0, 4, 7] : x.iv; for (let k = 1; k < 7; k++) for (const m of [n.m - k, n.m + k]) if (iv.includes(pcOf(m - x.r))) return { ...n, m }; return n };
  const regB = L => sube(L, V - 24 + (o.alto ? 12 : 0), "conito").map(n => limpia({ ...n, v: .85 })), mas = regB(o.bjMas);
  let bajo = o.bj ? regB(o.bj) : raiz("conito", .9, .75);
  if (mas.length) bajo = [...bajo.map(n => { const s = mas.find(x => x.t >= n.t && x.t < n.t + n.d); return s ? { ...n, d: s.t - n.t - .05 } : n }), ...mas].sort((a, b) => a.t - b.t);
  const mel = sube(o.v1, V), robo = sube(o.v2, V, "z2"), sibi = sube(o.sb, V, "sibi"), piso = o.piso ? raiz("piso", 1, .85) : [], dr = [...o.dr].sort((a, b) => a.t - b.t);
  return { ch, mel, robo, bajo, sibi, piso, dr, dib: [...piso, ...bajo, ...sibi, ...robo, ...mel], pn: piano(ch) };
}
function piano(ch) {
  let prev = [60, 64, 67];
  return ch.map(x => { const pcs = x.iv.map(v => pcOf(x.r + v)), all = [];
    for (let b = 55; b < 67; b++) if (pcs.includes(pcOf(b))) { const v = [b]; for (let m = b + 1; v.length < pcs.length; m++) if (pcs.includes(pcOf(m))) v.push(m); all.push(v) }
    const d = v => v.reduce((s, m) => s + Math.min(...prev.map(q => Math.abs(q - m))), 0) + .05 * Math.abs(v[0] - 60); all.sort((a, b) => d(a) - d(b)); return prev = all[0] });
}
