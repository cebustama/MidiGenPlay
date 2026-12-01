// node dump.js [caso] : vuelca el plan de cada caso (A frente a B) para comprobarlo antes de publicar.
const fs = require("fs"), vm = require("vm"), path = require("path");
const R = "D:/Projects/MidiGenPlay/MidiGenPlay/Documentation~/research/", V7 = R + "2026-11-30-v7-pruebas/";
const ctx = { console, Math, JSON, Object, Array, Map, Set, Number, String };
ctx.MC = require("D:/Projects/ALWTTT25/Docs/reference/taller-melodia/motor-canto.js");
ctx.PATTERNS = JSON.parse(fs.readFileSync(V7 + "patterns.json", "utf8"));
ctx.CARTAS = JSON.parse(fs.readFileSync(V7 + "cartas/cartas-notas.json", "utf8"));
vm.createContext(ctx);
// PHR = el motor de frases del Taller de bajo (paridad con BassPhrasePlanner.cs)
const tb = fs.readFileSync("D:/Projects/ALWTTT25/Docs/reference/taller-bajo/template.html", "utf8");
const phr = tb.slice(tb.indexOf("const PHR = (() => {"), tb.indexOf("/*/ENGINE*/"));
const src = [R + "2026-11-26-wh1a-pruebas/planner.js", R + "2026-11-28-wh1b-pruebas/hrplan.js", R + "2026-11-28-wh1d-pruebas/drumplan.js", path.join(__dirname, "listen.js"), path.join(__dirname, "answer.js"), path.join(__dirname, "cases.js")]
  .map(f => fs.readFileSync(f, "utf8").replace(/if \(typeof module[^\n]*\n?/g, "")).join("\n;\n");
vm.runInContext(phr + "\n;" + src + "\n;this.__C={CASES:ALLCASES,compute,PROG};", ctx);
const { CASES, compute } = ctx.__C;
const NN = ["C","Db","D","Eb","E","F","Gb","G","Ab","A","Bb","B"];
const fm = ns => ns.map(n => `${+n.s.toFixed(2)}${NN[n.m%12]}${Math.floor(n.m/12)-1}/${+n.d.toFixed(2)}${n.mv?"*":""}${n.atk?">":""}${n.ans?"~":""}${n.dead?"x":""}@${n.v}`).join(" ");
const only = process.argv[2];
const sigs = {};
for (const cs of CASES) {
  if (only && cs.id !== only) continue;
  const a = compute(cs, "off"), b = compute(cs, "on");
  const ma = fm(a.mel), mb = fm(b.mel), ba = fm(a.bass), bb = fm(b.bass);
  const over = b.bass.filter((n, i) => i > 0 && !n.dead && b.bass[i - 1].s + b.bass[i - 1].d > n.s + 1e-6).length;
  console.log(`== ${cs.id} ${cs.t} | voz ${a.mel.length}->${b.mel.length} ${ma !== mb ? "CAMBIA" : "igual"} | bajo ${a.bass.length}->${b.bass.length} ${ba !== bb ? "CAMBIA" : "igual"} (${b.bass.filter(n => n.ans).length} de respuesta, ${over} solapes)${ma === mb && ba === bb ? " IGUAL!!" : ""}`);
  if (only) { console.log("VOZ A ", ma); console.log("VOZ B ", mb); console.log("BAJO A", ba); console.log("BAJO B", bb); if (a.plan) console.log("PLAN", a.plan.map(p => `${p.nominal}->${p.at}`).join(" ")); console.log("FILLS", JSON.stringify(a.fills)); }
  const k = mb + "|" + bb; sigs[k] = (sigs[k] || []).concat(cs.id);
}
for (const v of Object.values(sigs)) if (v.length > 1) console.log("MISMO B:", v.join(","));
