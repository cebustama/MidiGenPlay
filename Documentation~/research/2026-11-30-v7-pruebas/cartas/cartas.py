# Lee las 5 cartas de melodía del juego (YAML de ALWTTT) y escribe cartas.json para el volcado C# (Volcado.cs).
import json, pathlib, re
BASE = pathlib.Path(r"D:\Projects\ALWTTT25\Assets\Resources\Data\Cards\Composition\Melody Tracks\MelodyCardConfigs")
out = []
for name in ["Balada", "Blues", "Grito", "RiseUp", "Showtime"]:
    txt = (BASE / name / f"MelodyCardConfig_{name}.asset").read_text(encoding="utf-8")
    blk = txt.split("figureSettings:")[1]
    fs = {}
    for line in blk.splitlines()[1:]:
        m = re.match(r"^    (\w+): (-?[\d.]+)\s*$", line)
        if not m: break
        fs[m.group(1)] = float(m.group(2))
    seed = int(re.search(r"figureSeed: (-?\d+)", txt).group(1))
    vary = int(re.search(r"figureVaryPerSong: (\d)", txt).group(1))
    out.append({"id": name, "fs": fs, "seed": seed, "vary": vary})
(pathlib.Path(__file__).parent / "cartas.json").write_text(json.dumps(out, indent=1), encoding="utf-8")
print([(c["id"], len(c["fs"]), c["seed"]) for c in out])
