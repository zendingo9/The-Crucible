"""Blackglass dry source / original generated sound. 48 kHz mono PCM16.
No third-party samples, impulse responses, or harmonic note sequences.
The brief impact excites many short, lossy bands. A correlated point
process links each pressure release with progressively smaller cracks.
"""
import wave
from pathlib import Path
import numpy as np
out=Path(__file__).resolve().parents[1]/'Build'/'Dry'
out.mkdir(parents=True,exist_ok=True)
R=48000

def make(thaw,take):
    rng=np.random.default_rng(81219+7331*take+503*thaw)
    U=rng.uniform
    duration=2.27 if thaw else 2.56
    mix=np.zeros(round(R*duration))
    def overlay(delay,s):
        k=round(delay*R)
        if k<len(mix):mix[k:k+len(s)]+=s[:len(mix)-k]
    def band(delay,seconds,low,high,attack,tail,gain):
        n=round(seconds*R)
        t=np.arange(n)/R
        freq=np.fft.rfftfreq(n,1/R)
        a=np.fft.rfft(rng.normal(size=n))
        b=np.fft.irfft(a*np.exp(-(freq/high)**4)*(1-np.exp(-(freq/low)**4)),n)
        env=-np.expm1(-t/attack)*np.exp(-t/tail)*np.minimum(1,(seconds-t)*160)
        overlay(delay,b*env*gain/(b.std()+1e-6))
    def fracture(at,power,scale):
        # Very short bipolar contact. All modes die in milliseconds,
        # leaving a dry brittle edge rather than a pitched sustain.
        n=int(.063*R*scale)
        t=np.arange(n)/R
        b=np.zeros(n)
        for j in range(13):
            freq=U(1120,9590)/scale
            loss=U(.00053,.0041)*scale
            b+=np.sin(2*np.pi*freq*t+rng.normal(0,.313))*np.exp(-t/loss)*(1150/freq)**.44
        b*=(-np.expm1(-t/.000045))*.234
        overlay(at,b*power)
        band(at,.049*scale,652/scale,6200/scale,.00016,.0048*scale,.205*power)
    def cascade(at,gain,scale,tail):
        fracture(at,gain,scale)
        for j in range(24):
            f=(j+U(.05,1.))/24
            fracture(at+tail*f**1.48,U(.054,.366)*gain*(1-.7*f),U(.69,1.49)*scale)
    if not thaw:
        # A fast rising ground strain, the body of the break, then
        # overlapping fracture fronts. Broad noisy layers carry the weight.
        band(.00,.42,167,1170,.076,.082,.19)
        band(.01,.6,1350,5852,.117,.118,.075)
        band(.032,.86,38,138,.062,.173,.325)
        band(.137,.71,53,244,.003,.101,.231)
        band(.143,.54,256,1241,.0013,.066,.18)
        band(.156,.51,42,96,.007,.136,.173)
        cascade(.099,.42,1.56,.158)
        cascade(.142,1.1,1.29,.35)
        cascade(U(.227,.269),.67,1.47,.296)
        cascade(U(.342,.389),.56,.89,.37)
        band(.173,1.65,1440,9100,.104,.343,.053)
        band(.205,1.33,302,1354,.05,.289,.044)
        for i in range(63):
            t=U(.51,1.98)
            fracture(t,U(.046,.46)*np.exp(-t*1.37),U(.71,1.28))
    else:
        # Cooling tension opens in spaced faults and falls away as fine grit.
        band(.00,1.48,3250,12500,.035,.291,.041)
        band(.00,1.24,312,1070,.066,.243,.071)
        band(.074,.66,57,207,.017,.124,.112)
        cascade(.041,.42,.85,.161)
        cascade(U(.133,.19),.742,1.45,.267)
        cascade(U(.339,.423),.489,1.21,.34)
        band(.181,1.2,86,488,.069,.223,.119)
        for j in range(134):
            f=U(.0,1.)
            at=.223+f**1.42*1.59
            fracture(at,U(.026,.178)*(1.-.88*f),U(.7,1.76))
        for at in [U(.59,.74),U(.94,1.18),U(1.33,1.50)]:
            cascade(at,.17/at,1.02,.08)
    # Sparse early reflections disperse the impact without a tonal tail.
    direct=mix.copy()
    for j in range(27):
        d=U(.011,.186)
        overlay(d,direct*U(-.081,.081)*np.exp(-d/.117))
    freq=np.fft.rfftfreq(len(mix),1/R)
    a=np.fft.rfft(mix)*np.exp(-(freq/14700)**6)*(1-np.exp(-(freq/34)**4))
    y=np.tanh(np.fft.irfft(a)*1.27)
    y*=np.minimum(1,(duration-np.arange(len(y))/R)/.14)
    y*=.834/np.max(abs(y))
    name=('Thaw' if thaw else 'Set')+('B' if take else '')
    with wave.open(str(out/(name+'.wav')),'wb') as f:
        f.setparams((1,2,R,0,'NONE',''))
        f.writeframes(np.int16(y*32767).tobytes())
    print(name, round(np.sqrt(np.mean(y*y)),4))
for release in [False,True]:
    for i in range(2):make(release,i)

