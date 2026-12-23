// SCAT-1 · prototipo para portar. carreras() → MidiGenPlay (pasada opt-in tras ApplyForm); silabasScat() y la dicción → ALWTTT.
const ESC = { mayor: [0, 2, 4, 5, 7, 9, 11], menor: [0, 2, 3, 5, 7, 8, 10] };
const semis = (esc, n) => { const L = 7, o = Math.floor(n.g / L); return 12 * o + esc[n.g - o * L] + n.a; };
// Una carrera llega por grados al final de frase E y ocupa los `len` tiempos anteriores.
// o = { cada: 2|4 compases, rejilla: "8"|"3"|"mix", forma: "alterna"|"sube"|"baja"|"arco", cromatica: bool }
const REJ = { "8": [0, 2 / 3], "3": [0, 1 / 3, 2 / 3] };
function carreras(notas, esc, o) {
  let ns = notas.map(n => ({ ...n })); const fines = ns.filter(n => n.f && !n.s);
  fines.forEach((E, i) => {
    if (o.cada === 4 && i % 2 === 0) return;                       // solo en la respuesta
    const T = E.b, S = Math.max(Math.floor(T) - 3, T - 3.01); let pos = [];
    for (let k = 0; Math.ceil(S - 1e-6) + k < T - 1e-6; k++) { const q = Math.ceil(S - 1e-6) + k, r = o.rejilla === "mix" ? (q + 1 >= T - 1e-6 ? "3" : "8") : o.rejilla; for (const x of REJ[r]) if (q + x < T - .2) pos.push([q + x, r]); }
    const n = pos.length, h = Math.ceil(n / 2), g = E.g, hi = Math.max(12, g + 2), lo = -3;
    const F = { sube: k => g - k, baja: k => g + k, arco: k => g + (k <= h ? k : 2 * h - k), valle: k => g - (k <= h ? k : 2 * h - k) };
    const cabe = f => { for (let k = 1; k <= n; k++) if (F[f](k) > hi || F[f](k) < lo) return false; return true; };
    const quiere = o.forma === "alterna" ? ((o.cada === 4 ? (i >> 1) : i) % 2 ? "baja" : "sube") : o.forma;
    const orden = [quiere, ...(quiere === "baja" ? ["arco", "valle", "sube"] : quiere === "sube" ? ["valle", "arco", "baja"] : ["valle", "baja", "sube"])];
    const ini = pos[0][0], ant0 = ns.filter(x => x.b < ini - 1e-6 && !x.s).pop(), cerca = f => !ant0 || Math.abs(F[f](n) - ant0.g) <= 6;
    const forma = orden.find(f => cabe(f) && cerca(f)) || orden.find(cabe); if (!forma) return; ns = ns.filter(x => x.b < ini - 1e-6 || x.b >= T - 1e-6);
    const prev = ns.filter(x => x.b < ini).pop(); if (prev && prev.b + prev.d > ini - .15) prev.d = Math.max(.2, ini - .15 - prev.b);   // respira antes
    pos.forEach(([b, r], j) => { const k = n - j, sig = j + 1 < n ? pos[j + 1][0] : T, gr = F[forma](k); let a = 0;
      if (o.cromatica && k === 1) { const dif = semis(esc, { g: E.g, a: E.a }) - semis(esc, { g: gr, a: 0 }); if (Math.abs(dif) === 2) a = Math.sign(dif); }
      ns.push({ b, d: (sig - b) * .96, g: gr, a, v: Math.round(82 + 20 * j / n + (Math.abs(b % 1) > .01 && r === "8" ? 6 : 0)), f: 0, s: 0, c: r, forma }); });
    ns.sort((x, y) => x.b - y.b);
  });
  return ns;
}
// ---- sílabas
const HOY = "du wap du dip du wap ski bi di bap shu bi du wa ba da ba du dat zu bi zu bi du ya".split(" ");
const silabasHoy = ns => ns.forEach((n, i) => n.sil = HOY[i % HOY.length]);
const S8 = [["du", "bi", "du", "ba"], ["ba", "di", "da", "bi"], ["shu", "bi", "du", "li"]], S3 = [["du", "bi", "da"], ["di", "ba", "du"], ["ba", "du", "li"]];
const LARGA = ["wa", "dwi", "ba", "ya", "da"], CORTA = ["bap", "dit", "dop", "dat"], MEDIA = ["du", "ba", "shu", "da"], CONTRA = ["bi", "ba", "wi", "di"];
function silabasScat(ns, seed) {
  const r = MC2.rng(seed), el = l => l[Math.floor(r() * l.length)]; let run = null, ri = 0, ant = "";
  ns.forEach((n, i) => { const s = ns[i + 1], hueco = s ? s.b - n.b - n.d : 9, corta = n.d <= .7, encad = s && s.b - n.b <= .7;
    let x;
    const sin = l => { let t, k = 0; do t = el(l); while (t === ant && k++ < 6); return t; };
    if (n.s) x = "di";
    else if (corta && (encad || (run && !hueco > .4))) { if (!run) { const t = n.c === "3"; run = el(t ? S3 : S8); run.t = t; ri = 0; } else if ((n.c === "3") !== !!run.t && n.c) { run = el(n.c === "3" ? S3 : S8); run.t = n.c === "3"; ri = 0; } x = run[ri++ % run.length]; }
    else if (n.f || hueco > .4) x = n.d >= 1.5 ? sin(LARGA) : sin(CORTA);
    else if (n.d >= 1.5) x = sin(LARGA);
    else x = Math.abs(n.b % 1) < .01 ? sin(MEDIA) : sin(CONTRA);
    if (!(corta && encad)) run = null;
    n.sil = ant = x; });
}
const MC2 = { rng: seed => { let a = (seed * 2654435761) >>> 0; return () => { a = (a + 0x6D2B79F5) >>> 0; let t = Math.imul(a ^ (a >>> 15), 1 | a); t = (t + Math.imul(t ^ (t >>> 7), 61 | t)) ^ t; return ((t ^ (t >>> 14)) >>> 0) / 4294967296; }; } };
