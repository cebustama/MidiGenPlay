// node casos.js : vuelca modoColor() (modo.js, la versión oída) para la paridad con MelodyFigurePlanner.ApplyMode.
const fs = require("fs"), vm = require("vm"), path = require("path"), D = path.join(__dirname, "..");
const ctx = { console, MC: require("D:/Projects/ALWTTT25/Docs/reference/taller-melodia/motor-canto.js") }; vm.createContext(ctx);
vm.runInContext(["modo.js", "cases.js"].map(f => fs.readFileSync(path.join(D, f), "utf8")).join("\n") + "\nthis.X={MODO,modoColor,P0,VAMP,REAL}", ctx);
const { MODO, modoColor, P0, VAMP, REAL } = ctx.X, MC = ctx.MC, out = [];
MC.PROGRESIONES.vamp = VAMP; for (const m in REAL) MC.PROGRESIONES["real" + m] = REAL[m];
const OPT = [["resolve", 2], ["resolve", 1], ["close", 2], ["both", 2], ["both", 1]];
for (const m in MODO) for (const fig of MC.FIGURAS.filter(f => f !== "Rise Up (exacto)")) for (const pr of ["vamp", "real" + m]) for (let seed = 1; seed <= 20; seed++) for (const [how, every] of OPT) {
  const p = Object.assign({}, P0, { figura: fig, escala: m, progresion: pr, semilla: seed, tonica: 60, densidad: .3 + .03 * seed, direccion: ["sube", "baja", "arco", "valle"][seed % 4] });
  const prog = MC.PROGRESIONES[pr], ns = modoColor(MC.componer(p).notas, m, prog, { how, every });
  out.push({ p, how, every, esc: MC.ESCALAS[m], prog, notas: ns.map(n => [n.beat, n.dur, n.grado, n.vel]) });
}
fs.writeFileSync(path.join(__dirname, "modo-cases.json"), JSON.stringify(out)); console.log(out.length, "casos");
