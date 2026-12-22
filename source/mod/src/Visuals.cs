using UnityEngine;

namespace FlagellantMod
{
    /// What the Cultist's skills look like (all but Bloody Strike and Blood Rain): built from the game's own effects
    /// (GameFx) so they read like the original classes' skills. Positions only - the logic is in SkillLogic.
    public static class FV
    {
        public static readonly Color Poison = new Color(0.5f, 1f, 0.3f, 1f);
        public static readonly Color Blood = new Color(1f, 0.16f, 0.12f, 1f);
        public static readonly Color DarkBlood = new Color(0.65f, 0.04f, 0.06f, 1f);
        public static readonly Color Holy = new Color(1f, 0.86f, 0.45f, 1f);
        public static readonly Color Ember = new Color(1f, 0.62f, 0.2f, 1f);

        static Vector2 Dir(float rot) => new Vector2(Mathf.Cos(rot * Mathf.Deg2Rad), Mathf.Sin(rot * Mathf.Deg2Rad));

        // ---------------- the whip striking something (the user's list): a micro shake of 1-2 pixels and a short sharp crack
        static AudioClip crackClip; static bool crackLooked;
        public static void WhipImpact(Vector2 at)
        {
            FLogic.Shake(0.06f, 0.035f);
            try
            {
                if (!crackLooked)
                {
                    crackLooked = true;
                    // a whip sound of the game, if it has one; else a crack made here: a sharp burst of noise, gone in 70 ms
                    foreach (var c in Resources.FindObjectsOfTypeAll<AudioClip>())
                        // (2.7.5) only a real whip sound: "lash" also matched the game's "Water Splash 1" - the crack was a splash
                        if (c != null && c.name.IndexOf("whip", System.StringComparison.OrdinalIgnoreCase) >= 0) { crackClip = c; break; }
                    if (crackClip == null)
                    {
                        int rate = 44100, n = (int)(rate * 0.07f);
                        var data = new float[n]; var rnd = new System.Random(7);
                        for (int i = 0; i < n; i++)
                        {
                            float t = i / (float)rate, env = Mathf.Exp(-t * 70f) * Mathf.Min(1f, t * 3000f);
                            data[i] = ((float)rnd.NextDouble() * 2f - 1f) * env * 0.75f + Mathf.Sin(t * 2f * Mathf.PI * 2400f) * env * 0.25f;
                        }
                        crackClip = AudioClip.Create("Flagellant_whipCrack", n, 1, rate, false);
                        crackClip.SetData(data, 0);
                    }
                    FlagellantPlugin.Log.LogInfo("Whip crack sound: " + crackClip.name);
                }
                if (crackClip != null) SFXController.Instance?.PlaySFX(crackClip, at);
            }
            catch { }
        }

        // ---------------- Poison Lash: the lash itself (no clouds or extra particles - the game shows the poison on its own)
        public static void LashSwing(Vector2 me, float rot, float reach, int k, Transform follow = null) { }
        public static void LashHit(Vector2 tp) { }

        /// which lash he swings: the look of the flail in his hands (like the hunter's bolts follow the bolts he carries);
        /// without one of the Cultist's flails it is a plain brown leather whip
        /// how many lashes are out now (the hand shows the bare handle while any is)
        public static int Lashing;
        public static float LastLash = -99f;
        /// a lash is out now (never longer than a lash can last - a counter left behind is put right)
        public static bool LashOut()
        {
            if (Lashing <= 0) return false;
            if (Time.time - LastLash > 1.2f) { Lashing = 0; return false; }
            return true;
        }

        public static string WhipStyle(Character ch)
        {
            try
            {
                // the whip is in his LEFT hand (MRX): the Ritual Scourge there gives its many tails; else a plain leather whip
                var n = ch != null && ch.ShieldWeapon != null ? ch.ShieldWeapon.Name : null;
                if (n != null && Weapons.IsWhip(ch.ShieldWeapon) && Art.Get("whip", n.Substring(4) + "_seg", 42f) != null) return n.Substring(4);
            }
            catch { }
            return "leather";
        }

        /// the look of the flail in his RIGHT hand (the Hammer of Penance swings that one)
        public static string FlailStyle(Character ch)
        {
            try
            {
                var n = ch != null && ch.Weapon != null ? ch.Weapon.Name : null;
                if (n != null && n.StartsWith("Flg_") && Art.Get("whip", n.Substring(4) + "_seg", 42f) != null) return n.Substring(4);
            }
            catch { }
            return "leather";
        }

        /// the hand that holds the whip (the RIGHT one since 2.6.6 - the club is in the left), where the lash comes out
        public static Vector2 WhipHand(Character ch)
        {
            Vector2 hand = (Vector2)ch.transform.position + (Vector2)ch.transform.right * 0.15f;
            // (2.7.9) the middle of the fist, not the game's holding point at its side
            try { if (ch.RightHandSprite != null) hand = ch.RightHandSprite.transform.TransformPoint(1.28f / 42f, -0.46f / 42f, 0f); } catch { }
            return hand;
        }

        /// (2.7.5, the user: "the two whip attacks - a normal hitbox, a normal animation, like the whip in my video")
        /// Poison Lash: ONE whip, a ROPE, ONE smooth swing (2.7.6, the user: two blows jerked). It comes out of his hand
        /// wound up behind his right shoulder, sweeps round his right side across the front and cracks ahead on the left;
        /// the arm follows through and the lash is drawn in - no lash back. Every piece
        /// of the rope is pulled toward a smooth swing that reaches the tip a little later than the hand; the pull is
        /// strong at the hand and weak at the tip, so the tip keeps its speed and whips past - the crack.
        /// The damage follows the rope: an enemy is hit (once) when a MOVING part of the outer lash passes
        /// through its body. The times follow his attack speed, like the game's own blows.
        public static FxWhip LashWhip(Character ch, Controller src, float reach, System.Action<Creature, int> onHit, System.Action<int, Vector2> onCrack, System.Action<Vector2> onThing = null)
        {
            if (ch == null) return null;
            var go = new GameObject("Flagellant_whip");
            var w = go.AddComponent<FxWhip>();
            w.hero = ch; w.src = src; w.style = WhipStyle(ch); w.reach = reach; w.onHit = onHit; w.onCrack = onCrack; w.onThing = onThing;
            return w;
        }

        /// how far the lash reaches (the hits of Poison Lash go as far as the whip does)
        public static float WhipLength(Character ch, float reach) => reach * Kind(WhipStyle(ch)).len;

        /// seconds of a swing per second of the game: his attack speed, as the game speeds up its own blows
        public static float SwingScale(Character ch)
        {
            float s = 1f;
            try { if (ch != null) s = ch.AttackSpeed(); } catch { }                    // the hero's attack speed, as his stats show it
            return 1f / Mathf.Clamp(s, 0.7f, 1.8f);
        }

        /// how each weapon's lash moves and looks: length, the strike (s1) and the lash back (s2), how much the tip
        /// lags behind (the snap), tails, trail colour and width
        struct WhipKind
        {
            public float len, s1, s2, lag, spread, trailW; public int tails; public Color trail;
            public WhipKind(float len, float s1, float s2, float lag, int tails, float spread, Color trail, float trailW)
            { this.len = len; this.s1 = s1; this.s2 = s2; this.lag = lag; this.tails = tails; this.spread = spread; this.trail = trail; this.trailW = trailW; }
        }
        /// how much later the tip follows the handle (the bend of the lash); the tip cracks this long after the handle stops
        static float TipDelay(WhipKind k) => k.s1 * 0.9f;

        /// (the user's list: "the swing explosive, literally 2-3 frames; the trail not a solid white but see-through grey
        /// or blood-red so it does not hide the enemies") every lash strikes about twice as fast, its trail half see-through
        static WhipKind Kind(string style)
        {
            var k = KindRaw(style);
            k.s1 = Mathf.Min(k.s1 * 0.5f, 0.045f); k.s2 = Mathf.Min(k.s2 * 0.6f, 0.08f);
            k.trail = new Color(k.trail.r, k.trail.g, k.trail.b, 0.5f);
            return k;
        }

        static WhipKind KindRaw(string style)
        {
            switch (style)
            {
                case "rustyFlail": return new WhipKind(1.72f, 0.09f, 0.15f, 0.0025f, 1, 0f, new Color(0.95f, 0.55f, 0.25f, 0.85f), 0.07f);
                case "ritualScourge": return new WhipKind(2.0f, 0.075f, 0.12f, 0.003f, 5, 9f, new Color(1f, 0.32f, 0.28f, 0.85f), 0.03f);
                case "inquisitorFlail": return new WhipKind(1.9f, 0.09f, 0.14f, 0.0025f, 1, 0f, new Color(1f, 0.72f, 0.25f, 0.9f), 0.08f);
                case "devastator": return new WhipKind(2.25f, 0.11f, 0.17f, 0.0022f, 1, 0f, new Color(0.8f, 0.08f, 0.06f, 0.9f), 0.11f);
                case "pilgrimFlail": return new WhipKind(2.0f, 0.08f, 0.13f, 0.0025f, 1, 0f, new Color(0.95f, 0.88f, 0.7f, 0.85f), 0.05f);
                case "penitentChain": return new WhipKind(1.9f, 0.085f, 0.14f, 0.0025f, 1, 0f, new Color(0.88f, 0.88f, 0.95f, 0.85f), 0.06f);
                case "thornStar": return new WhipKind(1.95f, 0.09f, 0.14f, 0.0025f, 1, 0f, new Color(0.55f, 0.9f, 0.4f, 0.85f), 0.07f);
                case "martyrChain": return new WhipKind(2.0f, 0.095f, 0.15f, 0.0024f, 1, 0f, new Color(1f, 0.92f, 0.6f, 0.9f), 0.08f);
                case "doomBell": return new WhipKind(2.1f, 0.1f, 0.16f, 0.0023f, 1, 0f, new Color(0.95f, 0.7f, 0.35f, 0.9f), 0.09f);
                default: return new WhipKind(2.2f, 0.08f, 0.13f, 0.0025f, 1, 0f, new Color(0.72f, 0.07f, 0.08f, 0.9f), 0.05f);   // blood-red, no more white
            }
        }

        static float EaseOut3(float x) { x = Mathf.Clamp01(x); return 1f - (1f - x) * (1f - x) * (1f - x); }
        static float EaseInOut3(float x) { x = Mathf.Clamp01(x); return x < 0.5f ? 4f * x * x * x : 1f - Mathf.Pow(-2f * x + 2f, 3f) / 2f; }

        /// one lash of rope: its points now and a moment ago (Verlet), and the pictures drawn along it
        class Rope
        {
            public Vector2[] p, q, aim; public SpriteRenderer[] segs; public SpriteRenderer tip; public float off, len;
            public float SegLen => len / (p.Length - 1);
            public float Speed(int i, float dt) => (p[i] - q[i]).magnitude / dt;

            /// one step: the points fly on (a little damped), each is pulled to its place in the swing (hard at the
            /// hand, soft at the tip), then the links are kept at their length (the hand end does not give)
            public void Step(float k0, float kTip, float damp, float segLen)
            {
                int n = p.Length;
                for (int i = 1; i < n; i++) { var c = p[i]; p[i] = c + (c - q[i]) * damp; q[i] = c; }
                q[0] = p[0]; p[0] = aim[0];
                for (int i = 1; i < n; i++)
                {
                    float f = i / (float)(n - 1), k = kTip + (k0 - kTip) * (1f - f) * (1f - f);
                    p[i] += (aim[i] - p[i]) * k;
                }
                for (int it = 0; it < 12; it++)
                    for (int i = 0; i < n - 1; i++)
                    {
                        Vector2 d = p[i + 1] - p[i]; float dist = d.magnitude;
                        if (dist < 1e-5f) continue;
                        Vector2 fix = d * ((dist - segLen) / dist);
                        if (i == 0) p[1] -= fix;
                        else { p[i] += fix * 0.5f; p[i + 1] -= fix * 0.5f; }
                    }
            }

            /// the pictures: a link between every two points (thinner toward the tip), the tip at the end
            public void Draw(float alpha, float spriteLen)
            {
                int n = p.Length;
                for (int i = 0; i < n - 1; i++)
                {
                    var s = segs[i]; Vector2 a = p[i], b = p[i + 1], d = b - a;
                    float f = i / (float)(n - 1);
                    s.transform.position = new Vector3((a.x + b.x) * 0.5f, (a.y + b.y) * 0.5f, 0f);
                    s.transform.rotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(d.y, d.x) * Mathf.Rad2Deg);
                    s.transform.localScale = new Vector3(Mathf.Max(0.2f, d.magnitude / spriteLen * 1.3f), Mathf.Lerp(1f, 0.5f, f), 1f);
                    s.color = new Color(1f, 1f, 1f, alpha);
                }
                if (tip != null)
                {
                    Vector2 d = p[n - 1] - p[n - 2];
                    tip.transform.position = new Vector3(p[n - 1].x, p[n - 1].y, 0f);
                    tip.transform.rotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(d.y, d.x) * Mathf.Rad2Deg);
                    tip.color = new Color(1f, 1f, 1f, alpha);
                }
            }
        }

        static SpriteRenderer[] RopePieces(Transform parent, Sprite seg, int n, SpriteRenderer heroSr)
        {
            var r = new SpriteRenderer[n];
            for (int i = 0; i < n; i++) r[i] = LashPiece(parent, seg, heroSr, 31);
            return r;
        }

        /// (2.7.8) the handle in the fist while the lash is out: it turns with the swing and the lash comes out of its end
        /// (the folded whip is hidden meanwhile, HandsLook)
        public const float HandLen = 0.2f;
        static SpriteRenderer HandlePiece(Transform parent, string style, Character hero, SpriteRenderer heroSr)
        {
            var sp = Art.Get("whip", style + "_grip", 42f) ?? Art.Get("whip", "leather_grip", 42f);
            if (sp == null) return null;
            var r = LashPiece(parent, sp, heroSr, 33);
            // (2.7.9) under the fist, as every weapon of the game: the hand lies over the handle
            try { if (hero != null && hero.RightHandSprite != null) { r.sortingLayerID = hero.RightHandSprite.sortingLayerID; r.sortingOrder = hero.RightHandSprite.sortingOrder + 1; } } catch { }
            return r;
        }
        static void PlaceHandle(SpriteRenderer h, Vector2 hand, float deg)
        {
            if (h == null) return;
            float a = deg * Mathf.Deg2Rad, half = h.sprite != null ? h.sprite.rect.width / 84f : 0.15f;
            Vector2 c = hand + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * (HandLen - half + 0.02f);      // its end = the root of the lash
            h.transform.position = new Vector3(c.x, c.y, 0f);
            h.transform.rotation = Quaternion.Euler(0f, 0f, deg);
            h.color = Color.white;
        }

        public class FxWhip : MonoBehaviour
        {
            public Character hero; public Controller src; public string style = "leather"; public float reach = 1.6f;
            public System.Action<Creature, int> onHit; public System.Action<int, Vector2> onCrack; public System.Action<Vector2> onThing;
            /// the handle's swing, degrees from where he faces (his right side is negative): wound up behind the right
            /// shoulder (-160), one sweep round his right side across the front (+35), the arm following through (+55)
            static readonly float[] KeyT = { 0f, 0.13f, 0.26f };
            static readonly float[] KeyA = { -160f, 35f, 55f };
            public const float Tau = 0.06f, Bend = 1.3f, RetractAt = 0.2f, Retract = 0.12f;
            const float Dt = 1f / 600f, HitSpeed = 2.5f, FrontAngle = 110f;   // (2.7.6) the slow follow-through hits too
            WhipKind kind; float scale = 1f, t, acc, spriteLen = 0.19f;
            readonly System.Collections.Generic.List<Rope> ropes = new System.Collections.Generic.List<Rope>();
            readonly System.Collections.Generic.HashSet<Creature> struck = new System.Collections.Generic.HashSet<Creature>();
            bool cracked;
            System.Collections.Generic.List<Creature> near = new System.Collections.Generic.List<Creature>();
            // (2.7.7) chests, barrels, levers, breakable walls in reach: the rope breaks them as it passes, like enemies
            readonly System.Collections.Generic.List<Collider2D> things = new System.Collections.Generic.List<Collider2D>();
            readonly System.Collections.Generic.HashSet<Collider2D> thingsHit = new System.Collections.Generic.HashSet<Collider2D>();
            SpriteRenderer heroSr, grip; bool started;

            static float HandleAng(float u)
            {
                if (u <= KeyT[0]) return KeyA[0];
                for (int i = 0; i < KeyT.Length - 1; i++)
                    if (u <= KeyT[i + 1]) return Mathf.Lerp(KeyA[i], KeyA[i + 1], EaseInOut3((u - KeyT[i]) / (KeyT[i + 1] - KeyT[i])));
                return KeyA[KeyA.Length - 1];
            }

            void Start()
            {
                kind = Kind(style);
                var seg = Art.Get("whip", style + "_seg", 42f);
                var tipS = Art.Get("whip", style + "_tip", 42f);
                if (seg == null || hero == null) { Destroy(gameObject); return; }
                scale = SwingScale(hero);
                spriteLen = Mathf.Max(0.05f, seg.rect.width / 42f);
                Out++; counted = true;
                try { heroSr = hero.heroSprite; } catch { }
                Lashing++; lashed = true; LastLash = Time.time;                       // (2.6.7) the handle stays in the hand: HandsLook shows it
                int tails = kind.tails;
                for (int l = 0; l < tails; l++)
                {
                    float off = tails > 1 ? (l - (tails - 1) / 2f) * kind.spread : 0f;
                    float len = Mathf.Max(0.3f, reach * kind.len * (tails > 1 ? 1f - Mathf.Abs(off) / (kind.spread * tails) * 0.5f : 1f) - HandLen);
                    int n = Mathf.Clamp(Mathf.RoundToInt(len / spriteLen * 1.1f), 10, 30) + 1;
                    var r = new Rope { off = off, len = len, p = new Vector2[n], q = new Vector2[n], aim = new Vector2[n] };
                    r.segs = RopePieces(transform, seg, n - 1, heroSr);
                    r.tip = tipS != null ? LashPiece(transform, tipS, heroSr, 32) : null;
                    ropes.Add(r);
                }
                foreach (var r in ropes) { Aim(r, 0f); for (int i = 0; i < r.p.Length; i++) { r.p[i] = r.aim[i]; r.q[i] = r.aim[i]; } }
                grip = HandlePiece(transform, style, hero, heroSr);
                started = true;
                Draw();
                var mid = ropes[ropes.Count / 2];
                if (mid.tip != null) LashTrail(mid.tip.gameObject, kind, heroSr, 0.05f);
            }

            /// where every point of a lash should be at swing time u: from the fist, each piece turned as the handle
            /// was a moment ago (later the further out), the whip coming out of the hand at the start and drawn in at the end
            void Aim(Rope r, float u)
            {
                float facing = Mathf.Atan2(hero.transform.right.y, hero.transform.right.x) * Mathf.Rad2Deg;
                float ha = (facing + HandleAng(u)) * Mathf.Deg2Rad;
                Vector2 x = WhipHand(hero) + new Vector2(Mathf.Cos(ha), Mathf.Sin(ha)) * HandLen;      // out of the handle's end
                float grow = 0.35f + 0.65f * EaseOut3(u / 0.05f);
                float shrink = 1f - 0.85f * EaseInOut3((u - RetractAt) / Retract);
                int n = r.p.Length; float s = r.SegLen * grow * shrink;
                for (int i = 0; i < n; i++)
                {
                    r.aim[i] = x;
                    float f = i / (float)(n - 1);
                    float a = (facing + r.off + HandleAng(u - Tau * Mathf.Pow(f, Bend))) * Mathf.Deg2Rad;
                    x += new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * s;
                }
            }

            void Update()
            {
                if (hero == null || !started) { if (started) Destroy(gameObject); return; }
                float facing = Mathf.Atan2(hero.transform.right.y, hero.transform.right.x) * Mathf.Rad2Deg;
                Vector2 me = hero.transform.position;
                // who may be hit this frame: enemies in front of him (not behind his back), in sight
                near.Clear();
                try
                {
                    foreach (var cr in FLogic.Enemies(hero, me, reach * kind.len + 0.8f))
                    {
                        Vector2 dd = (Vector2)cr.transform.position - me;
                        if (dd.sqrMagnitude > 0.04f && Mathf.Abs(Mathf.DeltaAngle(facing, Mathf.Atan2(dd.y, dd.x) * Mathf.Rad2Deg)) > FrontAngle) continue;
                        try { if (src != null && src.ObstacleToTarget(cr.transform.position)) continue; } catch { }
                        near.Add(cr);
                    }
                }
                catch { }
                things.Clear();
                try
                {
                    foreach (var col in Physics2D.OverlapCircleAll(WhipHand(hero), reach * kind.len + 0.6f, FLogic.Mask(hero) | FLogic.WallMask(src)))
                    {
                        if (thingsHit.Contains(col) || !FLogic.IsThing(col)) continue;
                        Vector2 dd = (Vector2)col.bounds.center - me;            // not behind his back, like the enemies
                        if (dd.sqrMagnitude > 0.04f && Mathf.Abs(Mathf.DeltaAngle(facing, Mathf.Atan2(dd.y, dd.x) * Mathf.Rad2Deg)) > FrontAngle) continue;
                        things.Add(col);
                    }
                }
                catch { }
                acc += Time.deltaTime;
                int steps = 0;
                while (acc >= Dt && steps < 40)
                {
                    acc -= Dt; steps++; t += Dt;
                    float u = t / scale;
                    foreach (var r in ropes) { Aim(r, u); r.Step(0.5f, 0.02f, 0.997f, r.SegLen * (0.35f + 0.65f * EaseOut3(u / 0.05f)) * (1f - 0.85f * EaseInOut3((u - RetractAt) / Retract))); }
                    if (u < RetractAt) Touch();
                    CrackCheck(u, facing);
                }
                Draw();
                if (t / scale >= RetractAt + Retract) Destroy(gameObject);
            }

            /// a moving part of the outer lash passing through an enemy's body hits it (once)
            void Touch()
            {
                TouchThings();
                if (near.Count == 0) return;
                float minSpeed = HitSpeed / scale;
                foreach (var r in ropes)
                {
                    int n = r.p.Length, from = Mathf.Max(1, (int)(n * 0.03f));
                    for (int k = near.Count - 1; k >= 0; k--)
                    {
                        var cr = near[k];
                        if (cr == null || !cr.alive || struck.Contains(cr)) continue;
                        Vector2 c = cr.transform.position; float rr = FLogic.BodyRadius(cr) + 0.06f;
                        for (int i = from; i < n - 1; i++)
                        {
                            if (r.Speed(i, Dt) < minSpeed && r.Speed(i + 1, Dt) < minSpeed) continue;
                            if (DistToSegment(c, r.p[i], r.p[i + 1]) > rr) continue;
                            struck.Add(cr);
                            try { onHit?.Invoke(cr, 0); } catch (System.Exception e) { FlagellantPlugin.Log.LogWarning("Lash hit: " + e.Message); }
                            break;
                        }
                    }
                }
            }

            /// (2.7.7) a moving part of the lash crossing a chest's, barrel's... shape: the game's own hit on it (once)
            void TouchThings()
            {
                if (things.Count == 0) return;
                float minSpeed = HitSpeed / scale;
                for (int k = things.Count - 1; k >= 0; k--)
                {
                    var col = things[k];
                    if (col == null || thingsHit.Contains(col)) { things.RemoveAt(k); continue; }
                    var b = col.bounds; b.Expand(0.1f);
                    bool hit = false; Vector2 at = default;
                    foreach (var r in ropes)
                    {
                        int n = r.p.Length;
                        for (int i = Mathf.Max(1, (int)(n * 0.03f)); i < n && !hit; i++)
                        {
                            if (r.Speed(i, Dt) < minSpeed) continue;
                            Vector2 pt = r.p[i], mid = (r.p[i] + r.p[i - 1]) * 0.5f;
                            if (b.Contains(new Vector3(pt.x, pt.y, b.center.z))) { hit = true; at = pt; }
                            else if (b.Contains(new Vector3(mid.x, mid.y, b.center.z))) { hit = true; at = mid; }
                        }
                        if (hit) break;
                    }
                    if (!hit) continue;
                    thingsHit.Add(col); things.RemoveAt(k);
                    if (FLogic.HitThing(hero, src, col)) try { onThing?.Invoke(at); } catch { }
                }
            }

            static float DistToSegment(Vector2 c, Vector2 a, Vector2 b)
            {
                Vector2 ab = b - a; float l2 = ab.sqrMagnitude;
                float tt = l2 > 1e-8f ? Mathf.Clamp01(Vector2.Dot(c - a, ab) / l2) : 0f;
                return (c - (a + ab * tt)).magnitude;
            }

            /// the crack: when the tip has come round ahead of him (or a moment after the sweep ended)
            void CrackCheck(float u, float facing)
            {
                if (cracked) return;
                var mid = ropes[ropes.Count / 2];
                Vector2 hand = mid.p[0], tip = mid.p[mid.p.Length - 1], d = tip - hand;
                float a = Mathf.DeltaAngle(facing, Mathf.Atan2(d.y, d.x) * Mathf.Rad2Deg);
                if (!((u >= KeyT[1] * 0.6f && a >= 10f && a <= 100f) || u >= KeyT[1] + Tau + 0.02f)) return;
                cracked = true;
                float ta = Mathf.Atan2(tip.y - mid.p[mid.p.Length - 2].y, tip.x - mid.p[mid.p.Length - 2].x) * Mathf.Rad2Deg;
                LashCrack(tip, ta, kind, hero, heroSr);
                try { onCrack?.Invoke(0, tip); } catch (System.Exception e) { FlagellantPlugin.Log.LogWarning("Lash crack: " + e.Message); }
            }

            void Draw()
            {
                float u = t / scale;
                float alpha = 1f - Mathf.Pow(Mathf.Clamp01((u - RetractAt) / Retract), 2f);
                foreach (var r in ropes) r.Draw(alpha, spriteLen);
                PlaceHandle(grip, WhipHand(hero), Mathf.Atan2(hero.transform.right.y, hero.transform.right.x) * Mathf.Rad2Deg + HandleAng(u));
            }

            public static int Out; bool counted;                                           // (lashes out now: the idle whip hides meanwhile)
            bool lashed;
            void OnDestroy() { if (counted) { counted = false; Out = Mathf.Max(0, Out - 1); } if (lashed) { lashed = false; Lashing = Mathf.Max(0, Lashing - 1); } }
        }
        // ---------------- Sinner's Strike: he vanishes in a dark beam, lands in dust, each blow breaks armour
        // (no round glows here: only the beam and the dust of those game effects are kept)
        public static void SinnerVanish(Vector2 from) =>
            GameFx.Spawn("Hunter_Step_Beamup", from, 0f, 0.8f, DarkBlood, 1.5f, null, new[] { "Hunter_Step_Beamup", "DustParticle_OnAttack" });
        public static readonly Color Dust = new Color(0.62f, 0.42f, 0.38f, 1f);
        public static void SinnerAppear(Vector2 to) =>
            GameFx.Spawn("DashBlue", to, 0f, 0.8f, Dust, 1.8f, null, new[] { "DashBlue", "Dust" });
        public static void SinnerHit(Vector2 me, Vector2 tp, bool last)
        {
            float rot = Mathf.Atan2(tp.y - me.y, tp.x - me.x) * Mathf.Rad2Deg;
            GameFx.Spawn("pcm:particles_armorReduce_Directed", tp, rot, 1f, null, 1.5f);
        }

        /// one, two, three: a sharp blood streak cut in one quick stroke from a to b (the Berserker's own leap trail,
        /// in blood red, drawn by a short fast stroke - only a picture, the hero is not moved by it)
        public static void SinnerStreak(Vector2 a, Vector2 b, int k)
        {
            var go = GameFx.Spawn("BersTrail", a, 0f, 0.8f + 0.15f * k, Blood, 0.7f);
            if (go == null) return;
            var mv = go.AddComponent<FxStroke>();
            mv.from = a; mv.to = b; mv.time = 0.06f;
        }

        // ---------------- Martyr's Hand: only the triangle of the blow, burning orange, a heavy impact in it
        public static void MartyrBlow(Vector2 me, float rot, float R, Character hero)
        {
            // the triangle: a soft additive glow like the game's own area particles
            var go = new GameObject("Flagellant_martyrWedge");
            go.transform.position = me + Dir(rot) * (R * 0.5f);
            go.transform.rotation = Quaternion.Euler(0f, 0f, rot);
            go.transform.localScale = Vector3.one * R;
            var w = go.AddComponent<SpriteRenderer>();
            w.sprite = GameFx.SoftWedge;
            var mat = GameFx.Additive; if (mat != null) w.sharedMaterial = mat;
            w.color = new Color(1f, 0.5f, 0.12f, 1f);
            try { var hs = hero != null ? hero.heroSprite : null; if (hs != null) { w.sortingLayerID = hs.sortingLayerID; w.sortingOrder = hs.sortingOrder + 30; } } catch { }
            if (GameFx.PreviewLayer >= 0) go.layer = GameFx.PreviewLayer;
            var f = go.AddComponent<FxLife>(); f.life = 0.4f; f.grow = 1.05f;
            GameFx.Spawn("DashBlue", me + Dir(rot) * (R * 0.35f), rot, 0.8f, Dust, 1.6f, null, new[] { "DashBlue", "Dust" });
        }
        public static void MartyrHit(Vector2 tp)
        {
            GameFx.Spawn("pcm:particles_dmg_bleed", tp, 0f, 1f, null, 1.5f);
        }

        // ---------------- Hammer of Penance: the spiked ball on its chain goes round over his head (from behind him),
        // then comes down in front of him; cracks in the ground, dust and stone chips where it lands
        /// (the user, 2.6.3: no separate club flying about - it looked bent - and no slow swing) the Hammer of
        /// Penance is the game's own blow of the club in his hand; the crack is left on the floor as it lands
        /// (2.6.4, the user: the blow was quick but the hit came late) the game calls the skill on the blow itself - the
        /// crack and the damage come at once, no wait of our own
        public static System.Collections.IEnumerator HammerSwing(Character ch, Vector2 target)
        {
            yield break;
        }

        public static void HammerImpact(Character ch, Vector2 at, float r)
        {
            // cracks in the floor that slowly fade, the game's dust, a ring of stone chips flying out
            var cr = Art.MakeSprite("hammer_crater", at, Mathf.Max(0.8f, r * 0.95f) * 24f / 42f * 1.5f, ch, -2);
            if (cr != null) { cr.transform.rotation = Quaternion.Euler(0f, 0f, Random.Range(0f, 360f)); var f = cr.gameObject.AddComponent<FxLife>(); f.life = 2.2f; f.grow = 1f; }
            GameFx.Spawn("DashBlue", at, 0f, 0.9f, Dust, 1.8f, null, new[] { "DashBlue", "Dust" });
            GameFx.Spawn("pcm:particles_armorReduce_Destr", at, 0f, 1f, null, 1.5f);
            for (int k = 0; k < 9; k++)
            {
                float a = k * 40f + Random.Range(-15f, 15f);
                FLogic.Fx("spark", at, Random.Range(0f, 360f), Random.Range(0.6f, 1f), Dust, Random.Range(0.25f, 0.4f), ch, 33, 0.7f, null, Dir(a) * Random.Range(1.6f, 3f));
            }
        }

        public static void HammerHit(Vector2 tp)
        {
            GameFx.Spawn("pcm:particles_armorReduce_Directed", tp, 90f, 1f, null, 1.5f);
        }

        // ---------------- Divine Punishment: a ring of holy light over the area, a beam from above on every enemy, cursed hits
        public static void Wrath(Vector2 me, float R, Transform follow = null)
        {
            GameFx.Spawn("RingAura_AntiUndead", me, 0f, R / 1.4f, Holy, 1.6f, follow);
            GameFx.Spawn("ShockwavePower", me, 0f, R * 0.45f, new Color(1f, 0.35f, 0.25f, 0.9f), 1.2f);
        }
        public static void WrathHit(Vector2 tp)
        {
            GameFx.Spawn("Hunter_Step_Beamup", tp, 0f, 1f, Holy, 1.6f);
            GameFx.Spawn("pcm:prefab_eff_curseMagic", tp, 0f, 1f, null, 2f);
        }

        // ---------------- Torment: blood is torn out of the enemies and gathers on him, then a great blood-and-fire blast
        public static void TormentDonor(Vector2 tp) => GameFx.Spawn("pcm:particles_dmg_bleed", tp, 0f, 1f, null, 1.5f);
        public static void TormentGather(Vector2 me, Transform follow = null) =>
            GameFx.Spawn("Flash_star_HunterSign", me, 0f, 0.35f, Blood, 0.8f, follow);
        public static void TormentBlast(Vector2 me, float R)
        {
            GameFx.Spawn("pcm:particles_explosion", me, 0f, Mathf.Max(1f, R * 0.5f), null, 2.5f);
            GameFx.Spawn("Explosion_Magic", me, 0f, R * 0.5f, Blood, 1.5f);
            GameFx.Spawn("ShockwavePower", me, 0f, R * 0.45f, Blood, 1.2f);
            GameFx.Spawn("pcm:prefab_dec_explosionTrace", me, 0f, 1f, null, 8f);
        }

        // ---------------- shared bits of the lashes
        static SpriteRenderer LashPiece(Transform parent, Sprite s, SpriteRenderer heroSr, int order)
        {
            var g = new GameObject("piece"); g.transform.SetParent(parent, false);
            var r = g.AddComponent<SpriteRenderer>(); r.sprite = s;
            if (heroSr != null) { r.sortingLayerID = heroSr.sortingLayerID; r.sortingOrder = heroSr.sortingOrder + order; }
            if (GameFx.PreviewLayer >= 0) g.layer = GameFx.PreviewLayer;
            return r;
        }

        static void LashTrail(GameObject g, WhipKind kind, SpriteRenderer heroSr, float time = 0.14f)
        {
            try
            {
                var tr = g.AddComponent<TrailRenderer>();
                tr.time = time; tr.minVertexDistance = 0.02f; tr.widthMultiplier = kind.trailW;
                tr.widthCurve = AnimationCurve.Linear(0f, 1f, 1f, 0f);
                var sh = Shader.Find("Sprites/Default");
                if (sh != null) tr.material = new Material(sh);
                tr.startColor = kind.trail; tr.endColor = new Color(kind.trail.r, kind.trail.g, kind.trail.b, 0f);
                if (heroSr != null) { tr.sortingLayerID = heroSr.sortingLayerID; tr.sortingOrder = heroSr.sortingOrder + 30; }
                tr.Clear();
            }
            catch { }
        }

        /// the crack of a lash tip: a white star flash and a few sparks in the lash's colour
        static void LashCrack(Vector2 at, float a, WhipKind kind, Character hero, SpriteRenderer heroSr, float size = 1.3f, int sparks = 7)
        {
            var s = Art.Get("whip", "crack", 42f);
            if (s != null)
            {
                var g = new GameObject("Flagellant_whipCrack");
                g.transform.position = new Vector3(at.x, at.y, 0f);
                g.transform.rotation = Quaternion.Euler(0f, 0f, a + 45f);
                g.transform.localScale = Vector3.one * size;
                var r = g.AddComponent<SpriteRenderer>(); r.sprite = s;
                r.color = Color.Lerp(Color.white, kind.trail, 0.3f);
                if (heroSr != null) { r.sortingLayerID = heroSr.sortingLayerID; r.sortingOrder = heroSr.sortingOrder + 33; }
                if (GameFx.PreviewLayer >= 0) g.layer = GameFx.PreviewLayer;
                var fl = g.AddComponent<FxLife>(); fl.life = 0.09f; fl.grow = 2.4f;
            }
            for (int k = 0; k < sparks; k++)
            {
                float sa = (a + Random.Range(-70f, 70f)) * Mathf.Deg2Rad;
                var v = new Vector2(Mathf.Cos(sa), Mathf.Sin(sa)) * Random.Range(1.5f, 3.2f);
                FLogic.Fx("spark", at, Random.Range(0f, 360f), Random.Range(0.6f, 1.0f), Color.Lerp(Color.white, kind.trail, 0.5f), Random.Range(0.12f, 0.22f), hero, 34, 0.6f, null, v);
            }
        }

        // ---------------- Quick Snap (2.7.5): thrown dead straight ahead as a rolling loop that runs out to the tip; when
        // the lash is straight its tip cracks (the hit), then he jerks it back and a ripple runs down it as it comes in
        public const float SnapOut = 0.07f, SnapHold = 0.04f, SnapBack = 0.1f;
        /// starts the lash; returns when its tip arrives (the moment of the hit), at his attack speed
        public static float Snap(Character ch, float len)
        {
            if (ch == null) return 0f;
            var go = new GameObject("Flagellant_snap");
            var s = go.AddComponent<FxSnap>(); s.hero = ch; s.style = WhipStyle(ch); s.len = len; s.scale = SwingScale(ch);
            return SnapOut * s.scale;
        }

        public class FxSnap : MonoBehaviour
        {
            public Character hero; public string style = "leather"; public float len = 3f, scale = 1f;
            const float Dt = 1f / 600f, Loop = 0.16f, Ripple = 0.12f;
            WhipKind kind; Rope rope; SpriteRenderer heroSr, grip; Vector2 fwd, side;
            float t, acc, spriteLen = 0.19f, curLe; bool cracked, started;

            void Start()
            {
                kind = Kind(style);
                var seg = Art.Get("whip", style + "_seg", 42f);
                var tp = Art.Get("whip", style + "_tip", 42f);
                if (seg == null || hero == null) { Destroy(gameObject); return; }
                try { heroSr = hero.heroSprite; } catch { }
                Lashing++; lashed = true; LastLash = Time.time;
                spriteLen = Mathf.Max(0.05f, seg.rect.width / 42f);
                fwd = ((Vector2)hero.transform.right).normalized;               // strictly straight: the line is fixed
                side = new Vector2(fwd.y, -fwd.x);                              // his right side
                len = Mathf.Max(0.2f, len - HandLen);
                int n = Mathf.Clamp(Mathf.RoundToInt(len / spriteLen * 1.1f), 10, 40) + 1;
                rope = new Rope { len = len, p = new Vector2[n], q = new Vector2[n], aim = new Vector2[n] };
                rope.segs = RopePieces(transform, seg, n - 1, heroSr);
                rope.tip = tp != null ? LashPiece(transform, tp, heroSr, 32) : null;
                Aim(0f);
                for (int i = 0; i < n; i++) { rope.p[i] = rope.aim[i]; rope.q[i] = rope.aim[i]; }
                grip = HandlePiece(transform, style, hero, heroSr);
                started = true;
                rope.Draw(1f, spriteLen);
                PlaceHandle(grip, WhipHand(hero), Mathf.Atan2(fwd.y, fwd.x) * Mathf.Rad2Deg);
                if (rope.tip != null) LashTrail(rope.tip.gameObject, kind, heroSr, 0.1f);
            }

            /// where the points should be: the part out to the fold lies on the line, the rest is folded back under it
            /// (the loop) - the fold runs out until the lash is straight; after the crack a ripple runs down it
            void Aim(float u)
            {
                Vector2 hand = WhipHand(hero) + fwd * HandLen;                          // out of the handle's end
                float uo = EaseOut3(u / SnapOut);
                float le = len * (0.3f + 0.7f * EaseOut3(u / (SnapOut * 0.6f)));
                float lc = u < SnapOut ? Mathf.Lerp(le * 0.5f, le, uo) : le;
                if (u > SnapOut + SnapHold) { float b = EaseOut3((u - SnapOut - SnapHold) / SnapBack); le = len * (1f - 0.85f * b); lc = le; }
                float w = u < SnapOut ? Loop * (1f - uo) : 0f;
                float rip = u < SnapOut ? 0f : Ripple * Mathf.Exp(-(u - SnapOut) * 22f);
                int n = rope.p.Length;
                for (int i = 0; i < n; i++)
                {
                    float s = le * i / (n - 1), along, sd;
                    if (s <= lc) { along = s; sd = 0f; } else { along = 2f * lc - s; sd = w; }
                    float r = along / Mathf.Max(len, 1e-3f);
                    sd += rip * r * Mathf.Sin((r * 2.2f - (u - SnapOut) * 9f) * Mathf.PI * 2f);
                    rope.aim[i] = hand + fwd * along + side * sd;
                }
                curLe = le;
            }

            void Update()
            {
                if (hero == null || !started) { if (started) Destroy(gameObject); return; }
                acc += Time.deltaTime;
                int steps = 0, n = rope.p.Length;
                while (acc >= Dt && steps < 40)
                {
                    acc -= Dt; steps++; t += Dt;
                    float u = t / scale;
                    Aim(u);
                    rope.Step(0.6f, 0.08f, 0.99f, curLe / (n - 1));
                    if (!cracked && u >= SnapOut)
                    {
                        cracked = true;
                        LashCrack(rope.p[n - 1], Mathf.Atan2(fwd.y, fwd.x) * Mathf.Rad2Deg, kind, hero, heroSr, 1.1f, 5);
                    }
                }
                float uu = t / scale;
                rope.Draw(uu < SnapOut + SnapHold ? 1f : 1f - Mathf.Clamp01((uu - SnapOut - SnapHold) / SnapBack), spriteLen);
                PlaceHandle(grip, WhipHand(hero), Mathf.Atan2(fwd.y, fwd.x) * Mathf.Rad2Deg);
                if (uu >= SnapOut + SnapHold + SnapBack) Destroy(gameObject);
            }

            bool lashed;
            void OnDestroy() { if (lashed) { lashed = false; Lashing = Mathf.Max(0, Lashing - 1); } }
        }

        // ---------------- Religious Ecstasy: he flogs himself with his whip - three blows over his shoulders onto his back
        // (right, left, right). Each blow: the lash is thrown out in front of him and held a moment, then SNAPPED over
        // the shoulder in one jerk and lies across his back (a crack, blood), a moment later it is thrown out again.
        // (A swing of the tip round him looked like twirling the whip - the user wants blows.)
        public const float SelfRaise = 0.12f, SelfHold = 0.05f, SelfStrike = 0.05f, SelfRest = 0.11f, SelfBack = 0.12f;
        /// starts the self-flogging; returns when the first blow lands on him
        public static float SelfLash(Character ch)
        {
            if (ch == null) return 0f;
            var go = new GameObject("Flagellant_selfLash");
            var s = go.AddComponent<FxSelfLash>(); s.hero = ch; s.style = WhipStyle(ch);
            return SelfRaise + SelfHold + SelfStrike;
        }

        public class FxSelfLash : MonoBehaviour
        {
            public Character hero; public string style = "leather";
            const float Len = 0.95f;
            WhipKind kind; SpriteRenderer[] segs; SpriteRenderer tip, heroSr, held;
            float t, segW = 0.15f; int cracked;
            static float Blow => SelfRaise + SelfHold + SelfStrike + SelfRest;
            static float Hit => SelfRaise + SelfHold + SelfStrike;                  // when in a blow the lash lands

            void Start()
            {
                kind = Kind(style);
                var seg = Art.Get("whip", style + "_seg", 42f);
                var tp = Art.Get("whip", style + "_tip", 42f);
                if (seg == null || hero == null) { Destroy(gameObject); return; }
                try { heroSr = hero.heroSprite; } catch { }
                held = null; Lashing++; lashed = true; LastLash = Time.time;
                segW = Mathf.Max(2f, seg.rect.width - 2f) / 42f;
                int n = Mathf.Clamp(Mathf.RoundToInt(Len / segW), 4, 14);
                segs = new SpriteRenderer[n];
                for (int i = 0; i < n; i++) segs[i] = LashPiece(transform, seg, heroSr, 31);
                tip = tp != null ? LashPiece(transform, tp, heroSr, 32) : null;
                Update();
            }

            const int Blows = 3;

            /// the tip of the lash and the bend point of its arc at a moment u of a blow (side -1 = over his right
            /// shoulder, +1 = over the left); same maths as ArtGen SelfLashSim (the frames were checked there)
            static (Vector2 tip, Vector2 ctrl) Pose(Vector2 me, Vector2 hand, float face, float u, float side, bool first)
            {
                Vector2 fwd = Dir(face), sd = Dir(face + side * 90f);
                Vector2 front = me + fwd * 0.95f + sd * 0.12f;                    // thrown out in front of him
                Vector2 back = me - fwd * 0.34f + sd * 0.06f;                     // lying across his back
                Vector2 shoulder = me + sd * 0.34f + fwd * 0.05f;                 // the lash goes over this shoulder
                Vector2 start = first ? hand + fwd * 0.25f : back;
                if (u < SelfRaise)
                {
                    float k = u / SelfRaise; k = 1f - (1f - k) * (1f - k);
                    Vector2 tip = Vector2.Lerp(start, front, k);
                    return (tip, Vector2.Lerp(first ? (hand + tip) * 0.5f : shoulder, (hand + tip) * 0.5f, k));
                }
                if (u < SelfRaise + SelfHold) return (front, (hand + front) * 0.5f + fwd * 0.04f);
                if (u < Hit)
                {
                    float k = (u - SelfRaise - SelfHold) / SelfStrike; k *= k;     // the jerk speeds up into the blow
                    return (Vector2.Lerp(front, back, k), Vector2.Lerp((hand + front) * 0.5f, shoulder, k));
                }
                return (back, shoulder);
            }

            static Vector2 Bez(Vector2 a, Vector2 c, Vector2 b, float t) { float m = 1f - t; return m * m * a + 2f * m * t * c + t * t * b; }

            void Update()
            {
                if (hero == null || segs == null) { Destroy(gameObject); return; }
                t += Time.deltaTime;
                Vector2 me = hero.transform.position;
                Vector2 hand = me;
                try { if (hero.RightHandSprite != null) hand = hero.RightHandSprite.transform.position; } catch { }
                float face = Mathf.Atan2(hero.transform.right.y, hero.transform.right.x) * Mathf.Rad2Deg;
                float end = Blows * Blow;
                int blow = Mathf.Min(Blows - 1, Mathf.FloorToInt(t / Blow));
                float u = Mathf.Min(t - blow * Blow, Blow);
                float side = blow % 2 == 0 ? -1f : 1f;                                // right shoulder, left, right
                float back = Mathf.Clamp01((t - end) / SelfBack);
                float alpha = 1f - back;
                var (tipP, ctrl) = Pose(me, hand, face, u, side, blow == 0);
                tipP = Vector2.Lerp(tipP, hand, back * 0.8f); ctrl = Vector2.Lerp(ctrl, hand, back * 0.8f);
                int n = segs.Length;
                Vector2 prev = hand;
                for (int i = 1; i <= n; i++)
                {
                    Vector2 q = Bez(hand, ctrl, tipP, i / (float)n);
                    Vector2 dd = q - prev; float seg = dd.magnitude;
                    float a = Mathf.Atan2(dd.y, dd.x) * Mathf.Rad2Deg;
                    var s = segs[i - 1];
                    s.transform.position = new Vector3((prev.x + q.x) * 0.5f, (prev.y + q.y) * 0.5f, 0f);
                    s.transform.rotation = Quaternion.Euler(0f, 0f, a);
                    s.transform.localScale = new Vector3(Mathf.Clamp(seg / Mathf.Max(0.01f, segW), 0.4f, 1.6f), 1f, 1f);
                    s.color = new Color(1f, 1f, 1f, alpha);
                    if (i == n && tip != null)
                    {
                        tip.transform.position = new Vector3(q.x, q.y, 0f);
                        tip.transform.rotation = Quaternion.Euler(0f, 0f, a);
                        tip.color = new Color(1f, 1f, 1f, alpha);
                    }
                    prev = q;
                }
                // every blow lands on his back: a crack, his blood spurts, the camera jolts a little
                if (cracked < Blows && t >= cracked * Blow + Hit)
                {
                    cracked++;
                    LashCrack(tipP, face + side * 175f, kind, hero, heroSr, 0.9f, 4);
                    GameFx.Spawn("pcm:particles_dmg_bleed", tipP, 0f, 0.9f, null, 1.2f);
                    FLogic.Splash(hero, tipP, 4, 1.4f, 0.9f);
                    FLogic.Shake(0.06f, 0.06f);
                }
                if (t >= end + SelfBack) Destroy(gameObject);
            }

            bool lashed;
            void OnDestroy() { if (lashed) { lashed = false; Lashing = Mathf.Max(0, Lashing - 1); } }
        }

        /// moves a trail picture from a to b in a moment (draws a sharp streak)
        public class FxStroke : MonoBehaviour
        {
            public Vector2 from, to; public float time = 0.06f;
            float t;
            void Update()
            {
                t += Time.deltaTime;
                Vector2 p = Vector2.Lerp(from, to, Mathf.Clamp01(t / Mathf.Max(0.01f, time)));
                transform.position = new Vector3(p.x, p.y, transform.position.z);
            }
        }

        // ---------------- Religious Ecstasy: a burst of his own blood and the game's "damage up" glow on him
        public static void Ecstasy(Vector2 me, Transform follow = null)
        {
            GameFx.Spawn("Flash_star_HunterSign", me, 0f, 0.6f, Blood, 0.9f, follow);
            GameFx.Spawn("pcm:particles_blood_onDie", me, 0f, 1f, null, 2f);
            GameFx.Spawn("pcm:particles_getBuff_dmgMod", me, 0f, 1f, null, 2.5f, follow);
        }

        // ---------------- Blood Cleansing: blood runs from the cut, a small holy flash of cleansing (a third of the old size)
        public static void Cleansing(Vector2 me, Vector2 fwd, Transform follow = null)
        {
            GameFx.Spawn("pcm:particles_dmg_bleed", me + fwd * 0.35f, 0f, 1f, null, 1.5f);
            GameFx.Spawn("Burst_rainbow_healGrass_12", me, 0f, 0.4f, new Color(1f, 0.3f, 0.25f, 1f), 2f, follow);
            GameFx.Spawn("Particles_Necr_OnSpawnSeal", me, 0f, 0.35f, Holy, 1.2f, follow);
        }
    }
}
