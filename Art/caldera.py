"""Original art for Caldera. Run with Python 3.12, NumPy, SciPy and Pillow."""
from pathlib import Path
import numpy as np
from scipy.ndimage import gaussian_filter as blur, map_coordinates as warp, zoom
from scipy.spatial import cKDTree
from PIL import Image
out=Path(__file__).resolve().parents[1]/'Build/Mod'/'Textures'/'Caldera'
out.mkdir(parents=True,exist_ok=True)
rng=np.random.default_rng(818262)
def sat(x):return np.clip(x,0,1)
def image(name,*channels):
    Image.fromarray(np.uint8(sat(np.stack(channels,axis=-1))*255+.5)).save(out/(name+'.png'))

def bake_fire():
    # Unroll the cylinder into a periodic simulation grid. Vertical boundaries
    # recirculate velocity only; the vent and the cold cap replace stale dye.
    n=256
    y,x=np.indices((n,n),dtype='f')
    def field(h,w):
        return zoom(rng.standard_normal((h,w)).astype('f'),(n/h,n/w),mode='grid-wrap')
    u=field(8,11)*.35
    v=3.+field(6,18)*.8
    heat=np.zeros_like(x)
    fuel=heat.copy()
    dye=heat.copy()
    def dx(a):return (np.roll(a,-1,1)-np.roll(a,1,1))*.5
    def dy(a):return (np.roll(a,-1,0)-np.roll(a,1,0))*.5
    # Fourier projection removes divergence without a per-frame Poisson iteration.
    k=np.sin(np.fft.fftfreq(n)*2*np.pi).astype('f')
    inv=1./(1e-5+k[:,None]**2+k[None,:]**2)
    atlas=np.zeros((8*n,8*n,3),dtype='f')
    vents=field(2,21);thermals=field(2,10)
    for i in range(186):
        curl=dx(v)-dy(u)
        mag=abs(curl);gx=dx(mag); gy=dy(mag)
        force=.22*curl/np.sqrt(.0001+gx*gx+gy*gy)
        u=.988*u+force*gy
        v=.969*v+.074+.094*heat-force*gx
        if i%5==0:
            vents=.77*vents+.64*field(2,19)
            thermals=.87*thermals+.48*field(2,9)
        src=sat((15.-y)/8.)
        hot=sat(.68+.33*vents+.27*thermals+.20*field(5,66))
        fuel=fuel*(1-src)+src*hot
        dye=dye*(1-src)+src*sat(.47+.5*field(8,70))
        v+=src*(.34*thermals+.4*vents)
        u+=src*field(5,18)*.3
        p=np.fft.ifft2(-np.fft.fft2(dx(u)+dy(v))*inv).real.astype('f')
        u-=dx(p);v-=dy(p)
        pos=(y-v,x-u)
        def adv(a):return warp(a,pos,order=1,mode='grid-wrap')
        u,v=adv(u),adv(v)
        fuel,dye=adv(fuel)*.973,adv(dye)*.993
        heat=(adv(heat)*.967+.052*fuel)*sat((254-y)/14)
        if i>=58 and i%2==0:
            j=(i-58)//2
            tile=atlas[(j//8)*n:(j//8+1)*n,(j%8)*n:(j%8+1)*n]
            tile[:]=np.stack([heat, dye*1.8, .5+curl*.33],axis=-1)
    image('Mantle',*atlas.transpose(2,0,1))

def bake_rock():
    n=1024
    y,x=(np.indices((n,n))-(n-1)/2)*2.6/n
    def f(k):return zoom(rng.normal(size=(k,k)),n/k)
    def fract(k):return f(k)+.58*f(k*2)+.33*f(k*4)+.19*f(k*8)
    r=np.hypot(x,y);a=np.arctan2(y,x)
    grit=fract(80)
    d=r+.017*fract(14)+.006*grit
    ang=a+.019*fract(18)+.006*grit
    def fractures(count,dist):
        pts=np.stack([np.cos(ang)*dist,np.sin(ang)*dist],axis=-1)
        seeds=rng.uniform(-1.45,1.45,(count,2))
        near,far=cKDTree(seeds).query(pts,k=2,workers=4)[0].transpose(2,0,1)
        return far-near
    # Compress the radial coordinate for long, torn wedges. Shorter fractures
    # cross the outer lip, where the exposed edges stay molten longest.
    veins=fractures(580,.85+(.35*(d-.85)))
    chips=fractures(2650,d)
    fine=fractures(12700,r+.003*grit)
    rim=np.exp(-((d-.916)/.14)**2)
    splinter=np.exp(-veins*155)
    cracks=np.exp(-chips*220)
    h=.47*rim+.17*d+.038*grit+.046*fract(22)+.017*fract(128)
    h+=.16*(1-np.exp(-veins*44))-.05*cracks-.032*np.exp(-fine*260)
    hy,hx=np.gradient(blur(h,1.4))
    lambert=sat((.016-.95*hy-.35*hx)/np.sqrt(.0011+hy**2+hx**2))
    ao=sat(.68+2.5*(h-blur(h,11)))
    glow=(.5+.4*rim)*sat(.52+.28*fract(20)+.13*grit)
    lava=sat((1.28*splinter+.54*cracks+.24*np.exp(-fine*290))*glow*(.2+.85*rim)+
          1.33*np.exp(-((d-.966)/.021)**2)*sat(.45+.47*fract(22))+.21*rim*sat(grit))
    lava=sat(lava+.36*blur(lava,3))*sat((1.049-d)*23)*sat((r-.1)*3)
    albedo=sat((.12+.79*lambert+.058*grit)*ao*(.09+.66*rim+.38*sat(d*1.1)))
    alpha=sat((1.09-d-.014*grit)*10)
    # Burn narrow, interrupted channels into the radiating bed. Their
    # rough edges need to survive minification to roughly 390 pixels.
    spokes=fractures(192,.9+.15*(d-.85))
    trench=np.exp(-spokes*117)*sat(1.55*r-.23)*sat((1.06-d)*18)
    magma=sat(trench*sat(.65+.35*fract(12))+.62*lava)
    lava=sat(magma*1.35+.09*blur(magma,5))
    albedo=albedo*(1.-.85*trench)+.15*sat((np.roll(trench,3,0)-trench)*2)
    image('Scoria',albedo,lava,alpha)
    # The HUD silhouette echoes the hot far wall, with the dark focus on axis.
    X=x;Y=y*1.83-.58
    R=np.hypot(X,Y)
    wall=sat((1-abs(x))*10)*sat((-Y-np.sqrt(sat(1-x*x))+.22)*4)*sat((y+1.26+.14*grit-.45*abs(x))*2.1)
    ring=np.exp(-((R-1+.02*grit)/.075)**2)
    t=wall*sat(.72+.24*fract(18))+.42*np.exp(-((R-1)/.19)**2)+ring+.14*sat((1-R)*2)
    core=np.exp(-(x*x+(y-.28)**2)*21)
    t+=core*1.9+sat((.065-abs(x+.06*(y-.26)))*18)*sat((.35-y)*9)*1.35
    t*=sat((np.hypot(x,y-.27)-.114)*75)
    image0=np.stack([.04+1.8*t,.013+.29*t**2,.063+.16*t+.22*t*t+.24*core,sat(wall*6+(.9+ring)*sat((1.18-R)*7)+core)],-1)
    Image.fromarray(np.uint8(sat(image0)*255)).resize((128,128),Image.Resampling.LANCZOS).save(out/'Command.png')
if __name__=='__main__':
    bake_rock()
    bake_fire()
    # Generate the study's plate map last to preserve the mantle bake's seed sequence.
    import plates
    plates.bake()
