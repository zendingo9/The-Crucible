"""Procedural command art. NumPy and Pillow."""
from pathlib import Path
import numpy as np
from PIL import Image
dest=Path(__file__).resolve().parents[1]/'Build/Mod'/'Textures'/'Hearth'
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
    # Vitrified heart in a pair of hammered, upturned wings.
    rad=np.hypot(x,y-.036)
    img+=c([.94,.026,.129],g(rad-.302,.157))
    img+=c([1.,.37,.16],g(rad-.294,.041))
    img*=sat((rad-.251)*53)[:,:,None]
    img+=c([.117,.036,.119],sat((.30-rad)*11))
    w=np.abs(x)
    u=sat((y+.75)/1.33)
    bend=.631*sat(np.sin(np.pi*u**1.66))**1.7
    metal=g(w-bend,.032+.053*np.sin(np.pi*u))*sat((1-u)*25)*sat(u*91)
    img+=c([1.,.207,.136],metal*.91)
    img+=c([1.,.86,.489],g(w-bend-.043,.02)*metal)
    img+=c([1.,.49,.29],g(x,.024)*g(y+.286,.317)+g(y+.301,.017)*g(x,.404))
    img+=c([1.,.764,.457],g(np.hypot(x,y+.302),.084))
    z=y-.25
    d=x-.145*np.sin(9.*z-.75)
    img+=c([1.,.043,.149],g(d,.096)*g(z-.175,.266)*sat(z*21))
    img+=c([1.,.687,.42],g(d-.025,.018)*g(z-.216,.201)*sat(z*21))
    glow=g(np.hypot(x,(y+.71)*5.4)-.26,.031)
    img+=c([.85,.22,.088],glow)
    render(img,border,'Command',(128,128))
    img=img*np.array([.68,.47,1.12])[None,None,:]
    cut=g(y-x,.079)*g(r,.73)+g(y+x,.079)*g(r,.73)
    img+=c([1.,.846,.757],cut*1.38)
    render(img,border,'Dismiss',(128,128))

if __name__=="__main__":mark()
