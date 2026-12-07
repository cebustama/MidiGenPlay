// node smoke.js : carga index.html con un DOM simulado y comprueba que el script de la página corre entero
// (pinta los 26 casos sin lanzar una excepción).
const fs = require("fs"), vm = require("vm"), path = require("path");
const html = fs.readFileSync(path.join(__dirname, "index.html"), "utf8");
const scripts = [...html.matchAll(/<script(?![^>]*text\/plain)[^>]*>([\s\S]*?)<\/script>/g)].map(m => m[1]);
const els = new Map(); let svgDrawn = 0, cards = 0;
function el(id) {
  const store = { children: [], attrs: {}, dataset: {}, style: {}, classList: { add() {}, remove() {}, toggle() {} }, _html: "" };
  const p = new Proxy({}, {
    get(t, k) {
      if (k in store) return store[k];
      if (k === "innerHTML") return store._html;
      if (k === "querySelector") return () => el();
      if (k === "closest") return () => el();
      if (k === "querySelectorAll") return sel => sel === ".pl" ? [el(), el()] : sel === ".rate .btn" ? [el(), el(), el()] : [];
      if (k === "appendChild") return c => { store.children.push(c); return c; };
      if (k === "setAttribute") return (a, v) => { store.attrs[a] = v; if (a === "viewBox") svgDrawn++; };
      if (k === "getAttribute") return a => store.attrs[a];
      if (k === "addEventListener") return () => {};
      if (k === "checked") return true;
      if (k === "value") return "";
      if (k === "textContent") return "";
      return undefined;
    },
    set(t, k, v) { if (k === "innerHTML") { store._html = v; if (/class="chead"/.test(v)) cards++; } else store[k] = v; return true; },
  });
  if (id) els.set(id, p); return p;
}
const document = { getElementById: id => els.get(id) || el(id), createElement: () => el(), querySelectorAll: () => [], documentElement: el(), body: el() };
const ctx = { console, Math, JSON, Object, Array, Map, Set, Number, String, Promise, setTimeout: () => 0, setInterval: () => 0, clearInterval() {}, document,
  getComputedStyle: () => ({ getPropertyValue: () => "#000" }), localStorage: { getItem: () => null, setItem() {} }, navigator: {}, requestAnimationFrame() {}, cancelAnimationFrame() {},
  Blob: function () {}, URL: { createObjectURL: () => "blob:" }, Worker: function () { this.postMessage = () => {}; }, getSelection: () => ({ removeAllRanges() {}, addRange() {} }) };
ctx.MutationObserver = function () { this.observe = () => {}; };
ctx.window = ctx; ctx.self = ctx; ctx.addEventListener = () => {}; ctx.matchMedia = () => ({ matches: false, addEventListener() {}, addListener() {} });
vm.createContext(ctx);
let ok = true;
scripts.forEach((s, i) => { try { vm.runInContext(s, ctx, { filename: "script" + i }); } catch (e) { ok = false; console.log("ERROR en script", i, "\n", e.stack.split("\n").slice(0, 5).join("\n")); } });
console.log(ok && cards === 26 && svgDrawn >= 26 ? `OK: ${scripts.length} scripts, ${cards} casos pintados, ${svgDrawn} dibujos` : `FALLA: casos ${cards}, dibujos ${svgDrawn}`);
process.exit(ok && cards === 26 ? 0 : 1);
