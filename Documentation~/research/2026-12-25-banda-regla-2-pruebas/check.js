// node check.js : registros, solapes, largos, diferencias A/B e intervalos entre músicos.
const fs=require("fs"),vm=require("vm"),path=require("path"),x={console};vm.createContext(x);
vm.runInContext([path.join(__dirname,"../2026-12-23-bajo-linea-pruebas/linea.js"),path.join(__dirname,"cases.js")].map(f=>fs.readFileSync(f,"utf8")).join("\n")+"\nthis.X={CASES,version,lenOf}",x);
const {CASES,version,lenOf}=x.X,J=JSON.stringify;let bad=0;const mal=(...a)=>{bad++;console.log("<<<",...a)};
const IVN=["unis","2m","2M","3m","3M","4","trit","5","6m","6M","7m","7M"],cruza=(P,Q,L)=>{const h={};let T=0;for(let t=.05;t<L;t+=.125){const a=P.find(n=>t>=n.t&&t<n.t+n.d),b=Q.find(n=>t>=n.t&&t<n.t+n.d);if(a&&b){const k=IVN[Math.abs(a.m-b.m)%12];h[k]=(h[k]||0)+1;T++}}return Object.entries(h).sort((a,b)=>b[1]-a[1]).map(([k,v])=>k+" "+Math.round(100*v/T)).join(", ")};
const K=["mel","robo","bajo","sibi","piso","dr"];
for(const c of CASES){const V=["a","b"].map(k=>version(c,c[k]));console.log(`\n${c.id} ${c.t}`);
 V.forEach((s,i)=>{const L=lenOf(s.ch);if(L!==32)mal("largo",L);console.log(" "+"AB"[i],K.map(k=>k+" "+s[k].length).join(", "));
  for(const [q,lo,hi] of [["mel",55,77],["robo",55,77],["bajo",28,50],["piso",28,43],["sibi",57,86]])s[q].forEach((n,j,P)=>{if(P[j+1]&&n.t+n.d>P[j+1].t+1e-6)mal(q,"solape",n.t);if(n.m<lo||n.m>hi)mal(q,"fuera de registro",n.m);if(!Number.isFinite(n.t+n.d+n.m)||n.d<.05||n.t+n.d>L+1e-6)mal(q,"nota rota",J(n))});
  if(s.robo.length)console.log("   dos voces %:",cruza(s.mel,s.robo,L));if(s.sibi.length)console.log("   voz y espejo %:",cruza(s.mel,s.sibi,L));if(s.piso.length)console.log("   Conito y suelo %:",cruza(s.bajo,s.piso,L))});
 if(J(K.map(k=>V[0][k]))===J(K.map(k=>V[1][k])))mal("A = B")}
console.log("\n"+CASES.length,"casos,",bad,"avisos");process.exitCode=bad?1:0;
