"""2.7.9: a smaller folded whip that is really HELD, as the hunter holds his crossbow: the handle goes through the hand and the
hand lies over it. The hand is the game's own (Characters_def_hand_R: a few skin pixels, no fingers), one pixel wider.
The lash comes out of the handle's far end, goes round, passes the hand, makes the second turn inside and hangs out as a thin tail.
The top of the picture points where he looks."""
import os, sys
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from PIL import Image
from pix import compose
from whip_upright import layer, LEA, RED, STEEL, GOLD, HND, END
SKIN={'b':(136,99,73),'c':(92,67,51),'h':(160,118,88),'o':(20,12,12)}
def pict(rows,p):
    im=Image.new('RGBA',(max(map(len,rows)),len(rows)))
    for y,r in enumerate(rows):
        for x,c in enumerate(r):
            if c in p: im.putpixel((x,y),p[c]+(255,))
    return im
def build(rows_list,p,size,off=(1,1)): return compose(size,[layer(r,p,*off) for r in rows_list])
def pal(tone,cap):
    p=dict(tone); p.update(cap); p.update(HND); p.update(END); return p
HAND=pict(["........","........","..ooo...",".ohbbo..",".obbbo..",".ocbco..","..ooo...","........","........"],SKIN)
E="................"
TOP=[
"....lhhll.......",
"..lm.....lm.....",
".l.........l....",
".m..........l...",
".l..........m...",
".m..........l...",
"..l.........l...",
"............m...",
"CAAAAAAAAACm....",
"caaaaaaaaac....."]
IN=[E,E,
"....mlmmm.......",
"...m.....m......",
"...d......m.....",
"...m......m.....",
"....d.....d.....",
".........m......"]
TAIL=[E]*10+["..........m.....","...........mm...",".............md."]
BARB1=[E]*10+["..........m.....","...........mm...",".............I.."]
BARB2=[E]*10+["..........m.....","..........m.....","..........m.....","..........I....."]
def leather(): return build([TAIL,IN,TOP],pal(LEA,STEEL),(18,16))
def scourge(): return build([BARB2,BARB1,IN,TOP],pal(RED,GOLD),(18,16))
def grip(cap,band):
    """the handle in the blow, lying to the right (the lash comes out of its right end); 14 x 4"""
    r=['CAAAAAAAAAAC','caaaaaaaaaac'] if not band else ['CAAACAACAAAC','caaacaacaaac']
    return compose((14,4),[layer(r,pal({},cap),1,1)])
GRIP=(6-1.28,10-0.46)                            # px from the left / top: the game's holding point, a little aside of the middle of the hand
if __name__=='__main__':
    out=sys.argv[1]; os.makedirs(out,exist_ok=True); a,b=leather(),scourge()
    for im,n in ((a,'leather_coil'),(b,'ritualScourge_coil')):
        im.save(os.path.join(out,n+'.png')); open(os.path.join(out,n+'.grip'),'w').write(f'{GRIP[0]:.2f},{im.height-GRIP[1]:.2f}')
    grip(STEEL,False).save(os.path.join(out,'leather_grip.png')); grip(GOLD,True).save(os.path.join(out,'ritualScourge_grip.png'))
    HAND.save(os.path.join(out,'hand_grip.png'))
    try:
        from rigview import sheet,S                  # a try-on on the hero, only where the test frames are
        sheet([('кожаный',a,GRIP,HAND),('плеть',b,GRIP,HAND)],S+'/WhipArt/k2.png',K=6,cols=2,sk=11)
    except (ImportError,OSError): pass
