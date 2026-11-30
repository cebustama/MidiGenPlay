// WH-1d · la batería lee el plan (prototipo en JS para la página de oído).
// Diseño que se porta a C#: función pura sobre la superficie de golpes de la
// batería (DrumFillPlanner.Hit) y el plan de HarmonicRhythmPlanner. Sin sorteos.
// Golpe de batería: { i: "K"|"S"|"H"|"O"|"C"|"R"|"P", b: tiempo, v: 1..127, fill?: bool }
//   K bombo · S caja · H charles cerrado · O charles abierto · C crash · R ride · P charles de pie

const DR_EPS = 1e-6;
const near = (a, b) => Math.abs(a - b) < DR_EPS;

// Dónde cae el golpe de preparación (D5).
//   A: el tiempo anterior a `at` (con empuje de corchea, el 4; con semicorchea, también el 4)
//   B: un tiempo antes de `at`
//   C: una semicorchea antes de `at`
function drLeadBeat(at, lead) {
  if (lead === "A") { let t = Math.floor(at + DR_EPS); if (near(t, at)) t -= 1; return t; }
  if (lead === "B") return at - 1;
  if (lead === "C") return at - 0.25;
  return null;
}

// Marca el plan en la batería.
// o = {
//   kick: "move" | "add" | "off"   D2 A (mover) / B (añadir) / sin bombo
//   crash: "off" | "all" | "phrase" D2 C: crash en todos los empujes o solo en el primero de cada frase
//   snare: bool                    D3: caja al unísono en `at`
//   hatMute: bool                  D3: se calla el charles (y el ride) del tiempo nominal
//   lead: null | "A" | "B" | "C"   D5: bombo fantasma antes del empuje
//   leadVel: 45
//   leadIns: "K" | "S"             D5: la preparación en el bombo o en la caja
//   openHat: bool                  D3 (Music Lab, rock): charles abierto un tiempo antes de `at`
//   setup: bool                    D3 (Music Lab, jazz/big band): caja en `at − 1` y en el tiempo anterior
//   kickVel: 0 | 1..127            0 = la del bombo del tiempo (o 110); jazz de grupo pequeño: suave
//   swing: 0 | 1/3                 jazz: el empuje cae en el & swingueado (nominal − 1/3)
// }
// D4: los golpes del fill entre `at` y el nominal se quitan (el fill desemboca en el empuje);
// el crash que caía en el nominal (después del fill) se mueve a `at`.
function drMark(hits, plan, o) {
  o = Object.assign({ kick: "move", crash: "off", snare: false, hatMute: false, lead: null, leadVel: 45, leadIns: "K", openHat: false, setup: false, kickVel: 0, swing: 0 }, o);
  let h = hits.map(x => Object.assign({}, x));
  if (!plan) return h;
  const add = (i, b, v, tag) => {
    const k = h.find(x => x.i === i && near(x.b, b));
    if (k) { k.v = Math.max(k.v, v); k[tag] = true; } else h.push({ i, b, v, [tag]: true });
  };
  for (const p of plan) {
    if (!(p.ant > 0)) continue;
    const at = o.swing ? p.nominal - o.swing : p.at;
    // D4: el fill desemboca en el empuje
    h = h.filter(x => !(x.fill && x.b >= at - DR_EPS && x.b < p.nominal - DR_EPS));
    // bombo
    const nomK = h.filter(x => x.i === "K" && near(x.b, p.nominal));
    const kv = o.kickVel || (nomK.length ? Math.max(...nomK.map(x => x.v)) : 110);
    if (o.kick === "move") h = h.filter(x => !(x.i === "K" && near(x.b, p.nominal)));
    if (o.kick !== "off") add("K", at, kv, "push");
    // crash: el del nominal se mueve; uno nuevo según la opción
    const nomC = h.filter(x => x.i === "C" && near(x.b, p.nominal));
    const wantC = o.crash === "all" || (o.crash === "phrase" && p.barInPhrase === 0);
    if (nomC.length || wantC) {
      h = h.filter(x => !(x.i === "C" && near(x.b, p.nominal)));
      add("C", at, nomC.length ? Math.max(...nomC.map(x => x.v)) : 112, "push");
    }
    if (o.snare) add("S", at, 105, "push");
    if (o.hatMute) h = h.filter(x => !((x.i === "H" || x.i === "R") && near(x.b, p.nominal)));
    // D5: preparación
    const lb = drLeadBeat(at, o.lead);
    if (lb !== null && !h.some(x => x.i === o.leadIns && near(x.b, lb) && x.v >= o.leadVel)) {
      h = h.filter(x => !(x.i === o.leadIns && near(x.b, lb)));
      h.push({ i: o.leadIns, b: lb, v: o.leadVel, lead: true });
    }
    if (o.openHat) { h = h.filter(x => !(x.i === "H" && near(x.b, at - 1))); add("O", at - 1, 95, "lead"); }
    if (o.setup) for (const sb of [at - 1, drLeadBeat(at, "A")]) add("S", sb, 80, "lead");
  }
  return h.sort((a, b) => a.b - b.b);
}

// El bajo con la nota muerta antes del empuje (D5): corta la nota que suena y
// toca una nota muerta corta (sin altura clara) en el punto de preparación.
function bassLead(bass, plan, lead, swing) {
  if (!plan || !lead) return bass;
  let h = bass.map(x => Object.assign({}, x));
  for (const p of plan) {
    if (!(p.ant > 0)) continue;
    const at = swing ? p.nominal - swing : p.at;
    const lb = drLeadBeat(at, lead);
    const x = h.find(y => !y.dead && y.s < lb - DR_EPS && y.s + y.d > lb + DR_EPS);
    if (x) x.d = lb - x.s;
    h.push({ s: lb, d: Math.min(0.125, at - lb), v: 60, ni: 0, k: x ? x.k : 0, dead: true });
  }
  return h.sort((a, b) => a.s - b.s);
}

// Bajo que sigue al bombo (como Pocket): la fundamental del acorde que suena en
// cada bombo, hasta el bombo siguiente (máx. un tiempo). Los fantasmas no cuentan.
function bassPocket(drums, plan, ev, len) {
  const kicks = drums.filter(x => x.i === "K" && !x.lead && x.v >= 60).map(x => x.b);
  const sounding = t => { // índice de acorde que suena en t según el plan (o el nominal)
    let k = 0;
    ev.forEach((e, i) => { const st = plan ? plan[i].at : e.start; if (st <= t + DR_EPS) k = e.k; });
    return k;
  };
  return kicks.map((b, j) => {
    const nx = j + 1 < kicks.length ? kicks[j + 1] : len;
    return { s: b, d: Math.min(1, nx - b), v: 96, ni: 0, k: sounding(b), push: drums.some(x => x.push && x.i === "K" && near(x.b, b)) };
  });
}
