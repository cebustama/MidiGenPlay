// Voicings en cuartas (propuesta, 18-dic). Pensado para portarse a QuartalPlanner.cs. Sin azar: mismo acorde, mismas notas.
// Formas: semitonos sobre la fundamental, de grave a aguda. La fundamental la pone el bajo.
const IV = { m7: [0, 3, 7, 10], maj7: [0, 4, 7, 11], 7: [0, 4, 7, 10], 9: [0, 4, 7, 10, 14], m7b5: [0, 3, 6, 10], m6: [0, 3, 7, 9], dim7: [0, 3, 6, 9] };
const mod = x => ((x % 12) + 12) % 12;
const MODOS = { dorico: [0, 2, 3, 5, 7, 9, 10], jonico: [0, 2, 4, 5, 7, 9, 11], eolico: [0, 2, 3, 5, 7, 8, 10] };
// n = 3, 4 o 5 voces. enEscala(pc) dice si la nota está en el modo: decide 13 y 9 naturales o bemoles en las dominantes.
function formas(q, root, enEscala, n) {
  const F = {
    m7: { 3: [[5, 10, 15]], 4: [[5, 10, 15, 19], [0, 5, 10, 15]], 5: [[0, 5, 10, 15, 19]] },
    maj7: { 3: [[4, 9, 14]], 4: [[4, 9, 14, 19], [-1, 4, 9, 14]], 5: [[4, 9, 14, 19, 23]] },
    m7b5: { 3: [[10, 15, 18]], 4: [[5, 10, 15, 18], [0, 6, 10, 15]], 5: [[5, 10, 15, 18, 24]] },
    m6: { 3: [[3, 9, 14]], 4: [[3, 9, 14, 19]], 5: [[3, 9, 14, 19, 24]] },
    dim7: { 3: [[0, 6, 9]], 4: [[0, 6, 9, 15]], 5: [[0, 6, 9, 15, 18]] },
  }[q];
  if (F) return F[n];
  const nat = enEscala(root + 9); // 7 y 9: tritono (♭7 y 3.ª) y encima 13 y 9, o ♭13 y ♭9 si el modo no tiene la 13
  return nat ? { 3: [[10, 16, 21]], 4: [[10, 16, 21, 26]], 5: [[10, 16, 21, 26, 31]] }[n]
             : { 3: [[10, 16, 20]], 4: [[10, 16, 20, 25]], 5: [[10, 16, 20, 25]] }[n];
}
const CENTRO = 62, SUELO = 48, TECHO = 81;
// Elige forma y octava de cada acorde para que las voces se muevan lo mínimo en todo el bucle (programación dinámica cíclica).
function cuartas(chords, escala, n) {
  const en = pc => escala.includes(mod(pc));
  const C = chords.map(c => formas(c.q, c.r, en, n).flatMap((f, k) => [36, 48, 60, 72].map(o => ({ v: f.map(x => o + c.r + x), k })))
    .filter(x => x.v[0] >= SUELO && x.v[x.v.length - 1] <= TECHO));
  const own = x => .3 * Math.abs(x.v.reduce((a, b) => a + b, 0) / x.v.length - CENTRO) + x.k * .5;
  const mov = (a, b) => { const m = Math.min(a.v.length, b.v.length); let s = 0; for (let i = 0; i < m; i++) s += Math.abs(a.v[i] - b.v[i]); return s / m; };
  let best = null;
  C[0].forEach((first, i0) => {
    let cost = C[0].map((x, i) => i === i0 ? own(x) : Infinity); const back = [];
    for (let t = 1; t < C.length; t++) { const pr = []; cost = C[t].map((x, i) => { let b = Infinity, bi = 0; C[t - 1].forEach((y, j) => { const z = cost[j] + mov(y, x); if (z < b - 1e-9) { b = z; bi = j } }); pr[i] = bi; return b + own(x) }); back.push(pr) }
    cost.forEach((z, i) => { const total = z + mov(C[C.length - 1][i], first); if (!best || total < best.total - 1e-9) { const path = [i]; for (let t = back.length - 1; t >= 0; t--) path.unshift(back[t][path[0]]); best = { total, path } } });
  });
  return best.path.map((i, t) => C[t][i].v);
}
// Deslizar: cada voz sube un grado de la escala del acorde. En los m7, el dórico de su propia fundamental.
function arriba(v, r) { const s = MODOS.dorico.map(x => mod(x + r)); return v.map(m => { let k = m + 1; while (!s.includes(mod(k))) k++; return k }); }

// Lo de hoy: BasicVoiceLeadingVoicer.cs con los pesos de MGP_VoiceLeadingConfig. La octava de salida, que en el juego sortea la semilla, aquí es fija (4).
function hoy(chords) {
  const rot = (a, k) => a.map((_, i) => a[(i + k) % a.length]), oc = m => Math.floor(m / 12) - 1, avg = v => v.reduce((a, b) => a + b, 0) / v.length;
  const par = x => { const f = Math.floor(x), d = x - f; return d > .5 || (d === .5 && f % 2) ? f + 1 : f };
  let last = null;
  return chords.map(c => {
    const p = IV[c.q].map(x => mod(c.r + x)), cs = p.map((_, k) => rot(p, k)); const d = p.slice(); [d[0], d[1]] = [d[1], d[0]]; cs.push(d);
    const o = last ? Math.max(3, Math.min(7, par(avg(last.map(oc))))) : 4; let bs = Infinity, bv = null;
    for (const pc of cs) {
      const v = []; let oct = o; for (const x of pc) { let m = (oct + 1) * 12 + x; while (v.length && m <= v[v.length - 1]) m = (++oct + 1) * 12 + x; v.push(m) }
      let s = 0; if (last) { const n = Math.min(last.length, v.length); for (let i = 0; i < n; i++) { const e = Math.abs(last[i] - v[i]); s += 1.25 * e; if (!e) s -= .3 } }
      for (let i = 1; i < v.length; i++) { const g = v[i] - v[i - 1]; if (g < 3) s += .1 * (3 - g); if (g > 9) s += .1 * (g - 9) }
      if (last) { const ex = Math.max(0, Math.abs(avg(v.map(oc)) - avg(last.map(oc))) - 1); s += 1.5 * ex * 12 }
      if (s < bs) { bs = s; bv = v }
    }
    return last = bv;
  });
}
