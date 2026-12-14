"""Analytic command glyphs for the two abilities and the Core's controls."""
import numpy as np
from pathlib import Path
from PIL import Image,ImageDraw,ImageFilter
dest=Path(__file__).resolve().parents[1]/'Build/Mod/Textures/OC'
dest.mkdir(parents=True,exist_ok=True)
m=5
size=128*m
y,x=np.mgrid[0:size,0:size]/m-64
r=np.hypot(x,y)
for key in ('Guard','Attack','Hold','Reforge','Stoke','Core','Dismiss','End'):
    img=Image.new('L',(size,size))
    draw=ImageDraw.Draw(img)
    def line(points,w=5):
        draw.line([((x+64)*m,(y+64)*m) for x,y in points],fill=255,width=int(w*m),joint='curve')
    def oval(x,y,r,w=3):
        draw.ellipse(((64+x-r)*m,(64+y-r)*m,(64+x+r)*m,(64+y+r)*m),outline=255,width=int(w*m))
    def star(x,y,a,w=3):
        for d in (1,-1):
            line([(x+d*a,y),(x,y+d*w),(x-d*a,y),(x,y-d*w),(x+d*a,y)],w)
    if key in ('Guard','Reforge'):
        line([(-32,-30),(-16,-34),(0,-42),(16,-34),(32,-30),(32,0),(25,19),(0,41),(-25,19),(-32,0),(-32,-30)],6)
        if key=='Reforge':line([(-17,-4),(17,-4)],6);line([(0,-21),(0,14)],6)
        else:line([(0,-31),(12,-2),(0,26),(-12,-2),(0,-31)],4)
    if key=='Attack':
        for yy in (-20,6):line([(-30,yy+16),(0,yy-11),(30,yy+16)],8)
        line([(-22,37),(22,37)],3)
    if key=='Hold':
        line([(-37,-15),(-37,-37),(-15,-37)]);line([(15,-37),(37,-37),(37,-15)])
        line([(37,15),(37,37),(15,37)]);line([(-15,37),(-37,37),(-37,15)])
        line([(0,-23),(20,0),(0,23),(-20,0),(0,-23)],6)
    if key=='Stoke':line([(-10,38),(-27,26),(-33,8),(-27,-13),(-20,-1),(-7,-17),(-4,-43),(14,-21),(15,-1),(26,-11),(32,9),(27,25),(12,39),(14,18),(0,3),(-12,19),(-10,38)],5)
    if key in ('End','Dismiss'):
        if key=='End':oval(0,0,40,5)
        for i in (-1,1):line([(-22,-22*i),(22,22*i)],7)
        if key=='Dismiss':line([(-40,-16),(-40,-38),(-18,-38)],4);line([(40,16),(40,38),(18,38)],4)
    if key=='Core':
        star(0,0,21);line([(0,-21),(0,21)],5)
        for s in (1,-1):
            line([(s*14,-31),(s*36,-23),(s*46,-2),(s*39,25),(s*28,34),(s*31,8),(s*27,-8),(s*12,-19)],4)
            line([(0,s*15),(-15,s*30),(0,s*49),(15,s*30),(0,s*15)],3)
    ink=np.asarray(img)/255.
    halo=np.asarray(img.filter(ImageFilter.GaussianBlur(3*m)))/255.
    mist=np.asarray(img.filter(ImageFilter.GaussianBlur(9*m)))/255.
    gold=key in ('Hold','Reforge')
    c=np.array([1,.38 if gold else .018,.08 if gold else .19])
    light=ink[:,:,None]*[1,.91,.86]+(halo*1.3+mist*.94)[:,:,None]*c
    a=np.minimum(1,np.maximum(np.clip((60-r)/18,0,1)*.85,light.max(2)*1.2))
    rgb=(light+np.array([.057,.021,.083])*a[:,:,None])/np.maximum(.01,a[:,:,None])
    icon=Image.fromarray(np.uint8(np.clip(np.dstack((rgb,a)),0,1)*255))
    icon.resize((128,128),Image.Resampling.LANCZOS).save(dest/(key+'.png'))

