"""Builds the "Acentos y fills" wrapped (MidiGenPlay, 2026-11-12).

Run: python -I -X utf8 build.py
Reads (read-only):
  - ../2026-11-12_biblioteca_fills_music_lab.md      the 13 Music Lab fills
  - ALWTTT25/Docs/reference/taller-bateria/patrones.json   demo grooves (real assets)
  - ALWTTT25/Docs/reference/taller-bateria/template.html   synthesized kit (copied block)
Writes: index.html (template.html with __DATA__ and __SYNTH__ filled).
"""
import json, re
from pathlib import Path

HERE = Path(__file__).resolve().parent
LIB = HERE.parent / "2026-11-12_biblioteca_fills_music_lab.md"
TALLER = Path(r"D:/Projects/ALWTTT25/Docs/reference/taller-bateria")
GROOVES = ["FF_DiscoPulse", "Syncopated Pocket (Funk)", "FF_HalfTimeHeavy", "WL_RockWaltz",
           "CS_RockBallad68", "OM_RockDrive54", "WL_JazzWaltz", "OM_TakeFiveSwing"]
TS = {"FourFour": (4, 4), "ThreeFour": (3, 4), "SixEight": (6, 8), "FiveFour": (5, 4)}
ACCENT, GHOST = 120, 50


def parse_fills(md):
    fills = []
    heads = list(re.finditer(r"^###\s+(.+?)\s*$", md, re.M))
    for i, h in enumerate(heads):
        body = md[h.end(): heads[i + 1].start() if i + 1 < len(heads) else len(md)]
        cut = re.search(r"^##\s", body, re.M)
        if cut: body = body[:cut.start()]
        fence = re.search(r"```\n(.*?)```", body, re.S)
        if not fence: continue
        name = h.group(1).replace("`", "").strip()
        w = re.search(r"(?:Peso|Weight)\s*:?\s*([0-9]+(?:[.,][0-9]+)?)", body, re.I)
        ts = re.search(r"Time signature:\s*(\w+)", body).group(1)
        subs = int(re.search(r"Subdivisions:\s*(\d+)", body).group(1))
        lanes = [(int(g), int(v)) for g, v in re.findall(r"\(GM (\d+)\)\s*—\s*default velocity (\d+)", body)]
        rows = [r.strip() for r in fence.group(1).strip().splitlines()]
        assert len(rows) == len(lanes), name
        beats = TS[ts][0]
        out = []
        for (gm, d), row in zip(lanes, rows):
            cells = row.replace("|", "").replace(" ", "")
            steps = []
            for c in cells[:beats * subs]:
                steps.append(-1 if c == "." else d if c == "x" else ACCENT if c == "X" else GHOST)
            out.append({"gm": gm, "def": d, "steps": steps})
        desc = re.search(r"\n\n([^\n*`|][^\n]+)\n", body)
        fills.append({"id": name, "ts": ts, "beats": beats, "unit": TS[ts][1], "subdivisions": subs,
                      "weight": float(w.group(1).replace(",", ".")) if w else 1.0,
                      "lanes": out, "desc": desc.group(1).strip() if desc else ""})
    return fills


def grooves():
    data = json.loads((TALLER / "patrones.json").read_text(encoding="utf-8"))
    by = {p["id"]: p for p in data["patterns"]}
    out = []
    for gid in GROOVES:
        p = by[gid]
        out.append({"id": gid, "ts": p["ts"], "beats": p["beats"], "unit": p["unit"], "measures": p["measures"],
                    "subdivisions": p["subdivisions"], "bpm": p.get("bpm") or 110,
                    "palette": p["palettes"][0]["id"] if p["palettes"] else "",
                    "lanes": [{"gm": l["gm"], "def": l["def"],
                               "steps": [(-1 if s < 0 else (l["def"] if s == 0 else s)) for s in l["steps"]]}
                              for l in p["lanes"]]})
    return out


def synth():
    t = (TALLER / "template.html").read_text(encoding="utf-8")
    a = t.index("/* ---------- kit:")
    b = t.index("/* ---------- transport ---------- */")
    return t[a:b]


fills = parse_fills(LIB.read_text(encoding="utf-8"))
assert len(fills) == 13, len(fills)
data = {"fills": fills, "grooves": grooves()}
page = (HERE / "template.html").read_text(encoding="utf-8")
page = page.replace("__DATA__", json.dumps(data, ensure_ascii=False, separators=(",", ":")))
page = page.replace("/*__SYNTH__*/", synth())
(HERE / "index.html").write_text(page, encoding="utf-8")
print(f"{len(fills)} fills, {len(data['grooves'])} grooves, index.html {len(page)} bytes")
