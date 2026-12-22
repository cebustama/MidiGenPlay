import re,json
M={'Ionian':[0,2,4,5,7,9,11],'Dorian':[0,2,3,5,7,9,10]}
R=['I','II','III','IV','V','VI','VII']; Q={'maj':(0,4,7),'m':(0,3,7)}
N='Do Reb Re Mib Mi Fa Solb Sol Lab La Sib Si'.split()
def prog(s,mode):
    out=[]
    for t in s.split(' – '):
        m=re.fullmatch(r'(♭?)([IViv]+)(maj|m) \(([\d.]+)\)',t); assert m,t
        r=(M[mode][R.index(m[2].upper())]-(m[1]=='♭'))%12
        out.append((t,[(r+i)%12 for i in Q[m[3]]],float(m[4])))
    return out
# 1. regla de la fuente x -> 7-x
for a,b in [('Imaj','im'),('IVmaj','vm'),('Vmaj','ivm'),('vim','♭IIImaj'),('iim','♭VIImaj'),('iiim','♭VImaj')]:
    A=prog(a+' (1)','Ionian')[0][1];B=prog(b+' (1)','Ionian')[0][1]
    assert {(7-x)%12 for x in A}==set(B); print('7-x',a,'->',b,'OK')
P=[('Prog_Pop_EspejoCincuentas','Ionian',7,'Imaj (1) – vim (1) – IVmaj (1) – Vmaj (1) – im (1) – ♭IIImaj (1) – vm (1) – ivm (1)'),
   ('Prog_Pop_EspejoHeroico','Ionian',7,'Imaj (1) – Vmaj (1) – iiim (1) – iim (1) – im (1) – ivm (1) – ♭VImaj (1) – ♭VIImaj (1)'),
   ('Prog_Modal_EspejoDorico','Dorian',0,'im (1) – iim (1) – vm (1) – IVmaj (1) – IVmaj (1) – IIImaj (1) – VIImaj (1) – im (1)')]
for n,mode,ax,s in P:
    c=prog(s,mode); assert sum(x[2] for x in c)==8
    for i in range(4): assert {(ax-x)%12 for x in c[i][1]}==set(c[i+4][1]),(n,i)
    print(n,'8c, espejo OK:',' | '.join('-'.join(N[x] for x in y[1]) for y in c))
assert {(-x)%12 for x in M['Dorian']}==set(M['Dorian']); print('dorico simetrico; ionico:',{(-x)%12 for x in M['Ionian']}==set(M['Ionian']))
# 2. melodia: (semitonos desde Do4, inicio, dur, vel)
f=[(0,0,1),(3,1,.5),(5,1.5,.5),(7,2,2),(5,4,1.5),(3,5.5,.5),(2,6,2),(-5,8,1),(-2,9,.5),(0,9.5,.5),(2,10,2),(3,12,.5),(2,12.5,.5),(0,13,3)]
mel=f+[(-p,s+16,d) for p,s,d in f]
D=prog(P[2][3],'Dorian'); tok=[];lst=[]; e=0
for p,s,d in mel:
    assert s==e and s*2%1==0 and d*2%1==0; e=s+d
    pc=p%12; assert pc in M['Dorian']; ch=D[int(s//4)][1]; assert int(s//4)==int((s+d-1e-6)//4)
    if d>=1.5: assert pc in ch,(p,s)
    tok.append(f"{M['Dorian'].index(pc)}:{p//12}:{s:g}:{d:g}:{100 if s%4==0 else 84}"); lst.append((60+p,s,d,pc in ch))
assert e==32; print('melodia OK, rango',min(x[0] for x in lst),max(x[0] for x in lst)); print(' '.join(f'({a},{b:g},{c:g})' for a,b,c,_ in lst))
print('ataques en 1 fuera del acorde:',[x for x in lst if x[1]%4==0 and not x[3]])
# 3. duraciones
E=[1.5,2,3,4,6,8]
for k in range(11):
    r=[E[k-E.index(v)] if 0<=k-E.index(v)<6 else None for v in (3,3,2,4)]
    if None not in r: print('eje',k,'3-3-2 / bombo 4 ->',r[:3],'/ bombo',r[3],'suma',sum(r[:3]),'semicorcheas')
print('7664 5:',7+6+4+6+5,4+5+7+5+6)
# 4. bateria 5/4, sub 2 (corchea): 6-6-8 semis = 3-3-4 corcheas
L=[('BassDrum1 (GM 36)',92,['x.x.x.x.x.']*7+['x.x.x.x...']),('SideStick (GM 37)',84,['x..x..x...']*7+['x..x......']),
   ('ClosedHiHat (GM 42)',60,['xoxoxoxoxo']*7+['xoxoxo....']),('AcousticSnare (GM 38)',84,['..........']*7+['......xxxX'])]
for _,_,b in L: assert len(b)==8 and all(len(x)==10 and set(x)<=set('.xoX') for x in b)
blk='### Pop_TresilloEspejo54_8c\n\n**Setup (configure in Grid mode):**\n\n- Time signature: FiveFour\n- Measures: 8\n- Subdivisions: 2\n- Lanes (in this order):\n'+'\n'.join(f'  {i+1}. {n} — default velocity {v}' for i,(n,v,_) in enumerate(L))+'\n\n```\n'+'\n'.join('|'.join(b) for *_,b in L)+'\n```'
ex=['Segunda mitad = la primera en armonía negativa. Cierra en iv, que cae al I al repetir. Original del agente; la regla es del video.','I–V–iii–ii y su espejo i–iv–bVI–bVII, que empuja hacia el I. Original del agente; la regla es del video.','Espejo respecto a la tónica dentro del dórico: i<->IV, ii<->III, v<->VII. Pareja de Mel_EspejoDorico_8c. Idea del agente.']
pal=['Chord Palette - Pop Ballad','Chord Palette - Core Major','Chord Palette - Modal']
J=dict(id='2026-12-22-espejo',origen='Levi McClain, «mobius music theory»',enlace='https://www.youtube.com/watch?v=TarhJNHfjig',
 progresiones=[dict(nombre=n,modo=m,compases=8,roman=s,explicacion=x,alAprobar=dict(paleta=p,peso=1)) for (n,m,_,s),x,p in zip(P,ex,pal)],
 melodias=[dict(nombre='Mel_EspejoDorico_8c',modo='Dorian',compases=8,subdivisiones=2,notas=' '.join(tok),explicacion='Cuatro compases y los mismos boca abajo. Misma nota final sobre IV y sobre i.')],
 baterias=[dict(nombre='Pop_TresilloEspejo54_8c',bpmMin=0,bpmMax=0,bloque=blk,explicacion='El 3-3-2 reflejado en duraciones: 6-6-8 sobre bombo a negras.',alAprobar=dict(paleta='DrumPatternPalette-Pop54',peso=1))])
json.dump(J,open('borrador.json','w',encoding='utf-8',newline='\n'),ensure_ascii=False,indent=1)
md='# Espejos (sin oír)\n\nRegla 7-x y duraciones 6-6-8: del video. Acordes concretos, melodía, dórico y batería: propuesta del agente.\n'
for (n,m,_,s),p in zip(P,pal):
    md+=f'\n## {n}\n\n**Setup (Roman mode):**\n\n- Time signature: FourFour\n- Measures (total): 8\n- Default duration (measures): 1\n- Reference tonality: {m}\n- Allowed tonalities: {m}\n- Quality render policy: AsAuthored\n\n**Progression (paste into the Roman string field):**\n\n```\n{s}\n```\n\nEn Do: '+' · '.join('-'.join(N[x] for x in y[1]) for y in prog(s,m))+f'\n\nDestino: {p}, peso 1.\n'
md+='\n## Mel_EspejoDorico_8c (sobre Prog_Modal_EspejoDorico)\n\n(MIDI, inicio, duración), negras:\n\n'+' '.join(f'({a},{b:g},{c:g})' for a,b,c,_ in lst)+'\n\nImportador (grado:octava:inicio:duración:velocidad):\n\n```\n'+' '.join(tok)+'\n```\n\n'+blk+'\n\nDestino: DrumPatternPalette-Pop54, peso 1.\n'
open('patrones.md','w',encoding='utf-8',newline='\n').write(md); print(' '.join(tok)); print(blk)
