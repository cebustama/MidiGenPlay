const $ = i => document.getElementById(i), KEY = "jazz-estilos-pruebas", NOTE = ["Do", "Re♭", "Re", "Mi♭", "Mi", "Fa", "Sol♭", "Sol", "La♭", "La", "Si♭", "Si"], ING = ["C", "D♭", "D", "E♭", "E", "F", "G♭", "G", "A♭", "A", "B♭", "B"];
const SUF = { m7: "m7", maj7: "maj7", 7: "7", 9: "9", m7b5: "ø7", m6: "m6", dim7: "°7" };
let saved = {}; try { saved = JSON.parse(localStorage.getItem(KEY)) || {} } catch (e) {}
const save = () => { try { localStorage.setItem(KEY, JSON.stringify(saved)) } catch (e) {} };
const esc = s => String(s).replace(/[&<>"]/g, x => ({ "&": "&amp;", "<": "&lt;", ">": "&gt;", '"': "&quot;" }[x]));
const DATA = {};
for (const c of CASES) { const side = o => { const p = plan(c, o); return { p, ch: chordsOf(c, o), L: lenOf(o), g: golpes(c, o, p), o } }; DATA[c.id] = { a: side(c.a), b: side(c.b) }; DATA[c.id].L = Math.max(DATA[c.id].a.L, DATA[c.id].b.L) }
const name = x => ING[x.r] + SUF[x.q];
// ---------------- dibujo
function roll(c) {
  const { a, b, L: N } = DATA[c.id], same = JSON.stringify(a.ch) === JSON.stringify(b.ch), W = 1000, L = 12, T = same ? 24 : 42, H = 190 + T, B = 18, all = [...a.p, ...b.p].flatMap(h => h.v), lo = Math.min(...all) - 1, hi = Math.max(...all) + 1;
  const x = t => L + t / N * (W - L - 6), y = m => T + (hi - m) / (hi - lo) * (H - T - B), h = Math.max(4, Math.min(11, (H - T - B) / (hi - lo)));
  let s = "";
  for (let k = 0; k < N / 4; k++) s += `<line x1="${x(k * 4)}" x2="${x(k * 4)}" y1="${T}" y2="${H - B}" stroke="var(--line)"/><text x="${x(k * 4) + 3}" y="${H - 4}" font-size="12" fill="var(--muted)">${k + 1}</text>`;
  const names = (ch, yy, l) => { if (l) s += `<text x="0" y="${yy}" font-size="12" fill="var(--muted)">${l}</text>`; ch.forEach(z => s += `<text x="${x(z.beat) + (l ? 10 : 3)}" y="${yy}" font-size="12" fill="var(--ink)">${name(z)}</text>`) };
  if (same) names(a.ch, 16); else { names(a.ch, 14, "A"); names(b.ch, 33, "B") }
  // Mismas notas en A y en B: se dibujan los golpes, que es lo que cambia.
  const hits = same && JSON.stringify(a.p) === JSON.stringify(b.p), put = (z, v) => (hits ? z.g.map(g => ({ beat: g.t, dur: g.d, v: g.v })) : z.p).map((n, i) => n.v.map(m => `<rect class="mn ${v}" data-i="${i}" x="${x(n.beat) + 2}" y="${y(m) - h / 2}" width="${Math.max(3, x(n.beat + n.dur) - x(n.beat) - 4)}" height="${h}" rx="2"/>`).join("")).join("");
  DATA[c.id].hits = hits;
  return `<svg viewBox="0 0 ${W} ${H}" role="img" aria-label="Notas del piano en el caso ${c.id}: A punteada, B rellena">${s}<g>${put(a, "va")}</g><g>${put(b, "vb")}</g><line class="ph" x1="-9" x2="-9" y1="${T}" y2="${H - B}"/></svg>`;
}
$("groups").innerHTML = GROUPS.map(g => `<section><div class="group-head"><h2>${g.t}</h2><p class="read">${g.q}</p></div><div class="cases">${g.cs.map(c => {
  const r = saved[c.id] || {}, d = DATA[c.id];
  return `<article class="case" id="case-${c.id}"><div class="chead"><span class="cid">${c.id}</span><h3 class="ctitle">${c.t}</h3></div><p class="cwhat">${c.w}</p>
  <div class="cfacts"><span class="tag ${c.tag === "motor" ? "motor" : "var"}">${c.tag === "motor" ? "ya se puede" : "pide código"}</span><span>Tono: <b>${NOTE[c.k % 12]}</b></span><span>Compases: <b>${d.a.L === d.b.L ? d.a.L / 4 : d.a.L / 4 + " y " + d.b.L / 4}</b></span><span>Tempo: <b>${c.bpm}</b></span></div>
  <div class="roll">${roll(c)}</div><div class="crow"><button type="button" class="btn pl" data-c="${c.id}" data-v="a" aria-pressed="false">▶ A · ${c.ta}</button><button type="button" class="btn pl on" data-c="${c.id}" data-v="b" aria-pressed="false">▶ B · ${c.tb}</button>
  <span class="rate" role="group" aria-label="Nota del caso ${c.id}">${[["ok", "✓"], ["meh", "~"], ["no", "✗"]].map(([k, t]) => `<button type="button" class="btn" data-c="${c.id}" data-r="${k}" aria-pressed="${r.r === k}" aria-label="${{ ok: "Bien", meh: "Regular", no: "No" }[k]}">${t}</button>`).join("")}</span></div>
  <input class="nota" id="nota-${c.id}" data-c="${c.id}" aria-label="Comentario del caso ${c.id}" placeholder="Comentario (opcional)" value="${esc(r.n || "")}"></article>`; }).join("")}</div></section>`).join("");
// ---------------- resultados
const SIG = { ok: "✓", meh: "~", no: "✗" };
function results() {
  const L = CASES.filter(c => saved[c.id] && (saved[c.id].r || saved[c.id].n)).map(c => `${c.id} ${SIG[saved[c.id].r] || "·"} ${c.t}${saved[c.id].n ? " — " + saved[c.id].n : ""}`);
  $("count").textContent = `${CASES.filter(c => (saved[c.id] || {}).r).length} de ${CASES.length} con nota`;
  if (saved.fin) L.push("General: " + saved.fin);
  return $("result").textContent = L.length ? "JAZZ-ESTILOS-PRUEBAS\n" + L.join("\n") : "Aún sin notas.";
}
$("fin").value = saved.fin || "";
document.addEventListener("input", e => { const c = e.target.dataset && e.target.dataset.c; if (e.target.id === "fin") saved.fin = e.target.value; else if (c) (saved[c] = saved[c] || {}).n = e.target.value; else return; save(); results() });
$("copy").onclick = async () => { try { await navigator.clipboard.writeText(results()); $("copied").textContent = "Copiado" } catch (e) { const r = document.createRange(); r.selectNodeContents($("result")); getSelection().removeAllRanges(); getSelection().addRange(r); $("copied").textContent = "Texto seleccionado: cópialo con Ctrl+C" } };
// ---------------- sonido
let ac, cur = null; const hz = m => 440 * 2 ** ((m - 69) / 12);
function stop() { if (!cur) return; const k = cur; cur = null; clearInterval(k.iv); cancelAnimationFrame(k.raf); k.bus.gain.cancelScheduledValues(0); k.bus.gain.setTargetAtTime(0, ac.currentTime, .008); setTimeout(() => k.bus.disconnect(), 120);
  document.querySelectorAll(".pl").forEach(b => b.setAttribute("aria-pressed", "false")); document.querySelectorAll(".case.playing").forEach(e => e.classList.remove("playing", "m-a", "m-b")); document.querySelectorAll(".lit").forEach(e => e.classList.remove("lit")); document.querySelectorAll(".ph").forEach(e => { e.setAttribute("x1", -9); e.setAttribute("x2", -9) }); $("now").textContent = "Nada sonando"; }
function tone(bus, type, f, t, d, g, cut, att = .01) { const o = ac.createOscillator(), a = ac.createGain(), l = ac.createBiquadFilter(); o.type = type; o.frequency.value = f; l.type = "lowpass"; l.frequency.value = cut; a.gain.setValueAtTime(0, t); a.gain.linearRampToValueAtTime(g, t + att); a.gain.setValueAtTime(g * .8, Math.max(t + att, t + d - .04)); a.gain.linearRampToValueAtTime(0, t + d + .03); o.connect(l).connect(a).connect(bus); o.start(t); o.stop(t + d + .06); return o }
let nb; function hit(bus, t, d, g, hp) { if (!nb) { nb = ac.createBuffer(1, ac.sampleRate, ac.sampleRate); const x = nb.getChannelData(0); for (let i = 0; i < x.length; i++) x[i] = Math.random() * 2 - 1 } const s = ac.createBufferSource(), a = ac.createGain(), f = ac.createBiquadFilter(); s.buffer = nb; f.type = "highpass"; f.frequency.value = hp; a.gain.setValueAtTime(g, t); a.gain.exponentialRampToValueAtTime(.0008, t + d); s.connect(f).connect(a).connect(bus); s.start(t); s.stop(t + d) }
// piano: cuatro parciales que se apagan
function key(bus, m, t, d, vel) { const a = ac.createGain(), g = .085 * vel; a.gain.setValueAtTime(0, t); a.gain.linearRampToValueAtTime(g, t + .006); a.gain.exponentialRampToValueAtTime(g * .35, t + Math.max(.1, Math.min(d, 1.2))); a.gain.setTargetAtTime(0, t + d, .05); a.connect(bus); [[1, 1], [2, .35], [3, .14], [4, .06]].forEach(([k, v]) => { const o = ac.createOscillator(), w = ac.createGain(); o.frequency.value = hz(m) * k; w.gain.value = v; o.connect(w).connect(a); o.start(t); o.stop(t + d + .35) }) }
const kick = (bus, z, g) => { const o = tone(bus, "sine", 105, z, .12, g, 400, .002); o.frequency.exponentialRampToValueAtTime(45, z + .1) };
function beat(bus, c, s, b, t, q) { // un tiempo de la banda
  const { p, ch, L, g, o } = s, at = z => ch.find(x => z >= x.beat && z < x.beat + x.dur), k = b % 4, x = at(b), up = o.resp && p.find(h => b >= h.beat && b < h.beat + h.dur).up;
  g.filter(h => Math.floor(h.t + 1e-9) === b).forEach(h => h.v.forEach(m => key(bus, m, t + (h.t - b) * q, h.d * q, h.g)));
  const low = r => r > 7 ? 28 + r - 4 : 36 + r, f = /b5|dim/.test(x.q) ? 6 : 7, r = low(x.r) + (up ? 2 : 0), rel = b - x.beat;
  if ($("mBass").checked) {
    if (c.band === "soul") [[0, 0, .9], [1.5, 0, .4], [2, f, .8], [3, 12, .4], [3.5, 10, .4]].filter(n => Math.floor(n[0]) === k).forEach(([z, n, d]) => tone(bus, "triangle", hz(r + n), t + (z - k) * q, d * q, .32, 750));
    else if (c.band === "balada") { if (k % 2 === 0) tone(bus, "triangle", hz(rel ? r + f - (r + f > 45 ? 12 : 0) : r), t, 1.9 * q, .32, 650) }
    else { const third = /^m\d|dim/.test(x.q) ? 3 : 4, nx = low(at((b + 1) % L).r), m = b + 1 >= x.beat + x.dur ? nx + (nx > r ? -1 : 1) : r + [0, third, f, third][rel % 4]; tone(bus, "triangle", hz(m), t, .92 * q, .34, 750) }
  }
  if ($("mDrums").checked) {
    if (c.band === "soul") { [0, .5].forEach(z => hit(bus, t + z * q, .04, .06, 7500)); [[0, 0, .32], [2.5, 0, .28], [1, 1, .2], [3, 1, .2], [1.75, 1, .05], [2.25, 1, .05]].filter(n => Math.floor(n[0]) === k).forEach(([z, sn, v]) => sn ? hit(bus, t + (z - k) * q, .12, v, 1800) : kick(bus, t + (z - k) * q, v));
      if (o.resp && k === 0 && p.some(h => h.up && h.beat === b)) { hit(bus, t, .9, .16, 5000); kick(bus, t, .3) }
      if (o.resp && k === 3 && p.some(h => h.up && h.beat === b + 1)) { hit(bus, t + .5 * q, .1, .2, 1800); hit(bus, t + .75 * q, .1, .22, 1800) } }
    else if (c.band === "balada") { hit(bus, t, .75 * q, k % 2 ? .05 : .03, 3200); hit(bus, t + 2 / 3 * q, .25 * q, .02, 3200); if (k % 2) hit(bus, t, .04, .05, 9000) }
    else { hit(bus, t, .16, k % 2 ? .09 : .07, 6500); if (k % 2) { hit(bus, t + 2 / 3 * q, .1, .05, 6500); hit(bus, t, .04, .07, 9000) } }
  }
}
function start(label, btn, run) { ac = ac || new (window.AudioContext || window.webkitAudioContext)(); ac.resume(); stop(); const bus = ac.createGain(); bus.gain.value = .8; bus.connect(ac.destination); cur = { bus }; btn.setAttribute("aria-pressed", "true"); $("now").innerHTML = "Suena <b>" + label + "</b>"; run(cur) }
function play(id, v, btn) {
  const c = CASES.find(x => x.id === id), s = DATA[id][v], el = $("case-" + id);
  start(`${id} · ${v.toUpperCase()}`, btn, k => {
    k.re = () => play(id, v, btn); el.classList.add("playing", "m-" + v);
    const q = 60 / (+$("bpm").value || c.bpm), t0 = ac.currentTime + .08; let n = 0;
    const fill = () => { while (t0 + n * q < ac.currentTime + .5) { beat(k.bus, c, s, n % s.L, t0 + n * q, q); n++ } };
    fill(); k.iv = setInterval(fill, 80);
    const rs = [...el.querySelectorAll(".v" + v)], ph = el.querySelector(".ph");
    const draw = () => { if (cur !== k) return; const z = Math.max(0, (ac.currentTime - t0) / q) % s.L, x = 12 + z / DATA[id].L * 982; ph.setAttribute("x1", x); ph.setAttribute("x2", x); rs.forEach(r => { const i = +r.dataset.i, h = DATA[id].hits ? s.g[i] : s.p[i], t = h.t ?? h.beat; r.classList.toggle("lit", z >= t && z < t + (h.d ?? h.dur)) }); k.raf = requestAnimationFrame(draw) }; draw();
  });
}
document.addEventListener("click", e => {
  const b = e.target.closest("button"); if (!b) return; const on = b.getAttribute("aria-pressed") === "true";
  if (b.classList.contains("pl")) on ? stop() : play(b.dataset.c, b.dataset.v, b);
  else if (b.dataset.r) { const r = saved[b.dataset.c] = saved[b.dataset.c] || {}; r.r = on ? null : b.dataset.r; b.parentNode.querySelectorAll("button").forEach(x => x.setAttribute("aria-pressed", String(x.dataset.r === r.r))); save(); results() }
});
$("stop").onclick = stop; ["bpm", "mBass", "mDrums"].forEach(i => $(i).onchange = () => cur && cur.re());
results();
