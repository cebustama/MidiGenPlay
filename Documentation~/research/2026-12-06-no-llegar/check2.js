// Comprueba los casos de index.html (receta de pruebas de oído): B distinto de A solo al final, sin duplicados, sin compases mudos.
const fs=require('fs');const h=fs.readFileSync(__dirname+'/ronda2.html','utf8');
const m=h.match(/const D=(\{[\s\S]*?\});\r?\nconst KEY/);const D=JSON.parse(m[1]);
const lastOf=ns=>{for(let i=ns.length-1;i>=0;i--)if(!ns[i].firma)return ns[i]};
const NAMES=['Do','Do#','Re','Mib','Mi','Fa','Fa#','Sol','Lab','La','Sib','Si'];const nm=x=>NAMES[x%12]+(Math.floor(x/12)-1);
const seen={};
for(const c of D.casos){const a=c.A,b=c.B;let diff=0,first=null;
 for(let i=0;i<Math.max(a.length,b.length);i++)if(!a[i]||!b[i]||a[i].m!==b[i].m||a[i].s!==b[i].s){diff++;if(first===null)first=(b[i]||a[i]).s}
 const k=JSON.stringify(b.map(n=>n.m));const dup=seen[k];seen[k]=c.l;
 const mute=[0,1,2,3,4,5,6,7].filter(x=>!b.some(n=>n.bar===x));
 console.log(`${c.l} ${c.carta.padEnd(8)} ${c.prog.padEnd(4)} ${c.var.padEnd(9)} notas ${a.length}/${b.length} distintas ${diff} desde el tiempo ${first} · A ${nm(lastOf(a).m)} → B ${nm(lastOf(b).m)}${dup?' · ¡IGUAL A '+dup+'!':''}${mute.length?' · mudos '+mute:''}`);}
const s=h.slice(h.lastIndexOf('<script>')+8,h.lastIndexOf('</script>'));try{new Function(s);console.log('script de la página: sintaxis OK')}catch(e){console.log('ERROR de sintaxis',e.message)}
