// BAJO-LINEA-1 · planificador de la línea del bajo. Puro, sin azar. Prototipo del port a C#.
// ch = [{r: clase de la fundamental, iv: intervalos, added: puesto por el nivel}] → [{m: nota MIDI, line: ¿es parte de la línea?}]
// alcance: "raiz" (hoy) | "suspiro" (solo donde hay una bajada cromática de 3 notas) | "toda"
const LO = 28, HI = 50, CENTRO = 41, pcOf = m => ((m % 12) + 12) % 12;
const NOTA = [0, 0, 0, .3, .3, 0, .8, .8, .8, .9, .9, .9];           // precio de cada grado en el bajo (3.ª barata, 5.ª y 7.ª caras)
const paso = d => d === -1 ? 0 : d === -2 ? .15 : d === 1 || d === 2 ? .9 : d === 0 ? 1.4 : d < 0 ? 1.2 + .12 * -d : 1.5 + .12 * d;
// Carreras: acordes seguidos con notas que bajan de semitono en semitono (al menos 2 bajadas); se permite repetir nota por el medio.
function bajadas(ch, usa) {
  const idx = ch.map((_, i) => i).filter(i => usa(ch[i])), best = {}, runs = [];
  const pcs = c => c.iv.slice(0, 4).map(v => pcOf(c.r + v));
  idx.forEach((i, k) => pcs(ch[i]).forEach(p => {
    const go = (k2, q, path, n) => {
      if (n >= 2 && path[path.length - 1].p !== (path[path.length - 2] || {}).p) runs.push({ path, n });
      const j = idx[k2 + 1]; if (j === undefined) return;
      const P = pcs(ch[j]);
      if (P.includes(pcOf(q - 1))) go(k2 + 1, pcOf(q - 1), [...path, { i: j, p: pcOf(q - 1) }], n + 1);
      else if (n && P.includes(q)) go(k2 + 1, q, [...path, { i: j, p: q }], n);
    };
    go(k, p, [{ i, p }], 0);
  }));
  runs.sort((a, b) => b.n - a.n || a.path.length - b.path.length || a.path[0].i - b.path[0].i);
  for (const r of runs) if (r.path.every(x => best[x.i] === undefined)) r.path.forEach(x => best[x.i] = x.p);
  return best;
}
function linea(ch, o) {
  const usa = c => o.nivel === "dentro" || !c.added, fijas = o.alcance === "suspiro" ? bajadas(ch, usa) : {};
  const cand = ch.map((c, i) => {
    let pcs = o.alcance === "toda" && usa(c) && !(i === 0 && !o.sigue) ? c.iv.slice(0, 4).map(v => pcOf(c.r + v)) : [fijas[i] !== undefined ? fijas[i] : c.r];
    const L = []; for (let m = LO; m <= HI; m++) if (pcs.includes(pcOf(m))) L.push(m); return L;
  });
  const uni = (i, m) => NOTA[pcOf(m - ch[i].r)] * (o.alcance === "toda" ? 1 : 0) + .04 * Math.abs(m - (o.centro || CENTRO)) + (o.largo && ch[i].largo && pcOf(m - ch[i].r) >= 9 ? 3 : 0);
  // o.centro y o.largo (24-dic, batería de Unity, casos 6 y 7): registro más grave y sin séptimas en acordes de un compás o más.
  // o.norep (24-dic, nota de Claudio en el caso A): la misma nota sobre un acorde NUEVO sale cara; sobre el mismo acorde, gratis.
  const mismo = i => ch[i].r === ch[i - 1].r && ch[i].iv.join() === ch[i - 1].iv.join(), mov = (i, d) => o.norep && d === 0 ? (mismo(i) ? 0 : 3) : paso(d);
  let cost = cand[0].map(m => uni(0, m)), back = [];
  for (let i = 1; i < ch.length; i++) {
    const nc = [], nb = [];
    for (const m of cand[i]) { let b = 1e9, k = 0; cand[i - 1].forEach((q, j) => { const v = cost[j] + mov(i, m - q); if (v < b - 1e-9) { b = v; k = j } }); nc.push(b + uni(i, m)); nb.push(k) }
    cost = nc; back.push(nb);
  }
  let k = 0; cost.forEach((v, j) => { if (v < cost[k] - 1e-9) k = j }); const out = [];
  for (let i = ch.length - 1; i >= 0; i--) { out[i] = cand[i][k]; if (i) k = back[i - 1][k] }
  return out.map((m, i) => ({ m, line: pcOf(m) !== ch[i].r }));
}
