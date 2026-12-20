using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace OccultSanctum
{
    /// (0.44.0, the user: the cult lives in the cracks of the rock; the first caves were long narrow ways with dead ends
    /// round square rooms) one broad cave in the middle, with islands of rock standing in it and ways round them; the
    /// great hall and the side rooms are hewn in the rock round the cave and open straight into it. The cave itself is
    /// made the game's way (GenerateCave): rock and floor thrown at random, smoothed till the noise clots, every part cut
    /// off joined by a tunnel, then more tunnels where the way round is long (the game's "extra connections").
    public partial class Layout
    {
        static Layout Cave()
        {
            int hw = Odd(11, 15), hh = N(11, 13);
            int W = N(41, 46), H = N(36, 41), gx = W / 2 + N(-4, 4);
            var l = new Layout { Name = "Пещеры", W = W, H = H, GateX = gx };
            // the hall: at the far end, or nearer the middle - then the cave runs right round it
            int hy = Rn.Next(3) > 0 ? N(H - hh - 5, H - hh - 3) : N(12, H - hh - 8);
            var hall = R(gx - hw / 2, hy, hw, hh);
            var mouth = R(gx - 1, 0, 3, 3);                                                  // the corridor of the way in comes out here
            l.Rects.Add(hall);
            l.Entry = mouth; l.HallRect = hall; l.Circle = new Vector2(gx, hall.yMin + hh / 2); l.Top = hall.yMax - 1;

            // rock everywhere; the hewn parts are fixed: their floor, and rock two tiles thick round them
            var rock = new bool[W, H]; var fixd = new bool[W, H]; var seed = new bool[W, H];
            for (int x = 0; x < W; x++) for (int y = 0; y < H; y++) rock[x, y] = true;
            bool In(int x, int y) => x >= 0 && y >= 0 && x < W && y < H;
            bool Inner(int x, int y) => x >= 1 && y >= 1 && x < W - 1 && y < H - 1;
            void Fix(RectInt r, bool isRock) { for (int x = r.xMin; x < r.xMax; x++) for (int y = r.yMin; y < r.yMax; y++) if (In(x, y)) { fixd[x, y] = true; rock[x, y] = isRock; } }
            RectInt Grow(RectInt r, int k) => R(r.xMin - k, r.yMin - k, r.width + 2 * k, r.height + 2 * k);
            bool Untouched(RectInt r) { for (int x = r.xMin; x < r.xMax; x++) for (int y = r.yMin; y < r.yMax; y++) if (In(x, y) && (fixd[x, y] || seed[x, y])) return false; return true; }
            // the rock walls of two rooms may run into one, but no room stands on a doorway
            bool Clear(RectInt r) { for (int x = r.xMin; x < r.xMax; x++) for (int y = r.yMin; y < r.yMax; y++) if (In(x, y) && (fixd[x, y] && !rock[x, y] || seed[x, y])) return false; return true; }
            void Seed(int cx, int cy, int rad) { for (int x = cx - rad; x <= cx + rad; x++) for (int y = cy - rad; y <= cy + rad; y++) if (Inner(x, y) && (x - cx) * (x - cx) + (y - cy) * (y - cy) <= rad * rad + 1) seed[x, y] = true; }
            Fix(Grow(hall, 2), true); Fix(hall, false);
            Fix(R(gx - 3, 0, 7, 3), true); Fix(mouth, false);
            Seed(gx, 5, 3);

            // a doorway: through the wall (2 thick), out into the cave. d = tiles out from the room, k = across the
            // doorway (-1 and cw are its side walls)
            Vector2Int P(RectInt r, char s, int at, int d, int k) =>
                s == 'w' ? new Vector2Int(r.xMin - d, r.yMin + at + k) : s == 'e' ? new Vector2Int(r.xMax - 1 + d, r.yMin + at + k)
              : s == 'n' ? new Vector2Int(r.xMin + at + k, r.yMax - 1 + d) : new Vector2Int(r.xMin + at + k, r.yMin - d);
            bool TryDoor(RectInt r, char s, int wallLen, int cw, int at)
            {
                const int len = 2;
                if (at < 1 || at + cw > wallLen - 1) return false;
                for (int d = 1; d <= len + 3; d++)                                            // beyond the wall: room for the cave
                    for (int k = 0; k < cw; k++)
                    {
                        var p = P(r, s, at, d, k);
                        if (!Inner(p.x, p.y) || (d > len && fixd[p.x, p.y])) return false;
                    }
                for (int d = 1; d <= len; d++)
                    for (int k = -1; k <= cw; k++)
                    {
                        var p = P(r, s, at, d, k);
                        if (!In(p.x, p.y)) continue;
                        fixd[p.x, p.y] = true; rock[p.x, p.y] = k < 0 || k == cw;
                    }
                var e = P(r, s, at, len + 2, cw / 2); Seed(e.x, e.y, 2);
                return true;
            }
            int Wall(RectInt r, char s) => s == 'w' || s == 'e' ? r.height : r.width;

            // the great hall: a broad way in opposite the altar, others on its sides
            int ways = 0;
            if (TryDoor(hall, 's', hw, 3, hw / 2 - 1)) ways++;
            foreach (char s in new[] { 'w', 'e' })
                if (TryDoor(hall, s, hh, Rn.Next(2) == 0 ? 3 : 2, N(2, hh - 6)) ) ways++;
            if (ways == 0) return null;

            // the side rooms, hewn square in the rock: mostly out by the edges, so the middle is left to the cave
            int want = N(5, 7);
            Vector2 mid = new Vector2(W / 2f, H / 2f);
            for (int tries = 0; tries < 60 && l.Side.Count < want; tries++)
            {
                bool big = Rn.Next(4) == 0;
                int rw = big ? N(8, 10) : N(5, 8), rh = big ? N(7, 9) : N(5, 8);
                if (Mathf.Max(rw, rh) > Mathf.Min(rw, rh) * 3 / 2 + 1) continue;
                RectInt? best = null; float score = float.MaxValue;
                for (int k = 0; k < 24; k++)
                {
                    var c = R(N(2, W - 2 - rw), N(2, H - 2 - rh), rw, rh);
                    if (!Untouched(Grow(c, 1)) || !Clear(Grow(c, 3))) continue;
                    float edge = Mathf.Min(Mathf.Min(c.xMin, W - c.xMax), Mathf.Min(c.yMin, H - c.yMax)) + (float)Rn.NextDouble() * 2.5f;
                    if (edge < score) { score = edge; best = c; }
                }
                if (best == null) continue;
                var room = best.Value;
                var fixWas = (bool[,])fixd.Clone(); var rockWas = (bool[,])rock.Clone();
                Fix(Grow(room, 2), true); Fix(room, false);
                var to = mid - room.center;
                char sx = to.x < 0 ? 'w' : 'e', sy = to.y < 0 ? 's' : 'n';
                var sides = Mathf.Abs(to.x) > Mathf.Abs(to.y) ? new List<char> { sx, sy } : new List<char> { sy, sx };
                if (Rn.Next(4) == 0) sides.Reverse();
                bool door = false; char first = ' ';
                foreach (char s in sides)
                {
                    int wl = Wall(room, s), cw = wl >= 7 && Rn.Next(3) == 0 ? 3 : 2;
                    if (TryDoor(room, s, wl, cw, Rn.Next(3) > 0 ? (wl - cw) / 2 : N(1, wl - 1 - cw)) || TryDoor(room, s, wl, 2, (wl - 2) / 2)) { door = true; first = s; break; }
                }
                if (!door)                                                                    // no way into it: give its rock back
                { fixd = fixWas; rock = rockWas; continue; }
                if (Rn.Next(4) == 0) foreach (char s in sides) if (s != first && TryDoor(room, s, Wall(room, s), 2, (Wall(room, s) - 2) / 2)) break;   // now and then a second door
                l.Side.Add(room); l.Rects.Add(room);
            }
            if (l.Side.Count < 4) return null;

            // the cave: noise, more floor than rock, then smoothed (the game's own rule, its smoothValue 4)
            int fill = N(36, 41);
            for (int x = 0; x < W; x++) for (int y = 0; y < H; y++)
                if (!fixd[x, y]) rock[x, y] = !Inner(x, y) || (!seed[x, y] && Rn.Next(100) < fill + (x < 3 || y < 3 || x > W - 4 || y > H - 4 ? 25 : 0));
            void Smooth()
            {
                var nx = (bool[,])rock.Clone();
                for (int x = 1; x < W - 1; x++) for (int y = 1; y < H - 1; y++)
                {
                    if (fixd[x, y] || seed[x, y]) continue;
                    int c = 0;
                    for (int dx = -1; dx <= 1; dx++) for (int dy = -1; dy <= 1; dy++) if ((dx != 0 || dy != 0) && rock[x + dx, y + dy]) c++;
                    if (c > 4) nx[x, y] = true; else if (c < 4) nx[x, y] = false;
                }
                rock = nx;
            }
            for (int it = 0; it < 4; it++) Smooth();

            // the parts of the floor (or of the rock), each on its own (4-connected)
            var lab = new int[W, H];
            List<List<Vector2Int>> Parts(bool ofRock)
            {
                var parts = new List<List<Vector2Int>>();
                for (int x = 0; x < W; x++) for (int y = 0; y < H; y++) lab[x, y] = -1;
                var st = new Stack<Vector2Int>();
                for (int x = 0; x < W; x++) for (int y = 0; y < H; y++)
                {
                    if (rock[x, y] != ofRock || lab[x, y] >= 0) continue;
                    var part = new List<Vector2Int>(); int id = parts.Count; parts.Add(part);
                    lab[x, y] = id; st.Push(new Vector2Int(x, y));
                    while (st.Count > 0)
                    {
                        var p = st.Pop(); part.Add(p);
                        foreach (var d in Dirs)
                        {
                            int qx = p.x + d.x, qy = p.y + d.y;
                            if (In(qx, qy) && rock[qx, qy] == ofRock && lab[qx, qy] < 0) { lab[qx, qy] = id; st.Push(new Vector2Int(qx, qy)); }
                        }
                    }
                }
                return parts;
            }
            bool HasFixed(List<Vector2Int> part) { foreach (var p in part) if (fixd[p.x, p.y]) return true; return false; }
            void Dig(int x, int y, int rad)                                                    // a round of floor, like the game's DrawCircle
            {
                for (int i = -rad; i <= rad; i++) for (int j = -rad; j <= rad; j++)
                    if (i * i + j * j <= rad * rad + 1 && Inner(x + i, y + j) && !fixd[x + i, y + j]) rock[x + i, y + j] = false;
            }
            // the crumbs: small pockets of floor on their own turn to rock, small lumps of rock to floor
            foreach (var part in Parts(false)) if (part.Count < 14 && !HasFixed(part)) foreach (var p in part) rock[p.x, p.y] = true;
            foreach (var part in Parts(true)) if (part.Count < 5 && !HasFixed(part)) foreach (var p in part) rock[p.x, p.y] = false;

            // every part joined to the one with the way in: the shortest way through the rock to the nearest other part
            var prev = new int[W, H];
            for (int guard = 0; guard < 80; guard++)
            {
                var parts = Parts(false);
                if (parts.Count <= 1) break;
                int main = lab[gx, 0];
                if (main < 0) return null;
                for (int x = 0; x < W; x++) for (int y = 0; y < H; y++) prev[x, y] = -2;
                var q = new Queue<Vector2Int>();
                foreach (var p in parts[main]) { prev[p.x, p.y] = -1; q.Enqueue(p); }
                Vector2Int? found = null;
                while (q.Count > 0 && found == null)
                {
                    var p = q.Dequeue();
                    foreach (var d in Dirs)
                    {
                        int qx = p.x + d.x, qy = p.y + d.y;
                        if (!Inner(qx, qy) || prev[qx, qy] != -2 || (fixd[qx, qy] && rock[qx, qy])) continue;
                        prev[qx, qy] = p.x * H + p.y;
                        if (!rock[qx, qy] && lab[qx, qy] != main) { found = new Vector2Int(qx, qy); break; }
                        q.Enqueue(new Vector2Int(qx, qy));
                    }
                }
                if (found == null) return null;                                               // a part no tunnel reaches: a spoilt plan
                for (int i = prev[found.Value.x, found.Value.y]; i >= 0; )
                {
                    int x = i / H, y = i % H;
                    if (lab[x, y] == main) break;
                    Dig(x, y, 2);
                    i = prev[x, y];
                }
            }

            int[,] Dist(int sx0, int sy0)                                                      // steps over the floor from a tile
            {
                var ds = new int[W, H]; for (int x = 0; x < W; x++) for (int y = 0; y < H; y++) ds[x, y] = -1;
                var q = new Queue<Vector2Int>(); ds[sx0, sy0] = 0; q.Enqueue(new Vector2Int(sx0, sy0));
                while (q.Count > 0)
                {
                    var p = q.Dequeue();
                    foreach (var d in Dirs) { int qx = p.x + d.x, qy = p.y + d.y; if (In(qx, qy) && !rock[qx, qy] && ds[qx, qy] < 0) { ds[qx, qy] = ds[p.x, p.y] + 1; q.Enqueue(new Vector2Int(qx, qy)); } }
                }
                return ds;
            }
            // the ways round: where the cave comes to an end and more of it lies close behind the rock, but far on foot,
            // a tunnel joins them (the farthest ends first)
            void Loops()
            {
                var tried = new HashSet<Vector2Int>();
                for (int made = 0, g = 0; made < 7 && g < 24; g++)
                {
                    var ds = Dist(gx, 0);
                    Vector2Int? end = null; int far = 12;
                    for (int x = 1; x < W - 1; x++) for (int y = 1; y < H - 1; y++)
                    {
                        if (rock[x, y] || fixd[x, y] || ds[x, y] <= far) continue;
                        bool top = true;
                        for (int i = -2; i <= 2 && top; i++) for (int j = -2; j <= 2 && top; j++) if (In(x + i, y + j) && !rock[x + i, y + j] && ds[x + i, y + j] > ds[x, y]) top = false;
                        if (!top || tried.Any(t => Mathf.Abs(t.x - x) + Mathf.Abs(t.y - y) < 5)) continue;
                        far = ds[x, y]; end = new Vector2Int(x, y);
                    }
                    if (end == null) break;
                    var e = end.Value; tried.Add(e);
                    var near = Dist(e.x, e.y);
                    // through the rock only, up to 9 tiles of it
                    for (int x = 0; x < W; x++) for (int y = 0; y < H; y++) prev[x, y] = -2;
                    var depth = new int[W, H]; var q = new Queue<Vector2Int>();
                    for (int x = e.x - 3; x <= e.x + 3; x++) for (int y = e.y - 3; y <= e.y + 3; y++)
                        if (In(x, y) && !rock[x, y] && !fixd[x, y] && near[x, y] >= 0 && near[x, y] <= 4) { prev[x, y] = -1; q.Enqueue(new Vector2Int(x, y)); }
                    Vector2Int? hit = null;
                    while (q.Count > 0 && hit == null)
                    {
                        var p = q.Dequeue(); if (depth[p.x, p.y] > 9) break;
                        foreach (var d in Dirs)
                        {
                            int qx = p.x + d.x, qy = p.y + d.y;
                            if (!Inner(qx, qy) || prev[qx, qy] != -2 || fixd[qx, qy]) continue;
                            if (!rock[qx, qy]) { if (near[qx, qy] >= 20 && depth[p.x, p.y] > 0) { prev[qx, qy] = p.x * H + p.y; hit = new Vector2Int(qx, qy); break; } continue; }
                            prev[qx, qy] = p.x * H + p.y; depth[qx, qy] = depth[p.x, p.y] + 1; q.Enqueue(new Vector2Int(qx, qy));
                        }
                    }
                    if (hit == null) continue;
                    for (int i = prev[hit.Value.x, hit.Value.y]; i >= 0; i = prev[i / H, i % H]) if (rock[i / H, i % H]) Dig(i / H, i % H, 1);
                    made++;
                }
            }
            Loops();

            // islands: a lump of rock in the middle of every great empty stretch of the cave
            int isles = 0;
            for (int k = 0; k < 400 && isles < 5; k++)
            {
                int x = N(4, W - 8), y = N(5, H - 8), iw = N(2, 4), ih = N(2, 4); bool open = true;
                for (int i = -3; i < iw + 3 && open; i++) for (int j = -3; j < ih + 3 && open; j++)
                    if (!Inner(x + i, y + j) || fixd[x + i, y + j] || rock[x + i, y + j]) open = false;
                if (!open || (Mathf.Abs(x - gx) < 4 && y < 9)) continue;
                int cut = iw * ih > 4 ? Rn.Next(5) : 4;
                for (int i = 0; i < iw; i++) for (int j = 0; j < ih; j++)
                    if (!(cut == 0 && i == 0 && j == 0 || cut == 1 && i == iw - 1 && j == 0 || cut == 2 && i == 0 && j == ih - 1 || cut == 3 && i == iw - 1 && j == ih - 1)) rock[x + i, y + j] = true;
                isles++;
            }

            // no narrow ways: where the cave is less than three tiles wide it is dug wider
            for (int it = 0; it < 3; it++)
            {
                var thin = new List<Vector2Int>();
                for (int x = 1; x < W - 1; x++) for (int y = 1; y < H - 1; y++)
                {
                    if (rock[x, y] || fixd[x, y]) continue;
                    bool ok = false;
                    for (int ox = -2; ox <= 0 && !ok; ox++) for (int oy = -2; oy <= 0 && !ok; oy++)
                    {
                        ok = true;
                        for (int i = 0; i < 3 && ok; i++) for (int j = 0; j < 3 && ok; j++) if (!In(x + ox + i, y + oy + j) || rock[x + ox + i, y + oy + j]) ok = false;
                    }
                    if (!ok) thin.Add(new Vector2Int(x, y));
                }
                if (thin.Count == 0) break;
                foreach (var p in thin) Dig(p.x, p.y, 1);
            }

            // tidying the rock, as the game does after its own caves: no rock one tile thin between two floors, no lone
            // rock teeth, no floor that meets only at a corner, no one-tile dead ends
            bool Free(int x, int y) => Inner(x, y) && !fixd[x, y];
            bool Rk(int x, int y) => !In(x, y) || rock[x, y];
            for (int pass2 = 0; pass2 < 8; pass2++)
            {
                bool changed = false;
                for (int x = 1; x < W - 1; x++) for (int y = 1; y < H - 1; y++)
                {
                    if (!Free(x, y)) continue;
                    int walls = (Rk(x - 1, y) ? 1 : 0) + (Rk(x + 1, y) ? 1 : 0) + (Rk(x, y - 1) ? 1 : 0) + (Rk(x, y + 1) ? 1 : 0);
                    if (rock[x, y])
                    {
                        bool thin = (!Rk(x - 1, y) && !Rk(x + 1, y)) || (!Rk(x, y - 1) && !Rk(x, y + 1));
                        if (thin || walls <= 1) { rock[x, y] = false; changed = true; }
                    }
                    else if (walls >= 3) { rock[x, y] = true; changed = true; }
                }
                for (int x = 0; x < W - 1; x++) for (int y = 0; y < H - 1; y++)                  // floor meeting floor only at a corner
                {
                    bool a = rock[x, y], b = rock[x + 1, y], c = rock[x, y + 1], d = rock[x + 1, y + 1];
                    if (a == d && b == c && a != b)
                    {
                        if (a) { if (Free(x, y)) rock[x, y] = false; else if (Free(x + 1, y + 1)) rock[x + 1, y + 1] = false; else continue; }
                        else { if (Free(x + 1, y)) rock[x + 1, y] = false; else if (Free(x, y + 1)) rock[x, y + 1] = false; else continue; }
                        changed = true;
                    }
                }
                if (!changed) break;
            }

            // what is left cut off: cave crumbs to rock; a hewn part cut off spoils the plan
            {
                var parts = Parts(false); int main = lab[gx, 0];
                if (main < 0) return null;
                for (int i = 0; i < parts.Count; i++)
                {
                    if (i == main) continue;
                    if (HasFixed(parts[i])) return null;
                    foreach (var p in parts[i]) rock[p.x, p.y] = true;
                }
            }

            l.Raw = new bool[W, H]; l.CaveMask = new bool[W, H]; int caveN = 0;
            for (int x = 0; x < W; x++) for (int y = 0; y < H; y++)
            {
                l.Raw[x, y] = !rock[x, y];
                var v = new Vector2Int(x, y);
                bool hewn = mouth.Contains(v) || hall.Contains(v);
                foreach (var r in l.Side) if (r.Contains(v)) hewn = true;
                l.CaveMask[x, y] = !rock[x, y] && !hewn;
                if (l.CaveMask[x, y]) caveN++;
            }
            if (caveN < 260) return null;                                                     // (too little cave left between the rooms)
            l.Name = "Пещеры (" + l.Side.Count + " комнат)";
            return l;
        }

        static readonly Vector2Int[] Dirs = { new Vector2Int(0, 1), new Vector2Int(0, -1), new Vector2Int(-1, 0), new Vector2Int(1, 0) };

        /// roomy places of the cave spread far from one another (the rounds of the patrols go by them)
        public List<Vector2Int> CaveSpots(int n)
        {
            var l = new List<Vector2Int>();
            if (CaveMask == null) return l;
            var roomy = new List<Vector2Int>();
            for (int x = 1; x < W - 1; x++) for (int y = 1; y < H - 1; y++)
            {
                if (!IsCave(x, y)) continue;
                bool ok = true;
                for (int i = -1; i <= 1 && ok; i++) for (int j = -1; j <= 1 && ok; j++) if (!IsCave(x + i, y + j)) ok = false;
                if (ok) roomy.Add(new Vector2Int(x, y));
            }
            var at = new Vector2Int(GateX, ShiftY);
            while (l.Count < n && roomy.Count > 0)
            {
                var best = roomy.OrderByDescending(p => l.Concat(new[] { at }).Min(q => (p - q).sqrMagnitude)).First();
                if (l.Count > 0 && l.Min(q => (best - q).sqrMagnitude) < 25) break;
                l.Add(best); roomy.Remove(best);
            }
            return l;
        }

        // ------------------------------------------------------------------ the shapes of the rooms
        /// (0.44.0, the user: the rooms are always the same) a side room is not always a plain square: its corners cut,
        /// its corners built out so that it is a cross, pillars, buttresses with niches between them. Every shape is the
        /// same on both sides of both axes, so it suits a door in any wall; nothing is built by a doorway
        public void ShapeRooms(System.Random rnd)
        {
            foreach (var r in Side)
            {
                if (Holes.Any(h => r.Overlaps(h))) continue;
                int w = r.width, h2 = r.height, m = Mathf.Min(w, h2);
                // (the twins of the complex, mirrored across its axis, get the same shape)
                int key = CaveMask != null ? rnd.Next(1000) : Mathf.Min(r.xMin, 2 * GateX - (r.xMax - 1)) * 31 + r.yMin * 7 + w + shapeSalt;
                var kinds = new List<int> { 0, 1, 1 };
                if (m >= 7) kinds.AddRange(new[] { 2, 3, 4, 4 });
                if (w >= 8 && h2 >= 7 || w >= 7 && h2 >= 8) kinds.AddRange(new[] { 5, 5 });
                int kind = kinds[Mathf.Abs(key) % kinds.Count];
                var put = new List<Vector2Int>();
                void Four(int u, int v) { foreach (int x in new[] { u, w - 1 - u }) foreach (int y in new[] { v, h2 - 1 - v }) put.Add(new Vector2Int(r.xMin + x, r.yMin + y)); }
                switch (kind)
                {
                    case 1: Four(0, 0); break;                                                // the corners cut
                    case 2: Four(0, 0); Four(1, 0); Four(0, 1); break;                        // cut deeper
                    case 3: Four(0, 0); Four(1, 0); Four(0, 1); Four(1, 1); break;            // a cross
                    case 4: Four(0, h2 / 2 - 2 > 0 ? h2 / 2 - 2 : 1); Four(w / 2 - 2 > 0 ? w / 2 - 2 : 1, 0); break;   // buttresses, niches between them
                    case 5: Four(2, 2); break;                                                // four pillars
                }
                if (put.Count == 0) continue;
                // the doors: tiles of the room with floor beyond its edge
                var doors = new List<Vector2Int>();
                for (int x = r.xMin; x < r.xMax; x++) { if (Floor(x, r.yMin - 1)) doors.Add(new Vector2Int(x, r.yMin)); if (Floor(x, r.yMax)) doors.Add(new Vector2Int(x, r.yMax - 1)); }
                for (int y = r.yMin; y < r.yMax; y++) { if (Floor(r.xMin - 1, y)) doors.Add(new Vector2Int(r.xMin, y)); if (Floor(r.xMax, y)) doors.Add(new Vector2Int(r.xMax - 1, y)); }
                if (put.Any(p => doors.Any(d => Mathf.Abs(d.x - p.x) <= 1 && Mathf.Abs(d.y - p.y) <= 1)))
                {
                    if (kind == 5 || CaveMask == null) continue;
                    put = new List<Vector2Int>(); Four(0, 0);                                  // the smallest shape, if that fits
                    if (put.Any(p => doors.Any(d => Mathf.Abs(d.x - p.x) <= 1 && Mathf.Abs(d.y - p.y) <= 1))) continue;
                }
                int n = Holes.Count;
                foreach (var p in put.Distinct()) Holes.Add(R(p.x, p.y, 1, 1));
                Done();
                if (!Connected()) { Holes.RemoveRange(n, Holes.Count - n); Done(); }
            }
        }
        static int shapeSalt;

        /// for the layout check outside the game: a cave plan alone, with its way in, or null if it came out spoilt
        public static Layout TestCave(System.Random rnd)
        {
            Rn = rnd;
            var l = Cave()?.Done();
            if (l == null || !l.Floor(l.GateX, 0) || !l.Connected()) return null;
            l.ShapeRooms(rnd);
            return l.WithEntrance(rnd);
        }
    }
}
