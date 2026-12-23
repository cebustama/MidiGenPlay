const $ = i => document.getElementById(i), KEY = "scat-1-pruebas", LEN = 32, LEAD = .15;
let saved = {}; try { saved = JSON.parse(localStorage.getItem(KEY)) || {} } catch (e) {}
const save = () => { try { localStorage.setItem(KEY, JSON.stringify(saved)) } catch (e) {} };
const esc = s => String(s).replace(/[&<>"]/g, x => ({ "&": "&amp;", "<": "&lt;", ">": "&gt;", '"': "&quot;" }[x]));
const DATA = {}; for (const c of CASES) DATA[c.id] = { a: lado(c, c.a), b: lado(c, c.b) };
const PROG = { mayor: [[2, [0, 5, 9]], [7, [-1, 5, 9]], [0, [-1, 4, 7]], [9, [0, 4, 7]]], menor: [[2, [0, 5, 8]], [7, [-1, 5, 8]], [0, [-2, 3, 7]], [0, [-2, 3, 7]]] };
const ACORDES = { mayor: "Dm7 · G7 · Cmaj7 · Am7", menor: "Dm7♭5 · G7 · Cm7 · Cm7" };
function roll(c, v) {
  const n = DATA[c.id][v], all = [...DATA[c.id].a, ...DATA[c.id].b].map(x => x.midi), W = 1000, H = 104, T = 8, B = 24, lo = Math.min(...all) - 1, hi = Math.max(...all) + 1;
  const x = t => 4 + t / 16 * (W - 8), y = m => T + (hi - m) / (hi - lo) * (H - T - B); let s = "";
  for (let k = 0; k < 4; k++) s += `<line x1="${x(k * 4)}" x2="${x(k * 4)}" y1="${T}" y2="${H - B + 4}" stroke="var(--line)"/>`;
  let ult = -99; n.forEach((q, i) => { if (q.b >= 16) return; const w = Math.max(5, Math.min(x(q.b + q.d), W - 4) - x(q.b) - 2); s += `<rect class="mn v${v}${q.forma ? " run" : ""}" data-i="${i}" x="${x(q.b) + 1}" y="${y(q.midi) - 4}" width="${w}" height="8" rx="2"/>`; if (x(q.b) - ult >= 21) { s += `<text x="${x(q.b) + 1}" y="${H - 5}" font-size="13" fill="var(--ink)">${q.sil}</text>`; ult = x(q.b) } });
  return `<div class="roll"><svg viewBox="0 0 ${W} ${H}" role="img" aria-label="Caso ${c.id}, lado ${v.toUpperCase()}: primeros cuatro compases y sus sílabas"><text x="2" y="12" font-size="13" fill="var(--muted)">${v.toUpperCase()}</text>${s}<line class="ph" data-v="${v}" x1="-9" x2="-9" y1="${T}" y2="${H - B}"/></svg></div>`;
}
$("groups").innerHTML = GROUPS.map(g => `<section><div class="group-head"><h2>${g.t}</h2><p class="read">${g.q}</p></div><div class="cases">${g.cs.map(c => {
  const r = saved[c.id] || {}, D = DATA[c.id];
  return `<article class="case" id="case-${c.id}"><div class="chead"><span class="cid">${c.id}</span><h3 class="ctitle">${c.t}</h3></div><p class="cwhat">${c.w}</p>
  <div class="cfacts"><span>Voz: <b>${c.v}</b></span><span>Acordes: <b>${ACORDES[c.modo]}</b></span><span>Notas por compás: <b>A ${(D.a.length / 8).toFixed(1).replace(".", ",")} · B ${(D.b.length / 8).toFixed(1).replace(".", ",")}</b></span></div>
  ${roll(c, "a")}${roll(c, "b")}<div class="crow"><button type="button" class="btn pl" data-c="${c.id}" data-v="a" aria-pressed="false">▶ A · ${c.ta}</button><button type="button" class="btn pl on" data-c="${c.id}" data-v="b" aria-pressed="false">▶ B · ${c.tb}</button>
  <span class="rate" role="group" aria-label="Nota del caso ${c.id}">${[["ok", "✓"], ["meh", "~"], ["no", "✗"]].map(([k, t]) => `<button type="button" class="btn" data-c="${c.id}" data-r="${k}" aria-pressed="${r.r === k}" aria-label="${{ ok: "Bien", meh: "Regular", no: "No" }[k]}">${t}</button>`).join("")}</span></div>
  <input class="nota" id="nota-${c.id}" data-c="${c.id}" aria-label="Comentario del caso ${c.id}" placeholder="Comentario (opcional)" value="${esc(r.n || "")}"></article>`; }).join("")}</div></section>`).join("");
const SIG = { ok: "✓", meh: "~", no: "✗" };
function results() {
  const L = CASES.filter(c => saved[c.id] && (saved[c.id].r || saved[c.id].n)).map(c => `${c.id} ${SIG[saved[c.id].r] || "·"} ${c.t}${saved[c.id].n ? " — " + saved[c.id].n : ""}`);
  $("count").textContent = `${CASES.filter(c => (saved[c.id] || {}).r).length} de ${CASES.length} con nota`; if (saved.fin) L.push("General: " + saved.fin);
  return $("result").textContent = L.length ? "SCAT-1-PRUEBAS\n" + L.join("\n") : "Aún sin notas.";
}
$("fin").value = saved.fin || "";
document.addEventListener("input", e => { const c = e.target.dataset && e.target.dataset.c; if (e.target.id === "fin") saved.fin = e.target.value; else if (c) (saved[c] = saved[c] || {}).n = e.target.value; else return; save(); results() });
$("copy").onclick = async () => { try { await navigator.clipboard.writeText(results()); $("copied").textContent = "Copiado" } catch (e) { const r = document.createRange(); r.selectNodeContents($("result")); getSelection().removeAllRanges(); getSelection().addRange(r); $("copied").textContent = "Texto seleccionado: cópialo con Ctrl+C" } };
// ---------------- la voz de Ziggy, en un worker
const W = new Worker(URL.createObjectURL(new Blob([$("motor").textContent + "\nonmessage=e=>{const{k,ns,V}=e.data,r=MC.cantarV2(ns,V,{seed:1}).audio;MC.normalizar(r,.1);postMessage({k,r},[r.buffer])};"], { type: "text/javascript" })));
const CACHE = {}, ESPERA = {}; W.onmessage = e => { CACHE[e.data.k] = e.data.r; (ESPERA[e.data.k] || []).forEach(f => f(e.data.r)); delete ESPERA[e.data.k] };
W.onerror = () => { $("now").textContent = "La voz no pudo arrancar en este navegador" };
function voz(id, v, bpm) { const k = id + v + bpm; if (CACHE[k]) return Promise.resolve(CACHE[k]);
  return new Promise(f => { if (ESPERA[k]) return ESPERA[k].push(f); ESPERA[k] = [f]; const c = CASES.find(x => x.id === id), q = 60 / bpm; W.postMessage({ k, V: { ...VOCES[c.v], dic: c[v].dic }, ns: DATA[id][v].map(n => ({ start: LEAD + n.b * q, end: LEAD + (n.b + n.d) * q - .001, note: n.midi, vel: n.v, sil: n.sil })) }) }) }
// ---------------- sonido
let ac, cur = null, turno = 0; const hz = m => 440 * 2 ** ((m - 69) / 12);
function stop() { turno++; document.querySelectorAll(".pl").forEach(b => b.setAttribute("aria-pressed", "false")); document.querySelectorAll(".case.playing").forEach(e => e.classList.remove("playing")); document.querySelectorAll(".lit").forEach(e => e.classList.remove("lit")); document.querySelectorAll(".ph").forEach(e => { e.setAttribute("x1", -9); e.setAttribute("x2", -9) }); $("now").textContent = "Nada sonando";
  if (!cur) return; const k = cur; cur = null; clearInterval(k.iv); cancelAnimationFrame(k.raf); k.bus.gain.cancelScheduledValues(0); k.bus.gain.setTargetAtTime(0, ac.currentTime, .008); setTimeout(() => k.bus.disconnect(), 120) }
function tone(bus, type, f, t, d, g, cut, att = .01) { const o = ac.createOscillator(), a = ac.createGain(), l = ac.createBiquadFilter(); o.type = type; o.frequency.value = f; l.type = "lowpass"; l.frequency.value = cut; a.gain.setValueAtTime(0, t); a.gain.linearRampToValueAtTime(g, t + att); a.gain.setValueAtTime(g * .8, Math.max(t + att, t + d - .04)); a.gain.linearRampToValueAtTime(0, t + d + .03); o.connect(l).connect(a).connect(bus); o.start(t); o.stop(t + d + .06) }
let nb; function hit(bus, t, d, g, hp) { if (!nb) { nb = ac.createBuffer(1, ac.sampleRate, ac.sampleRate); const x = nb.getChannelData(0); for (let i = 0; i < x.length; i++) x[i] = Math.random() * 2 - 1 } const s = ac.createBufferSource(), a = ac.createGain(), f = ac.createBiquadFilter(); s.buffer = nb; f.type = "highpass"; f.frequency.value = hp; a.gain.setValueAtTime(g, t); a.gain.exponentialRampToValueAtTime(.0008, t + d); s.connect(f).connect(a).connect(bus); s.start(t); s.stop(t + d) }
function band(bus, c, t, q, b) { const P = PROG[c.modo], [r, vs] = P[b % 4], sig = P[(b + 1) % 4][0], ba = m => { while (m > 9) m -= 12; return m + 36 }, ter = c.modo === "menor" && r !== 7 ? 3 : r === 2 || r === 9 ? 3 : 4;
  if ($("mBass").checked) [r, r + ter, r + (c.modo === "menor" && r === 2 ? 6 : 7), sig + 1].forEach((m, k) => tone(bus, "triangle", hz(ba(m)), t + k * q, .9 * q, .3, 700));
  if ($("mChords").checked) [[0, .5], [1 + 2 / 3, .4]].forEach(([s, l]) => vs.forEach(m => tone(bus, "triangle", hz(m + 60), t + s * q, l * q, .05, 1600, .008)));
  if ($("mDrums").checked) for (let k = 0; k < 4; k++) { hit(bus, t + k * q, .07, .06, 7500); if (k % 2) { hit(bus, t + (k + 2 / 3) * q, .05, .04, 7500); hit(bus, t + k * q, .04, .07, 5000) } } }
async function play(id, v, btn) {
  ac = ac || new (window.AudioContext || window.webkitAudioContext)(); ac.resume(); stop(); const yo = turno, c = CASES.find(x => x.id === id), el = $("case-" + id), bpm = +$("bpm").value;
  btn.setAttribute("aria-pressed", "true"); el.classList.add("playing"); $("now").textContent = `Ziggy ensaya ${id} · ${v.toUpperCase()}…`;
  const audio = await voz(id, v, bpm); if (yo !== turno) return; $("now").innerHTML = `Suena <b>${id} · ${v.toUpperCase()}</b>`;
  voz(id, v === "a" ? "b" : "a", bpm);   // el otro lado, por adelantado
  const bus = ac.createGain(), mel = ac.createGain(), k = cur = { bus, re: () => play(id, v, btn) }; bus.gain.value = .8; bus.connect(ac.destination); mel.gain.value = 1.7; mel.connect(bus);
  const buf = ac.createBuffer(1, audio.length, 48000); buf.copyToChannel(audio, 0); const q = 60 / bpm, t0 = ac.currentTime + .25; let bar = 0;
  const fill = () => { while (t0 + bar * 4 * q < ac.currentTime + .7) { const t = t0 + bar * 4 * q; band(bus, c, t, q, bar % 8); if ($("mVoz").checked && bar % 8 === 0) { const s = ac.createBufferSource(); s.buffer = buf; s.connect(mel); s.start(Math.max(ac.currentTime, t - LEAD)) } bar++ } };
  fill(); k.iv = setInterval(fill, 100); const ns = DATA[id][v], rs = [...el.querySelectorAll(".mn.v" + v)], ph = el.querySelector(`.ph[data-v="${v}"]`);
  const draw = () => { if (cur !== k) return; const p = Math.max(0, (ac.currentTime - t0) / q) % LEN, x = p < 16 ? 4 + p / 16 * 992 : -9; ph.setAttribute("x1", x); ph.setAttribute("x2", x); rs.forEach(r => { const n = ns[+r.dataset.i]; r.classList.toggle("lit", p >= n.b && p < n.b + n.d) }); k.raf = requestAnimationFrame(draw) }; draw();
}
document.addEventListener("click", e => { const b = e.target.closest("button"); if (!b) return; const on = b.getAttribute("aria-pressed") === "true";
  if (b.classList.contains("pl")) on ? stop() : play(b.dataset.c, b.dataset.v, b);
  else if (b.dataset.r) { const r = saved[b.dataset.c] = saved[b.dataset.c] || {}; r.r = on ? null : b.dataset.r; b.parentNode.querySelectorAll("button").forEach(x => x.setAttribute("aria-pressed", String(x.dataset.r === r.r))); save(); results() } });
$("stop").onclick = stop; ["bpm", "mBass", "mChords", "mDrums", "mVoz"].forEach(i => $(i).onchange = () => cur && cur.re()); results();
