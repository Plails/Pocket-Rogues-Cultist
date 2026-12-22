"""pixel-art helpers in the game's weapon style: 1 px pure black outline (4-neighbours), 1-2 px cores, 3-4 tones,
light from the upper left"""
import math
from PIL import Image

BLACK = (0, 0, 0, 255)
LIGHT = (-0.7071, -0.7071)

def pixel_perfect(pts):
    """drop L-corner doubles so a 1 px line steps diagonally like hand-drawn pixel art"""
    out = []
    for p in pts:
        if out and out[-1] == p: continue
        out.append(p)
    i = 1
    while i < len(out) - 1:
        a, b, c = out[i - 1], out[i], out[i + 1]
        if abs(a[0] - c[0]) == 1 and abs(a[1] - c[1]) == 1 and (a[0] == b[0] or a[1] == b[1]) and (c[0] == b[0] or c[1] == b[1]):
            del out[i]
        else:
            i += 1
    return out

def trace(f, t0, t1, steps=800):
    """pixels along a curve f(t) -> (x, y), 8-connected, pixel-perfect; returns [(x, y, t)]"""
    raw = []
    for k in range(steps + 1):
        t = t0 + (t1 - t0) * k / steps
        x, y = f(t); p = (int(math.floor(x + 0.5)), int(math.floor(y + 0.5)))
        if not raw or raw[-1][0] != p: raw.append((p, t))
    pts = pixel_perfect([p for p, _ in raw])
    tmap = {}
    for p, t in raw: tmap.setdefault(p, t)
    return [(x, y, tmap.get((x, y), 0)) for x, y in pts]

class Layer:
    """one piece (drawn over the earlier ones): its core pixels with colours; its own outline cuts what is under it"""
    def __init__(self): self.px = {}
    def put(self, x, y, col): self.px[(x, y)] = col
    def thick(self, x, y, col): self.px[(x, y)] = col

def compose(size, layers, outline=True):
    im = Image.new('RGBA', size, (0, 0, 0, 0))
    W, H = size
    for L in layers:
        if outline:
            for (x, y) in L.px:
                for dx, dy in ((1, 0), (-1, 0), (0, 1), (0, -1)):
                    q = (x + dx, y + dy)
                    if q not in L.px and 0 <= q[0] < W and 0 <= q[1] < H: im.putpixel(q, BLACK)
        for (x, y), col in L.px.items():
            if 0 <= x < W and 0 <= y < H: im.putpixel((x, y), col + (255,) if len(col) == 3 else col)
    return im

def tone_by_normal(nx, ny, tones):
    """tones = (dark, mid, light): the side facing the light is light"""
    d = nx * LIGHT[0] + ny * LIGHT[1]
    return tones[2] if d > 0.35 else (tones[0] if d < -0.35 else tones[1])
