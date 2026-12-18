const $ = i => document.getElementById(i), KEY = "mel-modo-pruebas", NOTE = ["Do", "Do♯", "Re", "Mi♭", "Mi", "Fa", "Fa♯", "Sol", "La♭", "La", "Si♭", "Si"];
let saved = {}; try { saved = JSON.parse(localStorage.getItem(KEY)) || {} } catch (e) {}
const save = () => { try { localStorage.setItem(KEY, JSON.stringify(saved)) } catch (e) {} };
const esc = s => String(s).replace(/[&<>"]/g, x => ({ "&": "&amp;", "<": "&lt;", ">": "&gt;", '"': "&quot;" }[x]));
const LEN = 32, DATA = {};
for (const c of CASES) DATA[c.id] = { a: melodia(c, c.a), b: melodia(c, c.b) };
// ---------------- dibujo
function roll(c) {
  const { a, b } = DATA[c.id], W = 1000, H = 170, L = 46, T = 8, B = 18, all = [...a.notas, ...b.notas].map(n => n.midi);
  const lo = Math.min(...all) - 1, hi = Math.max(...all) + 1, x = t => L + t / LEN * (W - L - 6), y = m => T + (hi - m) / (hi - lo) * (H - T - B), h = Math.max(5, Math.min(11, (H - T - B) / (hi - lo)));
  let s = "";
  for (let m = lo; m <= hi; m++) { const pc = ((m - a.tonica) % 12 + 12) % 12, md = pc === MODO[c.m].pc;
    if (pc === 0 || md) s += `<line x1="${L}" x2="${W - 6}" y1="${y(m)}" y2="${y(m)}" stroke="var(${md ? "--marker" : "--line"})" stroke-width="${md ? 1.5 : 2}" ${md ? 'stroke-dasharray="2 5"' : ""}/><text x="${L - 6}" y="${y(m) + 4}" text-anchor="end" font-size="12" fill="var(--muted)">${md ? MODO[c.m].name.replace("6.ª mayor", "6.ª") : "1"}</text>`; }
  for (let k = 0; k < 8; k++) s += `<line x1="${x(k * 4)}" x2="${x(k * 4)}" y1="${T}" y2="${H - B}" stroke="var(--line)"/><text x="${x(k * 4) + 3}" y="${H - 4}" font-size="11" fill="var(--muted)">${k + 1}</text>`;
  const put = (ns, v) => ns.map((n, i) => `<rect class="mn ${v}${n.color ? " c" : ""}" data-i="${i}" x="${x(n.beat) + 1}" y="${y(n.midi) - h / 2}" width="${Math.max(4, x(n.beat + n.dur) - x(n.beat) - 2)}" height="${h}" rx="2"/>`).join("");
  return `<svg viewBox="0 0 ${W} ${H}" role="img" aria-label="Melodía del caso ${c.id}: A punteada, B rellena, nota del modo en amarillo">${s}<g>${put(a.notas, "va")}</g><g>${put(b.notas, "vb")}</g><line class="ph" x1="-9" x2="-9" y1="${T}" y2="${H - B}"/></svg>`;
}
const ROM = { "Dórico": ["im7", "iim7", "", "IV", "", "", ""], "Frigio": ["im7", "♭II", "♭III", "iv", "", "", ""], "Lidio": ["Imaj7", "II", "", "", "", "", "viim7"], "Mixolidio": ["I", "", "", "IV", "vm7", "", "♭VII"] };
$("groups").innerHTML = GROUPS.map(g => `<section><div class="group-head"><h2>${g.t}</h2><p class="read">${g.q}</p></div><div class="cases">${g.cs.map(c => {
  const r = saved[c.id] || {}, cnt = v => DATA[c.id][v].notas.filter(n => n.color).length;
  return `<article class="case" id="case-${c.id}"><div class="chead"><span class="cid">${c.id}</span><h3 class="ctitle">${c.t}</h3></div><p class="cwhat">${c.w}</p>
  <div class="cfacts"><span>Tónica: <b>${NOTE[DATA[c.id].a.tonica % 12]}</b></span><span>Acordes: <b>${c.solo ? "ninguno" : c.real ? [...new Set(c.prog)].map(d => ROM[c.m][d]).join(" · ") : "solo " + ROM[c.m][0]}</b></span><span>Veces en tiempo fuerte o destacada: <b>A ${cnt("a")} · B ${cnt("b")}</b></span></div>
  <div class="roll">${roll(c)}</div><div class="crow"><button type="button" class="btn pl" data-c="${c.id}" data-v="a" aria-pressed="false">▶ A · ${c.ta}</button><button type="button" class="btn pl on" data-c="${c.id}" data-v="b" aria-pressed="false">▶ B · ${c.tb}</button>
  <span class="rate" role="group" aria-label="Nota del caso ${c.id}">${[["ok", "✓"], ["meh", "~"], ["no", "✗"]].map(([k, t]) => `<button type="button" class="btn" data-c="${c.id}" data-r="${k}" aria-pressed="${r.r === k}" aria-label="${{ ok: "Bien", meh: "Regular", no: "No" }[k]}">${t}</button>`).join("")}</span></div>
  <input class="nota" id="nota-${c.id}" data-c="${c.id}" aria-label="Comentario del caso ${c.id}" placeholder="Comentario (opcional)" value="${esc(r.n || "")}"></article>`; }).join("")}</div></section>`).join("");
// ---------------- resultados
const SIG = { ok: "✓", meh: "~", no: "✗" };
function results() {
  const L = CASES.filter(c => saved[c.id] && (saved[c.id].r || saved[c.id].n)).map(c => `${c.id} ${SIG[saved[c.id].r] || "·"} ${c.t}${saved[c.id].n ? " — " + saved[c.id].n : ""}`);
  $("count").textContent = `${CASES.filter(c => (saved[c.id] || {}).r).length} de ${CASES.length} con nota`;
  if (saved.fin) L.push("General: " + saved.fin);
  return $("result").textContent = L.length ? "MEL-MODO-PRUEBAS\n" + L.join("\n") : "Aún sin notas.";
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
function lead(bus, n, t, q) { const d = n.dur * q * .94, g = .10 + n.vel / 127 * .09; const o = tone(bus, "sawtooth", hz(n.midi), t, d, g * .55, 1900, .015); tone(bus, "triangle", hz(n.midi), t, d, g, 4000, .015); if (d > .5) { const v = ac.createOscillator(), vg = ac.createGain(); v.frequency.value = 5.4; vg.gain.setValueAtTime(0, t + .25); vg.gain.linearRampToValueAtTime(hz(n.midi) * .008, t + .5); v.connect(vg).connect(o.frequency); v.start(t); v.stop(t + d) } }
// séptima en los acordes menores de tónica y en Imaj7; tríada en el resto (el I mixolidio va sin ♭7, que delataría el modo)
const SEV = { "Dórico": [0, 1], "Frigio": [0], "Lidio": [0, 6], "Mixolidio": [4] };
function band(bus, c, ton, t0, q, from, to) {
  const sc = MC.ESCALAS[c.m];
  for (let b = from; b < to; b++) { const t = t0 + b * 4 * q, d = c.prog[b];
    if ($("mBass").checked) { const m = MC.gradoAMidi(sc, ton - 24, d > 3 ? d - 7 : d); [[0, 1.4], [1.5, .45], [2, 1.8]].forEach(([s, l]) => tone(bus, "triangle", hz(m), t + s * q, l * q, .3, 700)) }
    if (!c.solo && $("mChords").checked) [0, 2, 4, ...(SEV[c.m].includes(d) ? [6] : [])].forEach(k => { let m = MC.gradoAMidi(sc, ton - 12, d + k); while (m > 67) m -= 12; while (m < 52) m += 12; tone(bus, "triangle", hz(m), t, 3.8 * q, .05, 1500, .02) });
    if ($("mDrums").checked) for (let k = 0; k < 4; k++) { hit(bus, t + k * q, .05, .07, 7000); if (k % 2) { hit(bus, t + (k + 2 / 3) * q, .04, .04, 7000); hit(bus, t + k * q, .12, .10, 1800) } else { const o = tone(bus, "sine", 110, t + k * q, .12, .35, 400, .002); o.frequency.exponentialRampToValueAtTime(45, t + k * q + .1) } } }
}
function start(label, btn, run) { ac = ac || new (window.AudioContext || window.webkitAudioContext)(); ac.resume(); stop(); const bus = ac.createGain(); bus.gain.value = .8; bus.connect(ac.destination); cur = { bus }; btn.setAttribute("aria-pressed", "true"); $("now").innerHTML = "Suena <b>" + label + "</b>"; run(cur) }
function play(id, v, btn) {
  const c = CASES.find(x => x.id === id), m = DATA[id][v], el = $("case-" + id);
  start(`${id} · ${v.toUpperCase()}`, btn, k => {
    k.re = () => play(id, v, btn); el.classList.add("playing", "m-" + v);
    const q = 60 / +$("bpm").value, t0 = ac.currentTime + .08; let bar = 0;
    const fill = () => { while (t0 + bar * 4 * q < ac.currentTime + .6) { const b = bar % 8, base = t0 + (bar - b) * 4 * q; band(k.bus, c, m.tonica, base, q, b, b + 1); m.notas.forEach(n => { if (Math.floor(n.beat / 4 + 1e-9) === b) lead(k.bus, n, base + n.beat * q, q) }); bar++ } };
    fill(); k.iv = setInterval(fill, 100);
    const rs = [...el.querySelectorAll(".v" + v)], ph = el.querySelector(".ph");
    const draw = () => { if (cur !== k) return; const p = Math.max(0, (ac.currentTime - t0) / q) % LEN, x = 46 + p / LEN * 948; ph.setAttribute("x1", x); ph.setAttribute("x2", x); rs.forEach((r, i) => r.classList.toggle("lit", p >= m.notas[i].beat && p < m.notas[i].beat + m.notas[i].dur)); k.raf = requestAnimationFrame(draw) }; draw();
  });
}
// referencia: la escala del modo, subiendo y bajando sobre la tónica
function ref(m, btn) { start("la escala: " + m.toLowerCase(), btn, k => { k.re = () => ref(m, btn); const q = .36, t = ac.currentTime + .08, ton = BASE_M[m].tonica, g = [0, 1, 2, 3, 4, 5, 6, 7, 6, 5, 4, 3, 2, 1, 0]; tone(k.bus, "triangle", hz(ton - 24), t, 16 * q, .28, 700); tone(k.bus, "triangle", hz(ton - 12), t, 16 * q, .08, 900); g.forEach((d, i) => lead(k.bus, { midi: MC.gradoAMidi(MC.ESCALAS[m], ton, d), vel: d === MODO[m].deg ? 120 : 80, dur: i === 14 ? 2 : 1 }, t + i * q, q)); k.iv = setInterval(() => { if (ac.currentTime > t + 16.5 * q) stop() }, 100) }) }
$("refs").innerHTML = Object.keys(MODO).map(m => `<button type="button" class="btn ref" data-m="${m}" aria-pressed="false">▶ ${m} (${MODO[m].name})</button>`).join("");
document.addEventListener("click", e => {
  const b = e.target.closest("button"); if (!b) return; const on = b.getAttribute("aria-pressed") === "true";
  if (b.classList.contains("pl")) on ? stop() : play(b.dataset.c, b.dataset.v, b);
  else if (b.classList.contains("ref")) on ? stop() : ref(b.dataset.m, b);
  else if (b.dataset.r) { const r = saved[b.dataset.c] = saved[b.dataset.c] || {}; r.r = on ? null : b.dataset.r; b.parentNode.querySelectorAll("button").forEach(x => x.setAttribute("aria-pressed", String(x.dataset.r === r.r))); save(); results() }
});
$("stop").onclick = stop; ["bpm", "mBass", "mChords", "mDrums"].forEach(i => $(i).onchange = () => cur && cur.re());
results();
