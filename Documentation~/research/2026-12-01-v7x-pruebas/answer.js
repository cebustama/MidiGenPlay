// answer.js — referencia de BassAnswerPlanner (V7x, 2026-12-01; tanda 2 el 2026-12-01). Puro, sin azar.
// Cuando la voz calla en los compases 3–4 de cada frase (turnsWithBass), el bajo deja lo que
// tocaba en esa ventana y contesta con una frase propia. Es la referencia del C#.
//
// base: [{ s, d, v, m, dead?, push? }]   lo que el bajo toca según su carta (tiempos y MIDI)
// ctx:  { bpb, len, chords: [{ start, root, third, fifth, pc }] (ordenados; root = MIDI en la octava del bajo),
//         plan: [{ nominal, at, ant }] | null, fills: [{ s, e }],
//         phr:  notas de BassPhrasePlanner para toda la parte (solo phrase = "phrases"),
//         call: [{ s, d, m, v }] la voz tal como suena, ordenada (solo phrase = "echo") }
// o:    opciones (ver ANSWER_DEF). Las notas nuevas llevan ans = true.
const AN_EPS = 1e-6;
const ANSWER_DEF = {
  phrase: "arch",    // "arch" (la referencia X) | "walk" | "phrases" | "echo"
  phraseBars: 4,     // la frase de la melodía
  from: 2,           // primer compás de la ventana dentro de la frase (0 = el 1)
  bars: 2,           // compases de respuesta (2 = los compases 3–4; 1 = solo el 3)
  octave: 0,         // 12 = la respuesta sube una octava
  octaveFrom: 0,     // desde qué compás de la ventana sube (0 = toda; 1 = el compás 3 abajo y el 4 arriba)
  fill: "play",      // dentro de un fill de la batería: "play" sigue | "rest" calla | "pedal" una nota fija
  vel: 110,          // velocidad de las notas en el tiempo; lo que pase de 100 se suma a phrases y echo
  velOff: 94,        // velocidad de las notas a contratiempo (arch), de paso y de la nota fija
};
const anNear = (a, b) => Math.abs(a - b) < AN_EPS;

function bassAnswer(baseIn, ctx, opt) {
  const o = Object.assign({}, ANSWER_DEF, opt);
  const bpb = ctx.bpb || 4, len = ctx.len;
  let base = baseIn.map(n => Object.assign({}, n));
  if (bpb !== 4) return base;                                   // el modo figura de la melodía es de 4/4
  const chordAt = b => { let c = ctx.chords[0]; for (const x of ctx.chords) if (x.start <= b + AN_EPS) c = x; return c; };
  const pushed = (ctx.plan || []).filter(p => p.ant > 0);
  const gain = o.vel - 100, vcl = v => Math.max(1, Math.min(127, v));
  // ventanas: [ws, we) en compases enteros; con empuje, cada borde se adelanta a donde suena el cambio
  const wins = [];
  for (let b0 = 0; b0 * bpb < len - AN_EPS; b0 += o.phraseBars) {
    const ws = (b0 + o.from) * bpb, we = Math.min(len, (b0 + o.from + o.bars) * bpb);
    if (ws >= len - AN_EPS) continue;
    const ps = pushed.find(p => anNear(p.nominal, ws)), pe = pushed.find(p => anNear(p.nominal, we));
    wins.push({ ws, we, s: ps ? ps.at : ws, e: pe ? pe.at : we });
  }
  const out = [];
  for (const w of wins) {
    // el bajo de la carta sale de la ventana: lo que empieza dentro se quita, lo que la cruza se corta
    base = base.filter(n => !(n.s >= w.s - AN_EPS && n.s < w.e - AN_EPS));
    for (const n of base) if (n.s < w.s - AN_EPS && n.s + n.d > w.s + AN_EPS) { n.d = w.s - n.s; n.cut = true; }
    base = base.filter(n => !(n.cut && n.d < 0.125 - AN_EPS));
    let A = [];
    const wb = s => Math.floor((s - w.ws) / bpb + AN_EPS);       // compás dentro de la ventana
    const add = (s, d, off, v) => { const c = chordAt(s); A.push({ s, d, m: c.root + off, v, ans: true, wb: wb(s) }); };
    // eco: el ritmo de la llamada (los compases de la voz, `from` compases antes; cuenta la nota que
    // la voz empujó al borde adelantado). Sin llamada, el arco.
    const sh = o.from * bpb;
    const call = o.phrase === "echo" ? (ctx.call || []).filter(n => n.s + sh >= w.s - AN_EPS && n.s + sh < w.we - AN_EPS) : [];
    // el acorde que SUENA en s: dentro de [at, nominal) de un cambio empujado ya es el nuevo
    const sounding = s => { for (const p of pushed) if (s >= p.at - AN_EPS && s < p.nominal - AN_EPS) return chordAt(p.nominal); return chordAt(s); };
    const ph = o.phrase === "echo" && !call.length ? "arch" : o.phrase;
    if (ph === "phrases") {
      for (const n of ctx.phr || []) if (n.s >= w.ws - AN_EPS && n.s < w.we - AN_EPS)
        A.push({ s: n.s, d: Math.min(n.d, w.we - n.s), m: n.m, v: vcl(n.v + gain), ans: true, dead: !!n.dead, wb: wb(n.s) });
    } else if (ph === "echo") {
      // notas del acorde en escalera: 5.ª abajo, fundamental, 3.ª, 5.ª, octava, 3.ª arriba;
      // sube o baja un peldaño con la voz y cierra en la fundamental
      let idx = 1;
      call.forEach((n, i) => {
        if (i > 0) idx = Math.max(0, Math.min(5, idx + Math.sign(n.m - call[i - 1].m)));
        if (i === call.length - 1) idx = 1;
        const s = n.s + sh, c = sounding(s), L = [-5, 0, c.third, c.fifth, 12, 12 + c.third];
        A.push({ s, d: Math.min(n.d, w.we - s), m: c.root + L[idx], v: vcl(Math.max(70, Math.min(110, n.v)) + gain), ans: true, wb: wb(s) });
      });
    } else for (let bar = w.ws / bpb; bar * bpb < w.we - AN_EPS; bar++) {
      const t0 = bar * bpb, c = chordAt(t0);
      if (ph === "walk") {
        // negras: fundamental, 3.ª, 5.ª y una nota de paso a medio tono por debajo de la fundamental siguiente
        const nx = chordAt(((bar + 1) * bpb) % len);
        let t = nx.root; while (t - c.root > 6) t -= 12; while (c.root - t > 6) t += 12;
        const ap = nx.pc !== c.pc ? t - 1 - c.root : -5;
        [0, c.third, c.fifth, ap].forEach((off, j) => add(t0 + j, 0.9, off, j === 0 ? o.vel : j === 3 ? o.velOff + 10 : o.velOff + 4));
      } else {
        // arch (referencia X): corcheas fundamental, 3.ª, 5.ª, octava, 5.ª, 3.ª, fundamental, 5.ª abajo
        [0, c.third, c.fifth, 12, c.fifth, c.third, 0, -5].forEach((off, j) => add(t0 + j * 0.5, 0.45, off, j % 2 ? o.velOff : o.vel));
      }
    }
    // con empuje: la nota del 1 de un cambio empujado dentro de la ventana se adelanta a `at` y
    // se quita lo que la respuesta tenía en [at, nominal)
    for (const p of pushed) {
      if (!(p.nominal >= w.ws - AN_EPS && p.nominal < w.we - AN_EPS)) continue;
      const n = A.find(x => anNear(x.s, p.nominal)); if (!n) continue;
      A = A.filter(x => x === n || !(x.s >= p.at - AN_EPS && x.s < p.nominal - AN_EPS));
      for (const x of A) if (x !== n && x.s < p.at - AN_EPS && x.s + x.d > p.at + AN_EPS) x.d = p.at - x.s;
      n.d += n.s - p.at; n.s = p.at; n.push = true;
    }
    // el borde final adelantado: la nota empujada de la carta (la del compás 1 siguiente) manda
    A = A.filter(x => x.s < w.e - AN_EPS);
    for (const x of A) if (x.s + x.d > w.e + AN_EPS) x.d = w.e - x.s;
    if (o.octave) for (const x of A) if (x.wb >= o.octaveFrom) x.m += o.octave;
    // el fill de la batería: la respuesta calla ("rest") o deja una nota fija, la fundamental ("pedal")
    if (o.fill !== "play") for (const f of ctx.fills || []) {
      A = A.filter(x => !(x.s >= f.s - AN_EPS && x.s < f.e - AN_EPS));
      for (const x of A) if (x.s < f.s - AN_EPS && x.s + x.d > f.s + AN_EPS) x.d = f.s - x.s;
      if (o.fill === "pedal") {
        const ps = Math.max(f.s, w.s), pe = Math.min(f.e, w.e);
        if (pe - ps >= 0.25 - AN_EPS) A.push({ s: ps, d: pe - ps, m: chordAt(ps).root, v: o.velOff, ans: true, pedal: true });
      }
    }
    A = A.filter(x => x.d >= 0.05 - AN_EPS);
    out.push(...A);
  }
  return base.concat(out).map((x, k) => [x, k]).sort((a, b) => a[0].s - b[0].s || a[1] - b[1]).map(a => a[0]);
}
if (typeof module !== "undefined") module.exports = { bassAnswer, ANSWER_DEF };
