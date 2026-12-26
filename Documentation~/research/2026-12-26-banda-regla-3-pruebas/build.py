# BANDA-REGLA-2 · página de oído. `node check.js && python build.py`. Parte de la página de BANDA-REGLA-1; cada cambio encaja una sola vez.
import pathlib
aqui = pathlib.Path(__file__).parent
exec(compile((aqui.parent / "2026-12-25-banda-regla-2-pruebas" / "build.py").read_text(encoding="utf-8"), "banda1/build.py", "exec"))
h = (aqui / "index.html").read_text(encoding="utf-8")
c("<title>La banda matemática, segunda parte</title>", "<title>La banda matemática, todo junto</title>")
r(r'<meta name="claude:search" content="[^"]*">', '<meta name="claude:search" content="Prueba de escucha: siete parejas A y B de una banda de extraterrestres que toca en canon. Compara arreglos para que el bajo y el teclado no choquen, la banda entera a la vez y una voz que canta con una escala de cinco notas. Se marca bien, regular o no, y un botón copia los resultados.">')
c("<h1>La banda matemática, segunda parte</h1>", "<h1>La banda matemática, todo junto</h1>")
r(r'<p class="read"><b>Gastón, bienvenido\.</b>.*?</p>\s*<p class="read">Hoy se prueba.*?</p>', """<p class="read">Hoy suena a la vez lo que elegiste por separado: <b>tres entradas en canon y Sibi a dos manos</b>. Antes, dos formas de que el bajo y el teclado dejen de chocar. Al final, Ziggy canta en bati mayor.</p>""")
c("Hoy su bombo sigue a Ziggy en todos los casos.", "Su bombo sigue a Ziggy en todos los casos menos en F.")
c("No os repartáis un auricular cada uno: las dos voces", "Si sois dos, no os repartáis un auricular cada uno: las dos voces")
c("Cada uno marca lo suyo: ✓ me gusta la idea, ~ a medias, ✗ no. En el comentario, di si preferís A o B. Podéis no estar de acuerdo.", "Marca ✓ me gusta la idea, ~ a medias, ✗ no, y escribe si prefieres A o B. La fila de Gastón es opcional.")
c("Son siete parejas. Con poco rato, bastan A, E y G. Los instrumentos son sonidos sencillos del navegador: juzgad", "Son siete parejas. Con poco rato, bastan B, C y F. Los instrumentos son sonidos sencillos del navegador: juzga")
c("En general: ¿qué os ha sorprendido? ¿Qué le falta a esta banda?", "En general: ¿qué te ha sorprendido? ¿Qué le falta a esta banda?")
c('KEY = "banda-regla-2-pruebas"', 'KEY = "banda-regla-3-pruebas"')
c('"BANDA-REGLA-2-PRUEBAS\\n"', '"BANDA-REGLA-3-PRUEBAS\\n"')
c('${QUIEN.map((w, i) => w + " " + (SIG[s["r" + i]] || "·")).join(", ")}', '${QUIEN.map((w, i) => s["r" + i] ? w + " " + SIG[s["r" + i]] : "").filter(Boolean).join(", ") || "sin nota"}')
c('"5": "5" }', '"5": "5", maj7: "maj7" }')
(aqui / "index.html").write_text(h, encoding="utf-8", newline="\n"); print("final 3", len(h))
