const $ = i => document.getElementById(i), KEY = "bajo-linea-pruebas", NOTE = ["Do", "Re♭", "Re", "Mi♭", "Mi", "Fa", "Sol♭", "Sol", "La♭", "La", "Si♭", "Si"], ING = ["C", "D♭", "D", "E♭", "E", "F", "G♭", "G", "A♭", "A", "B♭", "B"];
const SOS = c => [2, 7, 9].includes(c.k), sos = (s, c) => SOS(c) ? ({ "Re♭": "Do♯", "Mi♭": c.k === 7 ? "Mi♭" : "Re♯", "Sol♭": "Fa♯", "La♭": "Sol♯", "Si♭": "La♯", "D♭": "C♯", "G♭": "F♯", "A♭": "G♯" }[s] || s) : s;
const SUF = { M: "", m: "m", "7": "7", m6: "m6", m7: "m7", "ø7": "ø7" };
let saved = {}; try { saved = JSON.parse(localStorage.getItem(KEY)) || {} } catch (e) {}
const save = () => { try { localStorage.setItem(KEY, JSON.stringify(saved)) } catch (e) {} };
const esc = s => String(s).replace(/[&<>"]/g, x => ({ "&": "&amp;", "<": "&lt;", ">": "&gt;", '"': "&quot;" }[x]));
const DATA = {};
for (const c of CASES) { const a = bajo(c, c.a), b = bajo(c, c.b); DATA[c.id] = { a: a.notes, b: b.notes, ch: a.ch, pn: piano(a.ch), L: lenOf(a.ch) } }
// ---------------- dibujo: solo el bajo, que es lo que cambia
function roll(c) {
  const { a, b, ch, L: N } = DATA[c.id], W = 1000, T = 26, H = 200, B = 18, all = [...a, ...b].map(n => n.m), lo = Math.min(...all) - 1, hi = Math.max(...all) + 1;
  const x = t => 12 + t / N * 982, y = m => T + (hi - m) / (hi - lo) * (H - T - B), h = Math.max(6, Math.min(13, (H - T - B) / (hi - lo)));
  let s = "";
  for (let k = 0; k < N / 4; k++) s += `<line x1="${x(k * 4)}" x2="${x(k * 4)}" y1="${T}" y2="${H - B}" stroke="var(--line)"/><text x="${x(k * 4) + 3}" y="${H - 4}" font-size="12" fill="var(--muted)">${k + 1}</text>`;
  ch.forEach(z => s += `<text x="${x(z.beat) + 3}" y="16" font-size="14" fill="${z.added ? "var(--bass)" : "var(--ink)"}">${sos(ING[z.r], c)}${SUF[z.q]}</text>`);
  const put = (L, v) => L.map((n, i) => { const X = x(n.t) + 2, w = Math.max(4, n.d / N * 982 - 3);
    return `<rect class="mn ${v}" data-i="${i}" x="${X}" y="${y(n.m) - h / 2}" width="${w}" height="${h}" rx="2"/>` }).join("");
  const names = L => L.filter(n => n.d > 1).map(n => `<text x="${x(n.t) + 4}" y="${y(n.m) - h / 2 - 3}" font-size="12" fill="var(--ink)">${sos(NOTE[n.m % 12], c)}</text>`).join("");
  return `<svg viewBox="0 0 ${W} ${H}" role="img" aria-label="Notas del bajo en el caso ${c.id}: A punteada, B rellena">${s}<g>${put(a, "va")}</g><g>${put(b, "vb")}</g><g class="na">${names(a)}</g><g class="nb">${names(b)}</g><line class="ph" x1="-9" x2="-9" y1="${T}" y2="${H - B}"/></svg>`;
}
$("groups").innerHTML = GROUPS.map(g => `<section><div class="group-head"><h2>${g.t}</h2><p class="read">${g.q}</p></div><div class="cases">${g.cs.map(c => {
  const r = saved[c.id] || {};
  return `<article class="case" id="case-${c.id}"><div class="chead"><span class="cid">${c.id}</span><h3 class="ctitle">${c.t}</h3></div><p class="cwhat">${c.w}</p>
  <div class="roll">${roll(c)}</div><div class="crow"><button type="button" class="btn pl" data-c="${c.id}" data-v="a" aria-pressed="false">▶ A · ${c.ta}</button><button type="button" class="btn pl on" data-c="${c.id}" data-v="b" aria-pressed="false">▶ B · ${c.tb}</button>
  <span class="rate" role="group" aria-label="Nota del caso ${c.id}">${[["ok", "✓"], ["meh", "~"], ["no", "✗"]].map(([k, t]) => `<button type="button" class="btn" data-c="${c.id}" data-r="${k}" aria-pressed="${r.r === k}" aria-label="${{ ok: "Bien", meh: "Regular", no: "No" }[k]}">${t}</button>`).join("")}</span></div>
  <input class="nota" id="nota-${c.id}" data-c="${c.id}" aria-label="Comentario del caso ${c.id}" placeholder="¿A o B? Comentario" value="${esc(r.n || "")}"></article>`; }).join("")}</div></section>`).join("");
// ---------------- resultados
const SIG = { ok: "✓", meh: "~", no: "✗" };
function results() {
  const L = CASES.filter(c => saved[c.id] && (saved[c.id].r || saved[c.id].n)).map(c => `${c.id} ${SIG[saved[c.id].r] || "·"} ${c.t}${saved[c.id].n ? " — " + saved[c.id].n : ""}`);
  $("count").textContent = `${CASES.filter(c => (saved[c.id] || {}).r).length} de ${CASES.length} con nota`;
  if (saved.fin) L.push("General: " + saved.fin);
  return $("result").textContent = L.length ? "BAJO-LINEA-PRUEBAS\n" + L.join("\n") : "Aún sin notas.";
}
$("fin").value = saved.fin || "";
document.addEventListener("input", e => { const c = e.target.dataset && e.target.dataset.c; if (e.target.id === "fin") saved.fin = e.target.value; else if (c) (saved[c] = saved[c] || {}).n = e.target.value; else return; save(); results() });
$("copy").onclick = async () => { try { await navigator.clipboard.writeText(results()); $("copied").textContent = "Copiado" } catch (e) { const r = document.createRange(); r.selectNodeContents($("result")); getSelection().removeAllRanges(); getSelection().addRange(r); $("copied").textContent = "Texto seleccionado: cópialo con Ctrl+C" } };
// ---------------- sonido
let ac, cur = null; const hz = m => 440 * 2 ** ((m - 69) / 12);
function stop() { if (!cur) return; const k = cur; cur = null; clearInterval(k.iv); cancelAnimationFrame(k.raf); k.bus.gain.cancelScheduledValues(0); k.bus.gain.setTargetAtTime(0, ac.currentTime, .008); setTimeout(() => k.bus.disconnect(), 120);
  document.querySelectorAll(".pl").forEach(b => b.setAttribute("aria-pressed", "false")); document.querySelectorAll(".case.playing").forEach(e => e.classList.remove("playing", "m-a", "m-b")); document.querySelectorAll(".lit").forEach(e => e.classList.remove("lit")); document.querySelectorAll(".ph").forEach(e => { e.setAttribute("x1", -9); e.setAttribute("x2", -9) }); $("now").textContent = "Nada sonando"; }
let nb; function hit(bus, t, d, g, hp) { if (!nb) { nb = ac.createBuffer(1, ac.sampleRate, ac.sampleRate); const x = nb.getChannelData(0); for (let i = 0; i < x.length; i++) x[i] = Math.random() * 2 - 1 } const s = ac.createBufferSource(), a = ac.createGain(), f = ac.createBiquadFilter(); s.buffer = nb; f.type = "highpass"; f.frequency.value = hp; a.gain.setValueAtTime(g, t); a.gain.exponentialRampToValueAtTime(.0008, t + d); s.connect(f).connect(a).connect(bus); s.start(t); s.stop(t + d) }
// voz de cuerda: parciales que se apagan; el bajo lleva más armónicos para que se oiga en altavoces pequeños
function voz(bus, m, t, d, g, parc, caida) { const a = ac.createGain(); a.gain.setValueAtTime(0, t); a.gain.linearRampToValueAtTime(g, t + .008); a.gain.exponentialRampToValueAtTime(g * .4, t + Math.max(.1, Math.min(d, caida))); a.gain.setTargetAtTime(0, t + d, .04); a.connect(bus);
  parc.forEach((v, i) => { const o = ac.createOscillator(), w = ac.createGain(); o.frequency.value = hz(m) * (i + 1); w.gain.value = v; o.connect(w).connect(a); o.start(t); o.stop(t + d + .3) }) }
function kick(bus, t, g) { const o = ac.createOscillator(), a = ac.createGain(); o.frequency.setValueAtTime(105, t); o.frequency.exponentialRampToValueAtTime(45, t + .1); a.gain.setValueAtTime(g, t); a.gain.linearRampToValueAtTime(0, t + .16); o.connect(a).connect(bus); o.start(t); o.stop(t + .18) }
function beat(bus, D, v, b, t, q) {
  const k = b % 4, en = z => z >= b && z < b + 1;
  D[v].filter(n => en(n.t)).forEach(n => voz(bus, n.m, t + (n.t - b) * q, n.d * q, .34 * n.v, [1, .55, .3, .16, .08], 2.4));
  if ($("mPiano").checked) D.ch.forEach((x, i) => { for (let z = 0; z < x.dur; z += 2) if (en(x.beat + z)) D.pn[i].forEach(m => voz(bus, m, t, 1.9 * q, z % 4 ? .035 : .05, [1, .35, .14, .06], 1.4)) });
  if ($("mDrums").checked) { [0, .5].forEach(z => hit(bus, t + z * q, .04, z ? .025 : .045, 8000)); if (k === 0) kick(bus, t, .32); if (k === 2) hit(bus, t, .06, .1, 1800); if (k === 2) kick(bus, t + .5 * q, .22) }
}
function play(id, v, btn) {
  const D = DATA[id], el = $("case-" + id);
  ac = ac || new (window.AudioContext || window.webkitAudioContext)(); ac.resume(); stop(); const bus = ac.createGain(); bus.gain.value = .8; bus.connect(ac.destination);
  const k = cur = { bus, re: () => play(id, v, btn) }; btn.setAttribute("aria-pressed", "true"); $("now").innerHTML = `Suena <b>${id} · ${v.toUpperCase()}</b>`; el.classList.add("playing", "m-" + v);
  const q = 60 / +$("bpm").value, t0 = ac.currentTime + .08; let n = 0;
  const fill = () => { while (t0 + n * q < ac.currentTime + .5) { beat(bus, D, v, n % D.L, t0 + n * q, q); n++ } };
  fill(); k.iv = setInterval(fill, 80);
  const rs = [...el.querySelectorAll(".v" + v)], ph = el.querySelector(".ph");
  const draw = () => { if (cur !== k) return; const z = Math.max(0, (ac.currentTime - t0) / q) % D.L, x = 12 + z / D.L * 982; ph.setAttribute("x1", x); ph.setAttribute("x2", x); rs.forEach(r => { const h = D[v][+r.dataset.i]; r.classList.toggle("lit", z >= h.t && z < h.t + h.d) }); k.raf = requestAnimationFrame(draw) }; draw();
}
document.addEventListener("click", e => {
  const b = e.target.closest("button"); if (!b) return; const on = b.getAttribute("aria-pressed") === "true";
  if (b.classList.contains("pl")) on ? stop() : play(b.dataset.c, b.dataset.v, b);
  else if (b.dataset.r) { const r = saved[b.dataset.c] = saved[b.dataset.c] || {}; r.r = on ? null : b.dataset.r; b.parentNode.querySelectorAll("button").forEach(x => x.setAttribute("aria-pressed", String(x.dataset.r === r.r))); save(); results() }
});
$("stop").onclick = stop; ["bpm", "mPiano", "mDrums"].forEach(i => $(i).onchange = () => cur && cur.re());
results();
