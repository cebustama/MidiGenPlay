// node check.js : vuelca los voicings y comprueba huecos, registro, que A y B difieren y que no hay dos casos iguales.
const fs = require("fs"), vm = require("vm"), path = require("path"), ctx = { console }; vm.createContext(ctx);
vm.runInContext(["cuartas.js", "cases.js"].map(f => fs.readFileSync(path.join(__dirname, f), "utf8")).join("\n") + "\nthis.X={CASES,plan,P,IV}", ctx);
const { CASES, plan, P, IV } = ctx.X, N = ["C", "Db", "D", "Eb", "E", "F", "Gb", "G", "Ab", "A", "Bb", "B"], nm = v => v.map(m => N[m % 12] + (Math.floor(m / 12) - 1)).join(" ");
let bad = 0; const seen = {};
for (const c of CASES) { const A = plan(c, c.a), B = plan(c, c.b), s = x => x.map(h => h.beat + ":" + h.v).join("|"), er = [];
  if (s(A) === s(B)) er.push("A = B"); const k = c.p + c.k + s(A) + s(B); if (seen[k]) er.push("igual que " + seen[k]); seen[k] = c.id;
  for (const [x, o] of [[A, c.a], [B, c.b]]) { if (Math.abs(x.reduce((a, h) => a + h.dur, 0) - 32) > 1e-9) er.push("no dura 8 compases");
    x.forEach(h => { const ch = P[c.p].c[h.ci], r = (ch[0] + c.k) % 12, has = i => h.v.some(m => ((m - r) % 12 + 12) % 12 === i);
      if (h.v.some((m, i) => i && m <= h.v[i - 1])) er.push("voces cruzadas"); if (h.v[0] < 48 || h.v[h.v.length - 1] > 84) er.push("registro " + nm(h.v));
      if (!h.up && !has(IV[ch[1]][1])) er.push("sin 3.ª en " + ch); if (/^(m7|7|9|m7b5)$/.test(ch[1]) && !h.up && !has(10)) er.push("sin 7.ª en " + ch);
      if (o.v && !o.solo) h.v.slice(1).forEach((m, i) => { if (m - h.v[i] < 3 || m - h.v[i] > 6) er.push("hueco " + (m - h.v[i]) + " en " + ch) }) }) }
  const mv = x => x.slice(1).reduce((a, h, i) => a + h.v.slice(0, 3).reduce((q, m, j) => q + Math.abs(m - x[i].v[j]), 0), 0);
  bad += er.length; console.log(c.id, c.t, `| movimiento ${mv(A)}→${mv(B)}`, er.length ? "<<< " + [...new Set(er)].join(", ") : "");
  if (process.argv[2]) for (const [l, x] of [["A", A], ["B", B]]) console.log("  ", l, x.map(h => `${N[(P[c.p].c[h.ci][0] + c.k) % 12]}${P[c.p].c[h.ci][1]}[${nm(h.v)}]`).join("  "));
}
console.log(CASES.length, "casos,", bad, "avisos"); process.exitCode = bad ? 1 : 0;
