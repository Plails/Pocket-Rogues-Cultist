# pictures for the game: the rift in 21 steps x 4 frames (one sheet), the burning pentagram in 8 steps, the map mark
import sys,math
sys.path.insert(0,sys.argv[2])
from rift_art import frame,N
from PIL import Image,ImageDraw,ImageChops
out=sys.argv[1]; LV=20; F=4
sh=Image.new("RGBA",(N*F,N*(LV+1)))
for l in range(LV+1):
    for f in range(F):
        im,_=frame(l/LV,f,F); sh.paste(im,(f*N,l*N))
sh.save(out+"/occ_rift.png"); print("rift",sh.size)
c=Image.open(out+"/occ_circle_1.png").convert("RGBA"); a=c.getchannel("A")
tips=[-90+72*i for i in range(5)]
for s in range(8):
    k=(s+1)/8; m=Image.new("L",c.size,0); d=ImageDraw.Draw(m)
    for t in tips: d.pieslice((-40,-40,172,172),t-36.5*k,t+36.5*k,fill=255)
    h=Image.new("RGBA",c.size,(255,108,58,255)); h.putalpha(ImageChops.multiply(a,m)); h.save(f"{out}/occ_circle_hot_{s}.png")
# the mark: a small pentagram in a ring, white so that the map's own colour can be laid on it
Z=4; W=26; m=Image.new("L",(W*Z,W*Z),0); d=ImageDraw.Draw(m); C=W*Z/2; R=C-3*Z/2
d.ellipse((C-R,C-R,C+R,C+R),outline=255,width=2*Z)
p=[(C+(R-Z/2)*math.cos(math.radians(t)),C+(R-Z/2)*math.sin(math.radians(t))) for t in tips]
for i in range(5): d.line([p[i],p[(i+2)%5]],fill=255,width=int(1.6*Z))
m=m.resize((W,W),Image.BOX).point(lambda v:255 if v>110 else 0)
mk=Image.new("RGBA",(W,W),(255,255,255,255)); mk.putalpha(m); mk.save(out+"/occ_mapmark.png")
