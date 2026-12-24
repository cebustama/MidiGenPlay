# REGLA-VOZ-0 · página de oído. `node check.js && python build.py && node smoke.js` (escribe index.html).
# Página de CONOCIDAS-1 (page.js, body.part) con la voz de Ziggy de SCAT-1 (motor del Taller de melodías con la perilla de dicción).
import pathlib, sys
d = pathlib.Path(__file__).parent; R = d.parent; con = R / "2026-12-24-conocidas-pruebas"; scat = R / "2026-12-23-scat-pruebas"
sys.dont_write_bytecode = True; sys.path.insert(0, str(scat)); import parche
rd = lambda p: p.read_text(encoding="utf-8")
def cambia(t, pares):
    for a, b in pares:
        assert t.count(a) == 1, (t.count(a), a)
        t = t.replace(a, b)
    return t
META = '<meta name="claude:search" content="Hoja de pruebas de oído de un motor de música generativa: ocho casos de melodías que siguen una regla matemática, cantadas por una voz sintética a una y a dos voces. Terceras y cuartas, frases con pausa, motivo invertido, ejercicio de voz, voces en paralelo, canon, espejo y tres contra cuatro. Dibujo, sonido en bucle y casillas para valorar; un botón copia los resultados.">'
head = cambia(rd(R / "2026-11-28-wh1d-pruebas" / "head.part"), [("<title>WH-1d · La batería empuja</title>", "<title>Ziggy canta con regla</title>\n" + META)])
body = cambia(rd(con / "body.part"), [
    ("</style>", '.btn.on[aria-pressed="true"]{background:var(--bass);border-color:var(--bass)}\n.mn.z2{opacity:.5}.mn.z2.lit{opacity:1}\n.cartas{color:var(--muted);font-size:14px}.cartas b{color:var(--ink)}\n</style>'),
    ("MidiGenPlay, CONOCIDAS-1, 24 de diciembre de 2026", "MidiGenPlay, REGLA-VOZ-0, 24 de diciembre de 2026"),
    ("<h1>«Esta la conozco»</h1>", "<h1>Ziggy canta con regla</h1>"),
    ("Ocho melodías y ruedas antiguas, libres de derechos. La primera mitad es siempre igual. En la segunda, A sigue tal cual y B da la sorpresa. La pregunta es si la sorpresa funciona y si se sigue reconociendo. Con poco rato, bastan A, F y G.",
     "Las melodías matemáticas que te gustaron, con la voz de Ziggy: cuatro a una voz y cuatro a dos. La primera vez, cada sonido tarda unos segundos en empezar, y más en el móvil: Ziggy lo canta entero antes de sonar. Con poco rato, bastan B, D y F."),
    ("A, melodía o bajo", "A</span><span>más claro: la segunda voz"),
    ("En general: ¿la sorpresa llega pronto, tarde o a tiempo? ¿Qué otra melodía antigua meterías?", "En general: ¿qué reglas merecen una carta? ¿Mejor a una voz o a dos?"),
    ("La voz es un silbido, no la de Ziggy. Lo que apruebes pasa a ser un borrador para oírlo en el Card Bench.", "La voz sí es la de Ziggy, con el perfil claro de Scat Cat. Las cartas de cada caso son una propuesta; ninguna existe todavía."),
])
page = cambia(rd(con / "page.js"), [
    ('KEY = "conocidas-pruebas"', 'KEY = "regla-voz-pruebas"'), ('"CONOCIDAS-PRUEBAS\\n"', '"REGLA-VOZ-PRUEBAS\\n"'),
    ('SUF = { M: "",', 'SUF = { c: "7sus4", M: "",'),
    ('fill="var(--bass)" opacity=".06"/>', 'fill="none"/>'), (". La segunda mitad es donde cambia", ""),
    ('class="mn v${v}"', 'class="mn v${v}${n.z2 ? " z2" : ""}"'),
    ('<p class="cwhat">${c.w}</p>', '<p class="cwhat">${c.w}</p><p class="cwhat cartas"><b>En cartas:</b> ${c.c}</p>'),
    ("1.9 * q, z % 4", "Math.min(1.9, x.dur - z - .08) * q, z % 4"),
    ('if ($("mVoz").checked) D.mel.filter(n => en(n.t)).forEach(n => canta(bus, n.m, t + (n.t - b) * q, n.d * q));', 'if ($("mVoz").checked && b === 0) suena(bus, D.au, t);'),
    ('if ($("mDrums").checked) {', 'if ($("mDrums").checked && !D.seco) {'),
    ("function play(id, v, btn) {", """// ---------------- la voz de Ziggy, en un worker; la segunda voz, en estéreo como en Doble Armonía (0,6)
const LEAD = .15, HILOS = [0, 1].map(() => new Worker(URL.createObjectURL(new Blob([$("motor").textContent + "\\nonmessage=e=>{const{k,ns,V,seed}=e.data,r=MC.cantarV2(ns,V,{seed}).audio;MC.normalizar(r,.1);postMessage({k,r},[r.buffer])};"], { type: "text/javascript" })))), AUD = {}, ESPERA = {};
for (const W of HILOS) { W.onmessage = e => { AUD[e.data.k] = e.data.r; (ESPERA[e.data.k] || []).forEach(f => f(e.data.r)); delete ESPERA[e.data.k] };
W.onerror = () => { $("now").textContent = "La voz no pudo arrancar en este navegador" } }
const CLARA = { ...VOCES.clara, dic: .6 };
function cantada(id, v, z, q) { const ns = z ? DATA[id][v].robo : DATA[id][v].mel, k = JSON.stringify([z, q, ns.map(n => [n.t, n.d, n.m, n.sil])]); if (AUD[k]) return Promise.resolve(AUD[k]);
  return new Promise(f => { if (ESPERA[k]) return ESPERA[k].push(f); ESPERA[k] = [f]; HILOS[z].postMessage({ k, seed: 1 + z, V: CLARA, ns: ns.map(n => ({ start: LEAD + n.t * q, end: LEAD + (n.t + n.d) * q - .001, note: n.m, vel: 100, sil: n.sil })) }) }) }
const voces = (id, v, q) => Promise.all((DATA[id][v].robo.length ? [0, 1] : [0]).map(z => cantada(id, v, z, q)));
function suena(bus, au, t) { au.forEach((r, z) => { const s = ac.createBufferSource(), g = ac.createGain(), b = ac.createBuffer(1, r.length, 48000); b.copyToChannel(r, 0); s.buffer = b; g.gain.value = au.length > 1 ? 1.45 : 1.7; s.connect(g);
  if (au.length > 1 && ac.createStereoPanner) { const p = ac.createStereoPanner(); p.pan.value = z ? .6 : -.6; g.connect(p).connect(bus) } else g.connect(bus); s.start(Math.max(ac.currentTime, t - LEAD)) }) }
let turno = 0;
async function play(id, v, btn) {"""),
    ('ac.resume(); stop(); const bus = ac.createGain();', 'ac.resume(); stop(); const yo = turno, q = 60 / (+$("bpm").value || CASES.find(z => z.id === id).bpm); btn.setAttribute("aria-pressed", "true"); $("now").textContent = `Ziggy ensaya ${id} · ${v.toUpperCase()}…`;\n  const au = await voces(id, v, q); if (yo !== turno) return; D[v].au = au; voces(id, v === "a" ? "b" : "a", q);\n  const bus = ac.createGain();'),
    ("q = 60 / (+$(\"bpm\").value || c.bpm), t0 = ac.currentTime + .08", "t0 = ac.currentTime + .25"),
    ("const c = CASES.find(z => z.id === id), t0", "const c = CASES.find(z => z.id === id), t0") if False else ("function stop() { if (!cur) return;", 'function stop() { turno++; document.querySelectorAll(".pl").forEach(b => b.setAttribute("aria-pressed", "false")); $("now").textContent = "Nada sonando"; if (!cur) return;'),
])
v, c = parche.motor(); assert "</script" not in v + c
voces = "\n".join(l for l in rd(scat / "voces.js").splitlines() if not l.startswith("if (typeof module"))
js = "\n".join([rd(R / "2026-12-23-bajo-linea-pruebas" / "linea.js"), rd(d / "cases.js"), "{", voces, page, "}"]); assert "</script" not in js
out = '<!DOCTYPE html>\n<html lang="es">\n<head>\n<meta charset="utf-8">\n<meta name="viewport" content="width=device-width, initial-scale=1, viewport-fit=cover">\n' + head + body + '<script type="text/plain" id="motor">\n' + v + "\n" + c + "\n</script>\n<script>\n" + js + "\n</script>\n</body>\n</html>\n"
(d / "index.html").write_text(out, encoding="utf-8", newline="\n"); print("index.html", len(out))
