// node smoke.js : ejecuta los scripts de index.html con un DOM falso (comprueba que la pagina arranca y dibuja).
const fs = require("fs"), vm = require("vm");
const h = fs.readFileSync(__dirname + "/index.html", "utf8");
const re = /<script>([\s\S]*?)<\/script>/g; let m; const parts = [];
while ((m = re.exec(h))) parts.push(m[1]);
let svgCount = 0;
const mk = () => new Proxy(function () {}, {
  get: (t, k) => k === Symbol.toPrimitive ? () => "" : k === "length" ? 0 : k === "checked" ? true : k === "value" ? "" : k === "textContent" ? "" : k === "dataset" ? {} : k === "style" ? {} : k === "forEach" ? () => {} : k === "then" ? undefined : mk(),
  apply: () => mk(), construct: () => mk(), set: (t, k, v) => { if (k === "innerHTML" && String(v).includes("<rect")) svgCount++; return true; } });
const els = {};
const g = { console, Math, JSON, Object, Array, Map, Set, Number, String, Symbol, Promise, Float32Array, Float64Array, Int32Array, Uint8Array, Uint32Array, setTimeout, clearInterval, setInterval, Error, Date, parseInt, parseFloat, isNaN, Infinity, NaN,
  document: { getElementById: id => els[id] || (els[id] = mk()), createElement: () => mk(), querySelectorAll: () => [], documentElement: mk() },
  localStorage: { getItem: () => null, setItem() {} }, matchMedia: () => mk(), MutationObserver: function () { return { observe() {} }; },
  getComputedStyle: () => ({ getPropertyValue: () => "#000" }), URL: { createObjectURL: () => "" }, Blob: function () {}, Worker: function () { throw 1; }, requestAnimationFrame: () => 0 };
g.window = g; g.self = g; g.globalThis = g;
vm.createContext(g);
vm.runInContext(parts[0], g); vm.runInContext(parts[1], g);
console.log("OK: casos", vm.runInContext("CASES.length", g), "| svgs dibujados", svgCount);
