// node smoke.js : ejecuta el <script> de index.html con un DOM simulado; falla si lanza algún error.
const fs = require("fs"), vm = require("vm"), path = require("path");
const h = fs.readFileSync(path.join(__dirname, "index.html"), "utf8"), js = h.slice(h.lastIndexOf("<script>") + 8, h.lastIndexOf("</script>"));
const els = {}, el = i => els[i] = els[i] || { id: i, dataset: {}, style: {}, set innerHTML(v) { this.h = v }, get innerHTML() { return this.h } };
const document = { getElementById: el, addEventListener() {}, querySelectorAll: () => [] };
const ctx = { console, document, localStorage: { getItem: () => null, setItem() {} } }; ctx.window = ctx.self = ctx.globalThis = ctx; vm.createContext(ctx); vm.runInContext(js, ctx);
const g = els.groups.h, n = (g.match(/<article/g) || []).length;
if (n !== 22 || /undefined|NaN/.test(g)) { console.error("mal", n, (g.match(/.{60}(undefined|NaN).{40}/) || [])[0]); process.exit(1) }
console.log("página: 22 casos dibujados;", els.count.textContent);
