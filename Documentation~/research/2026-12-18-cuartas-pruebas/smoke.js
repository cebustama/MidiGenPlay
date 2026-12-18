// node smoke.js : ejecuta el <script> de index.html con DOM y audio simulados, y toca un bucle entero de A y B de cada caso en las dos figuras.
const fs = require("fs"), vm = require("vm"), path = require("path");
const h = fs.readFileSync(path.join(__dirname, "index.html"), "utf8"), js = h.slice(h.lastIndexOf("<script>") + 8, h.lastIndexOf("</script>"));
const cl = () => ({ add() {}, remove() {}, toggle() {}, contains: x => x === "pl" });
const els = {}, el = i => els[i] = els[i] || { id: i, dataset: {}, style: {}, checked: true, value: { bpm: "132", fig: "juego" }[i] || "", classList: cl(), setAttribute() {}, querySelectorAll: () => [], querySelector: () => el("ph"), set innerHTML(v) { this.h = v }, get innerHTML() { return this.h } };
let on = {}, notes = 0, tick, now = 0; const num = x => { if (!Number.isFinite(x)) throw Error("valor de audio no finito") };
const par = () => ({ value: 0, setValueAtTime: (v, t) => { num(v); num(t) }, linearRampToValueAtTime: (v, t) => { num(v); num(t) }, exponentialRampToValueAtTime: (v, t) => { num(v); num(t) }, setTargetAtTime: (v, t) => num(t), cancelScheduledValues() {} });
const node = () => ({ frequency: par(), gain: par(), connect: x => x, disconnect() {}, start: t => { num(t); notes++ }, stop: num });
class AC { get currentTime() { return now } sampleRate = 100; resume() {} createOscillator = node; createGain = node; createBiquadFilter = node; createBufferSource = node; createBuffer() { return { getChannelData: () => new Float32Array(100) } } }
const document = { getElementById: el, addEventListener: (k, f) => on[k] = f, querySelectorAll: () => [] };
const ctx = { console, document, AudioContext: AC, setInterval: f => { tick = f; return 1 }, clearInterval() {}, setTimeout() {}, requestAnimationFrame() {}, cancelAnimationFrame() {}, localStorage: { getItem: () => null, setItem() {} } };
ctx.window = ctx.self = ctx.globalThis = ctx; vm.createContext(ctx); vm.runInContext(js, ctx);
const g = els.groups.h, n = (g.match(/<article/g) || []).length; if (n !== 14 || /undefined|NaN/.test(g)) { console.error("mal", n, (g.match(/.{60}(undefined|NaN).{40}/) || [])[0]); process.exit(1) }
for (const fig of ["juego", "largo"]) for (let i = 0; i < 14; i++) for (const v of ["a", "b"]) {
  els.fig.value = fig; const b = { dataset: { c: String.fromCharCode(65 + i), v }, classList: cl(), getAttribute: () => "false", setAttribute() {} }, n0 = notes;
  on.click({ target: { closest: () => b } }); const end = now + 15; while (now < end) { now += .25; tick() } if (notes - n0 < 100) throw Error("caso mudo " + b.dataset.c + v) }
console.log("página: 14 casos dibujados y tocados en las dos figuras;", notes, "sonidos");
