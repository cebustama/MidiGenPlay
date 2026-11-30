# Construye index.html = head.part (estilo de WH-1b) + body.part, con el
# planificador de líneas (WH-1a), el plan de ritmo armónico (WH-1b), el
# prototipo de la batería que marca el plan (drumplan.js) y los patrones
# reales del motor (taller de batería de ALWTTT, patrones.json).
import json, pathlib
d = pathlib.Path(__file__).parent
R = d.parent
head = (d / "head.part").read_text(encoding="utf-8")
body = (d / "body.part").read_text(encoding="utf-8")
lines = (R / "2026-11-26-wh1a-pruebas" / "planner.js").read_text(encoding="utf-8")
hr = (R / "2026-11-28-wh1b-pruebas" / "hrplan.js").read_text(encoding="utf-8")
dr = (d / "drumplan.js").read_text(encoding="utf-8")
lib = json.load(open(r"D:\Projects\ALWTTT25\Docs\reference\taller-bateria\patrones.json", encoding="utf-8"))
GM = {35: "K", 36: "K", 38: "S", 40: "S", 42: "H", 46: "O", 49: "C", 57: "C", 51: "R", 59: "R", 44: "P"}
WANT = ["FF_DiscoPulse", "FF_Rock8c", "SP_Funk8c", "SP_Jazz8c"]
pats = {}
for p in lib["patterns"]:
    if p["id"] not in WANT: continue
    sub = p["subdivisions"]; hits = []
    for l in p["lanes"]:
        ins = GM.get(l["gm"])
        if not ins: raise SystemExit("GM sin mapa: %s %s" % (p["id"], l["gm"]))
        for k, s in enumerate(l["steps"]):
            if s < 0: continue
            hits.append({"i": ins, "b": round(k / sub, 6), "v": l["def"] if s == 0 else s})
    pats[p["id"]] = {"bars": p["measures"], "sub": sub, "bpm": p.get("bpm"), "hits": hits}
assert set(pats) == set(WANT), set(WANT) - set(pats)
js = lines + "\n" + hr + "\n" + dr + "\nconst PATTERNS=" + json.dumps(pats) + ";\n"
out = head + body.replace("/*PLANNER*/", js)
(d / "index.html").write_text(out, encoding="utf-8")
print("index.html", len(out), {k: (v["bars"], v["sub"], len(v["hits"])) for k, v in pats.items()})
