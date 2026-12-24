// node check.js : reflejos contra la tabla del plan, doble reflejo = original, registros, duraciones y dónde difieren A y B.
const fs=require("fs"),vm=require("vm"),path=require("path"),x={console};vm.createContext(x);
vm.runInContext([path.join(__dirname,"../2026-12-23-bajo-linea-pruebas/linea.js"),path.join(__dirname,"cases.js")].map(f=>fs.readFileSync(f,"utf8")).join("\n")+"\nthis.X={CASES,version,lenOf,pcOf,espCh,espDr,espejo,melodia,cancion,mel,FUNK,POP}",x);
const X=x.X,{CASES,version,lenOf,pcOf}=X,N=["C","C#","D","Eb","E","F","F#","G","Ab","A","Bb","B"],nm=m=>N[m%12]+(Math.floor(m/12)-1);let bad=0;const mal=(...a)=>{bad++;console.log("<<<",...a)},J=JSON.stringify;
const nom=L=>L.map(([r,q])=>N[r]+(q==="m"?"m":"")).join(" ");
for(const [k,e] of [[4,"Am C Em Dm"],[7,"Cm Eb Gm Fm"],[0,"Fm Ab Cm Bbm"]]){const g=nom(X.espCh(X.cancion,k));if(g!==e)mal("eje",k,g,"esperado",e);if(J(X.espCh(X.espCh(X.cancion,k),k))!==J(X.cancion))mal("doble reflejo acordes",k);
 const c={k:0},L=X.melodia(c,X.mel,0,72),D=X.espejo(c,X.espejo(c,L,k,72),k,72);if(J(D.map(n=>n.m))!==J(L.map(n=>n.m)))mal("doble reflejo melodía",k)}
if(J(X.espDr(X.FUNK,0).k)!=="[0,6,13]")mal("funk",J(X.espDr(X.FUNK,0)));if(J(X.espDr(X.POP,0))!==J(X.POP))mal("pop k=0 debería ser igual");if(J(X.espDr(X.POP,4).k)!=="[4,12]")mal("pop k=4");
for(const c of CASES){const V=["a","b"].map(k=>version(c,c[k]));console.log(`\n${c.id} ${c.t}`);
 V.forEach((s,i)=>{const L=lenOf(s.ch);console.log("  "+"AB"[i],L,"|",s.ch.slice(0,16).map(h=>N[h.r]+h.q).join(" "));if(s.mel.length)console.log("     mel ",s.mel.map(n=>nm(n.m)).join(" "));if(s.robo.length)console.log("     bajo",s.bajo.map(n=>nm(n.m)).join(" "));
  if(s.mel.length&&Math.abs(s.fin-L)>1e-6)mal("melodía",s.fin,"acordes",L);
  for(const P of [s.mel,s.bajo])P.forEach((n,j)=>{if(P[j+1]&&n.t+n.d>P[j+1].t+1e-6)mal("solape",n.t)});
  s.bajo.forEach(n=>{if(n.m<28||n.m>55)mal("bajo fuera",nm(n.m))});s.mel.forEach(n=>{if(n.m<64||n.m>88)mal("voz fuera",nm(n.m));if(!c.todo&&n.d>1.5){const h=s.ch.find(h=>n.t>=h.beat&&n.t<h.beat+h.dur);if(!h.iv.some(v=>pcOf(h.r+v)===pcOf(n.m)))mal("larga fuera del acorde",nm(n.m),n.t)}})});
 const f=s=>J([s.ch,s.mel,s.bajo,s.dr]);if(f(V[0])===f(V[1]))mal("A = B");if(lenOf(V[0].ch)!==lenOf(V[1].ch))mal("largos distintos");
 const mitad=s=>J([s.ch.map(h=>[h.r,h.q,h.beat]).filter(h=>h[2]<lenOf(s.ch)/2),s.mel.filter(n=>n.t<lenOf(s.ch)/2)]);if(!c.todo&&mitad(V[0])!==mitad(V[1]))mal("la primera mitad debería ser igual")}
console.log("\n"+CASES.length,"casos,",bad,"avisos");process.exitCode=bad?1:0;
