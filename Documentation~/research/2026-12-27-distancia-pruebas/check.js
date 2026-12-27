// node check.js : vuelca acordes, bajo y melodía, y comprueba duraciones, registro y que A y B solo difieran donde toca.
const fs=require("fs"),vm=require("vm"),path=require("path"),x={console};vm.createContext(x);
vm.runInContext([path.join(__dirname,"../2026-12-23-bajo-linea-pruebas/linea.js"),path.join(__dirname,"cases.js")].map(f=>fs.readFileSync(f,"utf8")).join("\n")+"\nthis.X={CASES,version,lenOf,pcOf}",x);
const {CASES,version,lenOf,pcOf}=x.X,N=["C","C#","D","Eb","E","F","F#","G","Ab","A","Bb","B"],nm=m=>N[m%12]+(Math.floor(m/12)-1);let bad=0;const mal=(...a)=>{bad++;console.log("<<<",...a)};
for(const c of CASES){const V=["a","b"].map(k=>version(c,c[k]));console.log(`\n${c.id} ${c.t} (${N[c.k]})`);
 V.forEach((s,i)=>{const L=lenOf(s.ch);console.log("  "+"AB"[i],L,"|",s.ch.map(h=>N[h.r]+h.q).join(" "));console.log("     bajo",s.bajo.map(n=>nm(n.m)).join(" "));if(s.mel.length)console.log("     mel ",s.mel.map(n=>nm(n.m)).join(" "));
  if(c[["a","b"][i]].mel&&Math.abs(s.fin-L)>1e-6)mal("melodía",s.fin,"acordes",L);
  for(const P of [s.mel,s.bajo])P.forEach((n,j)=>{if(P[j+1]&&n.t+n.d>P[j+1].t+1e-6)mal("solape",n.t)});
  s.bajo.forEach(n=>{if(n.m<28||n.m>55)mal("bajo fuera",nm(n.m))});s.mel.forEach(n=>{if(n.m<67||n.m>86)mal("voz fuera",nm(n.m));if(n.d>.9){const h=s.ch.find(h=>n.t>=h.beat&&n.t<h.beat+h.dur);if(n.d>1.5&&!h.iv.some(v=>pcOf(h.r+v)===pcOf(n.m)))mal("larga fuera del acorde",nm(n.m),n.t)}})});
 const f=s=>JSON.stringify([s.ch,s.mel,s.bajo]);if(f(V[0])===f(V[1]))mal("A = B");if(lenOf(V[0].ch)!==lenOf(V[1].ch))mal("largos distintos");
 const h=V[0].ch.length/2,dif=V[0].ch.map((z,i)=>z.r!==V[1].ch[i].r||z.q!==V[1].ch[i].q?i-h+1:0).filter(Boolean);console.log("  cambian:",dif.join(" ")||"solo la melodía");if(dif.join()!==c.P.join())mal("cambian otros",dif);
 const mitad=s=>JSON.stringify([s.ch.map(h=>[h.r,h.q,h.beat]).filter(h=>h[2]<lenOf(s.ch)/2),s.mel.filter(n=>n.t<lenOf(s.ch)/2)]);if(mitad(V[0])!==mitad(V[1]))mal("la primera mitad debería ser igual")}
const E=version(CASES[4],CASES[4].b),F=version(CASES[5],CASES[5].b);if(JSON.stringify(E.ch)!==JSON.stringify(F.ch))mal("E y F deberían tener los mismos acordes");
const G=version(CASES[6],CASES[6].b),H=version(CASES[7],CASES[7].b),R=version(CASES[6],CASES[6].a);if(G.mel.map(n=>n.d+"@"+n.t).join()!==R.mel.map(n=>n.d+"@"+n.t).join())mal("G cambia el ritmo");if(H.mel.map(n=>n.m).join()!==R.mel.map(n=>n.m).join())mal("H cambia las notas");
console.log("\n"+CASES.length,"casos,",bad,"avisos");process.exitCode=bad?1:0;
