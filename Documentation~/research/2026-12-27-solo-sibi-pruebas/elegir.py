# Elige de cada tanda de 40 el solo MÁS TÍPICO (el más cercano a las medianas), no el mejor. Escribe notas.json.
import json,random,sys,pathlib
D=pathlib.Path(__file__).parent;sys.argv=['x','{}'];M={}
src=(D.parent/'2026-12-27-solo-sibi'/'medir.py').read_text(encoding='utf-8');exec(src[:src.index('def med(')],M)
SC={'eolico':(M['MOD']['eólico'][0],M['PR']['eólico'],'eólico'),'dorico':(M['MOD']['dórico'][0],M['PR']['dórico'],'dórico')}
F=json.load(open(D/'figura.json'))
def hoy(c,s):   # el port da 16 tiempos: dos vueltas seguidas con el mismo azar = 32
    r=random.Random(s*7+1);n=[];M['MOD']
    for v in(0,1):
        for w,d,m,cpc,l,sc in M['solo'](SC[c][2],4,r): n.append([w+16*v,d,m,96,0])
    return n
for c in SC: F[c+'-hoy']=[hoy(c,s) for s in range(1,41)]
def rasgos(c,n):
    sc,pr,_=SC[c];T=sum(x[1] for x in n);fu=sum(x[1] for x in n if x[2]%12 not in {sc[(pr[int(x[0]//4)%4]+i)%7] for i in(0,2,4)})
    return [len(n),fu/T,sum(x[4] for x in n),max(x[2] for x in n)-min(x[2] for x in n),sum(abs(x[0]*4-round(x[0]*4))>1e-6 for x in n)/len(n)]
out={}
for k,L in F.items():
    c=k.split('-')[0];R=[rasgos(c,n) for n in L];med=[sorted(z)[len(z)//2] for z in zip(*R)];esc=[(max(z)-min(z)) or 1 for z in zip(*R)]
    i=min(range(len(L)),key=lambda i:sum(abs(a-b)/e for a,b,e in zip(R[i],med,esc)));out[k]=L[i]
    n=L[i];sol=sum(a[0]+a[1]>b[0]+1e-6 for a,b in zip(n,n[1:]))
    print(f'{k:14} semilla {i+1:2} | {len(n)} notas | fuera del acorde {R[i][1]:.0%} | ligadas {R[i][2]} | ámbito {R[i][3]} | fuera de rejilla {R[i][4]:.0%} | solapes {sol} | rango {min(x[2] for x in n)}..{max(x[2] for x in n)} | última {n[-1][:3]}')
json.dump(out,open(D/'notas.json','w'))
