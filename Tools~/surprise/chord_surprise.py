#!/usr/bin/env python3
"""Chord surprise / uncertainty analyser for MidiGenPlay progressions.

Offline research tool (no Unity, stdlib only). It imitates the method of
Cheung et al. 2019 (Current Biology 29:4084) in a reduced form:

- alphabet: (root interval from the tonic in semitones, quality family);
  inversions and extensions above the seventh are dropped;
- long-term model (LTM): interpolated PPM (escape method C, order bound K)
  trained on the McGill Billboard corpus (CC0) plus, optionally, the own
  library layer (leave-one-out when scoring a library progression);
- short-term model (STM): the same PPM trained incrementally on the piece;
- BOTH: entropy-weighted geometric mean of LTM and STM (Pearce 2005).

Per chord: surprise = information content -log2 P(chord | context);
uncertainty = entropy of the predictive distribution before the chord.

It is NOT IDyOM: no viewpoints, no PPM*, no update exclusion. Numbers are
comparable inside this tool, not to the papers' absolute values.

Usage (from the package root, Python 3.10+):
  python -I "Tools~/surprise/chord_surprise.py" --corpus "Tools~/surprise/.cache/dl/McGill-Billboard" \
      --assets "<dir with ChordProgressionData .asset files>" [--assets ...] \
      [--extra "Tools~/surprise/extra_progressions.txt"] --out "Tools~/surprise/out"
"""
from __future__ import annotations

import argparse
import csv
import json
import math
import random
import re
import statistics
from collections import defaultdict
from pathlib import Path

# ---------------------------------------------------------------- alphabet
NOTE = {"C": 0, "D": 2, "E": 4, "F": 5, "G": 7, "A": 9, "B": 11}

# Harte quality (Billboard) -> family. Unknown qualities fall back by prefix.
HARTE = {
    "maj": "maj", "maj(9)": "maj", "maj(11)": "maj", "5": "maj", "1": "maj",
    "min": "min", "min(9)": "min", "min(11)": "min", "min(b13)": "min", "minmaj7": "min",
    "7": "7", "9": "7", "11": "7", "13": "7", "5(b7)": "7",
    "min7": "min7", "min9": "min7", "min11": "min7", "min7(11)": "min7", "min13": "min7",
    "maj7": "maj7", "maj9": "maj7", "maj13": "maj7",
    "maj6": "maj6", "maj6(9)": "maj6", "min6": "min6",
    "sus4": "sus4", "sus4(9)": "sus4", "sus2": "sus2",
    "sus4(b7)": "7sus4", "sus4(b7,9)": "7sus4", "sus4(b7,9,13)": "7sus4", "sus2(b7)": "7sus4",
    "dim": "dim", "hdim7": "hdim7", "dim7": "dim7", "aug": "aug", "aug(b7)": "aug",
}

# MidiGenPlay ChordQuality ordinals (MusicTheory.ChordQuality.cs, append-only enum).
MGP_QUALITY = ["maj", "min", "dim", "aug", "maj7", "min7", "7", "hdim7", "dim7",
               "sus2", "sus4", "maj6", "min6", "7sus4",
               "7", "maj7", "min7"]  # 14 Dominant9, 15 Major9, 16 Minor9 -> seventh family

# Tonality enum order and scale intervals (MusicTheory.Tonality.cs).
MODES = ["Ionian", "Dorian", "Phrygian", "Lydian", "Mixolydian", "Aeolian", "Locrian"]
IONIAN = [0, 2, 4, 5, 7, 9, 11]
MODE_STEPS = {m: [(IONIAN[(i + k) % 7] - IONIAN[i]) % 12 for k in range(7)] for i, m in enumerate(MODES)}


def harte_family(q: str) -> str:
    q = q.split("/")[0]
    if q in HARTE:
        return HARTE[q]
    for prefix, fam in (("hdim", "hdim7"), ("dim7", "dim7"), ("dim", "dim"), ("aug", "aug"),
                        ("minmaj", "min"), ("min7", "min7"), ("min", "min"), ("maj7", "maj7"),
                        ("maj", "maj"), ("sus4(b7", "7sus4"), ("sus", "sus4"), ("7", "7"), ("9", "7")):
        if q.startswith(prefix):
            return fam
    return "maj"


def sym(root_pc: int, fam: str) -> str:
    return f"{root_pc % 12}:{fam}"


# ------------------------------------------------------------- the corpus
CHORD_RE = re.compile(r"\b([A-G])([b#]*):([^\s|,]+)")


def parse_billboard(root: Path) -> list[list[str]]:
    """One symbol sequence per song (duplicates by title+artist dropped)."""
    songs, seen = [], set()
    for f in sorted(root.rglob("salami_chords.txt")):
        text = f.read_text(encoding="utf-8", errors="replace").splitlines()
        title = artist = ""
        tonic = None
        seq: list[str] = []
        for line in text:
            if line.startswith("#"):
                if line.startswith("# title:"):
                    title = line[8:].strip().lower()
                elif line.startswith("# artist:"):
                    artist = line[9:].strip().lower()
                elif line.startswith("# tonic:"):
                    t = line[8:].strip()
                    tonic = (NOTE[t[0]] + t.count("#") - t.count("b")) % 12 if t and t[0] in NOTE else None
                continue
            if tonic is None or "|" not in line:
                continue
            body = line.split("\t", 1)[-1]
            bars = body[body.find("|"):body.rfind("|") + 1]
            m = re.search(r"\|\s*x(\d+)", body)
            reps = int(m.group(1)) if m else 1
            chords = []
            for r, acc, q in CHORD_RE.findall(bars):
                pc = (NOTE[r] + acc.count("#") - acc.count("b") - tonic) % 12
                chords.append(sym(pc, harte_family(q)))
            for _ in range(reps):
                for s in chords:
                    if not seq or seq[-1] != s:
                        seq.append(s)
        key = (title, artist)
        if seq and key not in seen:
            seen.add(key)
            songs.append(seq)
    return songs


# ------------------------------------------------------ own progressions
def _hex_ints(h: str) -> list[int]:
    h = h.strip()
    return [int.from_bytes(bytes.fromhex(h[i:i + 8]), "little") for i in range(0, len(h) - 7, 8)]


def parse_asset(path: Path) -> dict | None:
    text = path.read_text(encoding="utf-8", errors="replace")
    if "ChordProgressionData" not in text:
        return None
    events, cur = [], None
    tonal, orig, policy = [], "", 0
    for line in text.splitlines():
        s = line.strip()
        if s.startswith("- startStep:"):
            cur = {"start": int(s.split(":")[1])}
            events.append(cur)
        elif cur is not None and ":" in s and not s.startswith("-"):
            k, v = s.split(":", 1)
            if k in ("degree", "quality", "degreeAccidental", "hasAppliedTarget", "appliedTarget", "isDiatonic"):
                cur[k] = int(v)
            elif k in ("tonalities", "originalInput", "qualityRenderPolicy", "m_Name"):
                cur = None
        if s.startswith("tonalities:"):
            tonal = _hex_ints(s.split(":", 1)[1])
        if s.startswith("originalInput:"):
            orig = s.split(":", 1)[1].strip().strip('"')
        if s.startswith("qualityRenderPolicy:"):
            policy = int(s.split(":")[1])
    if not events:
        return None
    mode = home_mode(path.stem, orig, [MODES[t] for t in tonal if 0 <= t < 7])
    steps = MODE_STEPS[mode]
    seq = []
    for e in sorted(events, key=lambda e: e["start"]):
        deg, acc = e.get("degree", 0) % 7, e.get("degreeAccidental", 0)
        if e.get("hasAppliedTarget"):
            pc, fam = steps[e.get("appliedTarget", 0) % 7] + 7, "7"
        else:
            pc = steps[deg] + acc
            q = e.get("quality", 0)
            fam = MGP_QUALITY[q] if 0 <= q < len(MGP_QUALITY) else "maj"
            if policy > 0 and acc == 0 and e.get("isDiatonic", 1):
                fam = diatonic_family(mode, deg, fam, functional=(policy == 2))
        s = sym(pc, fam)
        if not seq or seq[-1] != s:
            seq.append(s)
    return {"name": path.stem, "mode": mode, "policy": policy, "roman": orig, "seq": seq, "source": str(path)}


NAME_MODE = (("Dorico", "Dorian"), ("Dorian", "Dorian"), ("Frigio", "Phrygian"), ("Lidio", "Lydian"),
             ("Mixo", "Mixolydian"), ("Locrio", "Locrian"), ("Eolico", "Aeolian"), ("_Min_", "Aeolian"),
             ("_Maj_", "Ionian"))


def home_mode(name: str, roman: str, allowed: list[str]) -> str:
    """The mode a progression is analysed in. One allowed tonality wins; otherwise a
    name hint (Prog_Min_, Prog_Modal_Dorico_...), otherwise the case of the first numeral."""
    if len(allowed) == 1:
        return allowed[0]
    mode = next((m for hint, m in NAME_MODE if hint in name), None)
    if mode is None:
        m = re.match(r"^[b#♭♯]*([ivIV]+)", roman.strip())
        mode = "Aeolian" if m and m.group(1) == "i" else "Ionian"
    if allowed and mode not in allowed:
        mode = allowed[0]
    return mode


SEVENTH_FAMS = {"maj7", "min7", "7", "hdim7", "dim7"}


def diatonic_family(mode: str, deg: int, authored: str, functional: bool) -> str:
    """Approximates RUNTIME-REQUALITY: diatonic triad/seventh of the mode, size kept.
    Functional policy raises a minor v to V in modes without a leading tone (approx.)."""
    if authored not in SEVENTH_FAMS and authored not in ("maj", "min", "dim", "aug"):
        return authored                      # sus, sixths: left as authored
    st = MODE_STEPS[mode]
    third = (st[(deg + 2) % 7] - st[deg]) % 12
    fifth = (st[(deg + 4) % 7] - st[deg]) % 12
    seventh = (st[(deg + 6) % 7] - st[deg]) % 12
    if functional and deg == 4 and third == 3:
        third, seventh = 4, 10
    triad = {(4, 7): "maj", (3, 7): "min", (3, 6): "dim", (4, 8): "aug"}.get((third, fifth), "maj")
    if authored not in SEVENTH_FAMS:
        return triad
    return {("maj", 11): "maj7", ("maj", 10): "7", ("min", 10): "min7", ("min", 11): "min",
            ("dim", 10): "hdim7", ("dim", 9): "dim7"}.get((triad, seventh), triad)


ROMAN = ["I", "II", "III", "IV", "V", "VI", "VII"]
ROMAN_RE = re.compile(r"^([b#]?)(VII|VI|IV|V|III|II|I|vii|vi|iv|v|iii|ii|i)(.*)$")


def parse_roman(token: str, mode: str) -> str:
    m = ROMAN_RE.match(token)
    if not m:
        raise ValueError(f"bad numeral: {token}")
    acc, num, suf = m.groups()
    deg = ROMAN.index(num.upper())
    pc = MODE_STEPS[mode][deg] + (-1 if acc == "b" else 1 if acc == "#" else 0)
    lower = num.islower()
    suf = suf.replace("ø", "hdim").replace("°", "dim")
    if suf.startswith("hdim"):
        fam = "hdim7"
    elif suf.startswith("dim7"):
        fam = "dim7"
    elif suf.startswith("dim"):
        fam = "dim"
    elif suf.startswith("+") or suf.startswith("aug"):
        fam = "aug"
    elif suf in ("maj7", "maj9", "M7"):
        fam = "maj7"
    elif suf in ("7sus4",):
        fam = "7sus4"
    elif suf.startswith("sus"):
        fam = "sus2" if suf == "sus2" else "sus4"
    elif suf in ("7", "9", "13", "m7", "m9"):
        fam = "min7" if lower or suf.startswith("m") else "7"
    elif suf in ("6", "m6"):
        fam = "min6" if lower or suf == "m6" else "maj6"
    else:
        fam = "min" if lower else "maj"
    return sym(pc, fam)


def parse_extra(path: Path) -> list[dict]:
    """Lines: name | mode | numerals separated by spaces or dashes. # = comment."""
    out = []
    for line in path.read_text(encoding="utf-8").splitlines():
        line = line.strip()
        if not line or line.startswith("#"):
            continue
        name, mode, body = [p.strip() for p in line.split("|")]
        seq = []
        for tok in re.split(r"[\s–-]+", body):
            if tok:
                s = parse_roman(tok, mode)
                if not seq or seq[-1] != s:
                    seq.append(s)
        out.append({"name": name, "mode": mode, "policy": 0, "roman": body, "seq": seq, "source": str(path)})
    return out


# ------------------------------------------------------------------ PPM
class PPM:
    """Interpolated PPM, escape method C, order bound K (no exclusion).

    Symbols are ints 0..N-1. counts[ctx] = {symbol: weight}; totals cached."""

    def __init__(self, n: int, order: int):
        self.N = n
        self.K = order
        self.counts: dict[tuple, dict[int, float]] = defaultdict(dict)
        self.totals: dict[tuple, float] = defaultdict(float)

    def _ctxs(self, history: list[int]):
        h = len(history)
        for k in range(0, min(self.K, h) + 1):
            yield tuple(history[h - k:]) if k else ()

    def update(self, history: list[int], s: int, weight: float = 1.0) -> None:
        for ctx in self._ctxs(history):
            c = self.counts[ctx]
            c[s] = c.get(s, 0.0) + weight
            self.totals[ctx] += weight
            if c[s] <= 1e-9:
                del c[s]

    def train(self, seq: list[int], weight: float = 1.0) -> None:
        """Contexts start with BOS (id N, never predicted)."""
        hist = [self.N]
        for s in seq:
            self.update(hist, s, weight)
            hist.append(s)

    def untrain(self, seq: list[int], weight: float = 1.0) -> None:
        self.train(seq, -weight)

    def dist(self, history: list[int]) -> list[float]:
        p = [1.0 / self.N] * self.N
        for ctx in self._ctxs(history):
            c = self.counts.get(ctx)
            if not c:
                continue
            total, types = self.totals[ctx], len(c)
            denom = total + types
            beta = types / denom
            p = [beta * v for v in p]
            for a, n in c.items():
                p[a] += n / denom
        return p


def entropy(p: list[float]) -> float:
    return -sum(v * math.log2(v) for v in p if v > 0)


def both(pl: list[float], ps: list[float], bias: float = 1.0) -> list[float]:
    """Entropy-weighted geometric mean (IDyOM 'BOTH'), renormalised."""
    hmax = math.log2(len(pl))
    wl = (max(entropy(pl), 1e-6) / hmax) ** -bias
    ws = (max(entropy(ps), 1e-6) / hmax) ** -bias
    a, b = wl / (wl + ws), ws / (wl + ws)
    raw = [math.exp(a * math.log(x) + b * math.log(y)) for x, y in zip(pl, ps)]
    z = sum(raw)
    return [v / z for v in raw]


def score(seq: list[int], ltm: PPM, order: int) -> list[tuple[float, float, float, float]]:
    """Per chord: (S_both, U_both, S_ltm, U_ltm).

    LTM alone = schematic expectation (the style; persists across repeats).
    BOTH = LTM + STM learning this piece (dynamic; repetition wears it out)."""
    stm = PPM(ltm.N, order)
    out = []
    hist = [ltm.N]
    for s in seq:
        pl = ltm.dist(hist)
        p = both(pl, stm.dist(hist))
        out.append((-math.log2(p[s]), entropy(p), -math.log2(pl[s]), entropy(pl)))
        stm.update(hist, s)
        hist.append(s)
    return out


# ------------------------------------------------------------------ main
def pct(values: list[float], q: float) -> float:
    v = sorted(values)
    return v[min(len(v) - 1, int(q * len(v)))]



def main() -> None:
    ap = argparse.ArgumentParser(description=__doc__, formatter_class=argparse.RawDescriptionHelpFormatter)
    ap.add_argument("--corpus", required=True, type=Path)
    ap.add_argument("--assets", action="append", default=[], type=Path)
    ap.add_argument("--extra", type=Path)
    ap.add_argument("--out", required=True, type=Path)
    ap.add_argument("--order", type=int, default=3)
    ap.add_argument("--loops", type=int, default=4, help="times each own progression is looped")
    ap.add_argument("--layer-weight", type=float, default=1.0, help="weight of the own-library layer in the LTM")
    ap.add_argument("--folds", type=int, default=10)
    ap.add_argument("--seed", type=int, default=1)
    a = ap.parse_args()

    corpus = parse_billboard(a.corpus)
    own: list[dict] = []
    for d in a.assets:
        for f in sorted(d.rglob("*.asset")):
            r = parse_asset(f)
            if r and r["seq"]:
                own.append(r)
    if a.extra:
        own.extend(parse_extra(a.extra))

    alphabet = sorted({s for q in corpus for s in q} | {s for r in own for s in r["seq"]})
    code = {s: i for i, s in enumerate(alphabet)}
    corpus = [[code[s] for s in q] for q in corpus]
    for r in own:
        r["ids"] = [code[s] for s in r["seq"]]
    N = len(alphabet)
    a.out.mkdir(parents=True, exist_ok=True)

    # 1) corpus distribution with k-fold cross-validation (Billboard only)
    rng = random.Random(a.seed)
    idx = list(range(len(corpus)))
    rng.shuffle(idx)
    folds = [idx[i::a.folds] for i in range(a.folds)]
    cols = {"S": [], "U": [], "Sl": [], "Ul": []}
    for k, test in enumerate(folds):
        ltm = PPM(N, a.order)
        test_set = set(test)
        for i, q in enumerate(corpus):
            if i not in test_set:
                ltm.train(q)
        for i in test:
            for sb, ub, sl, ul in score(corpus[i], ltm, a.order):
                cols["S"].append(sb); cols["U"].append(ub); cols["Sl"].append(sl); cols["Ul"].append(ul)

    def stats(xs):
        return {"p40": pct(xs, .4), "p60": pct(xs, .6), "mean": statistics.fmean(xs), "sd": statistics.pstdev(xs)}
    th = {k: stats(v) for k, v in cols.items()}

    # 2) LTM for the own progressions: Billboard + own layer (leave-one-out)
    ltm = PPM(N, a.order)
    for q in corpus:
        ltm.train(q)
    looped = {}
    for r in own:
        unit = r["ids"]
        if len(unit) > 1 and unit[0] == unit[-1]:   # the loop seam would repeat a chord: cyclic unit
            unit = unit[:-1]
        r["unit"] = unit
        looped[r["name"]] = unit * a.loops
    if a.layer_weight > 0:
        for r in own:
            ltm.train(looped[r["name"]], a.layer_weight)

    def z(x, key):
        return (x - th[key]["mean"]) / th[key]["sd"]

    def zone(u, s, uk, sk):
        ul = "L" if u <= th[uk]["p40"] else "H" if u >= th[uk]["p60"] else "M"
        sl = "L" if s <= th[sk]["p40"] else "H" if s >= th[sk]["p60"] else "M"
        return {("L", "H"): "remate", ("H", "L"): "resolución", ("L", "L"): "familiar",
                ("H", "H"): "desconcierto"}.get((ul, sl), f"U{ul}S{sl}")

    def cheung(u, s, uk, sk):
        zu, zs = z(u, uk), z(s, sk)
        return -0.143 * zu - 0.327 * zs - 0.124 * zu * zs

    rows, summary = [], []
    for r in own:
        seq = looped[r["name"]]
        if a.layer_weight > 0:
            ltm.untrain(seq, a.layer_weight)      # leave-one-out
        sc = score(seq, ltm, a.order)
        if a.layer_weight > 0:
            ltm.train(seq, a.layer_weight)
        n = len(r["unit"])
        for i, (sb, ub, sl, ul) in enumerate(sc):
            rows.append({"progression": r["name"], "loop": i // n + 1, "step": i % n + 1, "chord": alphabet[seq[i]],
                         "S_style": round(sl, 3), "U_style": round(ul, 3), "zone_style": zone(ul, sl, "Ul", "Sl"),
                         "cheung_style": round(cheung(ul, sl, "Ul", "Sl"), 3),
                         "S_song": round(sb, 3), "U_song": round(ub, 3)})
        # schematic profile: loop 2 (the seam chord now has its real predecessor)
        l2 = sc[n:2 * n] if a.loops > 1 else sc[:n]
        peak = max(range(n), key=lambda i: l2[i][2])
        summary.append({
            "progression": r["name"], "mode": r["mode"], "policy": r["policy"], "roman": r["roman"], "chords": n,
            "S_style": round(statistics.fmean(x[2] for x in l2), 2),
            "U_style": round(statistics.fmean(x[3] for x in l2), 2),
            "peak_step": peak + 1, "peak_chord": alphabet[seq[n + peak if a.loops > 1 else peak]],
            "peak_S_style": round(l2[peak][2], 2),
            "cheung_style": round(statistics.fmean(cheung(x[3], x[2], "Ul", "Sl") for x in l2), 3),
            "zones_style": " ".join(zone(x[3], x[2], "Ul", "Sl") for x in l2),
            "S_song_loop1": round(statistics.fmean(x[0] for x in sc[:n]), 2),
            "S_song_loop2": round(statistics.fmean(x[0] for x in l2), 2),
            "S_song_last": round(statistics.fmean(x[0] for x in sc[-n:]), 2),
        })

    with open(a.out / "chords.csv", "w", newline="", encoding="utf-8") as f:
        w = csv.DictWriter(f, fieldnames=list(rows[0].keys()))
        w.writeheader()
        w.writerows(rows)
    with open(a.out / "progressions.csv", "w", newline="", encoding="utf-8") as f:
        w = csv.DictWriter(f, fieldnames=list(summary[0].keys()))
        w.writeheader()
        w.writerows(sorted(summary, key=lambda d: -d["cheung_style"]))
    meta = {"corpus_songs": len(corpus), "corpus_chords": sum(map(len, corpus)), "alphabet": len(alphabet),
            "order": a.order, "loops": a.loops, "layer_weight": a.layer_weight, "folds": a.folds,
            "thresholds": {k: {kk: round(vv, 3) for kk, vv in v.items()} for k, v in th.items()},
            "own_progressions": len(own)}
    (a.out / "meta.json").write_text(json.dumps(meta, indent=2, ensure_ascii=False), encoding="utf-8")
    print(json.dumps(meta, indent=2, ensure_ascii=False))


if __name__ == "__main__":
    main()
