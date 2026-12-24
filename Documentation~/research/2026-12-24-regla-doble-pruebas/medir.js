// node medir.js <velocidad 1|2|3|4> <todas|una> ['{"scoop":0}'] : ¿llega Ziggy a cada nota? Mide la afinación en una ventana del 30 % de cada nota que empieza en C (la voz sale hacia la siguiente 60 ms antes: medir el final engaña), con el motor de la página.
const fs=require("fs"),vm=require("vm"),path=require("path"),M=["voz","canto"].map(k=>fs.readFileSync(path.join(__dirname,"../2026-12-23-scat-pruebas/build/motor-"+k+".js"),"utf8")).join("\n"),w={console};w.self=w.globalThis=w;vm.createContext(w);vm.runInContext(M+"\nthis.MC=MC",w);
const src=fs.readFileSync(path.join(__dirname,"../2026-12-23-scat-pruebas/voces.js"),"utf8"),m={exports:{}};new Function("module",src)(m);
const vel=+process.argv[2],modo=process.argv[3]||"todas",q=60/105/vel,MAY=[0,2,4,5,7,9,11],RIT=[.75,.75,1,.75,.75],SIL=["da","di","du","ba","wi"];
for(const salto of [2,3]){let t=.15;const ns=Array.from({length:30},(_,i)=>{const d=RIT[i%5]*q,n={start:t,end:t+d*.9,note:58+MAY[(i*salto)%7],vel:100,sil:modo==="una"&&i%2?SIL[(i-1)%5].slice(-1):SIL[i%5]};t+=d;return n});
 const r=w.MC.cantarV2(ns,{...m.exports.VOCES.clara,dic:.6,...JSON.parse(process.argv[4]||"{}")},{seed:1}).audio,SR=48000;const C=+(process.argv[5]||.35);let ok=0,err=[];
 for(const n of ns){const a=Math.round((n.start+(n.end-n.start)*C)*SR),L=Math.round((n.end-n.start)*.3*SR),f=440*2**((n.note-69)/12);let best=-9,bc=0;
  for(let c=-500;c<=500;c+=20){const lag=SR/(f*2**(c/1200)),k=Math.floor(lag),u=lag-k;let s=0,x=0,y=0;for(let i=0;i<L;i+=2){const p=r[a+i],z=r[a+i+k]*(1-u)+r[a+i+k+1]*u;s+=p*z;x+=p*p;y+=z*z}const e=s/Math.sqrt(x*y+1e-12);if(e>best){best=e;bc=c}}
  err.push(Math.abs(bc));if(Math.abs(bc)<=50)ok++}
 err.sort((a,b)=>a-b);console.log(`C=${C} ${process.argv[4]||""} x${vel} ${modo} salto ${salto===2?"3.ª":"4.ª"}: nota media ${(q*.8*900|0)} ms, a tono ${ok}/30, error mediano ${err[15]} cents, peor ${err[29]}`)}
