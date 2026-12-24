// BANDA-REGLA-0 · toda la banda en la misma regla. La voz es la de REGLA-VOZ; aquí se suman C2 (golpes), Conito (bajo) y Sibi (campana).
const IV = { M: [0, 4, 7], m: [0, 3, 7], "5": [0, 7] }, MAY = [0, 2, 4, 5, 7, 9, 11], RIT = [.75, .75, 1, .75, .75];
const gr = g => 12 * Math.floor(g / 7) + MAY[((g % 7) + 7) % 7], SIL = ["da", "di", "du", "ba", "wi"];
const suelo = [[0, "5", 16], [9, "m", 16]];
// notas = [[grado, tiempos]]; null = silencio
const regla = (n, d0 = 0, rit = RIT) => Array.from({ length: n }, (_, i) => [(d0 + i * 2) % 7, rit[i % rit.length]]), vel = (L, k) => L.map(([g, d]) => [g, d / k]);
const pon = (L, t0 = 0) => { let t = t0; return L.map(([g, d], i) => { const n = { t, d: d * (d >= 1.5 ? .92 : .9), m: g === null ? null : gr(g), sil: SIL[i % 5] }; t += d; return n }).filter(n => n.m !== null) };
const para = f => [[f ? 0 : 4, 2.5], [null, 1.5]], frase = f => [...regla(15), ...para(f)], canto = [...frase(0), ...frase(1)], voz1 = pon(canto);
// A: dos compases normales y uno corriendo; la segunda vez corre más
const rafagas = [...regla(10), ...vel(regla(10, 6), 2), ...para(0), ...regla(10), ...vel(regla(15, 6), 3), ...para(1)];
// C2: la batería de siempre, o el bombo en cada nota de la regla (pasos 0, 3, 6, 10 y 13)
const patron = (p, a, b) => Array.from({ length: b - a }, (_, i) => Object.entries(p).flatMap(([z, L]) => L.map(s => ({ t: (a + i) * 4 + s / 4, z })))).flat();
const SIEMPRE = { k: [0, 10], s: [8], h: [0, 2, 4, 6, 8, 10, 12, 14] }, CUENTA = { k: [0, 3, 6, 10, 13], s: [4, 12], h: [0, 2, 4, 6, 8, 10, 12, 14] };
const normal = patron(SIEMPRE, 0, 8), espejo = L => L.map(([g, d]) => [g === null ? null : 11 - g, d]), desde = (L, t) => L.filter(n => n.t >= t - 1e-6), entre = (L, a, b) => L.filter(n => n.t >= a - 1e-6 && n.t < b - 1e-6);
const bajoCanon = pon(canto, 4), sibiEspejo = pon(espejo(canto));
// F: en el hueco de Ziggy (tiempos 14,5 y 30,5) contestan seis semicorcheas de C2 y seis notas rápidas de Conito
const huecos = [14.5, 30.5], responde = huecos.flatMap(t => pon([[4, .25], [6, .25], [1, .25], [3, .25], [5, .25], [0, .25]].map(([g, d], i, L) => [t > 20 && i === 5 ? 5 : g, d]), t)), redoble = huecos.flatMap(t => [0, 1, 2, 3, 4, 5].map(i => ({ t: t + i / 4, z: i === 5 ? "k" : "s" })));
// G: Ziggy cambia cada 3 semicorcheas, Conito cada 4 y Sibi cada 5; coinciden cada 60 (15 tiempos)
const PEN = [0, 1, 2, 4, 5], cuenta = (paso, notas, fase, fin, calla = () => 0, sube = 0) => { const out = []; for (let j = Math.ceil(-fase / paso); fase + j * paso < fin - 1e-6; j++) { const t = fase + j * paso, i = ((j % notas.length) + notas.length) % notas.length; if (t > -1e-6 && !calla(((j % 12) + 12) % 12)) out.push({ t: Math.max(0, t), d: paso * .88, m: gr(notas[i]) + sube, sil: SIL[i % 5] }) } return out };
const cruce = (fase, fin) => ({ v: cuenta(.75, [0, 2, 4, 5, 4], fase, fin, j => j === 4 || j === 5 || j === 10 || j === 11), b: cuenta(1, [0, 4, 5, 4], fase, fin), s: cuenta(1.25, [0, 4, 2, 5], fase, fin, () => 0, 12) });
const sigue = cruce(0, 32), cae = cruce(28, 28), final = m => ({ t: 28, d: 3.2, m, sil: "wa" });
const golpesCruce = (P, fin) => [...P.b.map(n => ({ t: n.t, z: "k" })), ...P.v.map(n => ({ t: n.t, z: "h" })), ...P.s.map(n => ({ t: n.t, z: "s" }))].filter(n => n.t < fin);
const TON = [[0, "5", 32]];
const GROUPS = [
  { t: "Correr solo a ratos", q: "Tu idea: que la velocidad llegue por ráfagas y no a toda la pista.", cs: [
    { t: "Ráfagas", k: -2, bpm: 105, ta: "Sin correr", tb: "Con ráfagas", a: { ch: suelo, v1: voz1 }, b: { ch: suelo, v1: pon(rafagas) }, w: "En B, Ziggy canta dos compases normales, corre en el tercero y para. La primera vez corre al doble; la segunda, al triple.", c: "Ziggy juega «canto matemático» y después la carta de velocidad. Cada vez que la vuelve a jugar, la ráfaga corre más." } ] },
  { t: "Uno a uno", q: "Ziggy canta siempre lo mismo. Cambia lo que hace otro músico con la misma regla.", cs: [
    { t: "C2 marca la cuenta", k: -2, bpm: 105, ta: "Batería de siempre", tb: "El bombo sigue la regla", a: { ch: suelo, v1: voz1 }, b: { ch: suelo, v1: voz1, dr: patron(CUENTA, 0, 8), verDr: 1 }, w: "En B, cada nota de Ziggy cae con un bombo: 3-3-4-3-3. La caja sigue en su sitio.", c: "Ziggy juega «canto matemático»; después, C2 juega una carta de ritmo que copia la cuenta que suena." },
    { t: "Conito llega tarde", k: -2, bpm: 105, ta: "Bajo de siempre", tb: "El bajo, en canon", a: { ch: suelo, v1: voz1 }, b: { ch: suelo, v1: voz1, bj: [{ t: 0, d: 3.8, m: 0 }, ...bajoCanon] }, w: "En B, el bajo canta la melodía de Ziggy un compás después. ¿Te falta el suelo?", c: "Ziggy juega «canto matemático» y, un loop después, Conito juega una carta de canon." },
    { t: "Sibi al otro lado", k: -2, bpm: 105, ta: "Sibi con acordes", tb: "Sibi refleja la voz", a: { ch: suelo, v1: voz1 }, b: { ch: suelo, v1: voz1, sb: sibiEspejo }, w: "En B, el teclado toca la melodía boca abajo a la vez que Ziggy, con el espejo suave.", c: "Ziggy juega «canto matemático»; después, Sibi juega su carta de espejo sobre la voz." } ] },
  { t: "La banda entera", q: "La pregunta grande: si todos siguen la misma regla, ¿suena a banda o a máquina?", cs: [
    { t: "Entran de uno en uno", k: -2, bpm: 105, ta: "Solo Ziggy", tb: "Uno más cada dos compases", a: { ch: suelo, v1: voz1 }, b: { ch: suelo, v1: voz1, dr: [...patron(SIEMPRE, 0, 2), ...patron(CUENTA, 2, 8)], verDr: 1, bj: [{ t: 0, d: 3.8, m: 0 }, { t: 4, d: 3.8, m: 0 }, { t: 8, d: 3.8, m: 0 }, { t: 12, d: 3.8, m: 0 }, ...desde(bajoCanon, 16)], sb: desde(sibiEspejo, 24) }, w: "En B entran C2 en el compás 3, Conito en el 5 y Sibi en el 7.", c: "Cuatro cartas, una por loop: Ziggy, C2, Conito y Sibi, en ese orden." },
    { t: "La banda contesta en la pausa", k: -2, bpm: 105, ta: "La pausa, vacía", tb: "Contestan con una ráfaga", a: { ch: suelo, v1: voz1, dr: patron(CUENTA, 0, 8), verDr: 1 }, b: { ch: suelo, v1: voz1, dr: [...patron(CUENTA, 0, 8).filter(n => n.t % 16 < 14.5 - 1e-6), ...redoble], verDr: 1, bjMas: responde }, w: "Al final de los compases 4 y 8, Ziggy respira. En B, Conito y C2 llenan ese hueco corriendo.", c: "Ziggy juega «canto matemático» y Conito, una carta de respuesta. El redoble de C2 entra solo." },
    { t: "El encuentro", k: -2, bpm: 105, ta: "Cada uno con su cuenta", tb: "Coinciden en el compás 8", a: { ch: TON, v1: sigue.v, bj: sigue.b, sb: sigue.s, dr: golpesCruce(sigue, 32), verDr: 1, sinP: 1 }, b: { ch: TON, v1: [...cae.v, final(0)], bj: [...cae.b, final(0)], sb: [...cae.s, final(12)], dr: [...golpesCruce(cae, 28), { t: 28, z: "k" }, { t: 28, z: "s" }, { t: 28, z: "c" }], verDr: 1, sinP: 1 }, w: "Ziggy cambia cada tres semicorcheas, Conito cada cuatro y Sibi cada cinco. En B, todo encaja para caer juntos en el compás 8.", c: "Las cartas de los tres ya están en juego. Una marca avisa del encuentro, y el Finisher jugado ahí pega más." } ] },
];
const CASES = GROUPS.flatMap(g => g.cs); CASES.forEach((c, i) => { c.id = String.fromCharCode(65 + i); c.todo = 1 });
const lenOf = ch => { const x = ch[ch.length - 1]; return x.beat + x.dur };
function version(c, o) {
  let t = 0; const V = 60 + c.k, ch = o.ch.map(([r, q, d]) => { const x = { r: pcOf(r + c.k), q, iv: IV[q], beat: t, dur: d }; t += d; return x });
  const sube = (L, base, cl) => (L || []).filter(n => n.t < t - 1e-6).map(n => ({ ...n, d: Math.min(n.d, t - n.t - .05), m: n.m + base, cl }));
  let bajo = []; ch.forEach(x => { for (let b = 0; b < x.dur; b += 4) bajo.push({ t: x.beat + b, d: Math.min(4, x.dur - b) - .12, m: 31 + pcOf(x.r - 7), v: b ? .75 : .9 }) });
  const regB = L => sube(L, V - 24, "conito").map(n => ({ ...n, v: .85 })), nuevo = o.bj ? regB(o.bj) : o.bjMas ? regB(o.bjMas) : [];
  if (o.bj) bajo = nuevo; if (o.bjMas) bajo = [...bajo.map(n => { const s = nuevo.find(x => x.t >= n.t && x.t < n.t + n.d); return s ? { ...n, d: s.t - n.t - .05 } : n }), ...nuevo].sort((a, b) => a.t - b.t);
  const mel = sube(o.v1, V), sibi = sube(o.sb, V, "sibi"), dr = [...(o.dr || normal)].sort((a, b) => a.t - b.t);
  const dib = [...mel, ...sibi, ...nuevo, ...(o.verDr ? dr.filter(n => n.z === "k").map(n => ({ t: n.t, d: .2, m: 29, cl: "cdos" })) : [])];
  return { ch, mel, robo: [], bajo, sibi, dr, dib, pn: piano(ch), sinP: o.sinP };
}
function piano(ch) {
  let prev = [60, 64, 67];
  return ch.map(x => { const pcs = x.iv.map(v => pcOf(x.r + v)), all = [];
    for (let b = 55; b < 67; b++) if (pcs.includes(pcOf(b))) { const v = [b]; for (let m = b + 1; v.length < pcs.length; m++) if (pcs.includes(pcOf(m))) v.push(m); all.push(v) }
    const d = v => v.reduce((s, m) => s + Math.min(...prev.map(q => Math.abs(q - m))), 0) + .05 * Math.abs(v[0] - 60); all.sort((a, b) => d(a) - d(b)); return prev = all[0] });
}
