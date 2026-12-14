"""Blackglass actions drawn as original vector primitives at 4x."""
from PIL import Image,ImageDraw,ImageFilter
from pathlib import Path
import math
out=Path(__file__).resolve().parents[1]/'Build/Mod'/'Textures'/'Blackglass'
out.mkdir(parents=True,exist_ok=True)
im=Image.new('RGBA',(512,512))
d=ImageDraw.Draw(im)
def pts(a):return [(round(x*4),round(y*4)) for x,y in a]
def line(a,c,w=1):d.line(pts(a),fill=c,width=int(w*4),joint='curve')
def face(a,c):d.polygon(pts(a),fill=c)
L=(6,74);A=(23,49);B=(55,32);C=(85,30);D=(113,47);E=(124,66);F=(103,85);G=(76,99);H=(35,100);I=(15,92)
X=(58,65);Y=(78,52);Z=(89,76);W=(34,69);U=(44,49)
outer=[L,A,B,C,D,E,F,G,H,I,L]
for shape,c in [([L,A,U,W],'#3d324e'),([W,U,X],'#24172d'),([A,B,C,U],'#645974'),([U,C,Y,X],'#21172a'),([Y,C,D],'#493752'),([X,Y,D,Z],'#342a40'),([D,E,F,Z],'#1b1222'),([X,Z,F,G],'#5c3d50'),([W,X,G,H],'#26182e'),([I,L,W,H],'#51445f')]:face(shape,c)
for a,b,c in [((14,69),(38,54),(31,63)),((30,49),(56,35),(70,35)),((55,51),(81,31),(70,46)),((41,80),(58,69),(51,79)),((65,80),(76,75),(70,81)),((84,63),(109,49),(101,59)),((88,69),(100,62),(96,67)),((42,91),(59,81),(51,89)),((98,75),(117,66),(109,72))]:
    face([a,b,c],'#897995');line([a,b],'#e6d5fc',1.45)
line(outer,'#d1add3',1.75)
for a in [[A,U,C],[L,W,H],[C,Y,D],[D,Z,F],[X,U]]:line(a,'#987698',1.4)
for w,c in [(5,'#89213b'),(3.4,'#ff5048'),(1.55,'#ffe2af')]:
    for a in [[I,W,X,Y,(88,46)],[G,X,Z,E],[X,(51,58),(54,51)]]:line(a,c,w)
for x,y in [X,Y,W,Z]:
    line([(x,y-9),(x,y+8)],'#ff9b79',1.8);line([(x-6,y),(x+6,y)],'#ffb380',1.6)
    d.ellipse((4*x-10,4*y-10,4*x+10,4*y+10),fill='#fffce6')
im.resize((128,128),Image.Resampling.LANCZOS).save(out/'Command.png')
im=Image.new('RGBA',(256,256));d=ImageDraw.Draw(im)
p=[(int(28+200*t/200),int(141+56*math.sin(6.6*t/200)-44*t/200)) for t in range(201)]
for w,a in [(45,(0,0,0,255)),(28,(240,240,240,255))]:
    d.line(p,fill=a,width=w,joint='curve')
    for x,y in (p[0],p[-1]):d.ellipse((x-w/2,y-w/2,x+w/2,y+w/2),fill=a)
im.resize((64,64),Image.Resampling.LANCZOS).save(out/'Stroke.png')
