const fs=require("fs"),vm=require("vm"),path=require("path");const R="D:/Projects/MidiGenPlay/MidiGenPlay/Documentation~/research/";
const ctx={console,Math,JSON,Object,Array,Map,Set,Number,String};ctx.MC=require("D:/Projects/ALWTTT25/Docs/reference/taller-melodia/motor-canto.js");ctx.PATTERNS=JSON.parse(fs.readFileSync(path.join(__dirname,"patterns.json"),"utf8"));vm.createContext(ctx);
const src=[R+"2026-11-26-wh1a-pruebas/planner.js",R+"2026-11-28-wh1b-pruebas/hrplan.js",R+"2026-11-28-wh1d-pruebas/drumplan.js",path.join(__dirname,"listen.js"),path.join(__dirname,"cases.js")].map(f=>fs.readFileSync(f,"utf8").replace(/if \(typeof module[^\n]*\n?/g,"")).join("\n;\n");
vm.runInContext(src+"\n;this.__C={CASES,compute};",ctx);const {CASES,compute}=ctx.__C;
const id=process.argv[2],base=CASES.find(c=>c.id===id);
for(let s=1;s<=40;s++){const cs=Object.assign({},base,{id:id+"_"+s,mel:Object.assign({},base.mel,{semilla:s})});const a=compute(cs,"off"),b=compute(cs,"on");console.log(s,b.mel.filter(n=>n.mv||n.hl||n.uni||n.fit).length,a.mel.length-b.mel.length)}
