// node parity.js : vuelca entradas y salidas de listen() para la paridad con MelodyListenPlanner.cs.
// Escribe paridad/listen-cases.json. Cada caso de la página × varias opciones (las del caso, cada
// opción sola, todas juntas y respirar con 50 %). El C# (paridad/, `dotnet run -c Release`) las compara.
const fs = require("fs"), vm = require("vm"), path = require("path");
const R = "D:/Projects/MidiGenPlay/MidiGenPlay/Documentation~/research/";
const ctx = { console, Math, JSON, Object, Array, Map, Set, Number, String };
ctx.MC = require("D:/Projects/ALWTTT25/Docs/reference/taller-melodia/motor-canto.js");
ctx.PATTERNS = JSON.parse(fs.readFileSync(path.join(__dirname, "patterns.json"), "utf8"));
ctx.CARTAS = JSON.parse(fs.readFileSync(path.join(__dirname, "cartas", "cartas-notas.json"), "utf8"));
vm.createContext(ctx);
const src = [R + "2026-11-26-wh1a-pruebas/planner.js", R + "2026-11-28-wh1b-pruebas/hrplan.js", R + "2026-11-28-wh1d-pruebas/drumplan.js", path.join(__dirname, "listen.js"), path.join(__dirname, "cases.js")]
  .map(f => fs.readFileSync(f, "utf8").replace(/if \(typeof module[^\n]*\n?/g, "")).join("\n;\n");
// bandOf: lo mismo que compute(cs, "on") hasta antes de listen(), con pcsAt como tabla.
const extra = `
function bandOf(cs) {
  const pr = PROG[cs.p];
  const R = hrRender(pr.ch, { bpb: BPB, fig: "Block", plan: cs.hr || null, bassFollow: true, nNotes: k => pr.V[k].length });
  const T = tileDrums(cs, R.len);
  let drums = T.hits;
  if (R.plan) drums = drMark(drums, R.plan, cs.m || { kick: "move" });
  const acc = accents(drums, T.fills);
  let claims = [];
  if (cs.stabs) ({ claims } = chordStabs(R.chords, acc, R.ev, .6));
  const pcs = R.ev.map((e, i) => ({ t: R.plan ? R.plan[i].at : e.start, pcs: pr.ch[e.k].pcs }));
  return { acc, fills: T.fills, plan: R.plan, claims, pcsTable: pcs, pcsAt: pcsAtFn(R, pr), bpb: BPB };
}
this.__C = { CASES, bandOf, melody, listen, LISTEN_DEF };`;
vm.runInContext(src + "\n;" + extra, ctx);
const { CASES, bandOf, melody, listen } = ctx.__C;

const SOLO = [
  { breatheFill: true }, { breatheFill: true, breatheChance: .5, seed: 7 }, { breatheFill: true, breatheChance: .5, seed: 12345 },
  { land: true }, { reinforce: true }, { magnet: true }, { hold: true },
  { antKick: "all" }, { antKick: "half" }, { dodgeSnare: true },
  { push: true }, { push: true, fit: true }, { push: true, fit: true, lead: true }, { push: true, fit: true, lead: true, breath: true },
  { fit: true }, { band: "avoid" }, { band: "double" }, { band: "double", stab: true }, { band: "doubleTurn", stab: true },
  { turns: true },
];
const ALL = { breatheFill: true, breatheChance: .7, seed: 3, land: true, reinforce: true, magnet: true, hold: true, antKick: "half", dodgeSnare: true, push: true, fit: true, lead: true, breath: true, band: "avoid", turns: false };
const r4 = x => Math.round(x * 1e9) / 1e9;
const out = [];
for (const cs of CASES) {
  const band = bandOf(cs), mel = melody(cs);
  const opts = [cs.o, ...SOLO, ALL, Object.assign({}, ALL, { band: "doubleTurn", stab: true, turns: true })];
  for (const o of opts) {
    const res = listen(mel, band, o);
    out.push({
      id: cs.id, opt: o,
      notes: mel.map(n => ({ s: n.s, d: n.d, m: n.m, v: n.v, bar: n.bar, fin: !!n.fin, firma: !!n.firma })),
      band: {
        acc: band.acc.map(a => ({ b: a.b, w: a.w, fill: !!a.fill, k: !!a.k, sn: !!a.sn, cr: !!a.cr })),
        fills: band.fills, claims: band.claims, bpb: band.bpb,
        plan: (band.plan || []).map(p => ({ nominal: p.nominal, at: p.at, ant: p.ant, breath: p.breath || 0 })),
        pcs: band.pcsTable,
      },
      out: res.map(n => ({ s: r4(n.s), d: r4(n.d), m: n.m, v: n.v })),
    });
  }
}
fs.mkdirSync(path.join(__dirname, "paridad"), { recursive: true });
fs.writeFileSync(path.join(__dirname, "paridad", "listen-cases.json"), JSON.stringify(out));
console.log(`${out.length} casos → paridad/listen-cases.json`);
