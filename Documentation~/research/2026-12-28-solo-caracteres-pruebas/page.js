const BASE = "El aprobado", GROUPS = [
  { t: "Cinco maneras de ser solista", q: "A es siempre el solo que ya elegiste. B es otro personaje: cambian las notas y también el sinte.", cs: [
    { id: "A", c: "eolico", t: "Flotante", w: "Pocas notas y aire entre ellas. Entran despacio y el vibrato llega tarde. Idea: Shine On You Crazy Diamond.", o: [["eol-base", BASE], ["flotante", "Flotante"]] },
    { id: "B", c: "eolico", t: "Eco", w: "Notas cortas que se repiten solas, cada vez más flojas, solo cuando caben en el acorde. Idea: Any Colour You Like.", o: [["eol-base", BASE], ["eco", "Eco"]] },
    { id: "C", c: "dorico", t: "Funk", w: "Notas muy cortas y a contratiempo, con el filtro picado. Manda el ritmo. Idea: Chameleon.", o: [["dor-base", BASE], ["funk", "Funk"]] },
    { id: "D", c: "dorico", t: "Monstruo", w: "Grave y sucio: un riff que vuelve, y notas largas que suben hasta su afinación. Idea: Frankenstein.", o: [["dor-base", BASE], ["monstruo", "Monstruo"]] },
    { id: "E", c: "eolico", t: "Gesto", w: "Casi nada: notas muy largas que resbalan de una a otra y, a la mitad, un salto enorme. Idea: Lucky Man.", o: [["eol-base", BASE], ["gesto", "Gesto"]] } ] },
  { t: "Dos recursos para el aprobado", q: "Las mismas notas del solo que elegiste. Solo se añade una cosa.", cs: [
    { id: "F", c: "eolico", t: "¿Empujar las notas largas?", w: "Cada nota larga empieza un tono por debajo y sube, como al estirar una cuerda.", o: [["eol-base", "Sin empujar"], ["bend", "Empujadas"]] },
    { id: "G", c: "eolico", t: "¿Una segunda voz al final?", w: "En la segunda mitad entra otra voz, una tercera por debajo. Idea: Something About Us.", o: [["eol-base", "Una voz"], ["dos", "Dos voces"]] } ] } ];
const CASES = GROUPS.flatMap(g => g.cs), $ = i => document.getElementById(i), KEY = "solo-2-pruebas", LET = i => "ABCDE"[i];
const AC = { eolico: [[0, 3, 7], [8, 0, 3], [3, 7, 10], [10, 2, 5]], dorico: [[0, 3, 7], [5, 9, 0], [0, 3, 7], [5, 9, 0]] }, NOM = { eolico: ["Cm", "A♭", "E♭", "B♭"], dorico: ["Cm", "F", "Cm", "F"] };
let saved = {}; try { saved = JSON.parse(localStorage.getItem(KEY)) || {} } catch (e) {}
const save = () => { try { localStorage.setItem(KEY, JSON.stringify(saved)) } catch (e) {} };
const esc = s => String(s).replace(/[&<>"]/g, x => ({ "&": "&amp;", "<": "&lt;", ">": "&gt;", '"': "&quot;" }[x]));
// ---------------- dibujo de una versión: 8 compases, las notas del acorde como franjas
function roll(c, k) {
  const N = DATOS.notas[k], all = c.o.flatMap(o => DATOS.notas[o[0]].map(n => n[2])), lo = Math.min(...all) - 1, hi = Math.max(...all) + 1, H = 220, T = 26, B = 18;
  const x = t => 6 + t / 32 * 988, y = m => T + (hi - m) / (hi - lo) * (H - T - B), h = Math.max(4, Math.min(11, (H - T - B) / (hi - lo))); let s = "";
  for (let b = 0; b < 8; b++) { const a = AC[c.c][b % 4]; for (let m = lo; m <= hi; m++) if (a.includes(m % 12)) s += `<rect class="ac" x="${x(b * 4)}" y="${y(m) - h / 2}" width="${988 / 8}" height="${h}"/>`;
    s += `<text x="${x(b * 4) + 3}" y="16" font-size="14" fill="var(--ink)">${NOM[c.c][b % 4]}</text><text x="${x(b * 4) + 3}" y="${H - 4}" font-size="12" fill="var(--muted)">${b + 1}</text>`;
    for (let z = 0; z < 4; z++) s += `<line x1="${x(b * 4 + z)}" x2="${x(b * 4 + z)}" y1="${T}" y2="${H - B}" stroke="var(--line)" stroke-width="${z ? .6 : 1.6}"/>` }
  s += N.map((n, i) => `<rect class="mn${AC[c.c][Math.floor(n[0] / 4 + 1e-9) % 4].includes(n[2] % 12) ? "" : " x"}" data-i="${i}" x="${x(n[0]) + 1}" y="${y(n[2]) - h / 2}" width="${Math.max(3, n[1] / 32 * 988 - 2)}" height="${h}" rx="2"/>`).join("");
  return `<svg viewBox="0 0 1000 ${H}" role="img" aria-label="Notas del caso ${c.id}, ${esc(c.o.find(o => o[0] === k)[1])}">${s}<line class="ph" x1="-9" x2="-9" y1="${T}" y2="${H - B}"/></svg>`;
}
$("groups").innerHTML = GROUPS.map(g => `<section><div class="group-head"><h2>${g.t}</h2><p class="read">${g.q}</p></div><div class="cases">${g.cs.map(c => { const r = saved[c.id] || {}, bt = (v, t, l) => `<button type="button" class="btn el" data-c="${c.id}" data-e="${v}" aria-pressed="${r.r === v}" aria-label="Caso ${c.id}: ${l}">${t}</button>`;
  return `<article class="case" id="case-${c.id}"><div class="chead"><span class="cid">${c.id}</span><h3 class="ctitle">${c.t}</h3></div><p class="cwhat">${c.w}</p><div class="roll" id="roll-${c.id}">${roll(c, c.o[0][0])}</div>
  <div class="crow">${c.o.map((o, i) => `<button type="button" class="btn pl" data-c="${c.id}" data-k="${o[0]}" aria-pressed="false">▶ ${LET(i)} · ${o[1]}</button>`).join("")}</div>
  <div class="elige" role="group" aria-label="Elección del caso ${c.id}"><span>Me quedo con:</span>${c.o.map((o, i) => bt(LET(i), LET(i), "me quedo con " + o[1])).join("")}${bt("las dos", "las dos", "me gustan las dos")}${bt("ninguno", "ninguna", "ninguna")}</div>
  <input class="nota" id="nota-${c.id}" data-c="${c.id}" aria-label="Comentario del caso ${c.id}" placeholder="Comentario (opcional)" value="${esc(r.n || "")}"></article>`; }).join("")}</div></section>`).join("");
// ---------------- resultados
function results() {
  const L = CASES.filter(c => saved[c.id] && (saved[c.id].r || saved[c.id].n)).map(c => { const r = saved[c.id], o = c.o["ABCDE".indexOf(r.r)]; return `${c.id} ${c.t} → ${r.r === "ninguno" ? "ninguna" : r.r === "las dos" ? "las dos" : o ? r.r + " · " + o[1] : "sin elegir"}${r.n ? " — " + r.n : ""}` });
  $("count").textContent = `${CASES.filter(c => (saved[c.id] || {}).r).length} de ${CASES.length} elegidos`;
  if (saved.fin) L.push("General: " + saved.fin);
  return $("result").textContent = L.length ? "SOLO-2-PRUEBAS\n" + L.join("\n") : "Aún sin notas.";
}
$("fin").value = saved.fin || "";
document.addEventListener("input", e => { const c = e.target.dataset && e.target.dataset.c; if (e.target.id === "fin") saved.fin = e.target.value; else if (c) (saved[c] = saved[c] || {}).n = e.target.value; else return; save(); results() });
$("copy").onclick = async () => { try { await navigator.clipboard.writeText(results()); $("copied").textContent = "Copiado" } catch (e) { const r = document.createRange(); r.selectNodeContents($("result")); getSelection().removeAllRanges(); getSelection().addRange(r); $("copied").textContent = "Texto seleccionado: cópialo con Ctrl+C" } };
// ---------------- sonido: solo y banda en bucle; al cambiar de versión sigue por el mismo sitio
let ac, cur = null, turno = 0; const BUF = {};
const carga = k => BUF[k] = BUF[k] || ac.decodeAudioData(Uint8Array.from(atob(AUDIO[k]), x => x.charCodeAt(0)).buffer);
const pos = k => (((ac.currentTime - k.t0) % k.dur) + k.dur) % k.dur;
function stop() { turno++; if (cur) { const k = cur; cur = null; cancelAnimationFrame(k.raf); k.out.gain.setTargetAtTime(0, ac.currentTime, .01); k.ss.forEach(s => s.stop(ac.currentTime + .08)) }
  document.querySelectorAll(".pl").forEach(b => b.setAttribute("aria-pressed", "false")); document.querySelectorAll(".lit").forEach(e => e.classList.remove("lit")); document.querySelectorAll(".ph").forEach(e => { e.setAttribute("x1", -9); e.setAttribute("x2", -9) }); $("now").textContent = "Nada sonando" }
async function play(id, k, btn) {
  const c = CASES.find(z => z.id === id), i = c.o.findIndex(o => o[0] === k); ac = ac || new (window.AudioContext || window.webkitAudioContext)(); ac.resume();
  const de = cur && cur.id === id ? cur : null; if (!de) stop(); const yo = ++turno; $("now").textContent = "Cargando…"; let bs;
  try { bs = await Promise.all([carga(k), carga("banda-" + c.c)]) } catch (e) { $("now").textContent = "Este navegador no pudo leer el sonido"; return }
  if (yo !== turno) return; const off = de && cur === de ? pos(de) + .05 : 0; stop();
  const dur = DATOS.dur[k], t = ac.currentTime + .05, out = ac.createGain(), gb = ac.createGain(); out.gain.value = .55; gb.gain.value = $("mBanda").checked ? 1 : 0; gb.connect(out); out.connect(ac.destination);
  const ss = bs.map((b, j) => { const s = ac.createBufferSource(); s.buffer = b; s.loop = true; s.loopStart = DATOS.pad; s.loopEnd = DATOS.pad + dur; s.connect(j ? gb : out); s.start(t, DATOS.pad + off % dur); return s });
  const me = cur = { id, out, gb, ss, dur, t0: t - off }; btn.setAttribute("aria-pressed", "true"); $("now").textContent = `Suena ${id} · ${LET(i)}, ${c.o[i][1]}`;
  $("roll-" + id).innerHTML = roll(c, k); const rs = [...$("roll-" + id).querySelectorAll(".mn")], ph = $("roll-" + id).querySelector(".ph"), N = DATOS.notas[k];
  const draw = () => { if (cur !== me) return; const z = pos(me) / dur * 32, x = 6 + z / 32 * 988; ph.setAttribute("x1", x); ph.setAttribute("x2", x); rs.forEach((r, j) => r.classList.toggle("lit", z >= N[j][0] && z < N[j][0] + N[j][1])); me.raf = requestAnimationFrame(draw) }; draw();
}
document.addEventListener("click", e => {
  const b = e.target.closest("button"); if (!b) return; const on = b.getAttribute("aria-pressed") === "true";
  if (b.dataset.k) on ? stop() : play(b.dataset.c, b.dataset.k, b);
  else if (b.dataset.e) { const r = saved[b.dataset.c] = saved[b.dataset.c] || {}; r.r = on ? null : b.dataset.e; b.parentNode.querySelectorAll("button").forEach(x => x.setAttribute("aria-pressed", String(x.dataset.e === r.r))); save(); results() }
});
$("stop").onclick = stop; $("mBanda").onchange = () => { if (cur) cur.gb.gain.setTargetAtTime($("mBanda").checked ? 1 : 0, ac.currentTime, .02) };
results();
