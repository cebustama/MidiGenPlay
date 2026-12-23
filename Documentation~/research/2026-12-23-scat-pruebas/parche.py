"""Copia de motor-voz.js y motor-canto.js con la perilla V.dic (dicción). No toca los originales de ALWTTT. Con dic = 0 suena igual byte a byte."""
import pathlib
TM = pathlib.Path(r"D:\Projects\ALWTTT25\Docs\reference\taller-melodia")
def cambia(s, a, b, n=1):
    assert s.count(a) == n, (s.count(a), a); return s.replace(a, b)
def motor():
    v = (TM / "motor-voz.js").read_text(encoding="utf-8"); c = (TM / "motor-canto.js").read_text(encoding="utf-8")
    v = cambia(v, "lifeTime: 0.2, strength: 0.3,", "lifeTime: 0.2, strength: this.golpe || 0.3,")
    i = c.index("function cantarV2("); h, c = c[:i], c[i:]
    c = cambia(c, "const pre = e.c ? preDe(e.c) : 0;", "let pre = e.c ? preDe(e.c) : 0; if (V.dic && i > 0) pre = Math.min(pre, 0.34 * (e.start - ev[i - 1].start));")
    c = cambia(c, "const enCons = t < e.start, hasta = e.legatoNext ? ev[cur + 1].cStart : e.end;",
      "const corta = V.dic && e.s.coda && CONS[e.s.coda].tipo === 'ocl', hasta0 = e.legatoNext ? ev[cur + 1].cStart : e.end;\n"
      "        const enCons = t < e.start, hasta = corta ? Math.min(hasta0 - 0.05, e.start + Math.max(0.09, 0.62 * (e.end - e.start))) : hasta0;")
    c = cambia(c, "if (e.s.coda && vivo && hasta - t < 0.08)", "if (e.s.coda && (corta ? t > hasta - 0.035 && t < hasta + 0.05 : vivo && hasta - t < 0.08))")
    c = cambia(c, "const drive = V.saturacion,", "const gol = V.dic && e && (Math.abs(t - e.start - 0.012) < 0.028 || (e.s.coda && t > e.end * 0 + e.start + 0.05 && T.transients.length > 0));\n"
      "      const ab = gol ? 1 - Math.exp(-2 * Math.PI * 9000 / SR) : a;\n      const drive = V.saturacion,")
    c = cambia(c, "lp1 += a * (out[i] - lp1); lp2 += a * (lp1 - lp2);", "lp1 += ab * (out[i] - lp1); lp2 += ab * (lp1 - lp2);")
    c = cambia(c, "v.reset();\n    for (let off = 0; off < frames; off += B)" if "v.reset();\n    for (let off = 0; off < frames; off += B)" in c else "    v.reset();\n", ("v.reset(); if (V.dic) S.golpe = 0.3 + V.dic;\n    for (let off = 0; off < frames; off += B)" if "v.reset();\n    for (let off = 0; off < frames; off += B)" in c else "    v.reset(); if (V.dic) S.golpe = 0.3 + V.dic;\n"))
    return v, h + c
if __name__ == "__main__":
    d = pathlib.Path(__file__).parent / "build"; d.mkdir(exist_ok=True); v, c = motor()
    (d / "motor-voz.js").write_text(v, encoding="utf-8"); (d / "motor-canto.js").write_text(c, encoding="utf-8"); print("ok", len(v), len(c))
