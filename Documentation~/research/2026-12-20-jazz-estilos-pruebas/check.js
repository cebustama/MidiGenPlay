// node check.js [v]: vuelca los planes y comprueba duración, registro, 3.ª y 7.ª, y que A y B difieren.
const fs = require("fs"), vm = require("vm"), path = require("path"), ctx = { console }; vm.createContext(ctx);
vm.runInContext(["../2026-12-18-cuartas-pruebas/cuartas.js", "cases.js"].map(f => fs.readFileSync(path.join(__dirname, f), "utf8")).join("\n") + "\nthis.X={CASES,plan,golpes,chordsOf,lenOf,P,IV}", ctx);
const { CASES, plan, golpes, chordsOf, lenOf, P, IV } = ctx.X, N = ["C", "Db", "D", "Eb", "E", "F", "Gb", "G", "Ab", "A", "Bb", "B"], nm = v => v.map(m => N[m % 12] + (Math.floor(m / 12) - 1)).join(" ");
const BARS = { blues3: 12, bebop: 12, bebop8: 8, menor: 12, footprints: 12, oleo: 8, misty: 8, green: 10, soul: 8, cantaloupe: 8 };
let bad = 0; for (const p in P) if (lenOf({ p }) !== BARS[p] * 4) { bad++; console.log("<<<", p, "dura", lenOf({ p }) / 4) }
for (const c of CASES) { const er = [], S = [c.a, c.b].map(o => { const p = plan(c, o); return { o, p, ch: chordsOf(c, o), g: golpes(c, o, p) } });
  if (JSON.stringify([S[0].g, S[0].ch, !!c.a.resp]) === JSON.stringify([S[1].g, S[1].ch, !!c.b.resp])) er.push("A = B");
  for (const { o, p, ch, g } of S) { const L = lenOf(o);
    if (Math.abs(p.reduce((a, h) => a + h.dur, 0) - L) > 1e-9) er.push("duración");
    g.forEach(h => { if (h.t < 0 || h.t >= L || !h.v) er.push("golpe fuera") });
    p.forEach(h => { const x = ch[h.ci], has = i => h.v.some(m => ((m - x.r) % 12 + 12) % 12 === i); if (h.up) return;
      if (h.v.some((m, i) => i && m <= h.v[i - 1])) er.push("cruce"); if (h.v[0] < 48 || h.v[h.v.length - 1] > 84) er.push("registro " + nm(h.v));
      if (!has(IV[x.q][1])) er.push("sin 3.ª " + x.q); if (/^(m7|7|m7b5)$/.test(x.q) && !has(10)) er.push("sin 7.ª " + x.q) }) }
  bad += er.length; console.log(c.id, c.t, "| golpes", S[0].g.length, S[1].g.length, er.length ? "<<< " + [...new Set(er)].join(", ") : "");
  if (process.argv[2]) for (const s of S) console.log("  ", s.p.map(h => `${N[s.ch[h.ci].r]}${s.ch[h.ci].q}${h.up ? "↑" : ""}[${nm(h.v)}]`).join("  ")) }
console.log(CASES.length, "casos,", bad, "avisos"); process.exitCode = bad ? 1 : 0;
