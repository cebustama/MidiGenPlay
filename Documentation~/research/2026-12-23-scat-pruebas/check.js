// node check.js [caso|all] : A ≠ B, sin solapes ni notas rotas, carreras presentes, registro razonable; y el audio de cada lado suena.
const fs = require("fs"), vm = require("vm"); const MC = require("./build/motor-canto.js"), ctx = { console }; vm.createContext(ctx);
vm.runInContext(["voces.js", "melodias.js", "scat.js", "cases.js"].map(f => fs.readFileSync(f, "utf8").replace(/^if \(typeof module.*$/m, "")).join("\n") + "\nthis.X={CASES,lado,VOCES,GROUPS}", ctx);
const { CASES, lado, VOCES } = ctx.X; let bad = 0;
const [P, K] = (process.env.PARTE || "0/1").split("/").map(Number);
for (const c of CASES.filter((_, i) => i % K === P)) { const L = { a: lado(c, c.a), b: lado(c, c.b) }, e = [], info = [];
  const s = n => n.map(x => [x.b, x.d, x.midi, x.sil]).join(); if (s(L.a) === s(L.b) && c.a.dic === c.b.dic) e.push("A = B");
  for (const k of ["a", "b"]) { const n = L[k]; let r = 1, mr = 1, salto = 0;
    n.forEach((x, i) => { if (!(x.d > 0) || !isFinite(x.midi) || !x.sil) e.push("nota rota"); const y = n[i + 1]; if (!y) return; if (x.b + x.d > y.b + 1e-6) e.push(k + " solape en " + x.b); salto = Math.max(salto, Math.abs(y.midi - x.midi)); r = y.b - x.b <= .7 ? r + 1 : 1; mr = Math.max(mr, r); });
    if (salto > 14) e.push(k + " salto " + salto); if (c[k].car && mr < 6) e.push(k + " sin carreras"); const q = 60 / 132, a = MC.cantarV2(n.map(x => ({ start: .15 + x.b * q, end: .15 + (x.b + x.d) * q - .001, note: x.midi, vel: x.v, sil: x.sil })), { ...VOCES[c.v], dic: c[k].dic }, { seed: 1 }).audio;
    let ss = 0, pk = 0; for (const x of a) { ss += x * x; pk = Math.max(pk, Math.abs(x)); } if (!(pk > .03)) e.push(k + " muda");
    const m = n.map(x => x.midi); info.push(`${k}: ${n.length} notas, racha ${mr}, salto ${salto}, ${Math.min(...m)}–${Math.max(...m)}, formas ${[...new Set(n.map(x => x.forma).filter(Boolean))]} pico ${pk.toFixed(2)}`); }
  bad += e.length; console.log(c.id, c.t, "|", info.join(" | "), e.length ? " <<< " + e.join(", ") : "");
  if ([c.id, "all"].includes(process.argv[2])) for (const k of ["a", "b"]) console.log("   ", k, L[k].map(x => x.sil + (x.f ? " |" : "")).join(" ")); }
console.log(CASES.length, "casos,", bad, "avisos"); process.exitCode = bad ? 1 : 0;
