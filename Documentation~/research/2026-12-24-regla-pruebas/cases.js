// REGLA-VOZ-0 · melodías con regla en la voz de Ziggy, a una y a dos voces.
// Una figura recorre la escala dando siempre el mismo salto (en grados); el ritmo es 3-3-4-3-3.
const IV = { M: [0, 4, 7], m: [0, 3, 7], "5": [0, 7], c: [0, 5, 10] }, MAY = [0, 2, 4, 5, 7, 9, 11], RIT = [.75, .75, 1, .75, .75];
const gr = g => 12 * Math.floor(g / 7) + MAY[((g % 7) + 7) % 7], SIL = ["da", "di", "du", "ba", "wi"];
const suelo = [[0, "5", 16], [9, "m", 16]], par = [[0, "M", 4], [2, "m", 4]], ida = [...par, ...par, [5, "M", 4], [0, "M", 4], [0, "M", 4], [7, "M", 1], [0, "M", 3]];
// notas = [[grado, tiempos]]; la sílaba va con la posición en la figura
const regla = (salto, n, rit = RIT, d0 = 0) => Array.from({ length: n }, (_, i) => [(d0 + i * salto) % 7, rit[i % rit.length]]);
const pon = (L, t0 = 0, f = gr, sil) => { let t = t0; const out = L.map(([g, d], i) => { const n = { t, d: d * (d >= 1.5 ? .92 : .9), m: g === null ? null : f(g), sil: sil || SIL[i % 5] }; t += d; return n }).filter(n => n.m !== null); out.fin = t; return out };
const doce = Array.from({ length: 40 }, (_, i) => [(i * 5) % 12, RIT[i % 5]]);
// B: los tres primeros compases de cada cuatro siguen la regla; el cuarto se para en una nota del acorde y respira
const fraseada = (() => { const L = []; for (let f = 0; f < 2; f++) { for (let i = 0; i < 15; i++) L.push([(i * 3) % 7, RIT[i % 5]]); L.push([f ? 0 : 4, 2.5], [null, 1.5]) } return L })();
// C: motivo dos veces, motivo boca abajo dos veces (la segunda, un grado más abajo), motivo y cierre
const mot = [0, 2, 4, 6, 4], mot2 = [1, 3, 5, 3, 1], con = (L, k = 0) => L.map((g, i) => [g + k, RIT[i]]);
const sorpresa = [...con(mot), ...con(mot2), ...con(mot), ...con(mot2), ...con(mot.map(g => 7 - g)), ...con(mot.map(g => 6 - g)), ...con(mot), [1, 1], [0, 3]];
const machaca = [0, 1, 2, 3].flatMap(() => [...con(mot), ...con(mot2)]);
// D: el ejercicio. El piano da el acorde y la voz sube y baja por cuartas; cada dos compases, medio tono más arriba
const ejer = [0, 1, 2, 3].flatMap(k => [[null, 1], [k, 1], [k + 5, 1], [k + 10, 1], [k + 5, 1], [k, 2.5], [null, .5]]);
const T3 = regla(2, 40), RECTO = Array(32).fill(0).map((_, i) => [(i * 2) % 7, 1]);
const GROUPS = [
  { t: "Una regla, una voz", q: "La figura recorre la escala siempre con el mismo salto. Los dos sonidos que te gustaron, ahora cantados.", cs: [
    { t: "Terceras o cuartas, cantadas", k: -2, bpm: 105, ta: "Saltos de tercera", tb: "Saltos de cuarta", a: { ch: suelo, v1: pon(T3) }, b: { ch: suelo, v1: pon(regla(3, 40)) }, w: "Las mismas notas de antes, con la voz de Ziggy. ¿Sigue ganando A como melodía? ¿Se entienden los saltos de B?", c: "Una carta de Ziggy, sola." },
    { t: "Que las cuartas respiren", k: -2, bpm: 105, ta: "La regla sin parar", tb: "La regla con frases", a: { ch: suelo, v1: pon(regla(3, 40)) }, b: { ch: suelo, v1: pon(fraseada) }, w: "B canta tres compases de regla y se para en el cuarto, en una nota del acorde. ¿Deja de sonar a ejercicio?", c: "Una carta de Ziggy. La pausa sería un ajuste de la carta." },
    { t: "Una regla que te sorprende", k: -2, bpm: 105, ta: "El motivo repetido", tb: "Motivo, vuelta y regreso", a: { ch: [...par, ...par, ...par, ...par], v1: pon(machaca) }, b: { ch: ida, v1: pon(sorpresa) }, w: "La lección de Fray Santiago: oyes el motivo dos veces, a mitad se pone boca abajo y al final vuelve a casa.", c: "Ziggy juega la carta. La vuelta entra sola, sin otra carta." },
    { t: "Ejercicio de voz", k: -3, bpm: 105, ta: "Doce notas sueltas", tb: "Doce notas como ejercicio", a: { ch: suelo, v1: pon(doce, 0, g => g) }, b: { ch: [0, 1, 2, 3].map(k => [k, "c", 8]), v1: pon(ejer, 0, g => g, "ma"), seco: 1 }, w: "Tu idea del contexto. En B el piano da el acorde y Ziggy calienta la voz, medio tono más arriba cada vez.", c: "Una carta de Ziggy. Al jugarla, la banda se calla y queda el piano de Sibi." } ] },
  { t: "Dos voces con regla", q: "La segunda voz sale de la primera por una cuenta. En estéreo: la primera a un lado y la segunda al otro.", cs: [
    { t: "Una voz o dos en paralelo", k: -3, bpm: 105, ta: "Una voz", tb: "Dos, a una tercera", a: { ch: suelo, v1: pon(T3) }, b: { ch: suelo, v1: pon(T3), v2: pon(T3.map(([g, d]) => [g + 2, d])) }, w: "La segunda voz canta siempre dos notas más arriba en la escala. Es la opción más sencilla.", c: "Ziggy juega la carta de regla y después Doble Armonía." },
    { t: "Un compás tarde", k: -3, bpm: 105, ta: "En paralelo", tb: "En canon", a: { ch: suelo, v1: pon(T3), v2: pon(T3.map(([g, d]) => [g + 2, d])) }, b: { ch: suelo, v1: pon(T3), v2: pon(regla(2, 35), 4) }, w: "La segunda canta lo mismo, pero entra un compás después. Con esta regla caen siempre a cuatro o cinco notas de distancia, casi siempre cómodas.", c: "Ziggy juega la carta de regla y, un loop después, una carta de canon." },
    { t: "La segunda voz, en el espejo", k: -3, bpm: 105, ta: "En paralelo", tb: "En espejo", a: { ch: suelo, v1: pon(T3), v2: pon(T3.map(([g, d]) => [g + 2, d])) }, b: { ch: suelo, v1: pon(T3), v2: pon(T3.map(([g, d]) => [11 - g, d])) }, w: "Cuando una sube, la otra baja, con el espejo suave de Sibi. Rozan a ratos: ¿tensión buena o choque?", c: "Ziggy juega la carta de regla; después, una carta de espejo de Sibi sobre la segunda voz." },
    { t: "Cada voz con su cuenta", k: -3, bpm: 105, ta: "Al mismo ritmo", tb: "Tres contra cuatro", a: { ch: suelo, v1: pon(RECTO), v2: pon(RECTO.map(([g, d]) => [g + 2, d])) }, b: { ch: suelo, v1: pon(RECTO), v2: pon(Array.from({ length: 42 }, (_, i) => [[4, 5, 7, 8, 9][i % 5], .75])) }, w: "En B, la primera cambia de nota en cada tiempo y la segunda cada tres cuartos de tiempo. Coinciden una vez cada tres tiempos.", c: "Ziggy juega la carta de regla con Robot C2 en escena: él marca la segunda cuenta." } ] },
];
const CASES = GROUPS.flatMap(g => g.cs); CASES.forEach((c, i) => { c.id = String.fromCharCode(65 + i); c.todo = 1 });
const lenOf = ch => { const x = ch[ch.length - 1]; return x.beat + x.dur };
function version(c, o) {
  let t = 0; const V = 60, ch = o.ch.map(([r, q, d]) => { const x = { r: pcOf(r + c.k), q, iv: IV[q], beat: t, dur: d }; t += d; return x }), bajo = [];
  const sube = (L, z2) => (L || []).filter(n => n.t < t - 1e-6).map(n => ({ ...n, d: Math.min(n.d, t - n.t - .05), m: n.m + V + c.k, z2 }));
  ch.forEach(x => { for (let b = 0; b < x.dur; b += 4) bajo.push({ t: x.beat + b, d: Math.min(4, x.dur - b) - .12, m: 31 + pcOf(x.r - 7), v: b ? .75 : .9 }) });
  return { ch, mel: sube(o.v1), robo: sube(o.v2, 1), bajo, pn: piano(ch), seco: o.seco };
}
function piano(ch) {
  let prev = [60, 64, 67];
  return ch.map(x => { const pcs = x.iv.map(v => pcOf(x.r + v)), all = [];
    for (let b = 55; b < 67; b++) if (pcs.includes(pcOf(b))) { const v = [b]; for (let m = b + 1; v.length < pcs.length; m++) if (pcs.includes(pcOf(m))) v.push(m); all.push(v) }
    const d = v => v.reduce((s, m) => s + Math.min(...prev.map(q => Math.abs(q - m))), 0) + .05 * Math.abs(v[0] - 60); all.sort((a, b) => d(a) - d(b)); return prev = all[0] });
}
