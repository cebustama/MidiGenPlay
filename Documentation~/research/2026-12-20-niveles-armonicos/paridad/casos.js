// MGP-HARM-LEVEL-1 (V3) · vuelca las ENTRADAS de la prueba de oro del taller armónico (los acordes ya leídos de cada
// progresión del catálogo) para que el arnés de C# corra ProgressionLevelArranger sobre ellas y compare con
// oro-v4.json (sin semilla) y oro-v5.json (semillas) tal como los escribió el taller.
// Uso: node casos.js [ruta a taller-armonia]   ->   casos.json
const fs = require("fs"), path = require("path"), vm = require("vm");
const dir = process.argv[2] || "D:/Projects/ALWTTT25/Docs/reference/taller-armonia";
const tpl = fs.readFileSync(path.join(dir, "template.html"), "utf8");
const idx = fs.readFileSync(path.join(dir, "index.html"), "utf8");
const lib = idx.match(/const LIB = (\[.*?\]);\r?\n/s)[1];
const a = tpl.indexOf("/* ---------- theory"), b = tpl.indexOf("/* ---------- state");
const code = "const LIB = " + lib + ";\nconst $ = () => null;\n" + tpl.slice(a, b) +
  "\nthis.api = {LIB, parse, arrange, INTENSIDAD, V3: PERILLAS_V3, romanOf, setMode: m => { mode = m; }, fmtDur};";
const ctx = {}; vm.createContext(ctx); vm.runInContext(code, ctx);
const { LIB, parse, arrange, INTENSIDAD, V3, romanOf, setMode, fmtDur } = ctx.api;
const textOf = e => e.text || e.events.map(([s, len, pc, fam]) => { const q = ({min:"min",min7:"m7",maj6:"6",min6:"m6"})[fam] || fam; return romanOf(pc, q) + (len !== 4 ? " (" + fmtDur(len/4) + ")" : ""); }).join(" – ");
const show = vs => vs.map(v => v.seq.map(c => c.rest ? `S(${fmtDur(c.dur)})` :
  romanOf(c.pc, c.q) + `(${fmtDur(c.dur)})` + (c.add ? "+" : "") + (c.col ? "*" : "") + (c.why ? "[" + c.why + "]" : "")).join(" ")).join(" || ");
const progs = [], escalera = {}, perillas = {};
for (const e of LIB.filter(x => x.origin !== "musiclab")) {
  setMode(e.mode);
  const chords = parse(textOf(e)).chords;
  progs.push({ name: e.name, mode: e.mode, chords: chords.map(c => c.rest ? { rest: true, dur: c.dur } : { pc: c.pc, q: c.q, dur: c.dur }) });
  // extra (no está en los oros del taller): la escalera de intensidad 0–6 y perillas sueltas, generadas aquí con el mismo arrange()
  for (let it = 0; it < INTENSIDAD.length; it++) for (const B of [3, 4]) for (const s of [null, 7]) {
    const st = INTENSIDAD[it], P = { 2: { ...V3[2] }, 3: { ...V3[3] } };
    if (st.lvl > 1) Object.assign(P[st.lvl], st.over || {});
    escalera[`${e.name} | ${e.mode} | I${it} | ${B}/4 | ${s === null ? "sin" : "s" + s}`] = show(arrange(chords, st.lvl, 3, B, P, s === null ? undefined : s));
  }
  const VAR = [["cromatico", 2, { paso: "cromatico" }], ["fiel", 2, { paso: "cromatico", remateFiel: true }], ["triadas", 2, { color: "triadas", paso: "no" }],
    ["deslizado", 3, { remate: "deslizado" }], ["iiV", 2, { remate: "iiV", iiDelDestino: false }], ["nuevo", 2, { preferirAcordeNuevo: true, presupuesto: 2 }],
    ["rico", 3, { remate: "rico", iiDelDestino: false }], ["sinDescenso", 3, { protegeDescenso: false }], ["sinDescenso2", 2, { protegeDescenso: false, sus4: false }], ["simple3", 3, { remate: "simple", paso: "clasico", sus4: true }]];
  for (const [nom, lvl, over] of VAR) for (const s of [null, 42]) {
    const P = { 2: { ...V3[2] }, 3: { ...V3[3] } }; Object.assign(P[lvl], over);
    perillas[`${e.name} | ${e.mode} | ${nom} | ${s === null ? "sin" : "s" + s}`] = { lvl, over, seed: s, out: show(arrange(chords, lvl, 3, 4, P, s === null ? undefined : s)) };
  }
}
fs.writeFileSync(path.join(__dirname, "casos.json"), JSON.stringify({ progs, escalera, perillas }, null, 1));
console.log(progs.length, "progresiones,", Object.keys(escalera).length, "casos de escalera,", Object.keys(perillas).length, "de perillas -> casos.json");
