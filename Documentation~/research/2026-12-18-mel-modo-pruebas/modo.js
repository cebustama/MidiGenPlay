// MGP-MEL-MODO-1 · prototipo de la regla (2026-12-18). Entra la melodía de componer() (motor-canto.js) y
// sale la misma melodía con la nota del modo destacada. Pensado para portarse a MelodyFigurePlanner.cs.
// how: "lean"    la nota del modo cae en un tiempo fuerte (1 o 3)
//      "resolve" igual, y la nota siguiente resuelve por grado al acorde de tónica (apoyatura)
//      "close"   el cierre de cada frase pasa por la nota del modo
//      "both"    resolve + close
// every: una aparición cada N compases. hold: la nota se alarga sobre la siguiente del mismo compás.
const MODO = {
  "Dórico":    { deg: 5, name: "6.ª mayor", pc: 9 },
  "Frigio":    { deg: 1, name: "♭2", pc: 1 },
  "Lidio":     { deg: 3, name: "♯4", pc: 6 },
  "Mixolidio": { deg: 6, name: "♭7", pc: 10 },
};
function modoColor(notas, modo, prog, o) {
  const esc = MC.ESCALAS[modo], L = 7, c = MODO[modo].deg;
  const N = notas.map(n => Object.assign({}, n)), log = [];
  const st = g => MC.gradoAMidi(esc, 0, g), mod = (a, b) => ((a % b) + b) % b;
  const near = (deg, g) => { let b = deg, bd = 99; for (let k = -2; k <= 3; k++) { const x = deg + k * L, d = Math.abs(x - g); if (d < bd) { bd = d; b = x; } } return b; };
  // a dónde resuelve: el vecino por grado que es del acorde de tónica, el más cercano en semitonos
  const step = [-1, 1].filter(s => [0, 2, 4].includes(mod(c + s, L))).sort((a, b) => Math.abs(st(c + a) - st(c)) - Math.abs(st(c + b) - st(c)))[0];
  const tones = bar => [0, 2, 4].map(k => mod(prog[bar % prog.length] + k, L));
  // sobre la tónica o un acorde que la contiene, siempre; sobre otro, solo si no choca a un semitono
  const ok = bar => prog[bar % prog.length] === 0 || tones(bar).includes(c) ||
    !tones(bar).some(t => { const d = mod(st(t) - st(c), 12); return d === 1 || d === 11; });
  const free = n => n && !n.firma && !n.finFrase && !n.usada;
  const nextOf = i => { for (let j = i + 1; j < N.length; j++) if (!N[j].firma && !N[j].quitada) return j; return -1; };
  const prevOf = i => { for (let j = i - 1; j >= 0; j--) if (!N[j].firma && !N[j].quitada) return j; return -1; };
  const mark = (i, g) => { N[i].grado = g; N[i].color = N[i].usada = true; log.push(N[i].beat); };
  if (o.how === "close" || o.how === "both") {
    const ends = N.map((n, i) => n.finFrase && !n.firma ? i : -1).filter(i => i >= 0);
    ends.forEach((e, q) => {
      const last = q === ends.length - 1, bar = N[e].bar, p1 = prevOf(e), p2 = p1 < 0 ? -1 : prevOf(p1);
      if (p1 < 0) return;
      if (last && mod(c + step, L) !== 0) {            // dórico 6-5-1, lidio ♯4-5-1
        if (p2 < 0 || !ok(N[p2].bar)) return;
        const g = near(c, N[p1].grado); mark(p2, g); N[p1].grado = g + step; N[p1].usada = true;
        N[e].grado = near(0, g + step);
      } else {
        if (!ok(N[p1].bar) || !tones(bar).includes(mod(c + step, L))) return;
        const g = near(c, N[p1].grado); mark(p1, g);   // en el registro de la frase, sin salto nuevo
         N[e].grado = g + step;
      }
      N[e].usada = true;
      for (const f of N) if (f.firma && f.beat < N[e].beat && f.beat > N[e].beat - 0.5) f.grado = N[e].grado + 1;
    });
  }
  if (o.how !== "close") {
    const bars = Math.max(...N.map(n => n.bar)) + 1, ev = o.every || 2;
    for (let w = 0; w < bars; w += ev) {
      let best = -1, bd = 99;
      N.forEach((n, i) => {
        if (n.quitada || n.bar < w || n.bar >= w + ev || !free(n) || n.beat < 1e-6) return;   // la primera nota de la parte queda: fija la casa
        if (Math.abs(n.beat % 2) > 1e-6 || !ok(n.bar)) return;
        const j = nextOf(i);
        if (j < 0) return;
        if (o.how !== "lean" && !(free(N[j]) && tones(N[j].bar).includes(mod(c + step, L)))) return;
        const g = near(c, n.grado), k = prevOf(i), land = o.how === "lean" ? g : g + step, z = o.how === "lean" ? j : nextOf(j);
        // distancia a la nota de hoy, más lo que pase de una quinta al entrar o al salir
        const jump = x => Math.max(0, Math.abs(x) - 4);
        const d = Math.abs(g - n.grado) + (k < 0 ? 0 : jump(g - N[k].grado)) + (z < 0 ? 0 : jump(N[z].grado - land));
        if (d < bd) { bd = d; best = i; }
      });
      if (best < 0 || bd > 3) continue;
      const g = near(c, N[best].grado), j = nextOf(best); mark(best, g);
      N[best].vel = Math.min(127, N[best].vel + 6);
      if (o.how !== "lean") { N[j].grado = g + step; N[j].usada = true; }
      else if (o.hold && free(N[j]) && N[j].bar === N[best].bar) { N[best].dur = N[j].beat + N[j].dur - N[best].beat; N[j].quitada = true; }
    }
  }
  const tonica = notas[0].midi - MC.gradoAMidi(esc, 0, notas[0].grado);
  return N.filter(n => !n.quitada).map(n => Object.assign(n, { midi: MC.gradoAMidi(esc, tonica, n.grado), color: !n.firma && mod(n.grado, L) === c && (n.color || Math.abs(n.beat % 2) < 1e-6) }));
}
if (typeof module !== "undefined") module.exports = { MODO, modoColor };
