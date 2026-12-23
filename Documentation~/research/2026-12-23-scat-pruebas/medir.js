// node medir.js : ¿se cierran las consonantes y se distinguen las vocales a tempo de swing?
const MC = require("D:/Projects/ALWTTT25/Docs/reference/taller-melodia/motor-canto.js"), { VOCES } = require("./voces.js");
const FR = "du wap du dip du wap ski bi di bap shu bi du wa ba da ba du dat zu bi zu bi du ya".split(" ");
function notas(bpm, sil, base, corta) { const q = 60 / bpm, out = []; let b = 0;
  for (let i = 0; i < sil.length; i++) { const on = i % 2 === 0, d = on ? 2 / 3 : 1 / 3; out.push({ start: .3 + b * q, end: .3 + (b + d * (corta || .97)) * q, note: base + [0, 2, 4, 5, 7, 5, 4, 2][i % 8], vel: on ? 100 : 84, sil: sil[i] }); b += d; } return out; }
const db = x => 20 * Math.log10(Math.max(x, 1e-6)), rms = (a, i, j) => { let s = 0; i = Math.max(0, i | 0); j = Math.min(a.length, j | 0); for (let k = i; k < j; k++) s += a[k] * a[k]; return Math.sqrt(s / Math.max(1, j - i)); };
function band(a, i, n, f0, f1) { let s = 0; for (let f = f0; f <= f1; f += 100) { let re = 0, im = 0; for (let k = 0; k < n; k++) { const w = .5 - .5 * Math.cos(2 * Math.PI * k / n), x = (a[i + k] || 0) * w, p = 2 * Math.PI * f * k / 48000; re += x * Math.cos(p); im += x * Math.sin(p); } s += re * re + im * im; } return 10 * Math.log10(s + 1e-12); }
let t0 = Date.now(), aud = 0;
for (const [nom, V] of Object.entries(VOCES)) for (const bpm of [110, 150]) {
  const base = nom === "rasposa" ? 46 : 60, ns = notas(bpm, FR, base), r = MC.cantarV2(ns, V, { seed: 1 }); aud += r.audio.length / 48000;
  let cierra = 0, oc = 0, dip = [], fl = [];
  ns.forEach((n, i) => { const c = MC.CONS[MC.parseSilaba(n.sil).onset[0]]; if (!c) return;
    const sn = r.snaps.filter(s => s.t > n.start - .1 && s.t < n.start + .02), idx = Math.round(c.i * r.snaps[0].n / 44);
    const m = Math.min(...sn.map(s => Math.min(...Array.from(s.d.slice(Math.max(0, idx - 2), idx + 3)))));
    if (c.d === 0) { oc++; if (m <= .05) cierra++; }
    if (i) { const v0 = rms(r.audio, (n.start - .14) * 48000, (n.start - .1) * 48000), v1 = rms(r.audio, (n.start + .05) * 48000, (n.start + .1) * 48000); let lo = 1; for (let t = n.start - .08; t < n.start + .01; t += .005) lo = Math.min(lo, rms(r.audio, t * 48000, (t + .01) * 48000)); dip.push(db(Math.min(v0, v1)) - db(lo)); } });
  const vs = {}; for (const v of ["du", "di", "da"]) { const a = MC.cantarV2(notas(bpm, Array(8).fill(v), base), V, { seed: 1 }); aud += a.audio.length / 48000; const i = ((.3 + 60 / bpm * .35) * 48000) | 0; vs[v] = band(a.audio, i, 2400, 1700, 3200) - band(a.audio, i, 2400, 200, 800); }
  dip.sort((a, b) => a - b);
  console.log(nom.padEnd(8), bpm, `oclusivas que cierran ${cierra}/${oc}`, `| hueco mediano ${dip[dip.length >> 1].toFixed(1)} dB (mín ${dip[0].toFixed(1)})`, `| agudos−graves u ${vs.du.toFixed(0)} i ${vs.di.toFixed(0)} a ${vs.da.toFixed(0)} dB`);
}
console.log("coste:", ((Date.now() - t0) / 1000 / aud).toFixed(2), "s por s de audio");
