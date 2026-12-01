// node parity.js : vuelca entradas y salidas de listen() y bassAnswer() para la paridad con
// MelodyListenPlanner.cs y BassAnswerPlanner.cs. Escribe paridad/listen-cases.json y paridad/answer-cases.json.
// El C# (paridad/, `dotnet run -c Release`) las compara.
const fs = require("fs"), vm = require("vm"), path = require("path");
const R = "D:/Projects/MidiGenPlay/MidiGenPlay/Documentation~/research/", V7 = R + "2026-11-30-v7-pruebas/";
const ctx = { console, Math, JSON, Object, Array, Map, Set, Number, String };
ctx.MC = require("D:/Projects/ALWTTT25/Docs/reference/taller-melodia/motor-canto.js");
ctx.PATTERNS = JSON.parse(fs.readFileSync(V7 + "patterns.json", "utf8"));
ctx.CARTAS = JSON.parse(fs.readFileSync(V7 + "cartas/cartas-notas.json", "utf8"));
vm.createContext(ctx);
const tb = fs.readFileSync("D:/Projects/ALWTTT25/Docs/reference/taller-bajo/template.html", "utf8");
const phr = tb.slice(tb.indexOf("const PHR = (() => {"), tb.indexOf("/*/ENGINE*/"));
const src = [R + "2026-11-26-wh1a-pruebas/planner.js", R + "2026-11-28-wh1b-pruebas/hrplan.js", R + "2026-11-28-wh1d-pruebas/drumplan.js", path.join(__dirname, "listen.js"), path.join(__dirname, "answer.js"), path.join(__dirname, "cases.js")]
  .map(f => fs.readFileSync(f, "utf8").replace(/if \(typeof module[^\n]*\n?/g, "")).join("\n;\n");
// partsOf: lo mismo que compute() hasta antes de listen() y bassAnswer(), con pcsAt como tabla.
const extra = [
  "function partsOf(cs, hrOn, fillOn, stabsOn) {",
  "  const c2 = Object.assign({}, cs, { hr: hrOn ? E8 : null, fill: fillOn ? 1 : 0, stabs: stabsOn ? 1 : 0 });",
  "  const pr = PROG[c2.p];",
  "  const R = hrRender(pr.ch, { bpb: BPB, fig: 'Block', plan: c2.hr || null, bassFollow: true, nNotes: k => pr.V[k].length });",
  "  const T = tileDrums(c2, R.len);",
  "  let drums = T.hits;",
  "  if (R.plan) drums = drMark(drums, R.plan, c2.m || { kick: 'move' });",
  "  const acc = accents(drums, T.fills);",
  "  let claims = [];",
  "  if (c2.stabs) ({ claims } = chordStabs(R.chords, acc, R.ev, .6));",
  "  const pcs = R.ev.map((e, i) => ({ t: R.plan ? R.plan[i].at : e.start, pcs: pr.ch[e.k].pcs }));",
  "  const band = { acc, fills: T.fills, plan: R.plan, claims, pcsTable: pcs, pcsAt: pcsAtFn(R, pr), bpb: BPB };",
  "  const mel0 = melody(c2);",
  "  return { band, mel0, bass: f => baseBass(Object.assign({}, c2, f), R, pr), actx: o => answerCtx(c2, R, pr, T, drums, acc, mel0, o) };",
  "}",
  "this.__C = { CASES: ALLCASES, partsOf, listen, bassAnswer };",
].join("\n");
vm.runInContext(phr + "\n;" + src + "\n;" + extra, ctx);
const { CASES, partsOf, listen, bassAnswer } = ctx.__C;
const r9 = x => Math.round(x * 1e9) / 1e9;

// ---------- listen ----------
const SOLO = [
  { breatheFill: true }, { breatheFill: true, breatheChance: .5, seed: 7 }, { breatheFill: true, breatheChance: .5, seed: 12345 },
  { land: true }, { magnet: true }, { hold: true }, { antKick: "all" }, { antKick: "half" }, { dodgeSnare: true },
  { push: true }, { push: true, fit: true }, { push: true, fit: true, lead: true }, { push: true, fit: true, lead: true, breath: true },
  { push: true, pushAttack: 12 }, { push: true, fit: true, pushAttack: 24 }, { push: true, fit: true, pushAttack: 12, pushGap: .25 },
  { push: true, fit: true, lead: true, pushAttack: 40, pushGap: .5 },
  { fit: true }, { band: "avoid" }, { band: "double" }, { band: "double", stab: true }, { band: "doubleTurn", stab: true }, { turns: true },
];
const ALL = { breatheFill: true, breatheChance: .7, seed: 3, land: true, magnet: true, hold: true, antKick: "half", dodgeSnare: true, push: true, fit: true, lead: true, breath: true, pushAttack: 12, pushGap: .25, band: "avoid", turns: false };
const L = [];
for (const cs of CASES) for (const [hr, fill, stabs] of [[!!cs.hr, !!cs.fill, !!cs.stabs], [true, true, true]]) {
  const P = partsOf(cs, hr, fill, stabs), band = P.band, mel = P.mel0;
  const opts = [cs.la, cs.lb, ...SOLO, ALL, Object.assign({}, ALL, { band: "doubleTurn", stab: true, turns: true })].filter(Boolean);
  for (const o of opts) {
    const res = listen(mel, band, o);
    L.push({
      id: cs.id, opt: o,
      notes: mel.map(n => ({ s: n.s, d: n.d, m: n.m, v: n.v, bar: n.bar, fin: !!n.fin, firma: !!n.firma })),
      band: {
        acc: band.acc.map(a => ({ b: a.b, w: a.w, fill: !!a.fill, k: !!a.k, sn: !!a.sn, cr: !!a.cr })),
        fills: band.fills, claims: band.claims, bpb: band.bpb,
        plan: (band.plan || []).map(p => ({ nominal: p.nominal, at: p.at, ant: p.ant, breath: p.breath || 0 })),
        pcs: band.pcsTable,
      },
      out: res.map(n => ({ s: r9(n.s), d: r9(n.d), m: n.m, v: n.v })),
    });
  }
}
fs.mkdirSync(path.join(__dirname, "paridad"), { recursive: true });
fs.writeFileSync(path.join(__dirname, "paridad", "listen-cases.json"), JSON.stringify(L));

// ---------- answer ----------
const AOPT = [
  { phrase: "arch" }, { phrase: "walk" }, { phrase: "phrases", style: "rock", seed: 7 }, { phrase: "phrases", style: "funk", seed: 11 },
  { phrase: "phrases", style: "ballad", seed: 3 }, { phrase: "arch", octave: 12 }, { phrase: "arch", bars: 1 }, { phrase: "walk", bars: 1 },
  { phrase: "arch", fill: "rest" }, { phrase: "walk", fill: "rest", octave: 12 }, { phrase: "phrases", style: "pop", seed: 5, fill: "rest" },
  { phrase: "arch", fill: "pedal" }, { phrase: "walk", fill: "pedal", octave: 12, octaveFrom: 1 }, { phrase: "phrases", style: "funk", seed: 5, fill: "pedal", vel: 120 },
  { phrase: "arch", octave: 12, octaveFrom: 1 }, { phrase: "echo" }, { phrase: "echo", fill: "pedal", octave: 12, octaveFrom: 1 }, { phrase: "echo", bars: 1, vel: 100 },
  { phrase: "echo", fill: "rest", vel: 127 }, { phrase: "echo", from: 1, bars: 1, phraseBars: 2 }, { phrase: "phrases", style: "rock", seed: 7, vel: 100 },
  { phrase: "arch", from: 3, bars: 1 }, { phrase: "walk", from: 0, bars: 4 }, { phrase: "arch", phraseBars: 2, from: 1, bars: 1 },
  { phrase: "arch", vel: 110, velOff: 70 },
];
const A = [];
for (const cs of CASES) for (const hr of [false, true]) for (const fill of [false, true]) for (const flags of [{}, { pulse: 1 }, { bassLead: "A" }]) {
  const P = partsOf(cs, hr, fill, false), base = P.bass(flags);
  for (const o of AOPT) {
    const c = P.actx(o), res = bassAnswer(base, c, o);
    A.push({
      id: cs.id, opt: o,
      base: base.map(n => ({ s: n.s, d: n.d, m: n.m, v: n.v, dead: !!n.dead, push: !!n.push })),
      ctx: { bpb: c.bpb, len: c.len, chords: c.chords, fills: c.fills,
        plan: (c.plan || []).map(p => ({ nominal: p.nominal, at: p.at, ant: p.ant })),
        phr: (c.phr || []).map(n => ({ s: n.s, d: n.d, m: n.m, v: n.v, dead: !!n.dead })),
        call: o.phrase === "echo" ? (c.call || []).map(n => ({ s: n.s, d: n.d, m: n.m, v: n.v })) : [] },
      out: res.map(n => ({ s: r9(n.s), d: r9(n.d), m: n.m, v: n.v, ans: !!n.ans })),
    });
  }
}
fs.writeFileSync(path.join(__dirname, "paridad", "answer-cases.json"), JSON.stringify(A));
console.log(`${L.length} casos de listen y ${A.length} de answer → paridad/`);
