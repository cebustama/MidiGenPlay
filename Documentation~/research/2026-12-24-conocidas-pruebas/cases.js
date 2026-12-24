// CONOCIDAS-1 · ocho melodías o ruedas de dominio público: tal cual (A) y con sorpresa (B).
// Acordes: [semitonos sobre la tónica, calidad, tiempos]. Melodía: grado mayor con b/#, ' octava arriba, , octava abajo, :tiempos (1 si falta).
const IV = { M: [0, 4, 7], m: [0, 3, 7], "7": [0, 4, 7, 10], d: [0, 3, 6], "5": [0, 7] };
const GR = { 1: 0, 2: 2, 3: 4, 4: 5, 5: 7, 6: 9, 7: 11 };
const s2 = L => L.map(([r, q]) => [r, q, 2]), s3 = L => L.map(([r, q]) => [r, q, 3]);
const canon = s2([[0, "M"], [7, "M"], [9, "m"], [4, "m"], [5, "M"], [0, "M"], [5, "M"], [7, "M"]]), canonM = "3:2 2:2 1:2 7,:2 6,:2 5,:2 6,:2 7,:2";
const folia = s3([[0, "m"], [7, "M"], [0, "m"], [10, "M"], [3, "M"], [10, "M"], [0, "m"], [7, "M"]]), sar = g => g.split(" ").map(x => `${x}:1 ${x}:2`).join(" ");
const quintas = s2([[0, "m"], [5, "m"], [10, "M"], [3, "M"], [8, "M"], [2, "d"], [7, "M"], [0, "m"]]);
const lamento = [[0, "m", 2], [7, "M", 2], [7, "m", 2], [5, "M", 2], [5, "m", 2]], lamentoFin = [[7, "M", 4], [7, "7", 2]];
const od1 = "3 3 4 5 5 4 3 2 1 1 2 3 3:1.5 2:.5 2:2", od2 = "3 3 4 5 5 4 3 2 1 1 2 3 2:1.5 1:.5 1:2", men = s => s.replace(/3/g, "b3");
const odA = [[0, "M", 4], [7, "M", 4], [0, "M", 4], [7, "M", 4]], odB = [[0, "M", 4], [7, "M", 4], [0, "M", 4], [7, "M", 2], [0, "M", 2]];
const gr12 = "1:.5 2:.5 b3:.5 4:.5 5:.5 b3:.5 5:1 #4:.5 2:.5 #4:1 4:.5 b2:.5 4:1", gr34 = "1:.5 2:.5 b3:.5 4:.5 5:.5 b3:.5 5:.5 1':.5 b7:.5 5:.5 b3:.5 5:.5 b7:2", gruta = [[0, "5", 12], [3, "M", 4]];
const fr14 = "1 2 3 1 1 2 3 1 3 4 5:2 3 4 5:2";
const GROUPS = [
  { t: "Ruedas que ya conoces", q: "La primera vuelta suena como siempre. En B, la segunda se sale del camino.", cs: [
    { t: "El canon de Pachelbel", k: 2, bpm: 84, al: "toda", ta: "Tal cual", tb: "Acaba en suspiro", a: { ch: [...canon, ...canon], mel: canonM + " " + canonM }, b: { ch: [...canon, ...canon.slice(0, 5), [5, "m", 2], [0, "M", 4]], mel: canonM + " 3:2 2:2 1:2 7,:2 6,:2 b6,:2 5,:4" }, w: "En B, la segunda vuelta cambia el final por IV–iv–I, y la melodía baja con él. Escucha los compases 7 y 8." },
    { t: "La Folía", k: 2, bpm: 105, al: "raiz", bar: 3, ta: "Tal cual", tb: "Sale a mayor", a: { ch: [...folia, ...folia.slice(0, 6), [0, "m", 2], [7, "M", 1], [0, "m", 3]], mel: sar("1 7, 1 2 b3 2 1 7,") + " " + sar("1 7, 1 2 b3 2") + " 1:2 7,:1 1:3" }, b: { ch: [...folia, ...folia.slice(0, 4), ...s3([[8, "M"], [10, "M"], [0, "M"], [0, "M"]])], mel: sar("1 7, 1 2 b3 2 1 7,") + " " + sar("1 7, 1 2 1 2") + " 3:6" }, w: "Ibérica, de hace unos cinco siglos, en 3/4. En B, los cuatro últimos compases suben hasta un final mayor, como al terminar un nivel." },
    { t: "La rueda de quintas", k: 7, bpm: 84, al: "raiz", ta: "Menor las dos veces", tb: "La segunda, en mayor", a: { ch: [...quintas, ...quintas] }, b: { ch: [...quintas, ...s2([[0, "M"], [5, "M"], [11, "d"], [4, "m"], [9, "m"], [2, "m"], [7, "M"], [0, "M"]])] }, w: "La cadena de la «Passacaglia» de Haendel. En B, los mismos pasos cambian de modo. ¿Se reconoce la segunda vuelta?" },
    { t: "El lamento", k: 7, bpm: 84, al: "toda", ta: "Vuelve a empezar", tb: "La caída acaba en mayor", a: { ch: [...lamento, ...lamentoFin, ...lamento, ...lamentoFin] }, b: { ch: [...lamento, ...lamentoFin, ...lamento, [0, "M", 6]] }, w: "Un bajo que baja por semitonos, usado desde el siglo XVII. En B baja igual, pero lo recibe un acorde mayor." } ] },
  { t: "Melodías que ya conoces", q: "Cuatro formas de jugar con una melodía: cambiar el modo, los acordes, el músico o el motivo.", cs: [
    { t: "Himno de la alegría: otro modo", k: 2, bpm: 105, al: "raiz", ta: "Mayor las dos veces", tb: "La segunda, en menor", a: { ch: [...odA, ...odB], mel: od1 + " " + od2 }, b: { ch: [...odA, [0, "m", 4], [7, "M", 4], [0, "m", 4], [7, "M", 2], [0, "m", 2]], mel: od1 + " " + men(od2) }, w: "El mismo dibujo con la tercera bajada. Mahler hizo algo así con «Fray Santiago» en su Primera sinfonía." },
    { t: "Himno de la alegría: otros acordes", k: 2, bpm: 105, al: "raiz", ta: "Acordes de siempre", tb: "Cambia el suelo", a: { ch: [...odA, ...odB], mel: od1 + " " + od2 }, b: { ch: [...odA, [9, "m", 4], [4, "m", 4], [5, "M", 4], [7, "M", 2], [8, "M", 2]], mel: od1 + " " + od2 }, w: "La melodía no cambia ni una nota. En B cambian los acordes de la segunda frase, y la última nota cae donde no esperas." },
    { t: "En la gruta: otro músico", k: 11, bpm: 126, al: "raiz", ta: "Canta siempre la voz", tb: "El bajo se la roba", a: { ch: [...gruta, ...gruta], mel: gr12 + " " + gr34 + " " + gr12 + " " + gr34 }, b: { ch: [...gruta, ...gruta], mel: gr12 + " " + gr34 + " " + "0:8 " + gr34, robo: { t: 16, mel: gr12 } }, w: "El tema de Grieg. En B, el bajo toca los compases 5 y 6 y la voz lo termina. Sería Conito quitándole la melodía a Ziggy." },
    { t: "Fray Santiago: el motivo", k: 0, bpm: 105, al: "raiz", ta: "La canción entera", tb: "Solo queda el motivo", a: { ch: [[0, "M", 32]], mel: fr14 + " 5:.5 6:.5 5:.5 4:.5 3 1 5:.5 6:.5 5:.5 4:.5 3 1 1 5, 1:2 1 5, 1:2" }, b: { ch: [[0, "M", 16], [9, "m", 4], [5, "M", 4], [0, "M", 4], [7, "M", 2], [0, "M", 2]], mel: fr14 + " 1' 7 6 1' 6 5 4 6 3 4 5:2 2 7, 1:2" }, w: "En B, la canción se corta a la mitad. Sus cuatro primeras notas vuelven boca abajo, y luego otra vez más abajo. ¿Sigues oyendo que es ella?" } ] },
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
