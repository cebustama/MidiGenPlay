# Comprueba que cada timbre suena a la nota escrita (autocorrelación, tras el ataque).
from render import *
bk = Banco(BANCO); mal = 0
for prog in (79, 80, 81, 82, 84, 85, 89, 33):
    L = []
    for m in ((36, 43) if prog == 33 else (65, 72, 79, 86)):
        x = nota(bk, prog, m, 100, .9)[int(.35*SR):int(.8*SR)]; X = np.fft.rfft(x*np.hanning(len(x)), 1 << 18); r = np.fft.irfft(abs(X)**2)[:3000]; f = 440*2**((m-69)/12)
        a = int(SR/f*.94); i = a+int(np.argmax(r[a:int(SR/f*1.06)+2])); k = (r[i-1]-r[i+1])/(2*(r[i-1]-2*r[i]+r[i+1])); c = 1200*np.log2(SR/(i+k)/f); L.append(f'{c:+.0f}c ({r[i]/r[0]:.2f})'); mal += abs(c) > 25
    print(prog, *L)
print('avisos', mal)
