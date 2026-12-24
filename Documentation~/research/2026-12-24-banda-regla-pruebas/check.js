// node check.js : registros, solapes, largos, diferencias A/B, choques entre músicos y el encuentro del último caso.
const fs=require("fs"),vm=require("vm"),path=require("path"),x={console};vm.createContext(x);
vm.runInContext([path.join(__dirname,"../2026-12-23-bajo-linea-pruebas/linea.js"),path.join(__dirname,"cases.js")].map(f=>fs.readFileSync(f,"utf8")).join("\n")+"\nthis.X={CASES,version,lenOf,pcOf}",x);
const {CASES,version,lenOf,pcOf}=x.X,N=["C","C#","D","Eb","E","F","F#","G","Ab","A","Bb","B"],nm=m=>N[m%12]+(Math.floor(m/12)-1),J=JSON.stringify;let bad=0;const mal=(...a)=>{bad++;console.log("<<<",...a)};
const IVN=["unis","2m","2M","3m","3M","4","trit","5","6m","6M","7m","7M"],cruza=(P,Q,L)=>{const h={};let T=0;for(let t=.05;t<L;t+=.125){const a=P.find(n=>t>=n.t&&t<n.t+n.d),b=Q.find(n=>t>=n.t&&t<n.t+n.d);if(a&&b){const k=IVN[Math.abs(a.m-b.m)%12];h[k]=(h[k]||0)+1;T++}}return Object.entries(h).sort((a,b)=>b[1]-a[1]).map(([k,v])=>k+" "+Math.round(100*v/T)).join(", ")};
for(const c of CASES){const V=["a","b"].map(k=>version(c,c[k]));console.log(`\n${c.id} ${c.t}`);
 V.forEach((s,i)=>{const L=lenOf(s.ch);if(L!==32)mal("largo",L);console.log(" "+"AB"[i],s.mel.length,"voz",s.bajo.length,"bajo",s.sibi.length,"sibi",s.dr.length,"golpes");
  for(const [q,P,lo,hi] of [["voz",s.mel,55,77],["bajo",s.bajo,28,50],["sibi",s.sibi,57,86]])P.forEach((n,j)=>{if(P[j+1]&&n.t+n.d>P[j+1].t+1e-6)mal(q,"solape",n.t);if(n.m<lo||n.m>hi)mal(q,"fuera de registro",nm(n.m));if(!Number.isFinite(n.t+n.d+n.m)||n.d<.05)mal(q,"nota rota",J(n))});
  s.dr.forEach(n=>{if(!(n.t>=0&&n.t<L)||!"kshc".includes(n.z))mal("golpe",J(n))});
  let calla=0;s.mel.forEach((n,j)=>{const f=s.mel[j+1]?s.mel[j+1].t:L;calla=Math.max(calla,f-n.t-n.d)});if(calla<1)mal("la voz no respira",calla);
  if(s.sibi.length)console.log("   voz y Sibi %:",cruza(s.mel,s.sibi,L));if(c[i?"b":"a"].bj)console.log("   voz y Conito %:",cruza(s.mel,s.bajo,L));});
 if(J([V[0].mel,V[0].bajo,V[0].sibi,V[0].dr])===J([V[1].mel,V[1].bajo,V[1].sibi,V[1].dr]))mal("A = B")}
const g=CASES.find(c=>c.t==="El encuentro");for(const k of "ab"){const s=version(g,g[k]),en=(P,t)=>P.some(n=>Math.abs(n.t-t)<1e-6),T=[];for(let i=0;i<128;i++){const t=i/4;if(en(s.mel,t)&&en(s.bajo,t)&&en(s.sibi,t))T.push(t)}console.log("encuentros",k,T.join(" "));if(k==="b"&&!T.includes(28))mal("no caen juntos en 28")}
console.log("\n"+CASES.length,"casos,",bad,"avisos");process.exitCode=bad?1:0;
