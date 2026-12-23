// node casos.js : carreras.json, lo que da el prototipo (scat.js) sobre las 120 melodías de melodias.js.
const fs = require("fs"), vm = require("vm"), x = {}; vm.createContext(x); const rd = f => fs.readFileSync(__dirname + "/../" + f, "utf8").replace(/^if \(typeof module.*$/m, "");
vm.runInContext(rd("melodias.js") + rd("scat.js") + "\nthis.X={MELODIAS,carreras,ESC}", x); const { MELODIAS: M, carreras, ESC } = x.X, out = [];
for (const k of Object.keys(M)) for (const rejilla of ["8", "3", "mix"]) for (const forma of ["alterna", "sube", "baja", "arco"]) for (const cada of [2, 4]) for (const cromatica of [false, true])
  out.push({ modo: k.replace(/\d+/, ""), seed: +k.replace(/\D/g, ""), rejilla, forma, cada, cromatica, n: carreras(M[k], ESC[k.replace(/\d+/, "")], { cada, rejilla, forma, cromatica }).map(n => [n.b, n.d, n.g, n.a, n.v]) });
fs.writeFileSync(__dirname + "/carreras.json", JSON.stringify(out)); console.log(out.length, "casos");
