// node casos.js : vuelca cuartas() (la versión oída) para la paridad con QuartalPlanner.Plan.
const fs = require("fs"), vm = require("vm"), path = require("path"), ctx = {}; vm.createContext(ctx);
vm.runInContext(fs.readFileSync(path.join(__dirname, "..", "cuartas.js"), "utf8") + "\nthis.X={cuartas,arriba,MODOS}", ctx);
const { cuartas, arriba, MODOS } = ctx.X, Q = ["m7", "maj7", "7", "m7b5", "m6", "dim7"], out = []; let s = 1;
const rnd = n => (s = (s * 48271) % 2147483647) % n, MS = Object.values(MODOS);
for (let i = 0; i < 6000; i++) {
  const n = 3 + i % 3, k = rnd(12), esc = MS[rnd(3)].map(x => (x + k) % 12), ch = Array.from({ length: 1 + rnd(8) }, () => ({ r: rnd(12), q: Q[rnd(6)] }));
  const v = cuartas(ch, esc, n); out.push([n, esc.join(" "), ch.map(c => c.r + ":" + Q.indexOf(c.q)).join(" "), v.map(x => x.join(" ")).join("|"), v.map((x, j) => arriba(x, ch[j].r).join(" ")).join("|")].join(";"));
}
fs.writeFileSync(path.join(__dirname, "casos.txt"), out.join("\n")); console.log(out.length, "casos");
