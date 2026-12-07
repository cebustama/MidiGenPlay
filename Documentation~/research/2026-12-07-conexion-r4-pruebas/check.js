// node check.js [caso] : vuelca el plan de cada caso (A frente a B) y comprueba lo que su texto promete.
const fs = require("fs"), vm = require("vm"), path = require("path");
const R = path.join(__dirname, "..") + "/", V7 = R + "2026-11-30-v7-pruebas/", VX = R + "2026-12-01-v7x-pruebas/";
const ctx = { console, Math, JSON, Object, Array, Map, Set, Number, String };
ctx.MC = require("D:/Projects/ALWTTT25/Docs/reference/taller-melodia/motor-canto.js");
ctx.PATTERNS = JSON.parse(fs.readFileSync(V7 + "patterns.json", "utf8"));
ctx.CARTAS = JSON.parse(fs.readFileSync(V7 + "cartas/cartas-notas.json", "utf8"));
vm.createContext(ctx);
const tb = fs.readFileSync("D:/Projects/ALWTTT25/Docs/reference/taller-bajo/template.html", "utf8");
const phr = tb.slice(tb.indexOf("const PHR = (() => {"), tb.indexOf("/*/ENGINE*/"));
const files = [R + "2026-11-26-wh1a-pruebas/planner.js", R + "2026-11-28-wh1b-pruebas/hrplan.js", R + "2026-11-28-wh1d-pruebas/drumplan.js", VX + "listen.js", VX + "answer.js", path.join(__dirname, "r4.js"), path.join(__dirname, "helpers.js")];
const src = files.map(f => fs.readFileSync(f, "utf8").replace(/if \(typeof module[^\n]*\n?/g, "")).join("\n;\n");
vm.runInContext(phr + "\n;" + src + "\n;this.__C={CASES,compute,PROG,r4Stat};", ctx);
const { CASES, compute, r4Stat } = ctx.__C;
const NN = ["C","Db","D","Eb","E","F","Gb","G","Ab","A","Bb","B"];
const fm = ns => ns.map(n => `${+n.s.toFixed(2)}${n.m !== undefined ? NN[n.m % 12] + (Math.floor(n.m / 12) - 1) : "k" + n.k}/${+n.d.toFixed(2)}${n.af ? "^" : ""}${n.ans ? "~" : ""}${n.pedal ? "_" : ""}${n.dead ? "x" : ""}@${n.v}`).join(" ");
const fd = hs => hs.map(h => `${h.i}${+h.b.toFixed(2)}@${h.v}`).join(" ");
const only = process.argv[2]; let bad = 0; const sigs = {};
const fail = (cs, m) => { bad++; console.log(`  !! ${cs.id}: ${m}`); };
const same = (a, b) => a.length === b.length && a.every((x, i) => Math.abs(x - b[i]) < 1e-4);
for (const cs of CASES) {
  if (only && cs.id !== only) continue;
  const a = compute(cs, "off"), b = compute(cs, "on");
  const S = c => [fm(c.mel), fm(c.bass), fm(c.chords), fd(c.drums)];
  const sa = S(a), sb = S(b), ch = ["voz", "bajo", "acordes", "batería"].filter((_, i) => sa[i] !== sb[i]);
  console.log(`== ${cs.id} ${cs.t}\n   cambia: ${ch.join(", ") || "NADA"} | golpes A ch${a.chHits.length}/bs${a.bsHits.length} B ch${b.chHits.length}/bs${b.bsHits.length} | fills A ${JSON.stringify(a.fills)} B ${JSON.stringify(b.fills)} | voz ${b.vary.n}n ${b.vary.pitches}alt ${Math.round(b.vary.change * 100)}%`);
  if (!ch.length) fail(cs, "A y B suenan igual");
  for (const c of [a, b]) {
    if (!c.mel.length || !c.bass.length || !c.chords.length || !c.drums.length) fail(cs, "una pista muda");
    const ov = c.bass.filter((n, i) => i > 0 && !n.dead && c.bass[i - 1].s + c.bass[i - 1].d > n.s + 1e-6).length; if (ov) fail(cs, `bajo con ${ov} solapes`);
    if (c.bass.some(n => n.d <= 0) || c.chords.some(n => n.d <= 0)) fail(cs, "duración ≤ 0");
  }
  const F = cs.fb && cs.fb.uni;
  if (F === "bassCopies" && !same(b.chHits, b.bsHits)) fail(cs, "el bajo no copia exactamente a los acordes");
  if (F === "chordsCopy" && !same(b.chHits, b.bsHits)) fail(cs, "los acordes no copian exactamente al bajo");
  if (F === "sum" && !b.chHits.every(x => b.bsHits.some(y => Math.abs(x - y) < 1e-4))) fail(cs, "al bajo le falta un golpe de los acordes");
  if (F === "bar4") { const l = h => h.filter(x => Math.floor(x / 4 + 1e-9) % 4 === 3); if (!same(l(b.chHits), l(b.bsHits))) fail(cs, "el compás 4 no va al unísono"); }
  if (F && same(a.chHits, a.bsHits) && a.chHits.length) fail(cs, "A ya iba al unísono");
  if (cs.db && cs.db.fill === "none" && b.fills.length) fail(cs, "B tiene fill");
  if (cs.db && cs.db.fill === "close") { const f = b.fills[0], sn = b.drums.filter(h => h.fill && h.b >= f.s && h.b < f.e).map(h => h.b), bn = [...new Set(b.bass.filter(n => n.s >= f.s - 1e-6 && n.s < f.e - 1e-6).map(n => n.s))]; if (!same(sn, bn)) fail(cs, `el fill no sigue al bajo: ${sn} vs ${bn}`); }
  if (cs.ab && cs.ab.fill === "rest") for (const f of b.fills) { const from = f.s + (cs.ab.restFrom || 0); if (b.bass.some(n => n.ans && n.s >= from - 1e-6 && n.s < f.e - 1e-6)) fail(cs, "el bajo toca donde debía callar"); }
  if (cs.aa && cs.aa.fill === "rest") for (const f of a.fills) if (a.bass.some(n => n.ans && n.s >= f.s - 1e-6 && n.s < f.e - 1e-6)) fail(cs, "A: el bajo toca en el fill");
  if (only) { console.log("VOZ   ", sb[0]); console.log("BAJO A", sa[1]); console.log("BAJO B", sb[1]); console.log("ACOR A", sa[2]); console.log("ACOR B", sb[2]); console.log("BAT B ", fd(b.drums.filter(h => h.b >= 12 && h.b < 16))); console.log(r4Stat(cs, 100).replace(/<[^>]+>/g, " ")); }
  const k = sb.join("|"); sigs[k] = (sigs[k] || []).concat(cs.id);
}
for (const v of Object.values(sigs)) if (v.length > 1) console.log("MISMO B:", v.join(","));
console.log(bad ? `FALLOS: ${bad}` : `OK: ${CASES.length} casos`);
process.exit(bad ? 1 : 0);
