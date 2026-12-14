"""The Crucible. Original offline instrument bank. 48 kHz mono point sources.
Run render.py with NumPy. All resonators, impulses and performers
are generated here except the explicitly credited Blackglass dry fracture tail.
"""
from pathlib import Path
import numpy as np, wave, sys, hashlib, csv, struct
root=Path(__file__).resolve().parents[1]/'Build'
rate=48000
pi=np.pi
R=lambda x:round(x*rate)
def time(d):return np.arange(R(d))/rate
def ease(v):return .5-.5*np.cos(pi*np.clip(v,0,1))
def env(t,*xy):
    a=np.asarray(xy).reshape(-1,2)
    return np.interp(t,a[:,0],a[:,1])
def unit(y):return y/(np.max(abs(y))+1e-15)
def rms(y):return np.sqrt(np.mean(y*y))
def curve(t,hz):return np.sin(2*pi/rate*np.cumsum(np.broadcast_to(hz,t.shape)))
def add(y,pos,x,vol=1):
    i=R(pos); a=max(0,-i); b=min(len(x),len(y)-i)
    if b>a:y[i+a:i+b]+=vol*x[a:b]
def band(x,lo,hi,power=2):
    # Smooth spectral shoulders avoid ringing at individual crack onsets.
    f=np.fft.rfftfreq(len(x),1/rate)
    response=1/np.sqrt((1+(f/hi)**(2*power))*(1+(lo/(f+.0001))**(2*power)))
    return np.fft.irfft(np.fft.rfft(x)*response,n=len(x))
def conv(x,h):
    n=1<<(len(x)+len(h)-1).bit_length()
    return np.fft.irfft(np.fft.rfft(x,n)*np.fft.rfft(h,n),n)[:len(x)]
def air(d,l,h,rough=1):
    t=time(d)
    y=band(rng.normal(size=len(t)),l,h,3)
    return y/(rms(y)+1e-9)*.31
def drift(t,hz=8):
    q=np.arange(0,t[-1]+1/hz*2,1/hz)
    return np.interp(t,q,rng.uniform(-1,1,len(q)))
def current(t,f,ratio=1.0,shimmer=0.05):
    # Lacquered, slightly beating upper sidebands. No sample loop or tuning library.
    phase=np.cumsum(f*2*pi/rate*(1+shimmer*(drift(t,5)+.23*drift(t,37))))
    bow=ratio*(.65+.3*drift(t,8))*(np.sin(phase*2.015)+.48*np.sin(phase*3.728))
    return (.54*np.sin(phase+bow)+.23*np.sin(1.005*phase)+.13*np.sin(phase*3.01+.7*bow)+.08*np.sin(phase*5.043+bow*2))
def choral(t,f,unison=.012):
    y=t*0
    for i,q in enumerate([1,1-unison,1+unison*.69,1.505,2.012,2.752,3.016,4.137]):
        y+=np.sin(2*pi/rate*np.cumsum(f*q*(1+.003*drift(t,4)))+U(0,6.28))*(.235 if i<4 else .13)*(.81+drift(t,1.8)*.2)
    return y
def plume(d,low=70,top=2300,speed=1,texture=.7):
    # Cascaded turbulent eddies. The roar opens in the treble on each billow.
    t=time(d)
    p=1+texture*(.44*drift(t,5*speed)+.27*drift(t,19*speed)+.22*drift(t,44*speed))
    a=air(d,low,low*2.7)*p
    b=air(d,low*2.3,low*7)*p**1.35
    c=air(d,low*6,top)*np.maximum(.25,p)**2*(1+.28*drift(t,29*speed))
    return .78*a+.51*b+.28*c
def formant(t,f,width=.4):
    # Air jets through successively smaller or larger openings.
    lo,hi=np.min(f),np.max(f);d=len(t)/rate
    y=t*0
    for c in np.geomspace(lo,hi,max(3,round(np.log(hi/lo)/width*2.4))):
        g=np.exp(-.5*(np.log(f/c)/width)**2)
        y+=g*air(d,c*.9,c*1.1)
    return y*.52
def shock(d,f,attack=.002,tight=.14,bite=.3):
    t=time(d)
    body=curve(t,f*(.79+.38*np.exp(-t/.077)+3.35*np.exp(-t/.011)))
    punch=(.88*body+.44*air(d,f*.7,f*3)+.19*air(d,4*f,14*f))
    grit=(air(d,450,2700)+.5*air(d,2400,9850))*np.exp(-t/.026)
    return (punch*np.exp(-t/tight)+grit*bite)*ease(t/attack)*ease((d-t)/.026)
def shell(d,f,kind='slate',decay=.18,bright=.6,detune=.018):
    # Irregular plates, hollow clay and a bowed crucible lip. Overtones
    # lose energy faster than the heavy modes and dephase across the plate.
    ratios={'slate':[1,1.483,2.436,3.287,4.181,5.812,8.43,10.241,13.6],
            'lip':[1,1.004,2.035,2.768,4.186,5.47,6.77,9.37],
            'ceramic':[1,1.253,1.978,3.19,4.553,6.231,7.81,11.42],
            'bar':[1,2.757,4.01,5.402,8.94,10.71,13.225]}[kind]
    t=time(d);y=t*0
    for i,r in enumerate(ratios):
        if f*r>15000:continue
        k=f*r*U(1-detune,1+detune)
        y+=np.cos(2*pi*k*t+U(0,6.28))*np.exp(-t*(1+r**.6*.35)/(decay*U(.69,1.4)))*(bright if i else 1)/(r**.38)
    return unit(y*ease(t/.00085)*ease((d-t)/.019))
def fracture(y,start,density,span,size=.7,amp=.34,bias=1,dry=False):
    # A break spawns several smaller contiguous breaks. No glockenspiel notes.
    for _ in range(density):
        cell=U(0,1)**bias
        pos=start+cell*span
        strength=amp*U(.45,1.3)*(1-cell*.72)
        for j in range(rng.integers(1,4)):
            d=U(.009,.044)*size
            t=time(d);f=U(980,4700)/size
            strike=air(d,min(f*.58,5500),min(f*2.7,14800))
            strike+=.53*curve(t,f*(1+.041*np.exp(-t/.0008)))*(1 if dry else .7)
            add(y,pos,strike*np.exp(-t*6/d)*ease(t/.00028)*ease((d-t)/.002),strength)
            strength*=U(.36,.8); pos+=U(.002,.016)
def ember(y,start,d,n,amp=.1):
    for j in range(n):
        u=U(0,1)
        k=U(.025,.185)
        t=time(k)
        f=U(180,1400)
        pop=curve(t,f*(1+U(1.2,4.9)*np.exp(-t/.0018)))
        add(y,start+d*u,(.48*pop+air(k,550,5200))*ease(t/.00035)*np.exp(-t*8/k),amp*U(.2,1.3)*(1-.66*u))
def skim(d,l,h,kind=0):
    t=time(d);x=t/d
    f=l*(h/l)**ease(x)
    line=.72*formant(t,f,.31)+.2*air(d,1800,8000)
    if kind:line+=.45*current(t,f*.48,kind,.03)
    return line*np.sin(pi*x)**1.5
def space(y,wet,tail,room):
    # Seeded early reflections and a two-band decaying diffuse field.
    htime=time(tail)
    h=air(tail,130,5300)*np.exp(-htime*9/tail)+air(tail,59,1200)*np.exp(-htime*5.6/tail)
    h*=ease((htime-.014*room)/(.026*room))*ease((tail-htime)/.05)
    h*=.72/np.sqrt(np.sum(h*h))
    for offset in [.009,.017,.0231,.028,.044,.068,.083,.099,.109,.135]:
        h[R(offset*U(.94,1.06)*room)]+=U(.14,.35)*rng.choice([-1,1])*np.exp(-offset*10)
    return y+wet*conv(y,h)
def master(name,d,vol,wet=.26,tail=1.25,room=1,loop=0):
    global rng,U,y,t,duration
    rng=np.random.default_rng(int(hashlib.sha256(('ivory3'+name).encode()).hexdigest()[:12],16))
    U=rng.uniform
    duration=d+loop;t=time(duration);y=t*0
    return (name,d,vol,wet,tail,room,loop)
def finish(recipe):
    name,d,vol,wet,tail,room,loop=recipe
    if selected and not name.split('/')[0] in selected:return
    a=space(y,wet,tail,room)
    a=band(a,31,15200)
    # Smooth saturation of dense transient peaks. Preserve shot envelopes.
    q=np.percentile(abs(a),99.83)+1e-8
    a=np.tanh(.83*a/q)
    if loop:
        k=R(loop); h=ease(np.arange(k)/k)
        b=a[:R(d)].copy()
        b[:k]=a[R(d):]*np.sqrt(1-h)+b[:k]*np.sqrt(h)
        a=b
    else:
        a*=ease(t/.0012)*ease((d-t)/min(.14,.14*d))
    a=vol*unit(a)
    assert np.max(abs(a))<=.995 and np.all(np.isfinite(a))
    path=root/'Masters'/f'{name}.wav'
    path.parent.mkdir(parents=True,exist_ok=True)
    # IEEE float mono WAV for later edits, with the actual samples kept pre-dither.
    b=a.astype('<f4').tobytes()
    path.write_bytes(struct.pack('<4sI4s4sIHHIIHH4sII4sI',b'RIFF',len(b)+48,b'WAVE',b'fmt ',16,3,1,rate,4*rate,4,32,b'fact',4,len(a),b'data',len(b))+b)
    dither=rng.random(len(a))-rng.random(len(a))
    b=np.rint(a*32767+dither).astype('<i2')
    target=root/'Mod'/'Sounds'/f'{name}.wav'
    target.parent.mkdir(parents=True,exist_ok=True)
    with wave.open(str(target),'wb') as z:
        z.setparams((1,2,rate,0,'NONE',''));z.writeframes(b.tobytes())
    print(name,'%.2f'%d,'peak %.1f rms %.1f'%(20*np.log10(max(abs(a))),20*np.log10(rms(a))))
def hit(pos,*parts):
    for x,v in parts:add(y,pos,x,v)
selected=sys.argv[1:]

