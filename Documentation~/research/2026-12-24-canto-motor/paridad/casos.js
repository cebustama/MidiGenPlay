// Vuelca las líneas que oyó Claudio (REGLA-VOZ-0, BANDA-REGLA-0) para compararlas con el motor: node casos.js
const fs = require("fs"), path = require("path"), R = path.join(__dirname, "..", "..");
const lee = (d, q) => new Function("pcOf", fs.readFileSync(path.join(R, d, "cases.js"), "utf8") + `;return {${q}}`)(x => ((x % 12) + 12) % 12);
const banda = lee("2026-12-24-banda-regla-pruebas", "canto,rafagas"), voz = lee("2026-12-24-regla-pruebas", "fraseada");
// [grado, tiempos], null = silencio -> [inicio, duración que suena, grado]
const notas = L => { let t = 0; return L.map(([g, d]) => { const n = [t, d * (d >= 1.5 ? .92 : .9), g]; t += d; return n }).filter(n => n[2] !== null) };
fs.writeFileSync(path.join(__dirname, "canto.json"), JSON.stringify([
  { id: "terceras que respiran", step: 2, burst: 0, n: notas(banda.canto) },
  { id: "terceras con ráfagas", step: 2, burst: 3, n: notas(banda.rafagas) },
  { id: "cuartas que respiran", step: 3, burst: 0, n: notas(voz.fraseada) }]));
