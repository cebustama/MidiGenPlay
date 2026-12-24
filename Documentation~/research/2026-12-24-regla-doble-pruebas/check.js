// node check.js : registros, solapes, duraciones, diferencias A/B, reglas e intervalos entre las dos voces.
const fs=require("fs"),vm=require("vm"),path=require("path"),x={console};vm.createContext(x);
vm.runInContext([path.join(__dirname,"../2026-12-23-bajo-linea-pruebas/linea.js"),path.join(__dirname,"cases.js")].map(f=>fs.readFileSync(f,"utf8")).join("\n")+"\nthis.X={CASES,version,lenOf,pcOf}",x);
const {CASES,version,lenOf,pcOf}=x.X,N=["C","C#","D","Eb","E","F","F#","G","Ab","A","Bb","B"],nm=m=>N[m%12]+(Math.floor(m/12)-1),J=JSON.stringify;let bad=0;const mal=(...a)=>{bad++;console.log("<<<",...a)};
const IVN=["unis","2m","2M","3m","3M","4","trit","5","6m","6M","7m","7M"];
for(const c of CASES){const V=["a","b"].map(k=>version(c,c[k]));console.log(`\n${c.id} ${c.t}`);
 V.forEach((s,i)=>{const L=lenOf(s.ch);if(L!==32)mal("largo",L);console.log(" "+"AB"[i],s.mel.map(n=>nm(n.m)).join(" "));if(s.robo.length)console.log("   2:",s.robo.map(n=>nm(n.m)).join(" "));
  for(const P of [s.mel,s.robo])P.forEach((n,j)=>{if(P[j+1]&&n.t+n.d>P[j+1].t+1e-6)mal("solape",n.t);if(n.m<55||n.m>77)mal("fuera de registro",nm(n.m));if(!n.sil||!Number.isFinite(n.t+n.d+n.m))mal("nota rota",J(n))});
  if(s.robo.length){const h={};let T=0;for(let t=.05;t<L;t+=.25){const a=s.mel.find(n=>t>=n.t&&t<n.t+n.d),b=s.robo.find(n=>t>=n.t&&t<n.t+n.d);if(a&&b){const k=IVN[Math.abs(a.m-b.m)%12];h[k]=(h[k]||0)+1;T++}}console.log("   intervalos %:",Object.entries(h).map(([k,v])=>k+" "+Math.round(100*v/T)).join(", "))}
  s.mel.filter(n=>n.d>1.5).forEach(n=>{const h=s.ch.find(h=>n.t>=h.beat&&n.t<h.beat+h.dur);if(!h.iv.some(v=>pcOf(h.r+v)===pcOf(n.m)))mal("larga fuera del acorde",nm(n.m),n.t)})});
 if(J([V[0].ch,V[0].mel,V[0].robo,V[0].lejos])===J([V[1].ch,V[1].mel,V[1].robo,V[1].lejos]))mal("A = B")}
console.log("\n"+CASES.length,"casos,",bad,"avisos");process.exitCode=bad?1:0;
