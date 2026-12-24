# CONOCIDAS-1 · página de oído. `node check.js && python build.py && node smoke.js` (escribe index.html).
import pathlib
d = pathlib.Path(__file__).parent
rd = lambda p: p.read_text(encoding="utf-8")
head = rd(d.parent / "2026-11-28-wh1d-pruebas" / "head.part")
META = '<meta name="claude:search" content="Hoja de pruebas de oído de un motor de música generativa. Ocho casos con melodías y progresiones de dominio público (canon de Pachelbel, Folía, Himno de la alegría, En la gruta…), tal cual o con una sorpresa en la segunda vuelta. Cada caso tiene dibujo de notas, sonido en bucle y casillas para valorar y anotar; un botón copia los resultados.">'
old = "<title>WH-1d · La batería empuja</title>"; assert head.count(old) == 1
head = head.replace(old, "<title>Esta la conozco</title>\n" + META)
CSS = ".nb,.na{display:none}.na{display:none}.case:not(.playing) .nb,.m-b .nb,.m-a .na{display:inline}.btn.on[aria-pressed=\"true\"]{background:var(--bass);border-color:var(--bass)}\n"
body = rd(d / "body.part"); assert body.count("</style>") == 1; body = body.replace("</style>", CSS + "</style>")
js = "\n".join([rd(d.parent / "2026-12-23-bajo-linea-pruebas" / "linea.js"), rd(d / "cases.js"), "{", rd(d / "page.js"), "}"]); assert "</script" not in js
out = '<!DOCTYPE html>\n<html lang="es">\n<head>\n<meta charset="utf-8">\n<meta name="viewport" content="width=device-width, initial-scale=1, viewport-fit=cover">\n' + head + body + "<script>\n" + js + "\n</script>\n</body>\n</html>\n"
(d / "index.html").write_text(out, encoding="utf-8", newline="\n"); print("index.html", len(out))
