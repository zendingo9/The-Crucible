"""Procedural command art. NumPy and Pillow."""
from pathlib import Path
import numpy as np
from PIL import Image
dest=Path(__file__).resolve().parents[1]/'Build/Mod'/'Textures'/'Prominence'
dest.mkdir(parents=True,exist_ok=True)
def sat(a):return np.clip(a,0,1)
def g(x,w):return np.exp(-(x/w)**2)
def c(color,weight):return np.array(color,dtype=np.float32)*weight[:,:,None]
def render(img,alpha,path,sz):
    data=np.uint8(sat(np.dstack((img,alpha)))*255+.5)
    Image.fromarray(data).resize(sz,Image.Resampling.LANCZOS).save(dest/(path+'.png'))
def mark():
    y,x=np.indices((512,512),dtype='f')/511
    x=2*x-1;y=1-2*y
    r=np.hypot(x,y)
    a=np.arctan2(y,x)
    border=sat((.993-r)*150)
    glow=g(r-.89,.024)
    img=c([.075,.027,.085],np.ones_like(x))+c([.43,.0,.125],g(r,.65))
    img+=c([1.,.08,.23],glow*(.6+.26*np.cos(3*a)))
    # A swept sickle, a descending cusp and the seed from which it flows.
    u=x+.52;v=y+.26
    d=np.hypot(u,v)
    for j in range(3):
        t=np.clip(u/(1.24-.173*j),0,1)
        z=np.sqrt(sat(1.-((t-.66)/.34)**2))
        arc=.075*j*t+.79*t*t*(1.-j*.205)+.22*np.sin(t*np.pi*1.51)*t
        arc-=(.73-.11*j)*(1.-z)*sat((t-.66)/.34)**3
        delta=v-arc
        width=.04+(.105-j*.02)*sat(np.sin(np.pi*t))**1.1
        ok=sat(130*(1.-t))*sat(200*t)
        img+=c([1.,.029,.132],g(delta,width*2.8)*ok*.68)
        img+=c([1.,.31,.21],g(delta,width)*ok)
        img+=c([1.,.79,.62],g(delta-.03,.026)*ok)
    R=np.hypot(x-.189,y+.068)
    aa=np.arctan2(y+.068,x-.189)
    seg=sat((aa+.71)*4)*sat((2.54-aa)*2.2)
    img+=c([1.,.057,.081],seg*g(R-.55,.15))
    img+=c([1.,.44,.139],seg*g(R-.55,.059))
    img+=c([1.,.91,.79],seg*g(R-.588,.016))
    img+=c([1.,.15,.32],g(d-.143,.099))+c([1.,1.,.96],g(d-.136,.035))
    img+=c([1.,.71,.8],g(u,.012)*g(v,.37)+g(v,.015)*g(u,.42))
    img=img*sat((d-.085)*48)[:,:,None]+c([.047,.0,.039],g(d,.08))
    render(img,border,'Command',(128,128))

if __name__=="__main__":mark()
