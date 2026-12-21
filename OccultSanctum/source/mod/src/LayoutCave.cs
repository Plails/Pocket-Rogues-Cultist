using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace OccultSanctum
{
    /// (0.46.0, the user: the cult came into the cracks of the rock first and hewed its rooms there afterwards; the
    /// cracks are to be made the way the game makes its own caves, crooked cracks and not broad halls or rounded
    /// corridors; every sanctum is made so) first the cracks, by the game's own rule (GenerateCave.GenerateMap): rock
    /// thrown at random over half the ground, smoothed ONCE in place, every crack cut off joined to the rest by a
    /// straight passage between their nearest edges (the game's CreatePassage). Then the great hall is hewn on the
    /// cracks in the middle, and the side rooms on the cracks round it, each opening where a crack runs into its wall.
    public partial class Layout
    {
        // the cracks: how much of the ground is rock at first (the game's tombs: 49 and 51), how much of the ground
        // the cracks may take at most, and how much of them may be broad (in a 6 x 6 square of floor)
        public static int KFill0 = 50, KFill1 = 52, KFloorMax = 52, KBroadMax = 30, KBalance = 65;

        static Layout Cave()
        {
            int W = N(44, 48), H = N(40, 44);
            var rock = new bool[W, H]; var fixd = new bool[W, H];
            bool In(int x, int y) => x >= 0 && y >= 0 && x < W && y < H;
            bool Inner(int x, int y) => x >= 1 && y >= 1 && x < W - 1 && y < H - 1;
            void Fix(RectInt r, bool isRock) { for (int x = r.xMin; x < r.xMax; x++) for (int y = r.yMin; y < r.yMax; y++) if (In(x, y)) { fixd[x, y] = true; rock[x, y] = isRock; } }
            RectInt Grow(RectInt r, int k) => R(r.xMin - k, r.yMin - k, r.width + 2 * k, r.height + 2 * k);
            bool Untouched(RectInt r) { for (int x = r.xMin; x < r.xMax; x++) for (int y = r.yMin; y < r.yMax; y++) if (!In(x, y) || fixd[x, y]) return false; return true; }
            // the rock walls of two rooms may run into one, but no room stands on a doorway
            bool Clear(RectInt r) { for (int x = r.xMin; x < r.xMax; x++) for (int y = r.yMin; y < r.yMax; y++) if (In(x, y) && fixd[x, y] && !rock[x, y]) return false; return true; }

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
            void Dig(int x, int y, int rad)                                                    // a round of floor
            {
                for (int i = -rad; i <= rad; i++) for (int j = -rad; j <= rad; j++)
                    if (i * i + j * j <= rad * rad + 1 && Inner(x + i, y + j) && !fixd[x + i, y + j]) rock[x + i, y + j] = false;
            }
            void Brush(int x, int y)                                                           // the game's DrawCircle(r 1): a cross
            {
                foreach (var d in new[] { Vector2Int.zero, Vector2Int.up, Vector2Int.down, Vector2Int.left, Vector2Int.right })
                    if (Inner(x + d.x, y + d.y) && !fixd[x + d.x, y + d.y]) rock[x + d.x, y + d.y] = false;
            }
            List<Vector2Int> Line(Vector2Int a, Vector2Int b)                                  // the game's GetLine
            {
                var l2 = new List<Vector2Int>();
                int x = a.x, y = a.y, dx = b.x - a.x, dy = b.y - a.y;
                bool inv = false; int step = System.Math.Sign(dx), gstep = System.Math.Sign(dy), lo = System.Math.Abs(dx), hi = System.Math.Abs(dy);
                if (lo < hi) { inv = true; (lo, hi) = (hi, lo); (step, gstep) = (gstep, step); }
                int acc = lo / 2;
                for (int i = 0; i < lo; i++)
                {
                    l2.Add(new Vector2Int(x, y));
                    if (inv) y += step; else x += step;
                    acc += hi;
                    if (acc >= lo) { if (inv) x += gstep; else y += gstep; acc -= lo; }
                }
                l2.Add(b);
                return l2;
            }

            // every part of the floor joined to the one with the anchor (or to the biggest), as the game's
            // ConnectAllRooms does: the nearest tile of another part, and a straight passage to it; where hewn rock
            // stands in the straight way, the passage goes round it
            var prev = new int[W, H]; var orig = new int[W, H];
            bool JoinAll(Vector2Int? anchor)
            {
                for (int guard = 0; guard < 80; guard++)
                {
                    var parts = Parts(false);
                    if (parts.Count <= 1) return true;
                    int main = anchor.HasValue ? lab[anchor.Value.x, anchor.Value.y] : 0;
                    if (!anchor.HasValue) for (int i = 1; i < parts.Count; i++) if (parts[i].Count > parts[main].Count) main = i;
                    if (main < 0) return false;
                    for (int x = 0; x < W; x++) for (int y = 0; y < H; y++) prev[x, y] = -2;
                    var q = new Queue<Vector2Int>();
                    foreach (var p in parts[main]) { prev[p.x, p.y] = -1; orig[p.x, p.y] = p.x * H + p.y; q.Enqueue(p); }
                    Vector2Int? found = null;
                    while (q.Count > 0 && found == null)
                    {
                        var p = q.Dequeue();
                        foreach (var d in Dirs)
                        {
                            int qx = p.x + d.x, qy = p.y + d.y;
                            if (!Inner(qx, qy) || prev[qx, qy] != -2 || (fixd[qx, qy] && rock[qx, qy])) continue;
                            prev[qx, qy] = p.x * H + p.y; orig[qx, qy] = orig[p.x, p.y];
                            if (!rock[qx, qy] && lab[qx, qy] != main) { found = new Vector2Int(qx, qy); break; }
                            q.Enqueue(new Vector2Int(qx, qy));
                        }
                    }
                    if (found == null) return false;                                          // a part no passage reaches
                    var f = found.Value; var from = new Vector2Int(orig[f.x, f.y] / H, orig[f.x, f.y] % H);
                    var straight = Line(from, f);
                    if (straight.All(p => !(fixd[p.x, p.y] && rock[p.x, p.y]))) foreach (var p in straight) Brush(p.x, p.y);
                    else for (int i = prev[f.x, f.y]; i >= 0; i = prev[i / H, i % H]) { Brush(i / H, i % H); if (lab[i / H, i % H] == main) break; }
                }
                return false;
            }

            // ---------------------------------------------------------------- 1. the cracks
            int lot = 0;
            for (; ; lot++)
            {
                if (lot >= 40) return null;
                for (int x = 0; x < W; x++) for (int y = 0; y < H; y++) { fixd[x, y] = false; rock[x, y] = true; }
                int fill = N(KFill0, KFill1);
                for (int x = 1; x < W - 1; x++) for (int y = 1; y < H - 1; y++) rock[x, y] = Rn.Next(100) < fill;
                for (int x = 1; x < W - 1; x++) for (int y = 1; y < H - 1; y++)                // once, in place, as the game
                {
                    int c = 0;
                    for (int dx = -1; dx <= 1; dx++) for (int dy = -1; dy <= 1; dy++) if ((dx != 0 || dy != 0) && rock[x + dx, y + dy]) c++;
                    if (c > 4) rock[x, y] = true; else if (c < 4) rock[x, y] = false;
                }
                foreach (var part in Parts(false)) if (part.Count < 8) foreach (var p in part) rock[p.x, p.y] = true;   // the crumbs
                if (!JoinAll(null)) continue;
                // cracks, not a broad cave: not too much floor, little of it broad
                int floorN = 0, broadN = 0; var broad = new bool[W, H];
                for (int x = 1; x + 6 <= W - 1; x++) for (int y = 1; y + 6 <= H - 1; y++)
                {
                    bool all = true;
                    for (int i = 0; i < 6 && all; i++) for (int j = 0; j < 6 && all; j++) if (rock[x + i, y + j]) all = false;
                    if (all) for (int i = 0; i < 6; i++) for (int j = 0; j < 6; j++) broad[x + i, y + j] = true;
                }
                for (int x = 1; x < W - 1; x++) for (int y = 1; y < H - 1; y++) if (!rock[x, y]) { floorN++; if (broad[x, y]) broadN++; }
                if (floorN * 100 > KFloorMax * (W - 2) * (H - 2) || broadN * 100 > KBroadMax * floorN) continue;
                // and spread over the whole ground, not all in one corner of it
                var quarter = new int[4];
                for (int x = 1; x < W - 1; x++) for (int y = 1; y < H - 1; y++) if (!rock[x, y]) quarter[(x < W / 2 ? 0 : 1) + (y < H / 2 ? 0 : 2)]++;
                if (quarter.Min() * 400 < KBalance * floorN) continue;
                break;
            }
            Lots += lot + 1;

            // ---------------------------------------------------------------- 2. the rooms hewn on the cracks
            Vector2Int P(RectInt r, char s, int at, int d, int k) =>
                s == 'w' ? new Vector2Int(r.xMin - d, r.yMin + at + k) : s == 'e' ? new Vector2Int(r.xMax - 1 + d, r.yMin + at + k)
              : s == 'n' ? new Vector2Int(r.xMin + at + k, r.yMax - 1 + d) : new Vector2Int(r.xMin + at + k, r.yMin - d);
            int Wall(RectInt r, char s) => s == 'w' || s == 'e' ? r.height : r.width;
            // where the cracks come up to a room's wall (just beyond its two tiles of rock): a doorway in the middle of
            // each stretch, the longest stretches first
            List<(char s, int at, int cw, int len)> Openings(RectInt r, string sides)
            {
                var o = new List<(char, int, int, int)>();
                foreach (char s in sides)
                {
                    int wl = Wall(r, s);
                    for (int a = 1; a < wl - 1; )
                    {
                        var p = P(r, s, a, 3, 0);
                        if (!In(p.x, p.y) || rock[p.x, p.y] || fixd[p.x, p.y]) { a++; continue; }
                        int b = a;
                        while (b + 1 < wl - 1) { var p2 = P(r, s, b + 1, 3, 0); if (!In(p2.x, p2.y) || rock[p2.x, p2.y] || fixd[p2.x, p2.y]) break; b++; }
                        int len = b - a + 1, cw = len >= 4 && Rn.Next(3) == 0 ? 3 : 2;
                        int at = Mathf.Clamp((a + b + 1) / 2 - cw / 2, 1, wl - 1 - cw);
                        if (at >= 1) o.Add((s, at, cw, len));
                        a = b + 1;
                    }
                }
                return o.OrderByDescending(t => t.Item4).ToList();
            }
            // the room cut in the rock, two tiles of rock round it, its doorways through that rock out to the cracks
            void Hew(RectInt r, List<(char s, int at, int cw, int len)> doors)
            {
                Fix(Grow(r, 2), true); Fix(r, false);
                foreach (var (s, at, cw, _) in doors)
                {
                    for (int d = 1; d <= 2; d++)
                        for (int k = -1; k <= cw; k++)
                        {
                            var p = P(r, s, at, d, k);
                            if (!In(p.x, p.y)) continue;
                            fixd[p.x, p.y] = true; rock[p.x, p.y] = k < 0 || k == cw;
                        }
                    for (int k = 0; k < cw; k++) { var p = P(r, s, at, 3, k); if (Inner(p.x, p.y) && !fixd[p.x, p.y]) rock[p.x, p.y] = false; }
                }
            }
            // no two doorways of one room side by side
            List<(char s, int at, int cw, int len)> Spread(List<(char s, int at, int cw, int len)> o, int most)
            {
                var got = new List<(char s, int at, int cw, int len)>();
                foreach (var t in o)
                    if (got.Count < most && !got.Any(g => g.s == t.s && Mathf.Abs(g.at - t.at) < 5)) got.Add(t);
                return got;
            }
            int CrackIn(RectInt r) { int n = 0; for (int x = r.xMin; x < r.xMax; x++) for (int y = r.yMin; y < r.yMax; y++) if (In(x, y) && !rock[x, y]) n++; return n; }

            // the great hall, the heart of the cult, in the middle; never a doorway behind the altar
            int hw = Odd(11, 15), hh = N(11, 13);
            RectInt hall = default; List<(char s, int at, int cw, int len)> hallDoors = null; float hallScore = float.MinValue;
            for (int k = 0; k < 60; k++)
            {
                int cx = W / 2 + N(-5, 5), cy = H / 2 + N(-4, 3);
                var c = R(cx - hw / 2, cy - hh / 2, hw, hh);
                if (c.yMin - 2 < 7 || c.yMax + 2 > H - 2 || c.xMin - 2 < 2 || c.xMax + 2 > W - 2) continue;
                var o = Spread(Openings(c, "swe"), 3);
                if (o.Count < 2) continue;
                float sc = o.Count * 12 + CrackIn(c) - (Mathf.Abs(cx - W / 2f) + Mathf.Abs(cy - H / 2f)) * 2 + (float)Rn.NextDouble() * 6;
                if (sc > hallScore) { hallScore = sc; hall = c; hallDoors = o; }
            }
            if (hallDoors == null) return null;
            int gx = hall.xMin + hw / 2;
            var l = new Layout { Name = "Пещеры", W = W, H = H, GateX = gx };
            Hew(hall, hallDoors);
            l.Rects.Add(hall); l.HallRect = hall; l.Circle = new Vector2(gx, hall.yMin + hh / 2); l.Top = hall.yMax - 1;
            // the way in at the south edge; a passage from it to the nearest crack (below, in the joining)
            var mouth = R(gx - 1, 0, 3, 3);
            Fix(R(gx - 3, 0, 7, 3), true); Fix(mouth, false);
            l.Entry = mouth;

            // the ends of the cracks: the side rooms are hewn there by choice (the farthest tiles round about from the hall)
            var ends = new List<Vector2Int>();
            {
                var ds = new int[W, H]; for (int x = 0; x < W; x++) for (int y = 0; y < H; y++) ds[x, y] = -1;
                var q = new Queue<Vector2Int>(); var h0 = new Vector2Int(gx, hall.yMin);
                ds[h0.x, h0.y] = 0; q.Enqueue(h0);
                while (q.Count > 0)
                {
                    var p = q.Dequeue();
                    foreach (var d in Dirs) { int qx = p.x + d.x, qy = p.y + d.y; if (In(qx, qy) && !rock[qx, qy] && ds[qx, qy] < 0) { ds[qx, qy] = ds[p.x, p.y] + 1; q.Enqueue(new Vector2Int(qx, qy)); } }
                }
                for (int x = 1; x < W - 1; x++) for (int y = 1; y < H - 1; y++)
                {
                    if (rock[x, y] || fixd[x, y] || ds[x, y] < 6) continue;
                    bool top = true;
                    for (int i = -3; i <= 3 && top; i++) for (int j = -3; j <= 3 && top; j++) if (In(x + i, y + j) && ds[x + i, y + j] > ds[x, y]) top = false;
                    if (top) ends.Add(new Vector2Int(x, y));
                }
            }

            int want = N(5, 7);
            for (int tries = 0; tries < 80 && l.Side.Count < want; tries++)
            {
                bool big = Rn.Next(4) == 0;
                int rw = big ? N(8, 10) : N(5, 8), rh = big ? N(7, 9) : N(5, 8);
                if (Mathf.Max(rw, rh) > Mathf.Min(rw, rh) * 3 / 2 + 1) continue;
                RectInt? best = null; float score = float.MinValue; List<(char s, int at, int cw, int len)> bestDoors = null;
                for (int k = 0; k < 30; k++)
                {
                    var c = R(N(3, W - 3 - rw), N(5, H - 3 - rh), rw, rh);
                    if (!Untouched(Grow(c, 1)) || !Clear(Grow(c, 3))) continue;
                    int inside = CrackIn(c);
                    if (inside < 3) continue;                                                // it stands on a crack
                    var o = Spread(Openings(c, "nsew"), 2);
                    if (o.Count == 0) continue;
                    int tips = ends.Count(e => Grow(c, 1).Contains(e));
                    float sc = inside + 10 * Mathf.Min(tips, 1) + 4 * o.Count + (float)Rn.NextDouble() * 8;
                    if (sc > score) { score = sc; best = c; bestDoors = o; }
                }
                if (best == null) continue;
                Hew(best.Value, bestDoors);
                l.Side.Add(best.Value); l.Rects.Add(best.Value);
            }
            if (l.Side.Count < 4) return null;

            // ---------------------------------------------------------------- 3. all of it joined, tidied
            // the rooms cut some cracks in two: joined again from the way in, the game's way
            if (!JoinAll(new Vector2Int(gx, 0))) return null;

            // no ways too narrow for the big ones (the general): where a crack is less than three tiles wide it is dug wider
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

            // what is left cut off: crumbs of crack to rock; a hewn part cut off spoils the plan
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
            if (caveN < 200) return null;                                                     // (too little crack left between the rooms)
            l.Name = "Пещеры (" + l.Side.Count + " комнат)";
            return l;
        }
        /// for the layout check outside the game: how many lots of cracks were thrown in all
        public static int Lots;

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
