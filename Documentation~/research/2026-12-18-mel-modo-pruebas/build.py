# MGP-MEL-MODO-1 · página de oído. `node check.js` y luego `python build.py` (escribe index.html).
import pathlib
d = pathlib.Path(__file__).parent; TM = pathlib.Path(r"D:\Projects\ALWTTT25\Docs\reference\taller-melodia")
rd = lambda p: p.read_text(encoding="utf-8")
head = rd(d.parent / "2026-11-28-wh1d-pruebas" / "head.part")
META = '<meta name="claude:search" content="Hoja de pruebas de oído de un motor de música generativa. Veintidós casos en cinco grupos comparan dos versiones A y B de una melodía en modo dórico, frigio, lidio o mixolidio, con dibujo de notas, sonido en bucle y casillas para valorar y anotar. Al final, un botón copia los resultados como texto.">'
old = "<title>WH-1d · La batería empuja</title>"; assert head.count(old) == 1
head = head.replace(old, "<title>Que la voz cuente el modo</title>\n" + META)
js = "\n".join([rd(TM / "motor-voz.js"), rd(TM / "motor-canto.js"), rd(d / "modo.js"), rd(d / "cases.js"), "{", rd(d / "page.js"), "}"])
assert "</script" not in js
out = '<!DOCTYPE html>\n<html lang="es">\n<head>\n<meta charset="utf-8">\n<meta name="viewport" content="width=device-width, initial-scale=1">\n' + head + rd(d / "body.part") + "<script>\n" + js + "\n</script>\n</body>\n</html>\n"
(d / "index.html").write_text(out, encoding="utf-8"); print("index.html", len(out))
