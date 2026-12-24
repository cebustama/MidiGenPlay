# BANDA-REGLA-0 · página de oído. `node check.js && python build.py`. Es la página de REGLA-VOZ-0 (su build.py) con estos cambios; cada uno encaja una sola vez.
import pathlib
aqui = pathlib.Path(__file__).parent; src = (aqui.parent / "2026-12-24-regla-pruebas" / "build.py").read_text(encoding="utf-8")
for a, b in [
    ("<title>Ziggy canta con regla</title>", "<title>La banda en la misma regla</title>"),
    ("ocho casos de melodías que siguen una regla matemática, cantadas por una voz sintética a una y a dos voces. Terceras y cuartas, frases con pausa, motivo invertido, ejercicio de voz, voces en paralelo, canon, espejo y tres contra cuatro.", "siete casos en los que voz, bajo, teclado y batería siguen la misma regla matemática: ráfagas, bombo que copia la cuenta, bajo en canon, teclado en espejo, entrada por turnos, respuesta en la pausa y un punto en el que todos coinciden."),
    ("MidiGenPlay, REGLA-VOZ-0,", "MidiGenPlay, BANDA-REGLA-0,"), ("<h1>Ziggy canta con regla</h1>", "<h1>La banda en la misma regla</h1>"),
    ("Las melodías matemáticas que te gustaron, con la voz de Ziggy: cuatro a una voz y cuatro a dos.", "El canto matemático deja de ser solo de Ziggy: C2, Conito y Sibi siguen la misma regla, primero uno a uno y luego todos."),
    ("Con poco rato, bastan B, D y F.", "Con poco rato, bastan A, E y G."),
    ("A</span><span>más claro: la segunda voz", "A</span><span>más claro: abajo Conito, arriba Sibi, y las marcas del fondo son el bombo de C2"),
    ("En general: ¿qué reglas merecen una carta? ¿Mejor a una voz o a dos?", "En general: ¿banda o máquina? ¿Quién debería entrar primero?"),
    ('"regla-voz-pruebas"', '"banda-regla-pruebas"'), ("REGLA-VOZ-PRUEBAS", "BANDA-REGLA-PRUEBAS"),
    (".mn.z2{opacity:.5}.mn.z2.lit{opacity:1}", ".mn.conito,.mn.sibi{opacity:.5}.mn.cdos{opacity:.35}.mn.conito.lit,.mn.sibi.lit,.mn.cdos.lit{opacity:1}"),
    ('${n.z2 ? " z2" : ""}', '${n.cl ? " " + n.cl : ""}'),
    ("""    ('if ($("mDrums").checked) {', 'if ($("mDrums").checked && !D.seco) {'),""",
     """    ('v.dib = v.mel.length ? [...v.mel, ...v.robo] : v.bajo;', ''),
    ('if ($("mPiano").checked) D.ch', 'if ($("mPiano").checked) D.sibi.filter(n => en(n.t)).forEach(n => voz(bus, n.m, t + (n.t - b) * q, n.d * q, .13, [1, .1, .35, .05], .9));\\n  if ($("mPiano").checked && !D.sinP) D.ch'),
    ('if ($("mDrums").checked) { [0, .5].forEach(z => hit(bus, t + z * q, .04, z ? .025 : .045, 8000)); if (k === 0) kick(bus, t, .32); if (k === bar - 2) hit(bus, t, .06, .1, 1800); if (bar === 4 && k === 2) kick(bus, t + .5 * q, .22) }',
     'if ($("mDrums").checked) D.dr.filter(n => en(n.t)).forEach(n => { const z = t + (n.t - b) * q; if (n.z === "k") kick(bus, z, .32); else if (n.z === "s") hit(bus, z, .1, .12, 1800); else if (n.z === "c") hit(bus, z, 1.1, .16, 5000); else hit(bus, z, .04, n.t % 1 ? .025 : .045, 8000) });'),"""),
]:
    assert src.count(a) == 1, (src.count(a), a); src = src.replace(a, b)
exec(compile(src, "banda/build.py", "exec"))
