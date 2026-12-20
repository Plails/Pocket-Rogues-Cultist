# the gates of the sanctum (0.45.1, chosen by the user): sharpened stakes set in an arc, an iron hoop across them, seen from
# above like the game's own gates; and the same gates broken down, for a sanctum already visited
# usage: python gate_stakes.py <folder>   ->   occ_gate.png, occ_gate_broken.png
import sys, math, random
from PIL import Image
hx = lambda s: tuple(int(s[i:i+2], 16) for i in (0, 2, 4))
WOOD = [hx(c) for c in "130c07 1f140d 2f2016 42301f 573f2c 6e523a".split()]
IRON = [hx(c) for c in "15191c 1c2226 242b2f 303a3e 3f4a4e 566266".split()]
black = lambda *a: '#'

class G:
    def __init__(s, seed=1, rx=22.5, ry=15.5, yc=16.5): s.p = {}; s.r = random.Random(seed); s.rx, s.ry, s.yc = rx, ry, yc
    def put(s, u, y, c):
        if u >= 0: s.p[(int(u), int(y))] = c
    def tone(s, ramp, v): return ramp[max(0, min(5, int(round(v))))]
    def polar(s, u, y):
        """distance inward from the arc's outer edge, and the angle: 0 = the side, 90 = the middle of the top"""
        a, b = u + .5, s.yc - (y + .5); e = math.hypot(a / s.rx, b / s.ry); r = math.hypot(a, b)
        return (r / e - r if e else 99), math.degrees(math.atan2(b / s.ry, a / s.rx))
    def at(s, ang, d=0):
        t = math.radians(ang); x, y = s.rx * math.cos(t), s.ry * math.sin(t); r = math.hypot(x, y); k = (r - d) / r; return x * k, s.yc - y * k

S4 = [(i + .5) / 4 for i in range(4)]

class B(G):
    def normal(s, ang):
        t = math.radians(ang); nx, ny = math.cos(t) / s.rx, -math.sin(t) / s.ry; n = math.hypot(nx, ny); return nx / n, ny / n
    def lump(s, test, shade, lo=-9, hi=28):
        """test(x, y) -> inside?; shade(x, y) -> a colour; a black line is drawn round the lump"""
        m = {(u, y) for u in range(0, 27) for y in range(lo, hi) if sum(test(u + i, y + j) for i in S4 for j in S4) >= 8}
        for (u, y) in m:
            for a, b in ((1, 0), (-1, 0), (0, 1), (0, -1)):
                if u + a >= 0 and (u + a, y + b) not in m: s.put(u + a, y + b, '#')
        for (u, y) in m: s.put(u, y, shade(u + .5, y + .5))
        return m
    def board(s, ang, w, out, inn, ramp, tone, tip=0, rnd=1.2, narrow=.85, crack=True):
        """a board or stake set across the arc at an angle: sticks out by `out`, goes in by `inn`"""
        (px, py), (nx, ny) = s.at(ang), s.normal(ang); tx, ty = ny, -nx                          # along / across
        def loc(x, y): return (x - px) * nx + (y - py) * ny, (x - px) * tx + (y - py) * ty
        def half(al): k = (al + inn) / (out + inn); return w / 2 * (narrow + (1 - narrow) * k)
        def test(x, y):
            al, ac = loc(x, y)
            if not -inn <= al <= out: return False
            h = half(al)
            if tip: h = min(h, max(0, (out - al)) * h / tip + .25)
            else:
                e = min(out - al, al + inn)
                if e < rnd: h -= rnd - e
            return abs(ac) <= h
        def shade(x, y):
            al, ac = loc(x, y); h = half(al); q = ac / h * (1 if ty < 0 or ang > 89 else 1); v = tone
            lit = q * (1 if tx * -1 + ty * -.6 > 0 else -1)                                       # the side turned up and to the middle
            if ang > 89: lit = .3 if abs(q) < .5 else -.4
            v += 1.0 if lit > .35 else -1.0 if lit < -.4 else 0
            if out - al < 1.1 and not tip: v += .8
            if al + inn < 1.6: v -= 1
            if crack and abs(q) < .16 and int(al * 1.3 + ang) % 4 in (1, 2): v -= 1.2
            return s.tone(ramp, v)
        return s.lump(test, shade)
    def bough(s, pts, w0, w1, ramp, tone):
        seg = list(zip(pts, pts[1:])); L_ = [math.dist(a, b) for a, b in seg]; tot = sum(L_)
        def near(x, y):
            best = (99, 0, 0); run = 0
            for (a, b), l in zip(seg, L_):
                t = max(0, min(1, ((x - a[0]) * (b[0] - a[0]) + (y - a[1]) * (b[1] - a[1])) / l / l)); cx, cy = a[0] + (b[0] - a[0]) * t, a[1] + (b[1] - a[1]) * t; q = math.hypot(x - cx, y - cy)
                if q < best[0]: best = (q, (run + t * l) / tot, (cy - y) + .35 * (cx - x))
                run += l
            return best
        def test(x, y): q, t, _ = near(x, y); return q <= (w0 + (w1 - w0) * t) / 2
        def shade(x, y):
            q, t, up = near(x, y); h = (w0 + (w1 - w0) * t) / 2; v = tone + (1.1 if up > h * .3 else -1.1 if up < -h * .35 else 0) - (.8 if int(t * tot) % 5 == 2 and abs(up) < h * .5 else 0); return s.tone(ramp, v)
        return s.lump(test, shade)
    def hoop(s, d1, d2, ramp, a0=0, studs=()):
        """an iron hoop or a strap nailed across the pieces; it goes only where there is wood"""
        for u in range(27):
            for y in range(-4, 27):
                d, a = s.polar(u, y)
                if d1 <= d < d2 and a >= a0 and s.p.get((u, y)) is not None: s.put(u, y, s.tone(ramp, 4.4 if d < (d1 + d2) / 2 else 2))
        for a in studs: x, y = s.at(a, (d1 + d2) / 2); s.put(max(0, int(x)), int(y), ramp[5])
    def way(s, d0, f=black, y0=14, k=3.6):
        for u in range(22):
            for y in range(27):
                d, a = s.polar(u, y)
                if d > d0 and y + .5 < y0 + k * (u / 21) ** 2 and (u, y) not in s.p: s.put(u, y, f(u, y, d, a))


def draw(left, right, dim=1.0):
    """both halves on one picture: black joints, a soft dark rim"""
    U = 26; y0 = min(y for h in (left, right) for _, y in h.p); H = max(y for h in (left, right) for _, y in h.p) - y0 + 5; full = {}
    for (u, y), c in left.p.items(): full[(U + 1 - u, y - y0 + 2)] = c
    for (u, y), c in right.p.items(): full[(U + 2 + u, y - y0 + 2)] = c
    n4 = ((1, 0), (-1, 0), (0, 1), (0, -1)); solid = set(full) | {(x + a, y + b) for (x, y), c in full.items() if c != '#' for a, b in n4}
    im = Image.new("RGBA", (2 * U + 4, H), (0, 0, 0, 0)); inside = lambda q: 0 <= q[0] < im.width and 0 <= q[1] < im.height
    for q in {(x + a, y + b) for x, y in solid for a, b in n4} - solid:
        if inside(q): im.putpixel(q, (0, 0, 0, 130))
    for q in solid:
        c = full.get(q, '#')
        if inside(q): im.putpixel(q, ((0, 0, 0) if c == '#' else tuple(int(k * dim) for k in c)) + (255,))
    return im

def whole():
    g = B(2, rx=20, ry=11.5, yc=16); g.way(4)
    for a, o, v in ((-8, 1.6, 2.9), (13, 3.4, 3.2), (31, 2.4, 2.7), (48, 4, 3.2), (66, 2.8, 2.8), (90, 4.6, 3.1)): g.board(a, 6.2 if a < 90 else 7, o + 1.2, 5.2, WOOD, v, tip=4)
    g.hoop(1, 3, IRON, a0=-12, studs=(13, 48, 90)); return g

def broken(side):
    """snapped stakes, the hoop torn in two, splinters and stakes heaped in the way; the two halves differ"""
    g = B(5 + side, rx=20, ry=11.5, yc=16); g.way(4)
    if side == 0: S = ((-8, 1.2, 4, 2.9), (13, -.6, 0, 3), (35, 3.4, 4, 2.7), (51, -1.6, 0, 2.9), (67, .4, 0, 2.8))
    else: S = ((-8, -.4, 0, 2.9), (11, 3.6, 4, 3.1), (30, -.2, 0, 2.7), (47, 1.2, 0, 3.1), (72, -1.8, 0, 2.8))
    for a, o, t, v in S: g.board(a, 6.2, o + 1.2, 5.2, WOOD, v, tip=t, rnd=.4)
    g.board(90, 7, .8, 5.2, WOOD, 3, rnd=.4)
    g.hoop(1, 3, IRON, a0=-12 if side else 28)
    for (u, y), c in list(g.p.items()):                                                # the snapped ends are ragged
        if c != '#' and (u, y - 1) in g.p and g.p[(u, y - 1)] == '#' and (u * 5 + y * 3 + side) % 4 == 0 and (u, y - 2) not in g.p: g.put(u, y, '#')
    if side == 0: P = (((-3, 15.2), (9, 11)), 3.4, 2.2), (((4, 17), (13, 15.4)), 2.8, 1.4), (((14, 19.5), (17, 18.6)), 2, 1.4)
    else: P = (((2, 11.4), (12, 15.6)), 3.4, 1.8), (((-2, 16.6), (5, 17.6)), 2.6, 1.8), (((9, 18.6), (12, 18)), 2, 1.4)
    for pts, w0, w1 in P: g.bough(pts, w0, w1, WOOD, 3.1)
    return g

if __name__ == "__main__":
    out = sys.argv[1]; w = whole(); a = draw(w, w); b = draw(broken(0), broken(1), .82)
    W, H = max(a.width, b.width), max(a.height, b.height)                                # both the same size, standing on the same line
    for n, im in (("occ_gate", a), ("occ_gate_broken", b)):
        c = Image.new("RGBA", (W, H), (0, 0, 0, 0)); c.paste(im, ((W - im.width) // 2, H - im.height)); c.save(f"{out}/{n}.png"); print(n, c.size, c.getbbox())
