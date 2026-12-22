"""2.7.8: the folded whip drawn upright pixel by pixel after the user's sketch: the handle lies across the fist, two turns of
the lash in front of it - together on the near side, fanning out on the far side - and a short tail with the popper.
In the hand the top of the picture points where he looks (like the hunter's crossbow).
a letter = a tone: d dark, m mid, l light, h highlight; H/h handle, C cap, P popper; every layer cuts its own outline."""
import os, sys
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from PIL import Image
from pix import Layer, compose
LEA={'d':(42,25,18),'m':(72,44,29),'l':(98,62,41),'h':(126,86,58)}
RED={'d':(58,12,14),'m':(98,20,22),'l':(134,34,32),'h':(168,62,52)}
STEEL={'C':(150,158,158),'c':(88,96,98)}; GOLD={'C':(200,156,64),'c':(132,94,30)}
HND={'A':(62,42,33),'a':(38,25,21)}
END={'P':(204,190,150),'p':(152,134,98),'I':(200,206,206),'i':(116,124,126)}
def layer(rows,pal,x0=0,y0=0):
    L=Layer()
    for y,r in enumerate(rows):
        for x,c in enumerate(r):
            if c!='.' and c!=' ': L.put(x+x0,y+y0,pal[c])
    return L
OUTER=[
"........hhhlll........",
".....lhh......lm......",
"....l...........l.....",
"...l.............l....",
"..m...............l...",
"..l...............m...",
"..l...............l...",
"..m..............l....",
"...l............l.....",
"....m.........ml......",
"......................",
"......................"]
INNER=[
"......................",
"......................",
".......lmmml..........",
".....mm.....mm........",
"....m.........m.......",
"....m.........m.......",
"....d.........m.......",
"....m........m........",
".....m......dm........",
"......................",
"......................",
"......................"]
# the handle: rows 9..10
HAND=[
"......................",
"......................",
"......................",
"......................",
"......................",
"......................",
"......................",
"......................",
"......................",
"...CAAAAAAAAAAC.......",
"...caaaaaaaaaac.......",
"......................"]
TAIL=[
"......................",
"......................",
"......................",
"......................",
"......................",
"......................",
"......................",
"......................",
"......................",
"..............mm......",
"................mPP...",
".................p...."]
TAILS=[["......................"]*9+["..............mm.iI...","................m.....","......................"],
       ["......................"]*10+["..............mm......","................iI...."],
       ["......................"]*10+["......................",".............m........","..............m.......","...............iI....."]]
SIZE=(24,18); OFF=(1,1); GRIP=(7.7,12.4)          # px from the left / from the top: the fist, just behind the handle's middle
def pic(outer,inner,hand,tails,tone,cap):
    pal=dict(tone); pal.update(cap); pal.update(HND); pal.update(END)
    return compose(SIZE,[layer(t,pal,*OFF) for t in tails]+[layer(inner,pal,*OFF),layer(outer,pal,*OFF),layer(hand,pal,*OFF)])
def leather(o=OUTER,i=INNER): return pic(o,i,HAND,[TAIL],LEA,STEEL)
def scourge(o=OUTER,i=INNER): return pic(o,i,HAND,TAILS,RED,GOLD)
def grip(cap,band):
    """the handle in the blow, lying to the right (the lash comes out of its right end); 13 x 4"""
    pal=dict(HND); pal.update(cap)
    r=['CAAAAAAAAAC','caaaaaaaaac'] if not band else ['CAAACAACAAC','caaacaacaac']
    return compose((13,4),[layer(r,pal,1,1)])
if __name__=='__main__':
    from tryon import sheet,S
    out=sys.argv[1]; os.makedirs(out,exist_ok=True)
    def save(im,n,g=None):
        im.save(os.path.join(out,n+'.png'))
        if g: open(os.path.join(out,n+'.grip'),'w').write(f'{g[0]},{round(im.height-g[1],2)}')
    a,b=leather(),scourge(); save(a,'leather_coil',GRIP); save(b,'ritualScourge_coil',GRIP)
    save(grip(STEEL,False),'leather_grip'); save(grip(GOLD,True),'ritualScourge_grip')
    print(a.getbbox(),b.getbbox())
    sheet([('кожаный',a,GRIP),('ритуальная плеть',b,GRIP)],S+'/WhipArt/sk6.png',K=5,cols=2,sk=16)
