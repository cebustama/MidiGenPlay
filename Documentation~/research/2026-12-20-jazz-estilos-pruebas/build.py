# JAZZ-ESTILOS-1 · página de oído. `node check.js && python build.py && node smoke.js` (escribe index.html).
import pathlib
d = pathlib.Path(__file__).parent
rd = lambda p: p.read_text(encoding="utf-8")
head = rd(d.parent / "2026-11-28-wh1d-pruebas" / "head.part")
META = '<meta name="claude:search" content="Hoja de pruebas de oído de un motor de música generativa. Nueve casos en cuatro grupos (blues, rhythm changes, balada y soul jazz) comparan dos versiones de cada progresión, con dibujo de notas, sonido en bucle y casillas para valorar y anotar. Al final, un botón copia los resultados como texto.">'
old = "<title>WH-1d · La batería empuja</title>"; assert head.count(old) == 1
head = head.replace(old, "<title>Cuatro estilos de jazz</title>\n" + META)
js = "\n".join([rd(d.parent / "2026-12-18-cuartas-pruebas" / "cuartas.js"), rd(d / "cases.js"), "{", rd(d / "page.js"), "}"]); assert "</script" not in js
out = '<!DOCTYPE html>\n<html lang="es">\n<head>\n<meta charset="utf-8">\n<meta name="viewport" content="width=device-width, initial-scale=1">\n' + head + rd(d / "body.part") + "<script>\n" + js + "\n</script>\n</body>\n</html>\n"
(d / "index.html").write_text(out, encoding="utf-8", newline="\n"); print("index.html", len(out))
