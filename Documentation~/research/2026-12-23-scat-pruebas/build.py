# SCAT-1 · página de oído. `python build.py` (escribe index.html). Antes: `node check.js`.
import pathlib, parche
d = pathlib.Path(__file__).parent; rd = lambda p: p.read_text(encoding="utf-8")
head = rd(d.parent / "2026-11-28-wh1d-pruebas" / "head.part"); old = "<title>WH-1d · La batería empuja</title>"; assert head.count(old) == 1
head = head.replace(old, '<title>Que el scat suene a scat</title>\n<meta name="claude:search" content="Hoja de pruebas de oído de un cantante sintético de jazz. Diez casos comparan dos versiones A y B de una melodía de scat: sílabas repartidas por ritmo, consonantes más marcadas y carreras de corcheas y tresillos, con dibujo de notas y sílabas, sonido en bucle y casillas para valorar. Un botón copia los resultados como texto.">')
v, c = parche.motor(); assert "</script" not in v + c
js = "\n".join("\n".join(l for l in rd(d / f).splitlines() if not l.startswith("if (typeof module")) for f in ["voces.js", "melodias.js", "scat.js", "cases.js"])
usadas = {m for m in __import__("re").findall(r'm: "(\w+)"', rd(d / "cases.js"))}
import json; m = rd(d / "melodias.js"); M = json.loads(m[m.index("{"):m.index(";\nif")]); js = js.replace(m[:m.index(";\nif") + 1], "const MELODIAS = " + json.dumps({k: M[k] for k in sorted(usadas)}, separators=(",", ":")) + ";")
out = '<!DOCTYPE html>\n<html lang="es">\n<head>\n<meta charset="utf-8">\n<meta name="viewport" content="width=device-width, initial-scale=1">\n' + head + rd(d / "body.part") + '<script type="text/plain" id="motor">\n' + v + "\n" + c + "\n</script>\n<script>\n{\n" + js + "\n" + rd(d / "page.js") + "\n}\n</script>\n</body>\n</html>\n"
(d / "index.html").write_text(out, encoding="utf-8"); print("index.html", len(out), "melodías", len(usadas))
