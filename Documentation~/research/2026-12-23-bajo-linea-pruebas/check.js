// node check.js : vuelca las notas del bajo de cada caso y comprueba lo que promete el texto.
const fs=require("fs"),vm=require("vm"),path=require("path"),x={console};vm.createContext(x);
vm.runInContext(["linea.js","cases.js"].map(f=>fs.readFileSync(path.join(__dirname,f),"utf8")).join("\n")+"\nthis.X={CASES,bajo,piano,lenOf,IV,pcOf,LO,HI}",x);
const {CASES,bajo,piano,lenOf,pcOf,LO,HI}=x.X,N=["C","Db","D","Eb","E","F","Gb","G","Ab","A","Bb","B"],nm=m=>N[m%12]+(Math.floor(m/12)-1);let bad=0;
for(const c of CASES){const S=["a","b"].map(k=>bajo(c,c[k]));console.log(`\n${c.id} ${c.t} (${N[c.k]})`);console.log("   ",S[0].ch.map(h=>N[h.r]+h.q+(h.added?"+":"")).join(" "));
 S.forEach((s,i)=>console.log("  "+"AB"[i],s.notes.map(n=>`${nm(n.m)}@${n.t}`).join(" ")));
 if(JSON.stringify(S[0].notes)===JSON.stringify(S[1].notes)){bad++;console.log("<<< A = B")}
 for(const s of S){const L=lenOf(s.ch);s.notes.forEach((n,i)=>{if(n.m<LO||n.m>HI+5||n.t+n.d>L||(s.notes[i+1]&&n.t+n.d>s.notes[i+1].t)){bad++;console.log("<<< nota",nm(n.m),n.t)}
  const h=s.ch.find(h=>n.t>=h.beat&&n.t<h.beat+h.dur);if(n.d>1&&!h.iv.some(v=>pcOf(h.r+v)===pcOf(n.m))){bad++;console.log("<<< fuera del acorde",nm(n.m),n.t)}})}}
console.log("\n"+CASES.length,"casos,",bad,"avisos");process.exitCode=bad?1:0;
