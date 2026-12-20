using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace OccultSanctum
{
    /// (0.45.0, the user: not a portal but a crack, a rift, and the demons climb out of it) the floor split open in the
    /// heart of the pentagram: one sheet of pictures, 21 steps from closed to wide open, four frames of lava each. It is
    /// always drawn at the floor's own pixel size - it opens and shuts by steps, it is never stretched. It lights the
    /// hall, sparks fly out of it, and nobody can walk over it.
    public class Rift : MonoBehaviour
    {
        const int N = 112, Steps = 20, Frames = 4;
        static readonly Sprite[,] cut = new Sprite[Steps + 1, Frames];
        public const float Tilt = 24f * Mathf.Deg2Rad;                    // the gash runs this way
        public float Level;                                               // 0 closed .. 1 wide open
        public float Flash;                                               // a burst of light: a demon is coming up
        public float Heat;                                                // the pentagram's own light before the floor gives way
        SpriteRenderer sr, glow;
        SFLight[] lamps; float[] lampI; SpriteRenderer[] halos; float[] haloA;
        class Spark { public SpriteRenderer sr; public Vector2 v; public float till, born; }
        readonly List<Spark> sparks = new List<Spark>(); float nextSpark; static Sprite dot1;
        float blocked = 0f;

        static Sprite Cut(int level, int f)
        {
            if (cut[level, f] != null) return cut[level, f];
            var sheet = Art.Get("occ_rift");
            if (sheet == null) return null;
            var t = sheet.texture;
            var s = Sprite.Create(t, new Rect(f * N, t.height - (level + 1) * N, N, N), new Vector2(.5f, .5f), Art.PPU, 0, SpriteMeshType.FullRect);
            s.hideFlags = HideFlags.HideAndDontSave; s.name = "OS_occ_rift_" + level + "_" + f;
            return cut[level, f] = s;
        }

        public static Rift Make(Vector2 at, Transform parent)
        {
            var go = new GameObject("Sanctum_rift");
            go.transform.SetParent(parent, false); go.transform.position = new Vector3(at.x, at.y, 0f);
            var r = go.AddComponent<Rift>();
            r.sr = Builder.Sr("occ_rift", at, Builder.floorLayer, Builder.floorOrder + 6, null, go.transform); r.sr.sprite = null;
            r.glow = Glow.Flare(go.transform, r.sr, 1); r.glow.color = Color.clear;
            var l = new GameObject("Sanctum_rift_light").transform; l.SetParent(go.transform, false);
            Builder.Glow(l, at, 1.5f, new Color(1f, .42f, .2f, 1f));
            r.lamps = l.GetComponentsInChildren<SFLight>(true); r.lampI = r.lamps.Select(x => x.intensity).ToArray();
            r.halos = l.GetComponentsInChildren<SpriteRenderer>(true); r.haloA = r.halos.Select(x => x.color.a).ToArray();
            r.Shine(0f);
            return r;
        }

        void Shine(float k)
        {
            for (int i = 0; i < lamps.Length; i++) if (lamps[i] != null) lamps[i].intensity = lampI[i] * k;
            for (int i = 0; i < halos.Length; i++) if (halos[i] != null) { var c = halos[i].color; c.a = Mathf.Clamp01(haloA[i] * k); halos[i].color = c; }
        }

        void Update()
        {
            Flash = Mathf.MoveTowards(Flash, 0f, Time.deltaTime * 2.2f);
            int l = Mathf.Clamp(Mathf.RoundToInt(Level * Steps), Level > 0.01f ? 1 : 0, Steps);
            sr.sprite = l == 0 ? null : Cut(l, (int)(Time.time / .17f) % Frames);
            float breath = .92f + .08f * Mathf.Sin(Time.time * 5.1f) * Mathf.Sin(Time.time * 2.3f + 1f);
            Shine(Mathf.Max(Heat * .35f, Mathf.Sqrt(Level) * breath) + Flash * .5f);
            glow.transform.localScale = new Vector3(3.4f * Mathf.Sqrt(Level), 2.2f * Level, 1f); glow.transform.localRotation = Quaternion.Euler(0f, 0f, Tilt * Mathf.Rad2Deg);
            glow.color = new Color(1f, .45f, .15f, Mathf.Clamp01(Level * .22f * breath + Flash * .3f));
            Sparks();
        }

        void Sparks()
        {
            if (Level > .2f && Time.time >= nextSpark)
            {
                nextSpark = Time.time + UnityEngine.Random.Range(.05f, .16f) / Level;
                var s = sparks.FirstOrDefault(x => x.till <= Time.time);
                if (s == null && sparks.Count < 28)
                {
                    if (dot1 == null)
                    {
                        var t = new Texture2D(1, 1, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point, hideFlags = HideFlags.HideAndDontSave }; t.SetPixel(0, 0, Color.white); t.Apply();
                        dot1 = Sprite.Create(t, new Rect(0, 0, 1, 1), new Vector2(.5f, .5f), Art.PPU); dot1.hideFlags = HideFlags.HideAndDontSave;
                    }
                    var g = new GameObject("spark"); g.transform.SetParent(transform, false);
                    s = new Spark { sr = g.AddComponent<SpriteRenderer>() }; s.sr.sprite = dot1; s.sr.sharedMaterial = Glow.Plain; s.sr.sortingLayerID = Builder.env; s.sr.sortingOrder = 60;
                    sparks.Add(s);
                }
                if (s != null)
                {
                    s.sr.transform.position = OnAxis(UnityEngine.Random.Range(-.9f, .9f) * Level) + UnityEngine.Random.insideUnitCircle * .25f * Level;
                    s.v = UnityEngine.Random.insideUnitCircle * 1.1f + Vector2.up * .5f; s.born = Time.time; s.till = Time.time + UnityEngine.Random.Range(.4f, 1f); s.sr.enabled = true;
                }
            }
            foreach (var s in sparks)
            {
                if (s.sr == null || !s.sr.enabled) continue;
                if (Time.time >= s.till) { s.sr.enabled = false; continue; }
                float k = (Time.time - s.born) / (s.till - s.born);
                s.sr.transform.position += (Vector3)(s.v * Time.deltaTime * (1f - .5f * k));
                s.sr.color = k < .5f ? new Color(1f, .74f, .34f) : new Color(.86f, .3f, .1f, 1.6f - 1.4f * k);
            }
        }

        /// a point on the gash's own line, d tiles from its middle
        public Vector2 OnAxis(float d) => (Vector2)transform.position + new Vector2(Mathf.Cos(Tilt), Mathf.Sin(Tilt)) * d;

        // ---- nobody walks over it: whoever is in the way is moved out to its edge, the monsters' paths go round it
        float A => 1.3f * Mathf.Pow(Level, .55f);
        float B => .6f * Mathf.Pow(Level, .9f) + .12f;
        readonly HashSet<Rigidbody2D> done = new HashSet<Rigidbody2D>();

        /// how deep a point lies in the gash: 0 in its middle, 1 at its edge, more outside
        public float Depth(Vector2 p, float wider = 0f)
        {
            if (Level <= .15f) return 9f;
            Vector2 d = p - (Vector2)transform.position; float cs = Mathf.Cos(Tilt), sn = Mathf.Sin(Tilt), a = A + wider, b = B + wider;
            float x = d.x * cs + d.y * sn, y = -d.x * sn + d.y * cs;
            return Mathf.Sqrt(x * x / (a * a) + y * y / (b * b));
        }

        void FixedUpdate()
        {
            if (Level > .15f)
            {
                done.Clear();
                foreach (var c in Physics2D.OverlapCircleAll(transform.position, A + .4f))
                {
                    if (c == null || c.isTrigger) continue;
                    var rb = c.attachedRigidbody;
                    if (rb == null || !done.Add(rb)) continue;
                    var cr = rb.GetComponent<Creature>();                                             // (no creature: a candle, a barrel - they are moved out too)
                    if (rb.bodyType != RigidbodyType2D.Dynamic || cr != null && (Ritual.Called.Contains(cr) || rb.GetComponent<DevilRise>() != null)) continue;
                    float off = cr != null ? .15f : .38f, e = Depth(rb.position, off);                  // (things are laid clear of its ragged edge)
                    if (e >= 1f) continue;
                    Vector2 d = rb.position - (Vector2)transform.position; float cs = Mathf.Cos(Tilt), sn = Mathf.Sin(Tilt), a = A + off, b = B + off;
                    var n = new Vector2((d.x * cs + d.y * sn) / (a * a), (-d.x * sn + d.y * cs) / (b * b)); n = n.sqrMagnitude < 1e-5f ? Vector2.up : n.normalized;
                    var w = new Vector2(n.x * cs - n.y * sn, n.x * sn + n.y * cs);
                    float into = Vector2.Dot(rb.velocity, w); if (into < 0f) rb.velocity -= w * into;
                    rb.position += w * Mathf.Min((1f - e) * b + .01f, 10f * Time.fixedDeltaTime);
                }
            }
            Lying();
            float step = Mathf.Round(Level * 5f) / 5f;
            if (!Mathf.Approximately(step, blocked)) { blocked = step; Block(); }
        }

        // ---- what lies on the floor where it opens: the dead sink into it, the loot slides to its edge
        class Dead { public Transform t; public SpriteRenderer sr; public Vector3 size; public Color col; public Vector2 from; public float k; }
        readonly List<Dead> sinking = new List<Dead>(); readonly List<Transform> loot = new List<Transform>(); readonly Dictionary<Transform, Vector2> seen = new Dictionary<Transform, Vector2>(); float nextLying; string corpse;

        void Lying()
        {
            if (Level > .15f && Time.time >= nextLying)
            {
                nextLying = Time.time + .4f; loot.Clear();
                if (corpse == null) corpse = PrefabsContainerManager.Instance.prefab_dec_deadBodyObject.name;
                foreach (var it in FindObjectsOfType<ItemDrop>())                                          // (wherever the game keeps them: coins, crystals, things)
                    if (Depth(it.transform.position, .38f) < 1f) loot.Add(it.transform);                    // (the thing alone: crystals lie in a common store)
                foreach (var go in gameObject.scene.GetRootGameObjects())
                {
                    if (!go.activeSelf || ((Vector2)(go.transform.position - transform.position)).sqrMagnitude > 5f || Depth(go.transform.position, .38f) >= 1f) continue;
                    if (Depth(go.transform.position, .15f) >= 1f) continue;
                    if (!go.name.StartsWith(corpse, StringComparison.Ordinal) || sinking.Any(x => x.t == go.transform)) continue;
                    if (!seen.TryGetValue(go.transform, out var was) || (was - (Vector2)go.transform.position).sqrMagnitude > .0001f) { seen[go.transform] = go.transform.position; continue; }      // (he is still falling)
                    var s = go.GetComponent<SpriteRenderer>(); if (s == null) continue;
                    sinking.Add(new Dead { t = go.transform, sr = s, size = go.transform.localScale, col = s.color, from = go.transform.position });
                }
            }
            for (int i = sinking.Count - 1; i >= 0; i--)
            {
                var x = sinking[i]; if (x.t == null) { sinking.RemoveAt(i); continue; }
                x.k += Time.fixedDeltaTime / .9f; float e = x.k * x.k;
                var p = Vector2.Lerp(x.from, (Vector2)transform.position + (x.from - (Vector2)transform.position) * .35f, e);
                x.t.position = new Vector3(p.x, p.y, x.t.position.z); x.t.localScale = x.size * Mathf.Lerp(1f, .35f, e);
                float dark = 1f - .85f * Mathf.Clamp01(x.k); x.sr.color = new Color(x.col.r * dark, x.col.g * dark * dark, x.col.b * dark * dark, x.col.a * Mathf.Clamp01((1f - x.k) * 3f));
                if (x.k >= 1f) { x.sr.enabled = false; x.t.position = new Vector3(0f, -50f, x.t.position.z); Destroy(x.t.gameObject, 3f); sinking.RemoveAt(i); }
            }
            // blood burns away (the game keeps its stains in a store: they are not destroyed, they go back into it)
            if (Level > .15f && BloodManager.Instance != null)
                foreach (var b in BloodManager.Instance.bloodsPool)
                {
                    if (b == null || !b.activeSelf || Depth(b.transform.position, .4f) >= 1f) continue;
                    var bs = b.GetComponent<SpriteRenderer>(); if (bs == null) continue;
                    var c = bs.color; c = new Color(c.r * .96f, c.g * .93f, c.b * .93f, c.a - Time.fixedDeltaTime * 1.6f); bs.color = c;
                    if (c.a <= 0f) b.SetActive(false);
                }
            foreach (var t in loot)
            {
                if (t == null) continue;
                Vector2 d = t.position - transform.position; if (Depth(t.position, .38f) >= 1f) continue;
                t.position += (Vector3)((d.sqrMagnitude < 1e-4f ? Vector2.down : d.normalized) * 2.5f * Time.fixedDeltaTime);
            }
        }

        void Block()
        {
            try
            {
                if (AstarPath.active == null) return;
                AstarPath.active.UpdateGraphs(new Bounds(transform.position, new Vector3(3.6f, 3.6f, 20f)));      // as it was
                if (blocked <= 0f) return;
                for (int i = -2; i <= 2; i++)
                {
                    var b = new Bounds(OnAxis(i * .5f * A), new Vector3(.75f, Mathf.Max(.7f, 1.7f * B * (Mathf.Abs(i) == 2 ? .6f : 1f)), 20f));
                    AstarPath.active.UpdateGraphs(new Pathfinding.GraphUpdateObject(b) { modifyWalkability = true, setWalkability = false, updatePhysics = false });
                }
            }
            catch (Exception e) { SanctumPlugin.Log.LogWarning("Sanctum rift, paths: " + e.Message); }
        }

        public void Close() { Level = 0f; FixedUpdate(); Destroy(gameObject); }
    }

    /// (0.45.0, the user: a smooth animation of the demons coming out) one demon climbing out of the rift: a dark shape
    /// deep down in the glow, then he rises over the edge, spreads his wings and hops down on the floor - only then can
    /// he fight and be struck
    public class DevilRise : MonoBehaviour
    {
        public Vector2 From, To;
        public const float Deep = .55f, Up = 1.1f, Land = 1.6f;
        Mob mob; AIController ai; Rigidbody2D rb; Vector3 size; SpriteRenderer[] srs; Color[] cols; Transform[] wings; Vector3[] wingSize; SpriteRenderer shadow; float t0; bool begun;

        public static void Begin(Mob m, Vector2 from, Vector2 to)
        {
            var r = m.gameObject.AddComponent<DevilRise>(); r.From = from; r.To = to; r.mob = m; r.ai = m.GetComponent<AIController>(); r.rb = m.GetComponent<Rigidbody2D>();
            r.Hold();
            r.srs = m.GetComponentsInChildren<SpriteRenderer>(false).Where(x => x.enabled && x.sprite != null).ToArray(); r.cols = r.srs.Select(x => x.color).ToArray();
            foreach (var s in r.srs) s.color = Color.clear;                                                    // not a glimpse of him before he starts
        }

        void Hold()
        {
            mob.Immortal = true;                                                                              // he cannot be struck on his way up
            if (ai != null) { ai._enableAI = false; if (ai._ai != null) { ai._ai.canMove = false; ((Behaviour)(object)ai._ai).enabled = false; } }
            if (rb != null) { rb.velocity = Vector2.zero; rb.simulated = false; }
        }

        static float Ease(float k) { k = Mathf.Clamp01(k); return k * k * (3f - 2f * k); }

        void LateUpdate()
        {
            if (mob == null) { Destroy(this); return; }
            if (!begun)
            {
                begun = true; t0 = Time.time; size = transform.localScale;
                wings = GetComponentsInChildren<Flap>(true).Select(f => f.transform).ToArray(); wingSize = wings.Select(w => w.localScale).ToArray();
                var g = new GameObject("Sanctum_devil_shadow"); g.transform.SetParent(transform.parent, false);
                shadow = g.AddComponent<SpriteRenderer>(); shadow.sprite = Glow.Dot; shadow.sharedMaterial = Glow.Plain; shadow.sortingLayerID = Builder.floorLayer; shadow.sortingOrder = Builder.floorOrder + 9; shadow.color = Color.clear;
                Ritual.MoveAnim(mob, true);                                                                    // arms and legs at work: he climbs
            }
            Hold();
            float t = Time.time - t0; Vector2 p; float k, sc, tint, alpha = 1f, spread, lift = 0f;
            if (t < Deep) { k = Ease(t / Deep); sc = Mathf.Lerp(.4f, .68f, k); tint = .12f + .3f * k; alpha = Mathf.Clamp01(t / .25f); spread = .28f; p = From; }
            else if (t < Up) { k = Ease((t - Deep) / (Up - Deep)); sc = Mathf.Lerp(.68f, 1.16f, k); tint = .42f + .58f * k; spread = .28f + .72f * k; p = From; lift = .18f * k; }
            else { k = (t - Up) / (Land - Up); float e = Ease(k); sc = Mathf.Lerp(1.16f, 1f, e) + .08f * Mathf.Sin(Mathf.Clamp01(k) * Mathf.PI); tint = 1f; spread = 1f; p = Vector2.Lerp(From, To, e); lift = .18f * (1f - e) + .22f * Mathf.Sin(Mathf.Clamp01(k) * Mathf.PI); }
            Vector2 d = To - From;
            transform.position = new Vector3(p.x, p.y, transform.position.z);
            transform.rotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(d.y, d.x) * Mathf.Rad2Deg);
            transform.localScale = size * sc;
            for (int i = 0; i < srs.Length; i++) if (srs[i] != null) { var c = cols[i]; srs[i].color = new Color(c.r * tint + .10f * (1f - tint), c.g * tint, c.b * tint, c.a * alpha); }
            for (int i = 0; i < wings.Length; i++) if (wings[i] != null) wings[i].localScale = new Vector3(wingSize[i].x * spread, wingSize[i].y, wingSize[i].z);
            if (shadow != null) { shadow.color = new Color(0f, 0f, 0f, t < Deep ? 0f : .55f * Mathf.Clamp01((t - Deep) / .3f)); shadow.transform.position = new Vector3(p.x + lift * .5f, p.y - lift, 0f); shadow.transform.localScale = Vector3.one * .75f; }
            if (t >= Land) Landed();
        }

        void Landed()
        {
            transform.localScale = size; transform.position = new Vector3(To.x, To.y, transform.position.z);
            for (int i = 0; i < srs.Length; i++) if (srs[i] != null) srs[i].color = cols[i];
            for (int i = 0; i < wings.Length; i++) if (wings[i] != null) wings[i].localScale = wingSize[i];
            if (shadow != null) Destroy(shadow.gameObject);
            Ritual.MoveAnim(mob, false);
            mob.Immortal = false;
            if (rb != null) { rb.simulated = true; rb.position = To; rb.velocity = Vector2.zero; }
            if (ai != null) { if (ai._ai != null) { ((Behaviour)(object)ai._ai).enabled = true; ai._ai.canMove = true; } ai._enableAI = true; }
            Destroy(this);
        }

        void OnDestroy() { if (shadow != null) Destroy(shadow.gameObject); }
    }

    /// (0.45.0, the user: on the map just the mark of the pentagram) shown while the ritual goes on
    public class RitualMark : MonoBehaviour
    {
        SpriteRenderer sr;
        public static RitualMark Make(Vector2 at, Transform parent)
        {
            try
            {
                var any = Resources.FindObjectsOfTypeAll<MinimapTarget>().Where(x => x != null && x.MinimapIcon != null && x.MinimapIcon.GetComponentInChildren<SpriteRenderer>(true) != null)
                    .OrderBy(x => x.MinimapIcon.name.IndexOf("Gate", StringComparison.OrdinalIgnoreCase) >= 0 ? 0 : 1).FirstOrDefault();
                if (any == null) { SanctumPlugin.Log.LogWarning("Sanctum ritual: the game has no map mark to go by"); return null; }
                var like = any.MinimapIcon.GetComponentInChildren<SpriteRenderer>(true);
                var go = new GameObject("Sanctum_ritual_mark"); go.transform.SetParent(parent, false); go.layer = like.gameObject.layer;
                go.transform.position = new Vector3(at.x, at.y, -1f); go.transform.localScale = Vector3.one * 5f;
                // (over the dark of the places not yet seen: wherever the hero is, he knows where to go)
                var dark = HarmonyLib.Traverse.Create(MinimapFowController.Instance).Field("_minimapFowLayer").GetValue<GameObject>(); var fog = dark != null ? dark.GetComponentInChildren<Renderer>(true) : null;
                var m = go.AddComponent<RitualMark>(); m.sr = go.AddComponent<SpriteRenderer>();
                m.sr.sprite = Art.Get("occ_mapmark"); m.sr.sharedMaterial = like.sharedMaterial; m.sr.sortingLayerID = fog != null ? fog.sortingLayerID : like.sortingLayerID; m.sr.sortingOrder = (fog != null ? fog.sortingOrder : like.sortingOrder) + 20; m.sr.color = new Color(1f, .27f, .16f);
                SanctumPlugin.Log.LogInfo($"Sanctum ritual: the pentagram is marked on the map (like {any.MinimapIcon.name}, layer {LayerMask.LayerToName(go.layer)}, {like.sortingLayerName} {like.sortingOrder}; the dark: {(fog != null ? fog.GetType().Name + " " + fog.sortingLayerName + " " + fog.sortingOrder + ", layer " + LayerMask.LayerToName(fog.gameObject.layer) + ", z " + fog.transform.position.z : dark != null ? "no picture" : "none")})");
                return m;
            }
            catch (Exception e) { SanctumPlugin.Log.LogWarning("Sanctum ritual, map mark: " + e.Message); return null; }
        }
        void Update() { if (sr != null) { float k = .75f + .25f * Mathf.Sin(Time.time * 4f); sr.color = new Color(1f, .27f * k, .16f * k, 1f); } }
    }
}
