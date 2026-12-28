# SOLO-2 · página de oído. render.py → build.py (escribe index.html, con el sonido dentro).
import base64, json, pathlib
d = pathlib.Path(__file__).parent; rd = lambda p: p.read_text(encoding="utf-8")
head = rd(d.parent / "2026-11-28-wh1d-pruebas" / "head.part"); old = "<title>WH-1d · La batería empuja</title>"; assert head.count(old) == 1
head = head.replace(old, '<title>Los personajes del solo</title>\n<meta name="claude:search" content="Prueba de escucha en siete casos: cinco caracteres de solista para el sinte de Sibi (Flotante, Eco, Funk, Monstruo, Gesto) frente al solo aprobado, más empujar las notas largas y una segunda voz. Un botón copia los resultados.">')
D = json.load(open(d / "casos.json")); A = {p.stem: base64.b64encode(p.read_bytes()).decode() for p in sorted((d / "audio").glob("*.mp3"))}; assert set(A) == set(D["dur"])
js = "const DATOS=" + json.dumps(D, separators=(",", ":")) + ",AUDIO=" + json.dumps(A, separators=(",", ":")) + ";\n" + rd(d / "page.js"); assert "</script" not in js
out = '<!DOCTYPE html>\n<html lang="es">\n<head>\n<meta charset="utf-8">\n<meta name="viewport" content="width=device-width, initial-scale=1, viewport-fit=cover">\n' + head + rd(d / "body.part") + "<script>\n{" + js + "}\n</script>\n</body>\n</html>\n"
(d / "index.html").write_text(out, encoding="utf-8", newline="\n"); print("index.html", len(out) // 1024, "KB")
