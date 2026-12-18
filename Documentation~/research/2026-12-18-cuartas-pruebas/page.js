const $ = i => document.getElementById(i), KEY = "cuartas-pruebas", NOTE = ["Do", "Re♭", "Re", "Mi♭", "Mi", "Fa", "Sol♭", "Sol", "La♭", "La", "Si♭", "Si"], ING = ["C", "D♭", "D", "E♭", "E", "F", "G♭", "G", "A♭", "A", "B♭", "B"];
const SUF = { m7: "m7", maj7: "maj7", 7: "7", 9: "9", m7b5: "ø7", m6: "m6", dim7: "°7" };
let saved = {}; try { saved = JSON.parse(localStorage.getItem(KEY)) || {} } catch (e) {}
const save = () => { try { localStorage.setItem(KEY, JSON.stringify(saved)) } catch (e) {} };
const esc = s => String(s).replace(/[&<>"]/g, x => ({ "&": "&amp;", "<": "&lt;", ">": "&gt;", '"': "&quot;" }[x]));
const LEN = 32, DATA = {};
for (const c of CASES) { let t = 0; DATA[c.id] = { a: plan(c, c.a), b: plan(c, c.b), ch: P[c.p].c.map(([r, q, n]) => { const x = { r: mod(r + c.k), q, beat: t, dur: n * 4 }; t += n * 4; return x }) } }
const name = x => ING[x.r] + SUF[x.q];
// ---------------- dibujo
function roll(c) {
  const { a, b, ch } = DATA[c.id], W = 1000, H = 210, L = 12, T = 24, B = 18, all = [...a, ...b].flatMap(h => h.v), lo = Math.min(...all) - 1, hi = Math.max(...all) + 1;
  const x = t => L + t / LEN * (W - L - 6), y = m => T + (hi - m) / (hi - lo) * (H - T - B), h = Math.max(4, Math.min(11, (H - T - B) / (hi - lo)));
  let s = "";
  for (let k = 0; k < 8; k++) s += `<line x1="${x(k * 4)}" x2="${x(k * 4)}" y1="${T}" y2="${H - B}" stroke="var(--line)"/><text x="${x(k * 4) + 3}" y="${H - 4}" font-size="11" fill="var(--muted)">${k + 1}</text>`;
  ch.forEach(z => s += `<text x="${x(z.beat) + 3}" y="16" font-size="14" fill="var(--ink)">${name(z)}</text>`);
  const put = (p, v) => p.map((n, i) => n.v.map(m => `<rect class="mn ${v}" data-i="${i}" x="${x(n.beat) + 2}" y="${y(m) - h / 2}" width="${x(n.beat + n.dur) - x(n.beat) - 4}" height="${h}" rx="2"/>`).join("")).join("");
  return `<svg viewBox="0 0 ${W} ${H}" role="img" aria-label="Notas del piano en el caso ${c.id}: A punteada, B rellena">${s}<g>${put(a, "va")}</g><g>${put(b, "vb")}</g><line class="ph" x1="-9" x2="-9" y1="${T}" y2="${H - B}"/></svg>`;
}
const first = p => p[0].v.map(m => NOTE[m % 12].toLowerCase()).join(" · ");
$("groups").innerHTML = GROUPS.map(g => `<section><div class="group-head"><h2>${g.t}</h2><p class="read">${g.q}</p></div><div class="cases">${g.cs.map(c => {
  const r = saved[c.id] || {}, d = DATA[c.id];
  return `<article class="case" id="case-${c.id}"><div class="chead"><span class="cid">${c.id}</span><h3 class="ctitle">${c.t}</h3></div><p class="cwhat">${c.w}</p>
  <div class="cfacts"><span>Primer acorde, A: <b>${first(d.a)}</b></span><span>B: <b>${first(d.b)}</b></span></div>
  <div class="roll">${roll(c)}</div><div class="crow"><button type="button" class="btn pl" data-c="${c.id}" data-v="a" aria-pressed="false">▶ A · ${c.ta}</button><button type="button" class="btn pl on" data-c="${c.id}" data-v="b" aria-pressed="false">▶ B · ${c.tb}</button>
  <span class="rate" role="group" aria-label="Nota del caso ${c.id}">${[["ok", "✓"], ["meh", "~"], ["no", "✗"]].map(([k, t]) => `<button type="button" class="btn" data-c="${c.id}" data-r="${k}" aria-pressed="${r.r === k}" aria-label="${{ ok: "Bien", meh: "Regular", no: "No" }[k]}">${t}</button>`).join("")}</span></div>
  <input class="nota" id="nota-${c.id}" data-c="${c.id}" aria-label="Comentario del caso ${c.id}" placeholder="Comentario (opcional)" value="${esc(r.n || "")}"></article>`; }).join("")}</div></section>`).join("");
// ---------------- resultados
const SIG = { ok: "✓", meh: "~", no: "✗" };
function results() {
  const L = CASES.filter(c => saved[c.id] && (saved[c.id].r || saved[c.id].n)).map(c => `${c.id} ${SIG[saved[c.id].r] || "·"} ${c.t}${saved[c.id].n ? " — " + saved[c.id].n : ""}`);
  $("count").textContent = `${CASES.filter(c => (saved[c.id] || {}).r).length} de ${CASES.length} con nota`;
  if (saved.fin) L.push("General: " + saved.fin);
  return $("result").textContent = L.length ? "CUARTAS-PRUEBAS\n" + L.join("\n") : "Aún sin notas.";
}
$("fin").value = saved.fin || "";
document.addEventListener("input", e => { const c = e.target.dataset && e.target.dataset.c; if (e.target.id === "fin") saved.fin = e.target.value; else if (c) (saved[c] = saved[c] || {}).n = e.target.value; else return; save(); results() });
$("copy").onclick = async () => { try { await navigator.clipboard.writeText(results()); $("copied").textContent = "Copiado" } catch (e) { const r = document.createRange(); r.selectNodeContents($("result")); getSelection().removeAllRanges(); getSelection().addRange(r); $("copied").textContent = "Texto seleccionado: cópialo con Ctrl+C" } };
// ---------------- sonido
let ac, cur = null; const hz = m => 440 * 2 ** ((m - 69) / 12);
function stop() { if (!cur) return; const k = cur; cur = null; clearInterval(k.iv); cancelAnimationFrame(k.raf); k.bus.gain.cancelScheduledValues(0); k.bus.gain.setTargetAtTime(0, ac.currentTime, .008); setTimeout(() => k.bus.disconnect(), 120);
  document.querySelectorAll(".pl,.ref").forEach(b => b.setAttribute("aria-pressed", "false")); document.querySelectorAll(".case.playing").forEach(e => e.classList.remove("playing", "m-a", "m-b")); document.querySelectorAll(".lit").forEach(e => e.classList.remove("lit")); document.querySelectorAll(".ph").forEach(e => { e.setAttribute("x1", -9); e.setAttribute("x2", -9) }); $("now").textContent = "Nada sonando"; }
function tone(bus, type, f, t, d, g, cut, att = .01) { const o = ac.createOscillator(), a = ac.createGain(), l = ac.createBiquadFilter(); o.type = type; o.frequency.value = f; l.type = "lowpass"; l.frequency.value = cut; a.gain.setValueAtTime(0, t); a.gain.linearRampToValueAtTime(g, t + att); a.gain.setValueAtTime(g * .8, Math.max(t + att, t + d - .04)); a.gain.linearRampToValueAtTime(0, t + d + .03); o.connect(l).connect(a).connect(bus); o.start(t); o.stop(t + d + .06); return o }
let nb; function hit(bus, t, d, g, hp) { if (!nb) { nb = ac.createBuffer(1, ac.sampleRate, ac.sampleRate); const x = nb.getChannelData(0); for (let i = 0; i < x.length; i++) x[i] = Math.random() * 2 - 1 } const s = ac.createBufferSource(), a = ac.createGain(), f = ac.createBiquadFilter(); s.buffer = nb; f.type = "highpass"; f.frequency.value = hp; a.gain.setValueAtTime(g, t); a.gain.exponentialRampToValueAtTime(.0008, t + d); s.connect(f).connect(a).connect(bus); s.start(t); s.stop(t + d) }
// piano: cuatro parciales que se apagan
function key(bus, m, t, d, vel) { const a = ac.createGain(), g = .085 * vel; a.gain.setValueAtTime(0, t); a.gain.linearRampToValueAtTime(g, t + .006); a.gain.exponentialRampToValueAtTime(g * .35, t + Math.max(.1, Math.min(d, 1.2))); a.gain.setTargetAtTime(0, t + d, .05); a.connect(bus); [[1, 1], [2, .35], [3, .14], [4, .06]].forEach(([k, v]) => { const o = ac.createOscillator(), w = ac.createGain(); o.frequency.value = hz(m) * k; w.gain.value = v; o.connect(w).connect(a); o.start(t); o.stop(t + d + .35) }) }
const BOSSA = [[0, 2, 1, .85], [0, 1, 0, .85], [1, 1.5, 0, .8], [2, 2, 1, 1], [2.5, 1.5, 0, 1]]; // BossaTemplate del motor: posición, duración, grave, peso
function beat(bus, c, p, b, t, q) { // un tiempo de la banda, b = 0..31
  const bossa = P[c.p].bossa, ch = DATA[c.id].ch, at = z => ch.find(x => z >= x.beat && z < x.beat + x.dur), seg = z => p.find(x => z >= x.beat && z < x.beat + x.dur), k = b % 4, x = at(b);
  if ($("fig").value === "largo") p.filter(h => h.beat === b).forEach(h => h.v.forEach(m => key(bus, m, t, h.dur * q * .97, .9)));
  else if (bossa) BOSSA.filter(r => Math.floor(r[0]) === k).forEach(([pos, dur, low, f]) => { const z = b - k + pos, h = seg(z); (low ? h.v.slice(0, 1) : h.v.slice(1)).forEach(m => key(bus, m, t + (pos - k) * q, Math.min(dur, h.beat + h.dur - z) * q * .95, f)) });
  else seg(b).v.forEach(m => key(bus, m, t, .5 * q, k ? .85 : 1)); // Staccato del motor: medio tiempo en cada pulso
  const low = r => r > 7 ? 28 + r - 4 : 36 + r, f = /b5|dim/.test(x.q) ? 6 : 7;
  if ($("mBass").checked) { const r = low(x.r), rel = b - x.beat;
    if (bossa) { if (k % 2 === 0) { const m = k && x.dur > 2 ? r + f - (r + f > 45 ? 12 : 0) : r; tone(bus, "triangle", hz(m), t, 1.4 * q, .34, 700); if (x.dur > 2) tone(bus, "triangle", hz(m), t + 1.5 * q, .45 * q, .26, 700) } }
    else { const third = /^m|dim/.test(x.q) && x.q !== "maj7" ? 3 : 4, nx = low(at((b + 1) % LEN).r), m = b + 1 >= x.beat + x.dur ? nx + (nx > r ? -1 : 1) : r + [0, third, f, third][rel % 4]; tone(bus, "triangle", hz(m), t, .92 * q, .34, 750) } }
  if ($("mDrums").checked) {
    if (bossa) { hit(bus, t, .04, .05, 7500); hit(bus, t + q / 2, .04, .035, 7500); const kick = (z, g) => { const o = tone(bus, "sine", 105, z, .12, g, 400, .002); o.frequency.exponentialRampToValueAtTime(45, z + .1) }; if (k % 2 === 0) { kick(t, .3); kick(t + 1.5 * q, .2) } [0, 3, 6, 10, 13].forEach(s => { const z = s / 2; if (Math.floor(z) === b % 8) hit(bus, t + (z - b % 8) * q, .03, .12, 2600) }) }
    else { hit(bus, t, .16, k % 2 ? .09 : .07, 6500); if (k % 2) { hit(bus, t + 2 / 3 * q, .1, .05, 6500); hit(bus, t, .04, .07, 9000) } }
  }
}
function start(label, btn, run) { ac = ac || new (window.AudioContext || window.webkitAudioContext)(); ac.resume(); stop(); const bus = ac.createGain(); bus.gain.value = .8; bus.connect(ac.destination); cur = { bus }; btn.setAttribute("aria-pressed", "true"); $("now").innerHTML = "Suena <b>" + label + "</b>"; run(cur) }
function play(id, v, btn) {
  const c = CASES.find(x => x.id === id), p = DATA[id][v], el = $("case-" + id);
  start(`${id} · ${v.toUpperCase()}`, btn, k => {
    k.re = () => play(id, v, btn); el.classList.add("playing", "m-" + v);
    const q = 60 / +$("bpm").value, t0 = ac.currentTime + .08; let n = 0;
    const fill = () => { while (t0 + n * q < ac.currentTime + .5) { beat(k.bus, c, p, n % LEN, t0 + n * q, q); n++ } };
    fill(); k.iv = setInterval(fill, 80);
    const rs = [...el.querySelectorAll(".v" + v)], ph = el.querySelector(".ph");
    const draw = () => { if (cur !== k) return; const z = Math.max(0, (ac.currentTime - t0) / q) % LEN, x = 12 + z / LEN * 982; ph.setAttribute("x1", x); ph.setAttribute("x2", x); rs.forEach(r => { const h = p[+r.dataset.i]; r.classList.toggle("lit", z >= h.beat && z < h.beat + h.dur) }); k.raf = requestAnimationFrame(draw) }; draw();
  });
}
const REFS = [["Terceras, como hoy", [62, 65, 69, 72]], ["Cuartas", [62, 67, 72, 77]], ["El acorde So What", [62, 67, 72, 77, 81]]];
function ref(i, btn) { start(REFS[i][0].toLowerCase(), btn, k => { k.re = () => ref(i, btn); const t = ac.currentTime + .08, v = REFS[i][1], e = t + v.length * .3 + .15; v.forEach((m, j) => key(k.bus, m, t + j * .3, .28, 1)); v.forEach(m => key(k.bus, m, e, 2.2, 1)); tone(k.bus, "triangle", hz(38), e, 2.2, .3, 700); k.iv = setInterval(() => { if (ac.currentTime > e + 2.5) stop() }, 100) }) }
$("refs").innerHTML = REFS.map((r, i) => `<button type="button" class="btn ref" data-i="${i}" aria-pressed="false">▶ ${r[0]} (${r[1].map(m => NOTE[m % 12].toLowerCase()).join(" ")})</button>`).join("");
document.addEventListener("click", e => {
  const b = e.target.closest("button"); if (!b) return; const on = b.getAttribute("aria-pressed") === "true";
  if (b.classList.contains("pl")) on ? stop() : play(b.dataset.c, b.dataset.v, b);
  else if (b.classList.contains("ref")) on ? stop() : ref(+b.dataset.i, b);
  else if (b.dataset.r) { const r = saved[b.dataset.c] = saved[b.dataset.c] || {}; r.r = on ? null : b.dataset.r; b.parentNode.querySelectorAll("button").forEach(x => x.setAttribute("aria-pressed", String(x.dataset.r === r.r))); save(); results() }
});
$("stop").onclick = stop; ["bpm", "mBass", "mDrums", "fig"].forEach(i => $(i).onchange = () => cur && cur.re());
results();
