"""Bake the two dyes in a pair of colliding jets. NumPy and Pillow, offline only.

Red and green retain each jet's density. Blue records fine shear. A pre-roll
blends the last eight frames back into frame zero without freezing the solver.
Crimson Lance samples this atlas for the moving layers of its impact.
"""
from pathlib import Path
import numpy as np
from PIL import Image
N=128
y,x=np.mgrid[:N,:N].astype(np.float32)
u=np.zeros_like(x); v=np.zeros_like(y)
warm=np.zeros_like(x); cool=np.zeros_like(y)
rng=np.random.default_rng(109)
def sample(field,xx,yy):
    xx=np.clip(xx,0,N-1.001); yy=np.clip(yy,0,N-1.001)
    i=xx.astype(np.int32); j=yy.astype(np.int32)
    dx=xx-i; dy=yy-j
    return ((1-dy)*((1-dx)*field[j,i]+dx*field[j,i+1])+
            dy*((1-dx)*field[j+1,i]+dx*field[j+1,i+1])).astype(np.float32)
def dx(f):return (np.roll(f,-1,1)-np.roll(f,1,1))*.5
def dy(f):return (np.roll(f,-1,0)-np.roll(f,1,0))*.5
frames=[]
for step in range(450):
    t=step*.073
    # Fast opposing jets enter a narrow mixing zone with slightly wandering
    # injection points. Side vents pull the mixed material off the centerline.
    u0=sample(u,x-u,y-v); v0=sample(v,x-u,y-v)
    u,v=u0*.978,v0*.978
    for sign in (-1,1):
        cy=63.5+2.2*np.sin(t*1.16+sign)+1.1*np.cos(t*2.14-sign)
        nozzle=np.exp(-((x-(63.5+sign*16))/8)**2-((y-cy)/4.2)**2)
        u+=nozzle*(-sign*1.9-u)*.68
        v+=nozzle*np.sin(t*2.4+sign)*.21
    baseline=np.exp(-((x-63.5)/17)**2)
    v+=.064*baseline*np.tanh((y-63.5)/5)
    curl=dx(v)-dy(u)
    gx,gy=dx(abs(curl)),dy(abs(curl))
    norm=np.sqrt(gx*gx+gy*gy)+1e-6
    u+=.88*gy/norm*curl; v-=.88*gx/norm*curl
    div=dx(u)+dy(v);p=np.zeros_like(x)
    for _ in range(20):
        p=(np.roll(p,-1,0)+np.roll(p,1,0)+np.roll(p,-1,1)+np.roll(p,1,1)-div)*.25
    u-=dx(p);v-=dy(p)
    u=np.clip(u,-3.4,3.4);v=np.clip(v,-3.4,3.4)
    warm=sample(warm,x-u,y-v)*.983;cool=sample(cool,x-u,y-v)*.983
    for s,dye in [(-1,warm),(1,cool)]:
        src=np.exp(-((x-(63.5+s*17))/6.0)**2-((y-(63.5+2*np.sin(t*1.16+s)))/3.1)**2)
        dye+=src*(.4+.18*np.sin(t*2.72+s)+.04*rng.random())
    if step>=234 and (step-234)%3==0:
        fade=np.clip(np.minimum.reduce([x,y,N-1-x,N-1-y])/10,0,1)
        dyes=[1-np.exp(-d*.66) for d in (warm,cool)]
        total=warm+cool
        ridge=np.clip(np.hypot(dx(total),dy(total))*.85+abs(curl)*.4,0,1)
        frames.append(np.stack([dyes[0],dyes[1],ridge],axis=-1)*fade[:,:,None])
assert len(frames)==72
atlas=Image.new('RGB',(8*N,8*N))
for i in range(64):
    f=frames[i+8]
    if i>=56:
        blend=(i-56)/8
        f=(1-blend)*f+blend*frames[i-56]
    atlas.paste(Image.fromarray(np.uint8(255*np.clip(f,0,1))),((i%8)*N,(i//8)*N))
out=Path(__file__).resolve().parents[1]/'Build/Mod/Textures/Crimson'
out.mkdir(parents=True,exist_ok=True)
atlas.save(out/'Flow.png')
