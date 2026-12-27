# Sinte mínimo de SoundFont 2 (mono, numpy): zonas, bucle, afinación, envolventes, filtro y los dos LFO.
# No lleva reverb, chorus ni los moduladores por velocidad: no es MPTK, pero usa las mismas muestras y los mismos ajustes del banco.
import struct, functools, numpy as np
from scipy.signal import lfilter
SR = 44100
class Banco:
    def __init__(s, ruta):
        b = s.b = open(ruta, 'rb').read(); ch = {}
        def walk(o, e):
            while o < e:
                i = b[o:o+4]; n = struct.unpack('<I', b[o+4:o+8])[0]
                if i == b'LIST': walk(o+12, o+8+n)
                else: ch.setdefault(i.decode('latin1'), (o+8, n))
                o += 8+n+(n & 1)
        walk(12, len(b)); rec = lambda k, f: [struct.unpack_from(f, b, ch[k][0]+i) for i in range(0, ch[k][1], struct.calcsize(f))]
        s.ph, s.pb, s.pg, s.ins, s.ib, s.ig, s.sh = rec('phdr', '<20sHHHIII'), rec('pbag', '<HH'), rec('pgen', '<HH'), rec('inst', '<20sH'), rec('ibag', '<HH'), rec('igen', '<HH'), rec('shdr', '<20sIIIIIBbHH')
        s.sm = np.frombuffer(b, '<i2', ch['smpl'][1]//2, ch['smpl'][0]) / 32768.
    def _zonas(s, bag, gen, a, z, fin):   # (zona global, zonas): la global no tiene el generador final
        G, Z = {}, []
        for i in range(a, z):
            d = {o: v if o in (43, 44, fin) else (v-65536 if v > 32767 else v) for o, v in gen[bag[i][0]:bag[i+1][0]]}
            if fin in d: Z.append({**G, **d})
            elif i == a: G = d
        return Z
    @functools.lru_cache(None)
    def capas(s, prog, nota, vel, bank=0):
        en = lambda d, k, x: k not in d or (d[k] & 255) <= x <= (d[k] >> 8)
        i = next(i for i, p in enumerate(s.ph[:-1]) if p[1] == prog and p[2] == bank); R = []
        for p in s._zonas(s.pb, s.pg, s.ph[i][3], s.ph[i+1][3], 41):
            if en(p, 43, nota) and en(p, 44, vel):
                for z in s._zonas(s.ib, s.ig, s.ins[p[41]][1], s.ins[p[41]+1][1], 53):
                    if en(z, 43, nota) and en(z, 44, vel): R.append({**z, **{k: z.get(k, DEF.get(k, 0))+v for k, v in p.items() if k not in (41, 43, 44)}})
        return R
DEF = {8: 13500, 21: -12000, 23: -12000, **{k: -12000 for k in (25, 26, 27, 28, 30, 33, 34, 35, 36, 38)}, 56: 100, 58: -1}
def env(t, d, g, vol):   # delay, attack, hold, decay, sustain, release
    q = lambda k: 2**(g(k)/1200) if g(k) > -11990 else 0.; b = 33 if vol else 25
    dl, at, ho, de, re = q(b), q(b+1), q(b+2), q(b+3), q(b+5); u = t-dl; e = np.where(u < 0, 0, np.minimum(1, u/max(at, 1e-3))); w = np.maximum(0, u-at-ho)
    if vol:
        db = np.minimum(w/max(de, 1e-3)*96, g(37)/10); f = lambda x: np.interp(x, t, db)
        r = np.maximum(0, t-d)/max(re, .004)*96; return e*10**(-(np.where(t < d, db, f(d))+r)/20)
    y = np.maximum(1-g(29)/1000, 1-w/max(de, 1e-3))*e; k = np.interp(d, t, y); return np.where(t < d, y, np.maximum(0, k-np.maximum(0, t-d)/max(re, .004)))
def paso_bajo(x, fc, q, B=64):   # biquad que se mueve cada 64 muestras
    y = np.empty_like(x); zi = np.zeros(2)
    for i in range(0, len(x), B):
        w = 2*np.pi*min(fc[i], SR*.45)/SR; al = np.sin(w)/(2*q); c = np.cos(w); a0 = 1+al
        y[i:i+B], zi = lfilter(np.array([(1-c)/2, 1-c, (1-c)/2])/a0, np.array([1, -2*c/a0, (1-al)/a0]), x[i:i+B], zi=zi)
    return y
def nota(bk, prog, m, vel, d, bend=None, bank=0):
    """d en segundos; bend(t) en semitonos."""
    out = None
    for z in bk.capas(prog, m, vel, bank):
        g = lambda k: z.get(k, DEF.get(k, 0)); h = bk.sh[z[53]]; rel = min(1.5, 2**(g(38)/1200)*.7+.03); n = int((d+rel)*SR); t = np.arange(n)/SR
        lfo = lambda dl, f: np.where(t < 2**(g(dl)/1200), 0, 2/np.pi*np.arcsin(np.sin(2*np.pi*8.176*2**(g(f)/1200)*(t-2**(g(dl)/1200)))))
        L1, L2 = lfo(21, 22), lfo(23, 24); me = env(t, d, g, False) if g(7) or g(11) else 0*t
        root = z[58] if z.get(58, -1) >= 0 else h[6]
        cent = (m-root)*g(56)+g(51)*100+g(52)+h[7]+L1*g(5)+L2*g(6)+me*g(7)+(100*bend(t) if bend else 0)
        pos = np.concatenate([[0], np.cumsum(h[5]/SR*2**(cent/1200))[:-1]])
        a, e, ls, le = h[1]+g(0)+32768*g(4), h[2]+g(1)+32768*g(12), h[3]+g(2)+32768*g(45), h[4]+g(3)+32768*g(50); p = a+pos
        if g(54) & 1 and le > ls: p = np.where(p >= le, ls+(p-ls) % (le-ls), p); viva = 1.
        else: viva = p < e-2; p = np.minimum(p, e-2)
        i = p.astype(int); f = p-i; j = i+1
        if g(54) & 1 and le > ls: j = np.where(j >= le, ls, j)
        x = (bk.sm[i]*(1-f)+bk.sm[j]*f)*viva
        fc = 8.176*2**((g(8)+me*g(11)+L1*g(10))/1200)
        if fc.min() < 18000: x = paso_bajo(x, fc, max(.707, 10**(g(9)/200)))
        x = x*env(t, d, g, True)*10**((L1*g(13)-.4*g(48))/200)*(vel/127)**2
        if out is None: out = x
        else:
            if len(x) > len(out): out, x = x, out
            out = out.copy(); out[:len(x)] += x
    if out is None: raise ValueError(f'sin muestra {prog} {m}')
    return out
