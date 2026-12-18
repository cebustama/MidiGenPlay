// node check.js : vuelca cada caso y comprueba que A y B difieren, que la nota del modo aparece y que no hay solapes.
const fs = require("fs"), vm = require("vm"), path = require("path");
const ctx = { console, MC: require("D:/Projects/ALWTTT25/Docs/reference/taller-melodia/motor-canto.js") }; vm.createContext(ctx);
vm.runInContext(["modo.js", "cases.js"].map(f => fs.readFileSync(path.join(__dirname, f), "utf8")).join("\n") + "\nthis.X={CASES,melodia,MODO}", ctx);
const { CASES, melodia, MODO } = ctx.X; let bad = 0; const seen = {};
for (const c of CASES) {
  const A = melodia(c, c.a), B = melodia(c, c.b), s = x => x.notas.map(n => `${n.beat}:${n.midi - x.tonica}/${n.dur}`).join(" ");
  const cnt = x => x.notas.filter(n => n.color).length, any = x => x.notas.filter(n => ((n.midi - x.tonica) % 12 + 12) % 12 === MODO[c.m].pc).length;
  const errs = [];
  if (s(A) === s(B)) errs.push("A = B"); if (cnt(B) < 1) errs.push("sin nota del modo"); if (cnt(B) <= cnt(A) && !c.b.hold) errs.push("B no destaca más");
  const k = c.m + s(B); if (seen[k]) errs.push("igual que " + seen[k]); seen[k] = c.id;
  for (const x of [A, B]) x.notas.forEach((n, i) => { if (!(n.dur > 0) || !isFinite(n.midi)) errs.push("nota rota"); const q = x.notas[i + 1]; if (q && n.beat + n.dur > q.beat + 1e-6) errs.push("solape en " + n.beat); });
  const leap = x => Math.max(...x.notas.slice(1).map((n, i) => Math.abs(n.midi - x.notas[i].midi)));
  if ((B.notas[B.notas.length - 1].midi - B.tonica) % 12) errs.push("no acaba en la tónica");
  bad += errs.length; console.log(c.id, c.t, `| destacadas ${cnt(A)}→${cnt(B)} (total ${any(A)}→${any(B)}) salto máx ${leap(A)}→${leap(B)}`, errs.length ? "  <<< " + errs.join(", ") : "");
  if (process.argv[2] === c.id || process.argv[2] === "all") console.log("  A", s(A), "\n  B", s(B));
}
console.log(CASES.length, "casos,", bad, "avisos"); process.exitCode = bad ? 1 : 0;
