# ESPEJO-0 · página de oído. `node check.js && python build.py && node smoke.js` (escribe index.html).
# Reutiliza la página de CONOCIDAS-1 (page.js, body.part) con los cambios de abajo; cada uno debe encajar una sola vez.
import pathlib
d = pathlib.Path(__file__).parent; con = d.parent / "2026-12-24-conocidas-pruebas"
rd = lambda p: p.read_text(encoding="utf-8")
def cambia(t, pares):
    for a, b in pares:
        assert t.count(a) == 1, (t.count(a), a)
        t = t.replace(a, b)
    return t
META = '<meta name="claude:search" content="Hoja de pruebas de oído de un motor de música generativa: una canción y su reflejo. Once casos con armonía negativa y otros ejes, melodía boca abajo, batería leída al revés, pregunta y respuesta entre voz y bajo, y melodías que recorren la escala a saltos fijos. Cada caso tiene dibujo, sonido en bucle y casillas para valorar y anotar; un botón copia los resultados.">'
head = cambia(rd(d.parent / "2026-11-28-wh1d-pruebas" / "head.part"), [("<title>WH-1d · La batería empuja</title>", "<title>Al otro lado del espejo</title>\n" + META)])
body = cambia(rd(con / "body.part"), [
    ("</style>", '.btn.on[aria-pressed="true"]{background:var(--bass);border-color:var(--bass)}\n</style>'),
    ("MidiGenPlay, CONOCIDAS-1, 24 de diciembre de 2026", "MidiGenPlay, ESPEJO-0, 24 de diciembre de 2026"),
    ("<h1>«Esta la conozco»</h1>", "<h1>Al otro lado del espejo</h1>"),
    ("Ocho melodías y ruedas antiguas, libres de derechos. La primera mitad es siempre igual. En la segunda, A sigue tal cual y B da la sorpresa. La pregunta es si la sorpresa funciona y si se sigue reconociendo. Con poco rato, bastan A, F y G.",
     "Las ideas para Sibi y Robot C2: reflejar la canción, la melodía y la batería. La pregunta es qué reflejos merecen una carta. Con poco rato, bastan B, D y H."),
    ("A, melodía o bajo", "A: melodía, bajo o batería"),
    ("En general: ¿la sorpresa llega pronto, tarde o a tiempo? ¿Qué otra melodía antigua meterías?", "En general: ¿qué espejo se quedaría Sibi? ¿Y cuál suena a C2?"),
    ("Lo que apruebes pasa a ser un borrador para oírlo en el Card Bench.", "La canción es de prueba, escrita para esta página. Lo que apruebes pasa a la siguiente sesión, ESPEJO-1."),
])
page = cambia(rd(con / "page.js"), [
    ('KEY = "conocidas-pruebas"', 'KEY = "espejo-pruebas"'), ('"CONOCIDAS-PRUEBAS\\n"', '"ESPEJO-PRUEBAS\\n"'),
    ("v.dib = v.mel.length", "v.dib = v.dib || (v.mel.length"), (": v.bajo; DATA", ": v.bajo); DATA"),
    ("1.9 * q, z % 4", "Math.min(1.9, x.dur - z - .08) * q, z % 4"),
    ('if ($("mDrums").checked) {', 'if ($("mDrums").checked && D.dr) { const p = D.dr[b < X.L / 2 ? 0 : 1], g = (L, f) => L.filter(s => s >= k * 4 && s < k * 4 + 4).forEach(s => f(t + (s / 4 - k) * q, s)); g(p.h, z => hit(bus, z, .04, .035, 8000)); g(p.k, z => kick(bus, z, .34)); g(p.s, z => { hit(bus, z, .12, .16, 1800) }) }\n  else if ($("mDrums").checked) {'),
])
js = "\n".join([rd(d.parent / "2026-12-23-bajo-linea-pruebas" / "linea.js"), rd(d / "cases.js"), "{", page, "}"]); assert "</script" not in js
out = '<!DOCTYPE html>\n<html lang="es">\n<head>\n<meta charset="utf-8">\n<meta name="viewport" content="width=device-width, initial-scale=1, viewport-fit=cover">\n' + head + body + "<script>\n" + js + "\n</script>\n</body>\n</html>\n"
(d / "index.html").write_text(out, encoding="utf-8", newline="\n"); print("index.html", len(out))
