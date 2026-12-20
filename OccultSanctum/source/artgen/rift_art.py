# the rift in the floor, drawn at the sanctum's own pixel size (24 px a tile); level 0..1 = how far it is open
import math, random
from PIL import Image, ImageDraw
N=112; C=N/2
def rnd(seed): return random.Random(seed)
R=rnd(44)
K=17                                                        # knots along the gash
mid=[R.uniform(-3.2,3.2) for _ in range(K)]; up=[R.uniform(.72,1.28) for _ in range(K)]; dn=[R.uniform(.72,1.28) for _ in range(K)]
TILT=math.radians(-24)
def rot(x,y): return C+x*math.cos(TILT)-y*math.sin(TILT), C+x*math.sin(TILT)+y*math.cos(TILT)
def outline(level):
    L=34*min(1,level**.55); W=15.5*level**.9; a=[];b=[]
    for i in range(K):
        t=-1+2*i/(K-1); prof=max(0,1-abs(t)**1.9)**.8; zig=(1 if i%2 else -1)*1.5*min(1,level*2)*(prof>0)
        x=t*L; m=mid[i]*(.4+.6*level)
        a.append(rot(x,m-W*prof*up[i]-zig*.8)); b.append(rot(x,m+W*prof*dn[i]-zig*.8))
    return a+b[::-1]
def cracks():
    out=[]; r=rnd(7)
    for ang0 in (8,38,74,112,150,188,221,262,300,334):
        a=math.radians(ang0); d=r.uniform(6,10); p=[]; far=r.uniform(38,53)
        while d<far:
            p.append((d,a)); d+=r.uniform(3,5.5); a+=r.uniform(-.17,.17)
        out.append(p)
        if len(p)>5:
            q=[p[4]]; d,a2=p[4]; s=r.choice((-1,1))
            for _ in range(r.randint(2,4)): d+=r.uniform(2.5,4); a2+=s*r.uniform(.1,.22); q.append((d,a2))
            out.append(q)
    return out
CR=cracks()
PAL=[(14,6,8),(44,12,14),(86,18,16),(140,30,18),(196,58,22),(232,108,32),(250,168,62),(255,222,134)]
def chips():
    r=rnd(19); l=[]
    for _ in range(30):
        a=r.uniform(0,2*math.pi); l.append((a,r.uniform(2,9),r.uniform(1.6,3.4),r.uniform(0,6.3),r.choice([(61,43,44),(74,54,54),(53,37,39),(88,66,64)])))
    return l
CH=chips()
def field(mask):                                           # steps from the edge, inside
    d=[[0]*N for _ in range(N)]; cur=[]
    for y in range(N):
        for x in range(N):
            if mask[y][x]: d[y][x]=99
    for y in range(N):
        for x in range(N):
            if d[y][x]: 
                if any(not mask[y+j][x+i] for i,j in ((1,0),(-1,0),(0,1),(0,-1)) if 0<=x+i<N and 0<=y+j<N): d[y][x]=1; cur.append((x,y))
    k=1
    while cur:
        nx=[]; k+=1
        for x,y in cur:
            for i,j in ((1,0),(-1,0),(0,1),(0,-1)) if k%2 else ((1,0),(-1,0),(0,1),(0,-1),(1,1),(1,-1),(-1,1),(-1,-1)):
                u,v=x+i,y+j
                if 0<=u<N and 0<=v<N and d[v][u]==99: d[v][u]=k; nx.append((u,v))
        cur=nx
    return d
def lava(x,y,ph):
    s=math.sin(x*.42+1.7*math.sin(y*.21+ph))+math.sin(y*.5-x*.17+1.3*math.sin(x*.13-ph)+2)+.7*math.sin((x+y)*.27+ph)
    return s/2.7
def frame(level,f,F=4):
    """-> picture RGBA, mask of the hole (L)"""
    im=Image.new("RGBA",(N,N),(0,0,0,0)); hole=Image.new("L",(N,N),0); ph=f*2*math.pi/F
    if level<=0: return im,hole
    dr=ImageDraw.Draw(im)
    reach=min(1,level*1.5+.12)                             # the cracks run ahead of the gash
    for p in CR:
        n=len(p)
        for i in range(n-1):
            (d0,a0),(d1,a1)=p[i],p[i+1]
            if d0>53*reach: break
            if d1>53*reach: d1=53*reach
            q=1-d0/(53*reach+1e-3)
            A=(C+d0*math.cos(a0),C+d0*math.sin(a0)); B=(C+d1*math.cos(a1),C+d1*math.sin(a1))
            if q>.45: dr.line([(A[0]+1,A[1]+1),(B[0]+1,B[1]+1)],fill=(12,6,8,255),width=2)
            dr.line([A,B],fill=(12,6,8,255),width=2 if q>.4 else 1)
            hot=q+.12*math.sin(ph+i+a0*3)
            if hot>.3: dr.line([A,B],fill=PAL[min(6,2+int(hot*5))]+(255,),width=1)
    if level>.12:
        o=outline(level); hd=ImageDraw.Draw(hole); hd.polygon(o,fill=255)
        m=[[hole.getpixel((x,y))>0 for x in range(N)] for y in range(N)]; d=field(m); px=im.load()
        # the broken edge of the slabs: a lit rim above, dark below; chips of stone thrown up round it
        for y in range(1,N-1):
            for x in range(1,N-1):
                if m[y][x]: continue
                if any(m[y+j][x+i] for i in (-1,0,1) for j in (-1,0,1)): px[x,y]=((104,62,52) if (x*7+y*13)%5 else (74,50,48))+(255,) if m[min(N-1,y+1)][x] or m[y][max(0,x-1)] else (12,7,8,255)
        for a,off,s,sp,c in CH:
            # walk out from the middle to the edge
            r=0
            while r<N/2-2 and m[int(C+r*math.sin(a))][int(C+r*math.cos(a))]: r+=1
            r+=off*(.5+.5*level)
            cx,cy=C+r*math.cos(a),C+r*math.sin(a); s2=s*(.6+.4*level)
            poly=[(cx+s2*math.cos(sp+k*1.57+.3*(k%2)),cy+s2*math.sin(sp+k*1.57+.3*(k%2))) for k in range(4)]
            dr.polygon([(u+1,v+1) for u,v in poly],fill=(12,7,8,255)); dr.polygon(poly,fill=c+(255,))
        for y in range(N):
            for x in range(N):
                if not m[y][x]: continue
                k=d[y][x]; up3=any(y-j>=0 and not m[y-j][x] for j in (1,2,3,4))
                wall=3 if up3 else 1.6                     # the far wall of the gash shows a little
                deep=(k-wall)/3.0+lava(x,y,ph)*1.25+level*.9
                c=0 if k<=1 else (1 if k<=wall and (x+y//2)%4 else 2 if k<=wall else max(2,min(7,int(2.2+deep))))
                px[x,y]=PAL[c]+(255,)
    return im,hole
if __name__=="__main__":
    import sys
    g,o=sys.argv[1:]
    fl=Image.open(g+"/occ_floor_big.png").convert("RGBA"); ci=Image.open(g+"/occ_circle_1.png").convert("RGBA")
    Z=4; W=150; s=Image.new("RGB",(3*W*Z,2*W*Z))
    for i,l in enumerate((1,.8,.6,.4,.22,.08)):
        b=fl.crop((200,200,200+W,200+W)); b.alpha_composite(ci,((W-132)//2,(W-132)//2)); r,_=frame(l,i%4); b.alpha_composite(r,((W-N)//2,(W-N)//2))
        s.paste(b.convert("RGB").resize((W*Z,W*Z),0),((i%3)*W*Z,(i//3)*W*Z))
    s.save(o)
