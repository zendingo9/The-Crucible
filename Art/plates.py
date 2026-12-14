"""Generate the three-channel fracture field for the Caldera ground pass."""
import numpy as np
from scipy.ndimage import gaussian_filter as blur, zoom
from scipy.spatial import cKDTree
from PIL import Image
from pathlib import Path

def bake():
    rng=np.random.default_rng(71224)
    size=1024
    y,x=(np.indices((size,size),dtype='f')-(size-1)*.5)*(20.8/size)
    def noise(n):
        return zoom(rng.standard_normal((n,n)).astype('f'),size/n,mode='reflect')
    def rough(n):
        return noise(n)+.52*noise(n*2)+.25*noise(n*4)+.115*noise(n*8)
    def sat(a):return np.clip(a,0,1)
    r=np.hypot(x,y)
    grit=rough(100)
    ridges=rough(15)
    # Distort the stone before finding neighbours. A seam that crosses a
    # bevel must stay attached when the whole field rotates between casts.
    dx=x+.081*rough(23)+.011*grit
    dy=y+.083*rough(23)+.011*rough(102)
    dist=r+.117*ridges+.044*grit
    def plates(xx,yy,n):
        seeds=rng.uniform(-12,12,(n,2))
        d,i=cKDTree(seeds).query(np.stack((xx,yy),-1),k=5,workers=4)
        # True distance to the nearest separating plane. Merely subtracting
        # the two smallest radii fills whole plates when two seeds coincide.
        margin=np.full_like(xx,20.)
        for j in range(1,5):
            span=seeds[i[:,:,0]]-seeds[i[:,:,j]]
            width=(d[:,:,j]**2-d[:,:,0]**2)/(2*np.linalg.norm(span,axis=-1)+1e-7)
            margin=np.minimum(margin,width)
        slope=rng.uniform(-1,1,(n,3))[i[:,:,0]]
        offset=np.stack([xx,yy],-1)-seeds[i[:,:,0]]
        tilt=.55*slope[:,:,0]+.49*(offset*slope[:,:,1:]).sum(-1)
        return margin,tilt
    gap,tilt=plates(dx,dy,163)
    seam,small=plates(dx+.07*ridges,dy+.05*rough(19),1190)
    gritGap,_=plates(dx,dy,7400)
    lip=np.exp(-((dist-7.36)/.78)**2)
    trench=gap/(.97+.27*sat(ridges)+.32*lip)
    plate=1.-np.exp(-trench*8)
    chip=1.-np.exp(-seam*18)
    rock=.32*plate+.19*tilt+.051*chip+.041*small+.036*grit+.013*noise(490)
    rock+=1.11*lip+.066*ridges-.028*np.exp(-gritGap*45)
    gy,gx=np.gradient(blur(rock,1.45))
    light=sat((.013-.93*gy-.38*gx)/np.sqrt(.0012+gx**2+gy**2))
    shade=sat(.61+2.1*(rock-blur(rock,10)))
    relief=sat((.15+1.11*light+.044*grit+.27*tilt)*shade*(.56+.43*lip+.18*sat(r/7))*plate)
    # Vary aperture over larger regions. Keep some coals stranded along
    # partially sealed fissures so the last moments do not read as a grid.
    opening=sat(.69+.315*rough(8)+.16*ridges)
    fire=np.exp(-trench*19)*(.64+.45*opening)+.12*np.exp(-trench*5.2)
    fire+=np.exp(-seam*37)*(.13+.56*opening)*(.47+.51*lip)
    fire+=.094*np.exp(-gritGap*79)*sat(grit)+.27*np.exp(-((dist-7.75)/.15)**2)*sat(grit+.45)
    fire=sat((fire+.11*blur(fire,3))*(.77+.32*opening+.11*lip)*sat((8.4-dist)*2.2))
    fire*=.38+.62*sat((r+.14*ridges-.48)*.52)
    cover=sat((8.65-dist-.16*small-.12*grit)*1.65)
    pixels=np.stack([relief,fire,cover],-1)
    dst=Path(__file__).resolve().parents[1]/'Build/Mod'/'Textures'/'Caldera'/'Scoria.png'
    dst.parent.mkdir(parents=True,exist_ok=True)
    Image.fromarray(np.uint8(pixels*255+.5)).save(dst)
if __name__=='__main__':bake()

