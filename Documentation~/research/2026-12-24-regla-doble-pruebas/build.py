# REGLA-VOZ-1 · página de oído. `node check.js && python build.py`. Es la página de REGLA-VOZ-0 (su build.py) con estos cambios; cada uno encaja una sola vez.
import pathlib
aqui = pathlib.Path(__file__).parent; src = (aqui.parent / "2026-12-24-regla-pruebas" / "build.py").read_text(encoding="utf-8")
for a, b in [
    ("<title>Ziggy canta con regla</title>", "<title>¿Ziggy se la puede?</title>"),
    ("ocho casos de melodías que siguen una regla matemática, cantadas por una voz sintética a una y a dos voces. Terceras y cuartas, frases con pausa, motivo invertido, ejercicio de voz, voces en paralelo, canon, espejo y tres contra cuatro.", "siete casos de melodías matemáticas cantadas por una voz sintética al doble, al triple y al cuádruple de velocidad, en canon, por niveles y como ensayo lejano."),
    ("MidiGenPlay, REGLA-VOZ-0,", "MidiGenPlay, REGLA-VOZ-1,"), ("<h1>Ziggy canta con regla</h1>", "<h1>¿Ziggy se la puede?</h1>"),
    ("Las melodías matemáticas que te gustaron, con la voz de Ziggy: cuatro a una voz y cuatro a dos.", "Su canto matemático, al doble de velocidad y más. También un canon que respira, los niveles de la segunda voz y el ensayo en la nave."),
    ("Con poco rato, bastan B, D y F.", "Con poco rato, bastan A, D y F."),
    ("En general: ¿qué reglas merecen una carta? ¿Mejor a una voz o a dos?", "En general: ¿hasta qué velocidad? ¿Qué nivel de Ziggy desbloquea qué?"),
    ('"regla-voz-pruebas"', '"regla-voz-1-pruebas"'), ("REGLA-VOZ-PRUEBAS", "REGLA-VOZ-1-PRUEBAS"),
    ("k = JSON.stringify([z, q,", "V = { ...CLARA, ...CASES.find(c => c.id === id).voz }, k = JSON.stringify([z, q, V.scoop,"), ("V: CLARA,", "V,"),
    ("const bus = ac.createGain();'),", "const bus = ac.createGain();'),\n    ('bus.connect(ac.destination);', 'if (D[v].lejos) { const f = ac.createBiquadFilter(); f.type = \"lowpass\"; f.frequency.value = 520; bus.gain.value = 1.3; bus.connect(f).connect(ac.destination) } else bus.connect(ac.destination);'),"),
]:
    assert src.count(a) == 1, (src.count(a), a); src = src.replace(a, b)
exec(compile(src, "regla/build.py", "exec"))
