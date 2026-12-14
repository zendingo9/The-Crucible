"""Procedural command art. NumPy and Pillow."""
from pathlib import Path
import numpy as np
from PIL import Image
dest=Path(__file__).resolve().parents[1]/'Build/Mod'/'Textures'/'Quench'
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
    y=y+.075
    r=np.hypot(x,y)
    a=np.arctan2(y,x)
    # Three falling flares enter an eclipsed centre.
    for i in range(3):
        w=a-2*np.pi*i/3-1.28+1.45*(r-.7)+.24*np.sin(7*r+i)
        life=sat((.864-r)*2.34)*sat((r-.16)*16)
        q=np.arctan2(np.sin(w),np.cos(w))
        img+=c([1.,.04,.16],life*g(q,.53))
        img+=c([1.,.21,.21],life*g(q,.2))
        img+=c([1.,.82,.66],life*g(q+.12,.049))
        img+=c([1.,.46,.24],life*g(q-.3,.066))
        img+=c([1.,.49,.27],g(q,.11)*g(r-.728,.079))
    img+=c([1.,.03,.39],g(r-.302,.09))+c([1.,.94,.94],g(r-.313,.025))
    img+=c([1.,.42,.52],g(x,.018)*g(y,.593)+g(y,.018)*g(x,.577))
    img=img*sat((r-.27)*43)[:,:,None]+c([.059,.012,.08],g(r,.32))
    render(img,border,'Command',(128,128))

if __name__=="__main__":mark()
