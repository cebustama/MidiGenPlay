// Turns the test list in juego.body.part into juego.json, the Card Bench test battery
// (format: ALWTTT25/Docs/reference/Herramientas_de_prueba.md, «Test battery»).
// Usage: node to_json.js  (run by build.py)
const fs = require("fs"), path = require("path");
const src = fs.readFileSync(path.join(__dirname, "juego.body.part"), "utf8");
const a = src.indexOf("const PREP=["), b = src.indexOf("const recipe=");
const e = src.indexOf("\n", b);
const code = src.slice(a, e) + "\n;({PREP,T,TESTS,recipe})";
const { PREP, T, recipe } = eval(code);
const plain = s => String(s).replace(/<\/?b>/g, "**").replace(/<[^>]+>/g, "").replace(/&nbsp;/g, " ");
let group = "";
const tests = [];
for (const t of T) {
  if (t.g) { group = plain(t.g); continue; }
  if (!t.id) continue;
  tests.push({
    n: +t.id, group, title: plain(t.t), case: t.page || "",
    listen: plain(t.listen || ""),
    a: recipe(t, "A"), b: recipe(t, "B"),
  });
}
const out = {
  id: "WH1B-JUEGO",
  title: "WH-1b · Harmonic rhythm in game",
  setup: [{ label: "Prepare WH-1b test material", menu: "ALWTTT/Sesiones/WH-1b ▸ Preparar pruebas de ritmo armónico" }],
  before: PREP.map(plain),
  tests,
};
fs.writeFileSync(path.join(__dirname, "juego.json"), JSON.stringify(out, null, 2) + "\n", "utf8");
console.log("juego.json", tests.length, "tests");
