# Patrones reales del taller de batería -> patterns.json (mismo mapeo que WH-1d build.py)
import json, pathlib
d = pathlib.Path(__file__).parent
lib = json.load(open(r"D:\Projects\ALWTTT25\Docs\reference\taller-bateria\patrones.json", encoding="utf-8"))
GM = {35: "K", 36: "K", 38: "S", 40: "S", 42: "H", 46: "O", 49: "C", 57: "C", 51: "R", 59: "R", 44: "P"}
WANT = ["FF_DiscoPulse", "FF_Rock8c", "SP_Funk8c"]
pats = {}
for p in lib["patterns"]:
    if p["id"] not in WANT: continue
    sub = p["subdivisions"]; hits = []
    for l in p["lanes"]:
        ins = GM[l["gm"]]
        for k, s in enumerate(l["steps"]):
            if s < 0: continue
            hits.append({"i": ins, "b": round(k / sub, 6), "v": l["def"] if s == 0 else s})
    pats[p["id"]] = {"bars": p["measures"], "sub": sub, "bpm": p.get("bpm"), "hits": hits}
assert set(pats) == set(WANT)
(d / "patterns.json").write_text(json.dumps(pats), encoding="utf-8")
print({k: (v["bars"], v["sub"], v["bpm"], len(v["hits"])) for k, v in pats.items()})
