# BANDA-REGLA-1 · página de oído. `node check.js && python build.py`. Genera la página de BANDA-REGLA-0 con estos casos y le hace estos cambios; cada uno encaja una sola vez.
import pathlib, re
aqui = pathlib.Path(__file__).parent
exec(compile((aqui.parent / "2026-12-24-banda-regla-pruebas" / "build.py").read_text(encoding="utf-8"), "banda0/build.py", "exec"))
h = (aqui / "index.html").read_text(encoding="utf-8")
def c(a, b):
    global h
    assert h.count(a) == 1, (h.count(a), a); h = h.replace(a, b)
def r(pat, b):
    global h
    h, n = re.subn(pat, lambda m: b, h, flags=re.S); assert n == 1, (n, pat)
c("<title>La banda en la misma regla</title>", "<title>La banda matemática, segunda parte</title>")
r(r'<meta name="claude:search" content="[^"]*">', '<meta name="claude:search" content="Prueba de escucha para dos personas: siete parejas A y B de una banda de extraterrestres en la que voz, bajo, teclado y batería siguen la misma regla musical. Se escuchan en bucle, con un dibujo de las notas, y cada persona marca bien, regular o no y deja un comentario. Un botón copia los resultados.">')
INTRO = """<header class="hero">
  <h1>La banda matemática, segunda parte</h1>
  <p class="read"><b>Gastón, bienvenido.</b> Esto es la música de <i>A Long Way To The Top</i>, el videojuego de Claudio: una banda de extraterrestres que intenta ganarse al público concierto a concierto. Nadie graba las canciones. El juego las compone mientras juegas, según las cartas que eliges.</p>
  <p class="read">Hoy se prueba una idea: <b>Ziggy canta siguiendo una regla</b> (saltar dos notas de la escala, siempre con el mismo ritmo, y parar a respirar cada cuatro compases) y el resto de la banda juega con esa misma melodía. Con lo que decidáis se programa lo siguiente.</p>
  <dl class="banda">
    <div><dt><i class="sw ziggy"></i>Ziggy</dt><dd>Canta. Puede sacar una segunda voz.</dd></div>
    <div><dt><i class="sw conito"></i>Conito</dt><dd>Toca el bajo.</dd></div>
    <div><dt><i class="sw sibi"></i>Sibi</dt><dd>Toca los teclados.</dd></div>
    <div><dt><i class="sw cdos"></i>Robot C2</dt><dd>Toca la batería. Hoy su bombo sigue a Ziggy en todos los casos.</dd></div>
  </dl>
  <ol class="read pasos">
    <li>Mejor con un altavoz que tenga graves, o con auriculares por turnos. No os repartáis un auricular cada uno: las dos voces de Ziggy van separadas, izquierda y derecha.</li>
    <li>Pulsa A y luego B. Cada una dura unos 18 segundos y se repite. La primera vez tarda un poco: Ziggy tiene que cantarla entera antes.</li>
    <li>Cada uno marca lo suyo: ✓ me gusta la idea, ~ a medias, ✗ no. En el comentario, di si preferís A o B. Podéis no estar de acuerdo.</li>
  </ol>
  <p class="read">Son siete parejas. Con poco rato, bastan A, E y G. Los instrumentos son sonidos sencillos del navegador: juzgad las notas, no el timbre.</p>
</header>"""
r(r'<header class="hero">.*?</header>', INTRO)
r(r'<div class="legend">.*?</div>', '<div class="legend"><span><i class="sw ziggy"></i>Ziggy</span><span><i class="sw z2"></i>su segunda voz</span><span><i class="sw conito"></i>Conito</span><span><i class="sw sibi"></i>Sibi, espejo</span><span><i class="sw piso"></i>Sibi, suelo</span><span>El dibujo enseña B, o la que esté sonando.</span></div>')
c('id="mPiano" checked> piano', 'id="mPiano" checked> teclados')
c("En general: ¿banda o máquina? ¿Quién debería entrar primero?", "En general: ¿qué os ha sorprendido? ¿Qué le falta a esta banda?")
r(r'<p class="read">Los sonidos son un sinte simple.*?</p>', '<p class="read">Al terminar, pulsa «Copiar resultados» y pégalos en el chat. Las notas se guardan solo en este navegador.</p>')
# un color por músico; solo se ve la versión que suena (o B)
r(r'\.va\{fill:none.*?\.m-b \.va\{opacity:\.3\}', """:root{--zig:var(--chord);--zig2:#7d5bb5;--sib:#b3541e;--pis:#8a6a3f}
@media (prefers-color-scheme: dark){:root:not([data-theme="light"]){--zig2:#c9a6ff;--sib:#ff9d5c;--pis:#c9a877}}
:root[data-theme="dark"]{--zig2:#c9a6ff;--sib:#ff9d5c;--pis:#c9a877}
.mn{fill:var(--zig)}.mn.z2{fill:var(--zig2)}.mn.conito{fill:var(--bass)}.mn.sibi{fill:var(--sib)}.mn.piso{fill:var(--pis)}
.sw.ziggy{background:var(--zig)}.sw.z2{background:var(--zig2)}.sw.conito{background:var(--bass)}.sw.sibi{background:var(--sib)}.sw.piso{background:var(--pis)}.sw.cdos{background:var(--drum)}
.va,.m-a .vb{display:none}.m-a .va{display:inline}
.banda{margin:0;display:grid;grid-template-columns:repeat(auto-fit,minmax(200px,1fr));gap:10px 24px}.banda dt{font-weight:600;display:flex;gap:8px;align-items:center}.banda dd{margin:0;font-size:14px}
.pasos{margin:0;padding-left:1.3em;display:grid;gap:6px}.preg{font-weight:600}.quien{font-size:14px;min-width:58px}""")
r(r'\.mn\.conito,\.mn\.sibi\{opacity:\.5\}[^\n]*', "")
c('<text x="2" y="18" font-size="14" fill="var(--muted)">A</text><text x="2" y="40" font-size="14" fill="var(--bass)">B</text>', "")
c("Notas del caso ${c.id}: A punteada, B rellena", "Notas del caso ${c.id}, un color por músico")
c('<p class="cwhat cartas"><b>En cartas:</b> ${c.c}</p>', '<p class="cwhat preg">${c.p}</p>')
# dos personas
c('KEY = "banda-regla-pruebas"', 'KEY = "banda-regla-2-pruebas", QUIEN = ["Claudio", "Gastón"]')
r(r'<span class="rate" role="group".*?</span></div>\n', """</div>${QUIEN.map((w, i) => `<div class="crow"><span class="quien">${w}</span><span class="rate" role="group" aria-label="Nota de ${w} en el caso ${c.id}">${[["ok", "✓"], ["meh", "~"], ["no", "✗"]].map(([k, t]) => `<button type="button" class="btn" data-c="${c.id}" data-q="${i}" data-r="${k}" aria-pressed="${r["r" + i] === k}" aria-label="${{ ok: "Bien", meh: "Regular", no: "No" }[k]}">${t}</button>`).join("")}</span></div>`).join("")}
""")
c('.rate{display:inline-flex;gap:4px;margin-left:auto}', '.rate{display:inline-flex;gap:4px}')
c("aria-label=\"Comentario del caso ${c.id}\" placeholder=\"¿A o B? Comentario\"", "aria-label=\"Comentario del caso ${c.id}\" placeholder=\"¿A o B? ¿Por qué?\"")
r(r'const L = CASES\.filter\(c => saved\[c\.id\].*?con nota`;', """const hay = c => { const s = saved[c.id] || {}; return s.r0 || s.r1 }, L = CASES.filter(c => hay(c) || (saved[c.id] || {}).n).map(c => { const s = saved[c.id]; return `${c.id} ${QUIEN.map((w, i) => w + " " + (SIG[s["r" + i]] || "·")).join(", ")} · ${c.t} (A ${c.ta} / B ${c.tb})${s.n ? " — " + s.n : ""}` });
  $("count").textContent = `${CASES.filter(hay).length} de ${CASES.length} con nota`;""")
c('"BANDA-REGLA-PRUEBAS\\n"', '"BANDA-REGLA-2-PRUEBAS\\n"')
c("r.r = on ? null : b.dataset.r; b.parentNode.querySelectorAll(\"button\").forEach(x => x.setAttribute(\"aria-pressed\", String(x.dataset.r === r.r)))", "const kq = \"r\" + b.dataset.q; r[kq] = on ? null : b.dataset.r; b.parentNode.querySelectorAll(\"button\").forEach(x => x.setAttribute(\"aria-pressed\", String(x.dataset.r === r[kq])))")
# el suelo de Sibi, y el dibujo que sigue a la música en pantallas estrechas
c('if ($("mPiano").checked) D.sibi.filter', 'if ($("mPiano").checked) D.piso.filter(n => en(n.t)).forEach(n => voz(bus, n.m, t + (n.t - b) * q, n.d * q, .26 * n.v, [1, .7, .15, .25, .05], 3.5));\n  if ($("mPiano").checked) D.sibi.filter')
c('ph = el.querySelector(".ph");', 'ph = el.querySelector(".ph"), caja = el.querySelector(".roll");')
c('ph.setAttribute("x2", x); rs.forEach', 'ph.setAttribute("x2", x); if (caja.scrollWidth > caja.clientWidth) caja.scrollLeft = x / 1000 * caja.scrollWidth - caja.clientWidth / 2; rs.forEach')
(aqui / "index.html").write_text(h, encoding="utf-8", newline="\n"); print("final", len(h))
