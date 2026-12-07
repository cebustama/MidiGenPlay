# CONEXION-1, rebanada 4 · página de oído (2026-12-07). python build.py escribe index.html.
# Misma página que V7x (head de WH-1d + cuerpo de V7x + los planificadores portados), con los casos de r4.js.
# El cuerpo se toma de 2026-12-01-v7x-pruebas/body.part y se adapta aquí con sustituciones comprobadas.
import pathlib
d = pathlib.Path(__file__).parent
R = d.parent
V7, VX = R / "2026-11-30-v7-pruebas", R / "2026-12-01-v7x-pruebas"
REF = pathlib.Path(r"D:\Projects\ALWTTT25\Docs\reference")
TM = REF / "taller-melodia"
rd = lambda p: p.read_text(encoding="utf-8")

head = rd(R / "2026-11-28-wh1d-pruebas" / "head.part")
head = head.replace("<title>WH-1d · La batería empuja</title>", "<title>CONEXION-1 · Rebanada 4 · como uno</title>").replace("Hoja de pruebas WH-1d", "Hoja de pruebas CONEXION-1 · rebanada 4")
assert "Rebanada 4" in head
META = '<meta name="claude:search" content="Hoja de pruebas de oído de un motor de música generativa. Veintiséis casos en cuatro grupos, cada uno con dos botones A y B que suenan en bucle con un sintetizador del navegador, un dibujo de batería, acordes, voz y bajo, y casillas para valorar y anotar. Al final, un botón copia los resultados como texto.">'
head = head.replace("</title>", "</title>\n" + META, 1)
assert META in head

body = rd(VX / "body.part")
def sub(old, new, count=1):
    global body
    assert body.count(old) == count, (body.count(old), old[:70])
    body = body.replace(old, new)
def between(a, b, new):
    global body
    i = body.index(a); j = body.index(b, i)
    body = body[:i] + new + body[j:]

# --- cabecera
between('<span class="eyebrow">MidiGenPlay · V7x', '</header>', '''<span class="eyebrow">MidiGenPlay · CONEXION-1 · rebanada 4 · 2026-12-07</span>
  <h1>Como uno: lo que el motor aún no sabe hacer</h1>
  <p class="read">Cuatro cosas que harían que el nivel 3 de conexión suene de verdad a una sola banda, y que hoy no existen en el motor. Esta página sirve para que <b>decidas de oído</b> las cuatro preguntas abiertas (R4-1 a R4-4) antes de programar nada. Cada caso tiene dos botones, <b>A</b> y <b>B</b>; lo que cambia lo dice el caso. Son 26 casos en cuatro grupos: puedes oír solo los grupos que te interesen.</p>
  <div class="facts">
    <span>Batería: <b>patrones reales</b> FF_Rock8c, SP_Funk8c, FF_DiscoPulse</span>
    <span>Golpes en los acentos: <b>las reglas de AccentFollowPlanner</b> y los niveles 2 y 3 de la tabla de conexión</span>
    <span>Respuesta y eco del bajo: <b>BassAnswerPlanner</b> (el de V7x)</span>
    <span>Melodías: <b>cartas reales de Zig</b> o el planificador del Taller</span>
    <span>Etiqueta <b>variante</b> = no existe en el motor: es lo que se decide aquí</span>
  </div>
''')
# --- leyenda y texto
sub('<span><i class="sw" style="border:1.5px dashed var(--muted)"></i>voz y bajo en A (al sonar A, en ámbar y al frente)</span>',
    '<span><i class="sw" style="border:1.5px dashed var(--muted)"></i>lo que suena en A cuando es distinto (voz y bajo: al sonar A, en ámbar y al frente)</span>')
sub('<span>● acento fuerte · ▒ fill · ▲ nota movida · › con ataque · ═ alargada · = unísono · ! ajustada al acorde · ♭ blue note · ⌒ ligada</span>',
    '<span>● acento fuerte · ▒ fill · ▲ golpe nuevo en un acento · ♭ blue note · ⌒ ligada</span>')
sub('La voz y el bajo se dibujan con altura (más arriba, más agudo). La franja verde clara marca los compases donde la voz calla y el bajo tiene el turno. La línea punteada amarilla marca dónde suena un cambio empujado.',
    'Las filas de batería, acentos y acordes muestran <b>B</b>; lo que A hace distinto va punteado. La voz y el bajo se dibujan con altura (más arriba, más agudo). La franja verde clara marca los compases donde la voz calla y el bajo tiene el turno.')
sub('<option value="0" selected>el del patrón</option><option>80</option><option>96</option><option>110</option><option>123</option>',
    '<option value="0" selected>el del caso</option><option>60</option><option>66</option><option>72</option><option>84</option><option>96</option><option>110</option><option>123</option>')
between('<p class="read">La banda es un sinte simple del navegador', '</section>',
    '<p class="read">La banda es un sinte simple del navegador: juzga el ritmo, las notas y el reparto de turnos, no el timbre. La voz puede ser el sinte o <b>la voz de Zig</b> (selector «Voz»); la primera vez que suena cada caso con una voz tarda un segundo. Lo que guste aquí se programa en el motor en otra sesión y se vuelve a oír en el juego, con las cartas y los sonidos reales.</p>\n')
# --- claves de almacenamiento y resultado
sub('"v7x-voz"', '"cx4-voz"', 2); sub('"v7x-mel"', '"cx4-mel"', 2)
sub('const KEY="v7x-pruebas-2"', 'const KEY="conexion-r4-pruebas"')
sub('"V7X-PRUEBAS-2\\n"', '"CONEXION-R4-PRUEBAS\\n"')
# --- datos de cada caso y etiquetas
between('function stat(cs){', '// ---------------- notas ----------------', 'function stat(cs){return r4Stat(cs,bpmOf(cs))}\n\n')
sub('const tg=cs.v?["var","variante"]:["motor","propuesta"];', 'const tg=cs.v?["var","variante"]:cs.ref?["ref","referencia"]:["motor","motor"];')
sub('const lblOf=(cs,m)=>m==="off"?(cs.ta||"Hoy"):(cs.tb||"Responde");', 'const lblOf=(cs,m)=>m==="off"?(cs.ta||"A"):(cs.tb||"B");')
between('document.getElementById("dec").innerHTML=[', '].map(([id,t,c])', '''document.getElementById("dec").innerHTML=[
 ["R4-1 · Unísono","¿quién copia a quién?","A–C funk · D–E rock · F solo en el compás 4 · G referencia"],
 ["R4-2 · El fill en el turno","¿qué hace la batería cuando el bajo contesta?","H hueco · I adelgaza · J cierra con el bajo · K da la entrada · L relevo · M con eco"],
 ["R4-3 · Eco condicionado","¿qué es «variedad»?","N–O referencias · P Grito · Q Balada · R Blues · S Showtime · T eco con contorno"],
 ["R4-4 · Tempo lento","¿umbral de BPM o de segundos?","U–W salidas a 66 · X 84 · Y 100 · Z 120"]
''')
# --- dibujo: batería, acentos y acordes de B, con lo de A punteado cuando difiere
sub('''const ROWS=[["bombo","d",dk(off.drums,["K"])],["caja","d",dk(off.drums,["S"])],["platos","d",dk(off.drums,["H","O","C","R","P"])],
    ["acentos","a",off.acc.filter(a=>a.w>=.6&&a.b<LEN-1e-6)],["acordes","c",off.chords.filter(h=>h.s<LEN-1e-6)]];''',
'''const rowsOf=C=>[["bombo","d",dk(C.drums,["K"])],["caja","d",dk(C.drums,["S"])],["platos","d",dk(C.drums,["H","O","C","R","P"])],
    ["acentos","a",C.acc.filter(a=>a.w>=.6&&a.b<LEN-1e-6)],["acordes","c",C.chords.filter(h=>h.s<LEN-1e-6)]];
  const ROWS=rowsOf(onC),GHOST=rowsOf(off);''')
sub('''off.fills.forEach(f=>{if(f.s<LEN)s+=`<rect x="${bx(f.s)}" y="${TOP-4}" width="${bx(Math.min(f.e,LEN))-bx(f.s)}" height="${H-TOP}" fill="${css("--fill")}" opacity=".16"/>`});''',
'''onC.fills.forEach(f=>{if(f.s<LEN)s+=`<rect x="${bx(f.s)}" y="${TOP-4}" width="${bx(Math.min(f.e,LEN))-bx(f.s)}" height="${H-TOP}" fill="${css("--fill")}" opacity=".16"/>`});
  if(JSON.stringify(off.fills)!==JSON.stringify(onC.fills))off.fills.forEach(f=>{if(f.s<LEN)s+=`<rect x="${bx(f.s)}" y="${TOP-4}" width="${bx(Math.min(f.e,LEN))-bx(f.s)}" height="${H-TOP}" fill="none" stroke="${css("--fill")}" stroke-dasharray="4 3" opacity=".8"/>`});''')
sub('''    hits.forEach(h=>{
      if(kind==="a"){''',
'''    const gh=GHOST[ri][2];
    if(kind!=="a"&&JSON.stringify(gh)!==JSON.stringify(hits))gh.forEach(h=>{let x,w,hh;
      if(kind==="d"){x=bx(h.b);w=Math.max(3,bw/BPB/4-1.5);hh=h.i==="C"?12:h.i==="R"||h.i==="O"?8:h.i==="H"||h.i==="P"?5:10}else{x=bx(h.s);w=Math.max(2,h.d*bw/BPB-1.5);hh=h.af?8:12}
      s+=`<rect x="${x+.5}" y="${y+(12-hh)-1}" width="${w}" height="${hh+2}" rx="1.5" fill="none" stroke="${css("--muted")}" stroke-dasharray="2 2" opacity=".9"/>`});
    hits.forEach(h=>{
      if(kind==="a"){''')
sub('else{x=bx(h.s);w=Math.max(2,h.d*bw/BPB-1.5);hh=h.stab?8:12}\n      s+=`<rect x="${x+.5}" y="${y+(12-hh)}" width="${w}" height="${hh}" rx="1.5" fill="${css(col)}" opacity="${h.v>=85?.9:.5}"/>`})});',
    'else{x=bx(h.s);w=Math.max(2,h.d*bw/BPB-1.5);hh=h.af?8:12}\n      s+=`<rect x="${x+.5}" y="${y+(12-hh)}" width="${w}" height="${hh}" rx="1.5" fill="${css(col)}" opacity="${h.v>=85?.9:.5}"/>`;\n      if(kind==="c"&&h.af)s+=`<text class="mk" x="${x-1}" y="${y+3}" font-size="8" fill="${css("--marker")}">▲</text>`})});')
sub('''fill="${css("--bass")}" opacity="${n.ans?(n.v>=95?.95:.65):.5}"/>`);''',
    '''fill="${css("--bass")}" opacity="${n.ans||n.af?(n.v>=95?.95:.65):.5}"/>`+(n.af?`<text class="mk" x="${bx(n.s)-1}" y="${by(n.m)-5}" font-size="8" fill="${css("--marker")}">▲</text>`:""));''')

tb = rd(REF / "taller-bajo" / "template.html")
phr = tb[tb.index("const PHR = (() => {"):tb.index("/*/ENGINE*/")]
assert phr.rstrip().endswith("})();")
voz, canto = rd(TM / "motor-voz.js"), rd(TM / "motor-canto.js")
js = "\n".join([
    rd(R / "2026-11-26-wh1a-pruebas" / "planner.js"),
    rd(R / "2026-11-28-wh1b-pruebas" / "hrplan.js"),
    rd(R / "2026-11-28-wh1d-pruebas" / "drumplan.js"),
    voz, canto, phr,
    rd(VX / "listen.js"), rd(VX / "answer.js"),
    "const PATTERNS=" + rd(V7 / "patterns.json") + ";",
    "const CARTAS=" + rd(V7 / "cartas" / "cartas-notas.json") + ";",
    rd(d / "r4.js"), rd(d / "helpers.js"),
])
assert "</script" not in js
worker = "\n".join([voz, canto, """self.onmessage = (ev) => {
  const m = ev.data; let r;
  if (m.tipo === 'juego') r = MC.cantarJuego(m.notas, m.perfil, m.opts);
  else r = MC.cantarV2(m.notas, m.voz, m.opts);
  MC.normalizar(r.audio, 0.11);
  self.postMessage({ id: m.id, audio: r.audio }, [r.audio.buffer]);
};"""])
assert body.count("/*WORKER*/") == 1 and body.count("/*PLANNER*/") == 1
out = head + body.replace("/*WORKER*/", worker).replace("/*PLANNER*/", js)
# documento completo (las páginas anteriores eran fragmentos): doctype, head y body explícitos
assert out.count("</style>\n<main>") == 1
DOC_HEAD = ["<!DOCTYPE html>", '<html lang="es">', "<head>", '<meta charset="utf-8">', '<meta name="viewport" content="width=device-width, initial-scale=1">', ""]
out = "\n".join(DOC_HEAD) + out.replace("</style>\n<main>", "</style>\n</head>\n<body>\n<main>") + "\n</body>\n</html>\n"
assert "El bajo responde: tanda 2" not in out and "v7x-voz" not in out and "v7x-pruebas-2" not in out, "queda texto de la página de V7x"
(d / "index.html").write_text(out, encoding="utf-8")
print("index.html", len(out))
