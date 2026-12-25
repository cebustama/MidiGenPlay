// BANDA-REGLA-1 · la banda matemática, segunda parte: suelo, respuesta, segunda voz y las dos manos de Sibi.
// La regla es la de BANDA-REGLA-0: terceras sobre 3-3-4-3-3; tres compases y uno para parar y respirar.
const IV = { M: [0, 4, 7], m: [0, 3, 7], "5": [0, 7] }, MAY = [0, 2, 4, 5, 7, 9, 11], RIT = [.75, .75, 1, .75, .75];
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
// la respuesta de BassRulePlanner: seis semicorcheas en la pausa, con el salto de la regla, hasta la fundamental
const responde = P => P.flatMap(t => pon([4, 6, 1, 3, 5, t > 20 ? 5 : 0].map(g => [g, .25]), t));
const base = { ch: suelo, v1: voz1, dr: CUENTA };
const GROUPS = [
  { t: "Conito, el bajo", q: "Ziggy canta siempre lo mismo. Conito puede repetirlo más tarde, o contestar cuando Ziggy respira.", cs: [
    { t: "¿Quién sostiene la canción?", ta: "Nadie", tb: "Sibi, con la mano izquierda", a: { ...base, bj: conito(4) }, b: { ...base, bj: conito(4), piso: 1 }, w: "Conito deja su trabajo de bajista y repite la melodía de Ziggy un compás después. En B, Sibi toca abajo la nota principal de cada acorde.", p: "¿A B ya no le falta suelo?" },
    { t: "¿Cuánto contesta Conito?", ta: "Una pausa sí y otra no", tb: "En todas las pausas", a: { ...base, bjMas: responde([30.5]) }, b: { ...base, bjMas: responde([14.5, 30.5]) }, w: "Aquí Conito toca de bajista normal. Ziggy respira al final de los compases 4 y 8, y Conito mete ahí seis notas rápidas.", p: "¿Se hace esperar en A, o cansa en B? Si sobra siempre, dilo también." } ] },
  { t: "La segunda voz de Ziggy", q: "Ziggy tiene dos gargantas: una suena a la izquierda y otra a la derecha.", cs: [
    { t: "¿Cuándo entra?", ta: "Un compás después", tb: "Medio compás después", a: { ...base, v2: canon(4) }, b: { ...base, v2: canon(2) }, w: "Las dos voces cantan lo mismo, como en un canon de colegio. En B se persiguen más de cerca y sus golpes se encajan unos entre otros.", p: "¿Cuál se sigue mejor?" },
    { t: "¿Qué sílabas canta?", ta: "Las mismas: da, di, du", tb: "Las suyas: no, na, lu", a: { ...base, v2: canon(4) }, b: { ...base, v2: canon(4, SIL2) }, w: "Solo cambian las sílabas de la segunda voz. Las de B son más blandas.", p: "¿Se distinguen mejor las dos voces en B?" } ] },
  { t: "Sibi, los teclados", q: "Cuando Conito va por libre, Sibi tiene dos trabajos posibles, y puede que no quepan juntos.", cs: [
    { t: "Suelo o espejo", ta: "Sostiene abajo", tb: "Le da la vuelta a la voz", a: { ...base, bj: conito(4), piso: 1 }, b: { ...base, bj: conito(4), sb: espejo }, w: "En los dos, Conito va un compás tarde. En A, Sibi sostiene los graves. En B los suelta y toca arriba la melodía al revés: si Ziggy sube, Sibi baja.", p: "Si solo puede hacer una cosa, ¿cuál?" },
    { t: "Una mano o las dos", ta: "Solo el suelo", tb: "Suelo y espejo", a: { ...base, bj: conito(4), piso: 1 }, b: { ...base, bj: conito(4), piso: 1, sb: espejo }, w: "En B, la mano izquierda sostiene y la derecha hace el espejo.", p: "¿Suena más rico o ya es demasiado?" } ] },
  { t: "Todos a la vez", q: "La segunda voz y Conito quieren entrar en el mismo momento.", cs: [
    { t: "Dos entradas o tres", ta: "Conito entra con la segunda voz", tb: "Conito entra un compás después que ella", a: { ...base, v2: canon(4), bj: conito(4), piso: 1 }, b: { ...base, v2: canon(4), bj: conito(8), piso: 1 }, w: "En A, Conito dobla a la segunda voz por abajo. En B hay tres entradas: Ziggy, su segunda voz y Conito, una en cada compás.", p: "¿Suena a banda o a máquina?" } ] },
];
const CASES = GROUPS.flatMap(g => g.cs); CASES.forEach((c, i) => { c.id = String.fromCharCode(65 + i); c.todo = 1; c.k = -2; c.bpm = 105 });
const lenOf = ch => { const x = ch[ch.length - 1]; return x.beat + x.dur };
function version(c, o) {
  let t = 0; const V = 60 + c.k, ch = o.ch.map(([r, q, d]) => { const x = { r: pcOf(r + c.k), q, iv: IV[q], beat: t, dur: d }; t += d; return x });
  const sube = (L, base, cl) => (L || []).filter(n => n.t < t - 1e-6).map(n => ({ ...n, d: Math.min(n.d, t - n.t - .05), m: n.m + base, cl }));
  const raiz = (cl, v1, v2) => ch.flatMap(x => Array.from({ length: x.dur / 4 }, (_, i) => ({ t: x.beat + i * 4, d: 3.88, m: 31 + pcOf(x.r - 7), v: i ? v2 : v1, cl })));
  const regB = L => sube(L, V - 24, "conito").map(n => ({ ...n, v: .85 })), mas = regB(o.bjMas);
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
