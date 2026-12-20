using System.Collections.Generic;
using UnityEngine;

namespace OccultSanctum
{
    /// (0.44.0, the user's picture: the hewn floor ended in a straight line and the bare earth of the cave began at
    /// once) where the stone floor of a hall or a room meets the cave it breaks up slab by slab: whole slabs of the same
    /// floor are missing near the edge, single slabs lie out in the earth, the farther the fewer, half sunk in it, with
    /// chips round them. The slabs are cut out of the floor picture itself along its joints, so every one lies exactly
    /// where the floor would have it.
    public static class FloorEdge
    {
        const int N = 24;                          // pixels to a tile
        public const int Pad = 1, Cell = N + 2 * Pad;   // (each tile is kept with a pixel of its neighbours round it: no seams)
        const float Inner = 0.8f, Outer = 3.0f;    // how far the break-up reaches into the stone floor and into the cave, in tiles

        static Color32[] px; static int S; static int[] id; static bool[] joint; static Vector2[] centre;

        /// cuts the floor picture into its slabs (once)
        public static void Prepare(Color32[] picture, int size)
        {
            if (id != null && S == size) return;
            px = picture; S = size; int n = S * S;
            id = new int[n]; joint = new bool[n];
            for (int i = 0; i < n; i++) { joint[i] = px[i].r + px[i].g + px[i].b < Dark; id[i] = -1; }
            var q = new Queue<int>(); int made = 0; var sums = new List<Vector3>();       // x, y measured from the first pixel (the picture repeats)
            var first = new List<Vector2Int>(); var part = new List<int>();
            for (int i = 0; i < n; i++)
            {
                if (joint[i] || id[i] >= 0) continue;
                int x0 = i % S, y0 = i / S; float sx = 0, sy = 0; part.Clear();
                id[i] = made; q.Enqueue(i);
                while (q.Count > 0)
                {
                    int p = q.Dequeue(), x = p % S, y = p / S; part.Add(p);
                    sx += Near(x - x0); sy += Near(y - y0);
                    foreach (int o in Around(x, y)) if (!joint[o] && id[o] < 0) { id[o] = made; q.Enqueue(o); }
                }
                if (part.Count < 14) { foreach (int p in part) { id[p] = -1; joint[p] = true; } continue; }      // a speck in a joint
                first.Add(new Vector2Int(x0, y0)); sums.Add(new Vector3(sx, sy, part.Count)); made++;
            }
            centre = new Vector2[made];
            for (int i = 0; i < made; i++) centre[i] = new Vector2(first[i].x + sums[i].x / sums[i].z, first[i].y + sums[i].y / sums[i].z);
            // the joints go to the slabs beside them
            for (int i = 0; i < n; i++) if (id[i] >= 0) q.Enqueue(i);
            while (q.Count > 0)
            {
                int p = q.Dequeue();
                foreach (int o in Around(p % S, p / S)) if (id[o] < 0) { id[o] = id[p]; q.Enqueue(o); }
            }
        }
        const int Dark = 75;
        public static int Slabs => centre?.Length ?? 0;
        static int Near(int d) => d > S / 2 ? d - S : d < -S / 2 ? d + S : d;
        static int At(int x, int y) => ((y % S + S) % S) * S + (x % S + S) % S;
        static int[] Around(int x, int y) => new[] { At(x + 1, y), At(x - 1, y), At(x, y + 1), At(x, y - 1) };

        // ------------------------------------------------------------------ one sanctum's edge
        static Layout L; static int salt; static readonly Dictionary<(int, int, int), (bool keep, float s)> slabs = new Dictionary<(int, int, int), (bool, float)>();

        static float Rnd(int a, int b, int c)
        {
            unchecked
            {
                uint h = (uint)(a * 374761393 + b * 668265263 + c * 1274126177 + salt * 1013);
                h = (h ^ (h >> 13)) * 1274126177; h ^= h >> 16;
                return (h & 0xFFFFFF) / (float)0x1000000;
            }
        }
        static float ToTile(float px, float py, int x, int y)
        {
            float dx = Mathf.Max(0f, Mathf.Abs(px - x) - .5f), dy = Mathf.Max(0f, Mathf.Abs(py - y) - .5f);
            return Mathf.Sqrt(dx * dx + dy * dy);
        }
        /// how far a place (in tiles) lies from the edge: below 0 in the stone floor, above 0 in the cave; 9 = no edge near
        static float Side(float x, float y)
        {
            float hewn = 9f, cave = 9f; int cx = Mathf.RoundToInt(x), cy = Mathf.RoundToInt(y);
            for (int i = cx - 5; i <= cx + 5; i++) for (int j = cy - 5; j <= cy + 5; j++)
            {
                if (!L.Floor(i, j)) continue;
                float d = ToTile(x, y, i, j);
                if (L.IsCave(i, j)) { if (d < cave) cave = d; } else if (d < hewn) hewn = d;
            }
            return cave >= 9f ? -9f : hewn >= 9f ? 9f : hewn - cave;
        }

        static (bool keep, float s) Slab(int gx, int gy)
        {
            int k = id[At(gx, gy)];
            int wx = Mathf.RoundToInt((gx - centre[k].x) / S), wy = Mathf.RoundToInt((gy - centre[k].y) / S);
            if (slabs.TryGetValue((k, wx, wy), out var v)) return v;
            float s = Side((centre[k].x + wx * S) / N - .5f + .5f / N, (centre[k].y + wy * S) / N - .5f + .5f / N);
            float t = Mathf.Clamp01((s + Inner) / (Inner + Outer));
            v = (Rnd(k, wx, wy) < Mathf.Pow(1f - t, 1.25f), s);
            return slabs[(k, wx, wy)] = v;
        }

        /// the floor picture's pixel at gx, gy (in pixels of the whole sanctum), with the edge broken up
        static Color32 Pixel(int gx, int gy)
        {
            var (keep, s) = Slab(gx, gy);
            float t = Mathf.Clamp01((s + Inner) / (Inner + Outer)), r = Rnd(gx, gy, 7);
            if (!keep)
            {
                // chips of slabs on the earth
                int bx = gx >> 1, by = gy >> 1;
                if (s < 3.2f && Rnd(bx, by, 3) < .012f * (1f - .6f * t) && r < .8f) { var ch = px[At(gx, gy)]; ch.a = 170; return joint[At(gx, gy)] ? new Color32(20, 13, 14, 110) : ch; }
                return new Color32(0, 0, 0, 0);
            }
            int at = At(gx, gy); var c = px[at];
            // the farther out, the more of the earth shows through: a thin cover of it, and grains
            float a = Mathf.Lerp(1f, .72f, t);
            if (r < .16f * t) a *= .4f;
            if (joint[at])
            {
                a *= Mathf.Lerp(1f, .8f, t);
                bool open = false;                          // the slab's outer rim, where the next slab is gone: a ragged shadow
                for (int i = -2; i <= 2 && !open; i++) for (int j = -2; j <= 2 && !open; j++) if (!Slab(gx + i, gy + j).keep) open = true;
                if (open) a *= r < .22f ? .25f : .85f;
            }
            c.a = (byte)Mathf.RoundToInt(255f * Mathf.Clamp01(a));
            return c;
        }

        /// the tiles whose floor is broken up (or that get slabs, in the cave), each with its picture of Cell x Cell pixels
        public static List<(Vector2Int tile, Color32[] pic)> Compose(Layout layout, int seed)
        {
            var list = new List<(Vector2Int, Color32[])>();
            if (layout.CaveMask == null || id == null) return list;
            L = layout; salt = seed; slabs.Clear();
            for (int x = 0; x < L.W; x++) for (int y = 0; y < L.H; y++)
            {
                if (!L.Floor(x, y)) continue;
                float s = Side(x, y); bool cave = L.IsCave(x, y);
                if (cave ? s > Outer + 1.2f : s < -Inner - 1.2f) continue;
                var pic = new Color32[Cell * Cell];
                bool any = false;
                for (int i = 0; i < Cell; i++) for (int j = 0; j < Cell; j++) { var c = Pixel(x * N + i - Pad, y * N + j - Pad); pic[j * Cell + i] = c; if (c.a > 0) any = true; }
                if (any) list.Add((new Vector2Int(x, y), pic));
            }
            return list;
        }

#if !CHECK
        static Texture2D atlas; static readonly List<Sprite> made = new List<Sprite>();

        /// the sprites of the edge's tiles for this sanctum (those of the last one are thrown away)
        public static Dictionary<Vector2Int, Sprite> Sprites(Layout layout, int seed)
        {
            foreach (var s in made) if (s != null) Object.Destroy(s);
            made.Clear(); if (atlas != null) Object.Destroy(atlas); atlas = null;
            var d = new Dictionary<Vector2Int, Sprite>();
            if (layout.CaveMask == null) return d;
            var big = Art.Get("occ_floor_big"); if (big == null) return d;
            Prepare(big.texture.GetPixels32(), big.texture.width);
            var tiles = Compose(layout, seed); if (tiles.Count == 0) return d;
            int cols = 32, rows = (tiles.Count + cols - 1) / cols;
            atlas = new Texture2D(cols * Cell, rows * Cell, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp, hideFlags = HideFlags.HideAndDontSave };
            atlas.SetPixels32(new Color32[atlas.width * atlas.height]);
            for (int i = 0; i < tiles.Count; i++)
            {
                int ax = (i % cols) * Cell, ay = (i / cols) * Cell;
                atlas.SetPixels32(ax, ay, Cell, Cell, tiles[i].pic);
                var sp = Sprite.Create(atlas, new Rect(ax + Pad, ay + Pad, N, N), new Vector2(.5f, .5f), Art.PPU, 0, SpriteMeshType.FullRect);
                sp.hideFlags = HideFlags.HideAndDontSave; made.Add(sp); d[tiles[i].tile] = sp;
            }
            atlas.Apply(false, false);
            return d;
        }
#endif
    }
}
