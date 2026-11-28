// WH-1b · plan de ritmo armónico (prototipo en JS para la página de oído).
// Es el diseño que se porta a C# (HarmonicRhythmPlanner): función pura, sin
// sorteos; la semilla solo entra como clave de hash (density < 1).
// Las figuras son las de ChordArticulator.cs copiadas del código (Block,
// PerBeat, Offbeat, ArpeggioUp, BassUpperSplit) con su curva de velocidad SD-5.

const HR_EPS = 1e-6;

// ---------------- figuras (ChordArticulator.PlanCore) ----------------
// Hit = { s, d, v, ni }  ni: -1 acorde entero, -2 voces de arriba, >=0 nota (orden ascendente)
function hrCurved(pos, bpb, base) {
  const n = Math.round(pos), on = Math.abs(pos - n) < HR_EPS;
  const f = on ? (bpb > 0 && (n % bpb) === 0 ? 1.0 : 0.85) : 0.80;
  return Math.max(1, Math.min(127, Math.round(base * f)));
}
function hrFigure(fig, s, d, bpb, nNotes, base) {
  const end = s + d, H = [];
  const block = () => [{ s, d, v: Math.max(0, Math.min(127, base)), ni: -1 }];
  if (fig === "PerBeat") {
    const pos = []; const fb = Math.ceil(s - HR_EPS);
    if (fb > s + HR_EPS) pos.push(s);
    for (let p = fb; p < end - HR_EPS; p += 1) pos.push(p);
    if (!pos.length) return block();
    pos.forEach((p, i) => H.push({ s: p, d: (i + 1 < pos.length ? pos[i + 1] : end) - p, v: hrCurved(p, bpb, base), ni: -1 }));
    return H;
  }
  if (fig === "Offbeat") {
    let p = Math.floor(s + HR_EPS) + .5; while (p < s - HR_EPS) p += 1;
    for (; p < end - HR_EPS; p += 1) H.push({ s: p, d: Math.min(.5, end - p), v: hrCurved(p, bpb, base), ni: -1 });
    return H.length ? H : block();
  }
  if (fig === "ArpeggioUp") { // rate Eighth
    const iv = .5; if (nNotes <= 0 || d < iv - HR_EPS) return block();
    for (let k = 0; ; k++) { const t = s + k * iv; if (t >= end - HR_EPS) break; H.push({ s: t, d: Math.min(iv, end - t), v: hrCurved(t, bpb, base), ni: k % nNotes }); }
    return H;
  }
  if (fig === "BassUpperSplit") {
    if (nNotes <= 1) return block();
    let p = Math.floor(s + HR_EPS) + .5; while (p < s - HR_EPS) p += 1;
    const up = []; for (; p < end - HR_EPS; p += 1) up.push(p);
    if (!up.length) return block();
    const low = [s]; const fbar = (Math.floor((s + HR_EPS) / bpb) + 1) * bpb;
    for (let b = fbar; b < end - HR_EPS; b += bpb) low.push(b);
    let li = 0, ui = 0;
    while (li < low.length || ui < up.length) {
      const takeLow = li < low.length && (ui >= up.length || low[li] <= up[ui] + HR_EPS);
      if (takeLow) { const q = low[li]; H.push({ s: q, d: (li + 1 < low.length ? low[li + 1] : end) - q, v: hrCurved(q, bpb, base), ni: 0 }); li++; }
      else { const q = up[ui]; H.push({ s: q, d: Math.min(.5, end - q), v: hrCurved(q, bpb, base), ni: -2 }); ui++; }
    }
    return H;
  }
  return block(); // Block
}

// ---------------- el plan (HarmonicRhythmPlanner.Plan) ----------------
// events: [{ start, len }] en tiempos, de todo el render (todas las vueltas).
// s: { anticipation: 0|.5|.25, restrike: bool, breath: 0|.25|.5, density: 0..1, phraseBars, seed }
// cycle: eventos por vuelta.
function hrPlan(events, bpb, s, cycle) {
  const o = Object.assign({ anticipation: 0, restrike: false, breath: 0, density: 1, phraseBars: 4, seed: 7 }, s);
  const n = events.length, P = [];
  for (let i = 0; i < n; i++) {
    const e = events[i], prev = i > 0 ? events[i - 1] : null;
    const onBeat = Math.abs(e.start - Math.round(e.start)) < HR_EPS;
    let ant = 0, why;
    if (i === 0) why = "en tierra (primer acorde del render)";
    else if (!(o.anticipation > 0)) why = "sin anticipación";
    else if (!onBeat) why = "el cambio no cae en un tiempo";
    else if (prev.len < 1 - HR_EPS) why = "el acorde anterior dura menos de un tiempo";
    else if (o.density < 1 && hash01(o.seed, i, 0x4852) >= o.density) why = "sorteo (density)";
    else { ant = o.anticipation; why = "adelantado"; }
    let breath = i > 0 ? (o.breath || 0) : 0;
    if (prev && prev.len - (ant + breath) < .5 - HR_EPS) breath = 0; // que el anterior conserve al menos una corchea
    const bar = Math.floor(e.start / bpb + 1e-9), pb = Math.max(1, o.phraseBars);
    P.push({
      i, nominal: e.start, at: e.start - ant, ant, breath, first: i === 0, why,
      bar, barInPhrase: bar % pb, turnBar: bar % pb === pb - 1, phrase: Math.floor(bar / pb), pass: Math.floor(i / cycle)
    });
  }
  // ventana de cada evento y re-ataques
  for (let i = 0; i < n; i++) {
    const p = P[i], e = events[i];
    p.winStart = p.at;
    p.winEnd = i + 1 < n ? P[i + 1].at - P[i + 1].breath : e.start + e.len;
    p.restrikes = [];
    if (o.restrike && bpb >= 3) {
      const off = bpb - 1.5; // & del 3 en 4/4, & del 2 en 3/4
      for (let b = Math.floor(p.winStart / bpb + 1e-9); b * bpb < p.winEnd - HR_EPS; b++) {
        const r = b * bpb + off;
        if (r >= p.winStart + 1 - HR_EPS && r <= p.winEnd - .5 + HR_EPS) p.restrikes.push(r);
      }
    }
  }
  return P;
}

// ---------------- aplicar el plan a los golpes de un evento ----------------
// El golpe que se adelanta (D5): se corta al final de la ventana; el primer golpe
// del evento se adelanta y queda ligado (o se añade un golpe corto de empuje si
// la figura no toca en el 1); el re-ataque parte un golpe sostenido.
function hrApply(hits, p, base) {
  let h = hits.map(x => Object.assign({}, x));
  h = h.filter(x => x.s < p.winEnd - HR_EPS);
  h.forEach(x => { x.d = Math.min(x.d, p.winEnd - x.s); });
  if (p.ant > 0) {
    const f = h.find(x => Math.abs(x.s - p.nominal) < HR_EPS && x.ni !== -2);
    if (f) { f.s = p.at; f.d += p.ant; f.push = true; }
    else h.unshift({ s: p.at, d: Math.min(.5, p.winEnd - p.at), v: Math.min(127, base), ni: -1, push: true });
  }
  for (const r of p.restrikes) {
    const x = h.find(y => y.s < r - HR_EPS && y.s + y.d > r + HR_EPS && y.d > 1 + HR_EPS); // > 1 beat: PerBeat (1-beat hits) is left alone
    if (!x) continue; // figuras rítmicas: no se tocan
    const end = x.s + x.d; x.d = r - x.s;
    h.push({ s: r, d: end - r, v: Math.round(base * .8), ni: x.ni, re: true });
  }
  return h.map((x, k) => [x, k]).sort((a, b) => a[0].s - b[0].s || a[1] - b[1]).map(a => a[0]);
}

// Un render completo: eventos de las vueltas, golpes de acordes y de bajo.
// prog: [{ bars, ... }]; settings null = apagado (el motor de hoy).
function hrRender(prog, opt) {
  const o = Object.assign({ bpb: 4, passes: 2, fig: "Block", plan: null, bassFollow: true, chordVel: 90, bassVel: 96, nNotes: 4 }, opt);
  const ev = []; let t = 0;
  for (let r = 0; r < o.passes; r++) prog.forEach((c, k) => { ev.push({ start: t, len: c.bars * o.bpb, k, r }); t += c.bars * o.bpb; });
  const plan = o.plan ? hrPlan(ev, o.bpb, o.plan, prog.length) : null;
  const chords = [], bass = [];
  ev.forEach((e, i) => {
    const nn = typeof o.nNotes === "function" ? o.nNotes(e.k) : o.nNotes;
    let ch = hrFigure(o.fig, e.start, e.len, o.bpb, nn, o.chordVel);
    let bs = [{ s: e.start, d: e.len, v: o.bassVel, ni: 0 }];
    if (plan) { ch = hrApply(ch, plan[i], o.chordVel); if (o.bassFollow) bs = hrApply(bs, plan[i], o.bassVel); }
    ch.forEach(x => chords.push(Object.assign(x, { k: e.k })));
    bs.forEach(x => bass.push(Object.assign(x, { k: e.k })));
  });
  return { ev, plan, chords, bass, len: t };
}
