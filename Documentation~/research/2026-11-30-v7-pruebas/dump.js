// node dump.js : vuelca el plan de cada caso (apagado frente a encendido) para comprobarlo antes de publicar.
const fs = require("fs"), vm = require("vm"), path = require("path");
const R = "D:/Projects/MidiGenPlay/MidiGenPlay/Documentation~/research/";
const ctx = { console, Math, JSON, Object, Array, Map, Set, Number, String };
ctx.MC = require("D:/Projects/ALWTTT25/Docs/reference/taller-melodia/motor-canto.js");
ctx.PATTERNS = JSON.parse(fs.readFileSync(path.join(__dirname, "patterns.json"), "utf8"));
ctx.CARTAS = JSON.parse(fs.readFileSync(path.join(__dirname, "cartas", "cartas-notas.json"), "utf8"));
vm.createContext(ctx);
const src = [R + "2026-11-26-wh1a-pruebas/planner.js", R + "2026-11-28-wh1b-pruebas/hrplan.js", R + "2026-11-28-wh1d-pruebas/drumplan.js", path.join(__dirname, "listen.js"), path.join(__dirname, "cases.js")]
  .map(f => fs.readFileSync(f, "utf8").replace(/if \(typeof module[^\n]*\n?/g, "")).join("\n;\n");
vm.runInContext(src + "\n;this.__C={CASES,compute,PROG};", ctx);
const { CASES, compute, PROG } = ctx.__C;
const NN = ["C","Db","D","Eb","E","F","Gb","G","Ab","A","Bb","B"];
const fm = ns => ns.map(n => `${+n.s.toFixed(2)}${NN[n.m%12]}${Math.floor(n.m/12)-1}/${+n.d.toFixed(2)}${n.mv?"*":""}${n.hl?"_":""}${n.uni?"=":""}${n.fit?"!":""}`).join(" ");
const only = process.argv[2];
const sigs = {};
for (const cs of CASES) {
  if (only && cs.id !== only) continue;
  const a = compute(cs, "off"), b = compute(cs, "on");
  const sa = fm(a.mel), sb = fm(b.mel);
  const changed = sa !== sb || JSON.stringify(a.bass) !== JSON.stringify(b.bass);
  console.log(`== ${cs.id} ${cs.t} | notes ${a.mel.length}->${b.mel.length} | ${changed ? "CAMBIA" : "IGUAL!!"} | claims ${a.claims.length} | fills ${a.fills.length}`);
  if (only) { console.log("OFF", sa); console.log("ON ", sb); console.log("ACC", a.acc.filter(x=>x.w>=.6).map(x=>`${+x.b.toFixed(2)}${x.k?"k":""}${x.sn?"s":""}${x.cr?"c":""}${x.fill?"f":""}`).join(" ")); if (a.plan) console.log("PLAN", a.plan.map(p=>`${p.nominal}->${p.at}`).join(" ")); console.log("CLAIMS", a.claims.join(" ")); }
  sigs[sb] = (sigs[sb] || []).concat(cs.id);
}
for (const [k, v] of Object.entries(sigs)) if (v.length > 1) console.log("MISMO ENCENDIDO:", v.join(","));
const d=CASES.find(c=>c.id==="D");const va=compute(d,"off").mel.map(n=>n.v).join(","),vb=compute(d,"on").mel.map(n=>n.v).join(",");console.log("D vel off",va);console.log("D vel on ",vb);
