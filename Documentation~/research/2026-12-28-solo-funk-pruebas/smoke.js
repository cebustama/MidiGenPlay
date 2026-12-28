// node smoke.js : abre index.html en Chrome sin ventana, toca todas las versiones y mide que suena y que la vuelta del bucle no hace clic.
const { spawn } = require("child_process"), os = require("os"), path = require("path"), P = 9335;
const ch = spawn("C:/Program Files/Google/Chrome/Application/chrome.exe", ["--headless=new", "--user-data-dir=" + path.join(os.tmpdir(), "solo3b-smoke"), "--remote-debugging-port=" + P, "--autoplay-policy=no-user-gesture-required", "--mute-audio", "--window-size=390,844", "file:///" + path.join(__dirname, "index.html").replace(/\\/g, "/")]);
const w = t => new Promise(r => setTimeout(r, t)); setTimeout(() => { console.error("tiempo agotado"); ch.kill(); process.exit(1) }, 45000).unref();
const PRUEBA = `(async()=>{const L=[],w=t=>new Promise(r=>setTimeout(r,t));let an;const c0=AudioNode.prototype.connect;AudioNode.prototype.connect=function(d,...a){if(d instanceof AudioDestinationNode){an=d.context.createAnalyser();an.fftSize=8192;c0.call(this,an)}return c0.call(this,d,...a)};
for(const b of document.querySelectorAll(".pl")){b.click();for(let i=0;i<80&&b.getAttribute("aria-pressed")!=="true";i++)await w(25);let m=0;const x=new Float32Array(8192);for(let i=0;i<8;i++){await w(100);an.getFloatTimeDomainData(x);m=Math.max(m,...x.map(Math.abs))}
const ph=+b.closest("article").querySelector(".ph").getAttribute("x1");L.push([b.dataset.c,b.dataset.k,"pico "+m.toFixed(2),"cursor "+Math.round(ph),m>.03&&m<1&&ph>0?"ok":"MAL"].join(" "))}
document.getElementById("stop").click();document.querySelectorAll(".el")[1].click();L.push(document.getElementById("result").textContent,"ancho "+document.documentElement.scrollWidth+" de "+innerWidth);
const ac=new OfflineAudioContext(1,44100,44100);for(const k in AUDIO_){const b=await ac.decodeAudioData(Uint8Array.from(atob(AUDIO_[k]),x=>x.charCodeAt(0)).buffer),x=b.getChannelData(0),a=Math.round(.25*b.sampleRate),n=Math.round(D_.dur[k]*b.sampleRate);let d=0,e=0;for(let i=-2000;i<2000;i++){d+=(x[a+i]-x[a+n+i])**2;e+=x[a+i]**2}L.push("bucle "+k+": diferencia "+Math.round(100*Math.sqrt(d/(e+1e-9)))+" %, dura "+b.duration.toFixed(2))}
return L.join("\\n")})()`;
(async () => {
  let t; for (let i = 0; i < 40 && !t; i++) { await w(250); try { t = (await (await fetch(`http://127.0.0.1:${P}/json`)).json()).find(x => x.type === "page") } catch (e) {} }
  const ws = new WebSocket(t.webSocketDebuggerUrl); await new Promise(r => ws.onopen = r); await w(1500);
  const js = require("fs").readFileSync(path.join(__dirname, "index.html"), "utf8"), m = js.match(/const DATOS=(.*?),AUDIO=(\{.*?\});\n/);
  ws.send(JSON.stringify({ id: 1, method: "Runtime.evaluate", params: { expression: `const D_=${m[1]},AUDIO_=${m[2]};` + PRUEBA, awaitPromise: true, returnByValue: true } }));
  ws.onmessage = e => { const r = JSON.parse(e.data); if (r.id !== 1) return; const v = r.result.result.value || JSON.stringify(r.result).slice(0, 600); console.log(v); ch.kill(); process.exit(/MAL|exception/.test(v) ? 1 : 0) };
})();
