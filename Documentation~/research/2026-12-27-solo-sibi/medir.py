# Port del camino procedural (PhrasePlanner + arquetipos de SingingField + ScaleFlow + Hipnosis). Misma lógica, otro generador de azar.
import random
MOD={'jónico':([0,2,4,5,7,9,11],[]),'eólico':([0,2,3,5,7,8,10],[5,6]),'dórico':([0,2,3,5,7,9,10],[5]),'mixolidio':([0,2,4,5,7,9,10],[6]),'lidio':([0,2,4,6,7,9,11],[3])}
PR={'jónico':[0,4,5,3],'eólico':[0,5,2,6],'dórico':[0,3,0,3],'mixolidio':[0,6,3,0],'lidio':[0,1,0,1]}
met=lambda d:any(abs(d-2.0**n)<1e-6 for n in range(-4,5))
def snap(k,sp):
    b=None
    for j in range(1,33):
        if met(sp/j) and (b is None or abs(j-k)<=abs(b-k)): b=j
    return b
def slots(st,sp,r,fit):
    a=r.choice(['BS','FD','BD','FS','SP'])
    if a in('BS','BD'):
        n=r.randint(*((2,3) if a=='BS' else (6,8)));d=.25
        if n*d>sp: d=sp*.5/n
        if fit: d=max([2.0**i for i in range(-4,5) if 2.0**i<=d+1e-9])
        L=[(st+i*d,d,1,i==0,0) for i in range(n)];rem=sp-n*d
        return L+[(st+n*d,rem if rem>0 else d,1,0,1)]
    if a in('FD','FS'):
        n=r.randint(*((7,9) if a=='FD' else (3,4)));p=.05 if a=='FD' else .45
        if fit:n=snap(n,sp)
        d=sp/n
        return [(st+i*d,d,not(0<i<n-1 and r.random()<p),i==0,i==n-1) for i in range(n)]
    if r.random()<.85: return [(st,.125,0,0,0),(st+.125,.125,1,1,0),(st+.25,sp-.25,1,0,1)]
    return [(st,sp,1,0,1)]
def solo(mode,span,r,fit=0,src='escala',memo=0):
    sc,ch=MOD[mode];pcs=[(d,sc[d]) for d in range(7)];last=None;out=[]
    for ci in range(int(16/span)):
        deg=PR[mode][ci%4];cpc={sc[deg],sc[(deg+2)%7],sc[(deg+4)%7]}
        for w,d,pl,acc,end in slots(ci*span,span,r,fit):
            if not pl:
                if not memo:last=None
                continue
            C=[(o*12+12+p,g) for o in range(3,8) for g,p in pcs]
            if last is None:
                C.sort(key=lambda x:((src!='escala' and x[0]%12 not in cpc),x[1] not in ch,abs(x[0]//12-1-5)));m=C[0][0]
            else:
                W=[]
                for m,g in C:
                    z=abs(m-last);v=3 if z<=2 else 1.5 if z<=4 else .25
                    if src!='escala' and m%12 in cpc:v*=2
                    if g in ch:v*=2
                    if acc and g==0:v*=1.5
                    if z>2:v*=.01
                    if z==0:v=1. if r.random()<=.45 else 0.
                    W.append(v)
                m=r.choices([c[0] for c in C],W)[0]
            out.append((w,d,m,cpc,last,sc));last=m
    return out
def med(**k):
    print('\n',k or 'HOY')
    for span in(4,2):
        for mode in MOD:
            N=off=o32=lon=lonx=T=tx=sm=0;first=[];hi=0;leap=0
            for s in range(400):
                r=random.Random(s*7+1);S=solo(mode,span,r,**k);prev=None
                for w,d,m,cpc,l,sc in S:
                    N+=1;off+=abs(w*4-round(w*4))>1e-6;o32+=abs(w*8-round(w*8))>1e-6;T+=d;x=m%12 not in cpc;tx+=d*x
                    if d>=1:lon+=1;lonx+=x;sm+=((m%12-1)%12 in cpc)
                    if l is None:first.append(m%12)
                    if prev and abs(m-prev)>4:leap+=1
                    prev=m;hi+=m>=84
            top=max(set(first),key=first.count)
            print(f'{span}t {mode:9} fuera de semicorchea {off/N:4.0%}, ni en fusas {o32/N:4.0%} | tiempo fuera del acorde {tx/T:4.0%} | largas fuera {lonx/lon:4.0%}, a semitono por encima {sm/lon:4.0%} | reinicios/solo {len(first)/400:.1f}, misma nota {first.count(top)/len(first):4.0%} (+{top}) | saltos>4st {leap/N:4.0%} | agudas≥Do6 {hi/N:4.0%}')
import sys;med(**eval(sys.argv[1]))
