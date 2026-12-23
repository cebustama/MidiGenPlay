// node medir-diccion.js : golpe de la consonante (2–6 kHz al soltar, frente a la vocal) con y sin dicción; y que dic = 0 es el motor de siempre.
const A = require("D:/Projects/ALWTTT25/Docs/reference/taller-melodia/motor-canto.js"), B = require("./build/motor-canto.js"), { VOCES } = require("./voces.js");
function hp(a, f) { const k = Math.exp(-2 * Math.PI * f / 48000), o = new Float32Array(a.length); let y = 0, x0 = 0; for (let i = 0; i < a.length; i++) { y = k * (y + a[i] - x0); x0 = a[i]; o[i] = y; } return o; }
const rms = (a, t0, t1) => { let s = 0, i = t0 * 48000 | 0, j = t1 * 48000 | 0; for (let k = i; k < j; k++) s += a[k] * a[k]; return Math.sqrt(s / (j - i)); }, db = x => 20 * Math.log10(x + 1e-7);
const sil = "du bi du ba di bap da bi du dit ba dop".split(" "), med = l => l.sort((a, b) => a - b)[l.length >> 1];
for (const [nom, V] of Object.entries(VOCES)) { const b = nom === "rasposa" ? 46 : 60;
  const ns = sil.map((s, i) => ({ start: .3 + i * .22, end: .3 + i * .22 + .21, note: b + [0, 2, 4, 5][i % 4], vel: 96, sil: s }));
  const a0 = A.cantarV2(ns, V, { seed: 1 }).audio, b0 = B.cantarV2(ns, V, { seed: 1 }).audio; let eq = a0.length === b0.length; for (let i = 0; eq && i < a0.length; i++) eq = a0[i] === b0[i];
  let s = nom.padEnd(8) + ` dic 0 idéntico: ${eq}`;
  for (const dic of [0, .6, 1.2, 2]) { const a = B.cantarV2(ns, { ...V, dic }, { seed: 1 }).audio, h = hp(hp(a, 2000), 2000); let pk = 0; for (const x of a) pk = Math.max(pk, Math.abs(x));
    const g = med(ns.map(n => db(rms(h, n.start - .02, n.start + .02)) - db(rms(h, n.start + .06, n.start + .11)))), cod = med(ns.filter(n => /[ptk]$/.test(n.sil)).map(n => db(rms(a, n.start + .06, n.start + .1)) - db(rms(a, n.end - .035, n.end))));
    s += ` | dic ${dic}: golpe ${g.toFixed(1)} dB, corte de coda ${cod.toFixed(0)} dB, pico ${pk.toFixed(2)}`; }
  console.log(s); }
