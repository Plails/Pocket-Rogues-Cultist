using System;
using System.Collections.Generic;
using System.Linq;
using HarmonyLib;
using UnityEngine;

namespace OccultSanctum
{
    /// The cultists' ritual, made anew for 0.45.0 with the user. Once only five plain cultists are left alive in the whole
    /// sanctum they drop everything and RUN to the great circle, each to a point of its star (they do not fight back on
    /// the way, they can be cut down). When all who live have come, the pentagram takes fire from their points inwards,
    /// they raise and lower their hands in one rhythm, and the floor splits open in its heart. Winged demons climb out of
    /// the rift one by one - every two seconds with five cultists, every four with one, never more than ten alive at
    /// once - for as long as a cultist lives. With every cultist slain the rift draws together; with the last it closes.
    public class Ritual : MonoBehaviour
    {
        public Vector2 Center;
        public const int Five = 5, MaxDevils = 10;
        const float Points = 51f / 24f;          // the star's points: 51 px from the middle of the picture
        const float RunSpeed = 4.6f, StuckFor = 20f;
        static readonly float[] Width = { 0f, .26f, .44f, .62f, .82f, 1f };     // how wide the rift is held by 0..5 cultists
        static float Every(int men) => Mathf.Lerp(4f, 2f, (men - 1) / 4f);

        enum St { Waiting, Gathering, Lighting, Open, Closing, Done }
        St st = St.Waiting;
        float t0, nextLook, nextDevil, beat0;
        public string State => st.ToString();
        public Rift TheRift => rift;
        public readonly List<Mob> Devils = new List<Mob>(); public int Came;

        /// one of those who hold the rift
        public class Man
        {
            public Mob m; public AIController ai; public Pathfinding.AIPath path; public Rigidbody2D rb; public Animator an;
            public Vector2 tip, mark; public float markT, poseT; public AnimationClip clip; public Transform[] bones; public Vector3[] pos; public Quaternion[] rot; public bool there; public RigidbodyConstraints2D cons; public SpriteRenderer hands;
        }
        public readonly List<Man> Men = new List<Man>();
        public static readonly HashSet<Creature> Called = new HashSet<Creature>();

        Rift rift; SpriteRenderer fire; RitualMark mapMark; float fireK;

        static int moveHash = int.MinValue;
        static System.Reflection.PropertyInfo animProp;
        public static void MoveAnim(Creature c, bool on)
        {
            try
            {
                if (moveHash == int.MinValue) { var f = AccessTools.Field(typeof(AIController), "s_animMove"); moveHash = f != null ? (int)f.GetValue(null) : Animator.StringToHash("Move"); }
                if (animProp == null) animProp = AccessTools.Property(typeof(Controller), "anim");
                var an = c != null && c.ctrl != null && animProp != null ? animProp.GetValue(c.ctrl) as Animator : null;
                if (an != null) an.SetBool(moveHash, on);
            }
            catch { }
        }

        /// those who pray in the game's healing pose: its shot is swallowed (RitualNoShotPatch)
        public static readonly HashSet<Controller> Casters = new HashSet<Controller>();

        // the summoning: one of the game's own movements of the arms, led forth and back between two of its moments
        public static string ClipName = "rm_wizStr"; public static float Low = .03f, High = .42f;
        const float BeatLen = 2.4f;

        static bool Lives(Mob m) => m != null && m.alive && m.gameObject.activeInHierarchy;

        void FixedUpdate() { try { Tick(); } catch (Exception e) { SanctumPlugin.Log.LogError("Sanctum ritual: " + e); Abort(); } }
        void Update()
        {
            try { if (st == St.Lighting || st == St.Open) foreach (var h in Men) if (h.there && Lives(h.m)) Pose(h); Fire(); }
            catch (Exception e) { SanctumPlugin.Log.LogError("Sanctum ritual, pose: " + e); Abort(); }
        }

        void Tick()
        {
            float dt = Time.fixedDeltaTime;
            if (st == St.Done) return;
            if (st == St.Waiting)
            {
                if (Time.time < nextLook) return;
                nextLook = Time.time + .4f;
                Look();
                return;
            }
            if (st == St.Closing)
            {
                rift.Level = Mathf.MoveTowards(rift.Level, 0f, dt * .6f);
                fireK = Mathf.MoveTowards(fireK, 0f, dt * .8f); rift.Heat = fireK;
                if (fireK <= 0f && rift.Level <= 0f) { CleanUp(); st = St.Done; SanctumPlugin.Log.LogInfo("Sanctum ritual: done"); }
                return;
            }
            // the men: to their points, or standing there
            bool all = true; int holding = 0;
            foreach (var h in Men.ToList())
            {
                if (!Lives(h.m))
                {
                    LetGo(h); Men.Remove(h);
                    if (st == St.Open) { rift.Flash = Mathf.Max(rift.Flash, .4f); Shake(.15f, .12f); Breakables.StoneSound(Center); }
                    SanctumPlugin.Log.LogInfo("Sanctum ritual: a cultist falls, " + Men.Count + " left");
                    continue;
                }
                bool ready = Bring(h, dt);
                if (!Men.Contains(h)) continue;                                        // he cannot get through: they go on without him
                if (h.there) holding++;
                if (!ready) all = false;
            }
            if (Men.Count == 0)
            {
                SanctumPlugin.Log.LogInfo("Sanctum ritual: no cultist is left, " + (rift.Level > 0f ? "the rift closes" : "it never began") + "; demons came: " + Came);
                st = St.Closing; t0 = Time.time; return;
            }
            if (st == St.Gathering)
            {
                if (all) { st = St.Lighting; t0 = beat0 = Time.time; SanctumPlugin.Log.LogInfo("Sanctum ritual: " + Men.Count + " stand on the star, the pentagram takes fire"); }
                return;
            }
            if (st == St.Lighting)
            {
                float k = (Time.time - t0) / 1.3f; fireK = Mathf.Clamp01(k); rift.Heat = fireK;
                if (k < 1.15f) return;
                st = St.Open; t0 = Time.time; nextDevil = Time.time + 2f;
                Shake(1.1f, .22f); Breakables.StoneSound(Center);
                try { SFXController.Instance.PlaySFX(new[] { GameManager.Instance.sfx_openPortal }, Center, 0f, 1f, 200f); } catch { }
                SanctumPlugin.Log.LogInfo("Sanctum ritual: the floor splits open");
                return;
            }
            // open: the rift follows the number of those who hold it
            float want = Width[Mathf.Clamp(holding, 0, Five)];
            rift.Level = Mathf.MoveTowards(rift.Level, want, dt * .6f);
            Devils.RemoveAll(d => !Lives(d));
            if (Devils.Count >= MaxDevils) { nextDevil = Mathf.Max(nextDevil, Time.time + .6f); return; }
            if (holding > 0 && Time.time >= nextDevil && rift.Level >= want - .05f) { nextDevil = Time.time + Every(holding); CallDevil(); }
        }

        /// how many plain cultists live in the whole sanctum; those shut in behind a secret wall cannot come, they do not count
        void Look()
        {
            if (Cultist.All.Count <= Five) return;
            var can = Cultist.All.Where(Lives).Where(Reaches).ToList();
            if (can.Count > Five || can.Count == 0) return;
            st = St.Gathering; t0 = Time.time;
            Sermon.End();
            rift = Rift.Make(Center, transform);
            fire = Builder.Sr("occ_circle_hot_0", Center, Builder.floorLayer, Builder.floorOrder + 4, null, transform); fire.color = Color.clear;
            mapMark = RitualMark.Make(Center, transform);
            // each his own point of the star, the nearest ones first
            var tips = Enumerable.Range(0, Five).Select(i => Center + Dir(90f + 72f * i) * Points).ToList();
            var left = new List<Mob>(can);
            while (left.Count > 0)
            {
                var best = left.SelectMany(a => tips.Select(b => (man: a, tip: b))).OrderBy(x => ((Vector2)x.man.transform.position - x.tip).sqrMagnitude).First();
                var m = best.man; left.Remove(m); tips.Remove(best.tip);
                var ai = m.GetComponent<AIController>();
                Animator an = null; try { an = m.ctrl != null ? m.ctrl.anim : null; } catch { }
                Men.Add(new Man { m = m, ai = ai, path = ai != null ? ai._ai : null, rb = m.GetComponent<Rigidbody2D>(), an = an, tip = best.tip, mark = m.transform.position, markT = Time.time, cons = RigidbodyConstraints2D.FreezeRotation });
                Called.Add(m);
            }
            // nobody stands in their way in the passages, and they do not kick the candles and the barrels along
            var goods = FindObjectsOfType<Container>().Select(x => x.GetComponent<Rigidbody2D>()).Where(x => x != null && x.bodyType == RigidbodyType2D.Dynamic).SelectMany(x => x.GetComponentsInChildren<Collider2D>()).ToList();
            foreach (var h in Men) foreach (var a in h.m.GetComponents<Collider2D>()) foreach (var b in goods) if (a != null && b != null) Physics2D.IgnoreCollision(a, b);
            foreach (var h in Men)
                foreach (var go in GameManager.Instance.mobsGo)
                {
                    if (go == null || go == h.m.gameObject) continue;
                    foreach (var a in h.m.GetComponents<Collider2D>()) foreach (var b in go.GetComponents<Collider2D>()) if (a != null && b != null) Physics2D.IgnoreCollision(a, b);
                }
            SanctumPlugin.Log.LogInfo("Sanctum ritual: " + Men.Count + " cultists are left of " + Cultist.All.Count + ", they run to the circle from " + string.Join(", ", Men.Select(h => ((Vector2)h.m.transform.position - h.tip).magnitude.ToString("0"))) + " tiles away");
        }

        bool Reaches(Mob m)
        {
            try
            {
                var ap = AstarPath.active; if (ap == null) return true;
                var a = ap.GetNearest(m.transform.position, Pathfinding.NNConstraint.Default).node;
                var b = ap.GetNearest(Center + Vector2.down * Points, Pathfinding.NNConstraint.Default).node;
                return a == null || b == null || a.Area == b.Area;
            }
            catch { return true; }
        }

        static Vector2 Dir(float deg) => new Vector2(Mathf.Cos(deg * Mathf.Deg2Rad), Mathf.Sin(deg * Mathf.Deg2Rad));
        static float Ang(Vector2 d) => Mathf.Atan2(d.y, d.x) * Mathf.Rad2Deg;

        /// brings him to his point and turns him to the middle; true when he stands there
        bool Bring(Man h, float dt)
        {
            // (far from the hero the game puts its monsters to sleep, and wakes them with their own mind again: not these)
            if (h.ai != null) h.ai._enableAI = false;
            if (h.rb != null && !h.rb.simulated) { h.rb.simulated = true; foreach (var c in h.m.GetComponents<Collider2D>()) c.enabled = true; }
            var path = h.path; Vector2 at = h.m.transform.position, d = h.tip - at;
            if (h.there)
            {
                if (path != null) path.canMove = false;
                if (h.rb != null) { h.rb.velocity = Vector2.zero; h.rb.constraints = RigidbodyConstraints2D.FreezeAll; }
                float face = Ang(Center - at);
                h.m.transform.rotation = Quaternion.RotateTowards(h.m.transform.rotation, Quaternion.Euler(0f, 0f, face), 260f * dt);
                return Mathf.Abs(Mathf.DeltaAngle(h.m.transform.eulerAngles.z, face)) < 6f;
            }
            if ((at - h.mark).sqrMagnitude > .36f) { h.mark = at; h.markT = Time.time; }
            else if (Time.time - h.markT > StuckFor)
            {
                SanctumPlugin.Log.LogInfo("Sanctum ritual: one of them cannot get through (" + at + "), they begin without him");
                LetGo(h); Men.Remove(h); if (h.ai != null) h.ai._enableAI = true; if (path != null) path.canMove = true;
                return false;
            }
            if (d.magnitude < .08f) { h.there = true; if (h.an != null) h.an.speed = 1f; MoveAnim(h.m, false); return false; }
            if (h.rb != null) h.rb.constraints = RigidbodyConstraints2D.FreezeRotation;
            if (h.an != null) h.an.speed = 1.5f;                                              // he runs
            MoveAnim(h.m, true);
            Vector2 v;
            if (d.magnitude < 1f || path == null)                                             // the last steps: straight to the very point
            {
                if (path != null) path.canMove = false;
                v = d.normalized; var p = Vector2.MoveTowards(at, h.tip, (path == null ? RunSpeed : 2.6f) * dt);
                if (h.rb != null) { h.rb.velocity = Vector2.zero; h.rb.position = p; }
                h.m.transform.position = new Vector3(p.x, p.y, h.m.transform.position.z);
            }
            else
            {
                if (!((Behaviour)(object)path).enabled) ((Behaviour)(object)path).enabled = true;
                path.canMove = true; path.enableRotation = false; path.maxSpeed = RunSpeed; path.destination = new Vector3(h.tip.x, h.tip.y, 0f);
                v = path.velocity; if (v.sqrMagnitude < .04f) v = d;
            }
            h.m.transform.rotation = Quaternion.RotateTowards(h.m.transform.rotation, Quaternion.Euler(0f, 0f, Ang(v)), 540f * dt);
            return false;
        }

        /// hands up, hands down, all in one rhythm, without a stop: the game's own animation, its arms only led by the
        /// ritual's beat. They begin softly, out of the pose they came to a stand in.
        void Pose(Man h)
        {
            var an = h.an; if (an == null) return;
            if (h.clip == null)
            {
                h.clip = an.runtimeAnimatorController.animationClips.FirstOrDefault(x => x != null && x.name == ClipName);
                if (h.clip == null) { h.an = null; SanctumPlugin.Log.LogWarning("Sanctum ritual: no movement " + ClipName); return; }
                h.poseT = Time.time; an.enabled = false;
                h.bones = h.m.GetComponentsInChildren<Transform>(true).Where(x => x != h.m.transform).ToArray();
                h.pos = h.bones.Select(x => x.localPosition).ToArray(); h.rot = h.bones.Select(x => x.localRotation).ToArray();
            }
            float wave = .5f - .5f * Mathf.Cos((Time.time - beat0) / BeatLen * 2f * Mathf.PI);
            var root = h.m.transform; var p = root.position; var q = root.rotation; var sc = root.localScale;
            h.clip.SampleAnimation(h.m.gameObject, h.clip.length * Mathf.Lerp(Low, High, wave));
            root.position = p; root.rotation = q; root.localScale = sc;
            float k = Mathf.Clamp01((Time.time - h.poseT) / .6f); k = k * k * (3f - 2f * k);
            if (k < 1f) for (int i = 0; i < h.bones.Length; i++) if (h.bones[i] != null) { h.bones[i].localPosition = Vector3.Lerp(h.pos[i], h.bones[i].localPosition, k); h.bones[i].localRotation = Quaternion.Slerp(h.rot[i], h.bones[i].localRotation, k); }
            if (h.hands == null) h.hands = Glow.Flare(transform, h.m.GetComponentsInChildren<SpriteRenderer>(true).FirstOrDefault(x => x.name == "Body"), 12);
            var f = Dir(root.eulerAngles.z);
            h.hands.transform.position = (Vector2)p + f * .34f; h.hands.transform.localScale = Vector3.one * (.45f + .3f * wave); h.hands.color = new Color(1f, .22f, .12f, k * (.25f + .45f * wave));
        }

        void LetGo(Man h)
        {
            if (h.hands != null) Destroy(h.hands.gameObject);
            if (h.m == null) return;
            Called.Remove(h.m);
            if (h.an != null) { h.an.enabled = true; h.an.speed = 1f; }
            if (h.rb != null) h.rb.constraints = h.cons;
            MoveAnim(h.m, false);
        }

        void Fire()
        {
            if (fire == null) return;
            fire.sprite = Art.Get("occ_circle_hot_" + Mathf.Clamp(Mathf.FloorToInt(fireK * 8f), 0, 7));
            fire.color = new Color(1f, 1f, 1f, fireK <= 0f ? 0f : Mathf.Min(1f, fireK * 2f) * (.72f + .18f * Mathf.Sin((Time.time - beat0) / BeatLen * 2f * Mathf.PI - 1.57f)));
        }

        /// one demon climbs out and hops down between two of the star's points
        void CallDevil()
        {
            var from = rift.OnAxis(UnityEngine.Random.Range(-.55f, .55f) * rift.Level); Vector2 to = from;
            for (int i = 0; i < 14; i++)
            {
                to = Center + Dir(126f + 72f * UnityEngine.Random.Range(0, 5) + UnityEngine.Random.Range(-13f, 13f)) * UnityEngine.Random.Range(1.75f, 2f);
                if (Room.In(to) && !Physics2D.OverlapCircleAll(to, .3f).Any(c => c != null && !c.isTrigger)) break;
            }
            var dv = Devil.Spawn(from);
            if (dv == null) return;
            Devils.Add(dv); Came++;
            DevilRise.Begin(dv, from, to);
            rift.Flash = 1f; Shake(.18f, .12f);
            try { SFXController.Instance.PlaySFX(PrefabsContainerManager.Instance.sfx_dmg_fire, Center, 0f, .8f, 120f); } catch { }
        }

        /// the ground trembles for a hero who is near
        void Shake(float time, float str) { try { CameraController.Instance.ShakeAll(time, str, rift.transform, 12f * 12f); } catch { } }

        void CleanUp()
        {
            foreach (var h in Men) LetGo(h);
            Men.Clear(); Called.Clear();
            if (rift != null) rift.Close(); rift = null;
            if (fire != null) Destroy(fire.gameObject);
            if (mapMark != null) Destroy(mapMark.gameObject);
        }

        /// something went wrong: they take up the fight again
        void Abort()
        {
            st = St.Done;
            foreach (var h in Men) if (Lives(h.m)) { if (h.ai != null) h.ai._enableAI = true; if (h.path != null) h.path.canMove = true; }
            try { CleanUp(); } catch { }
        }

        void OnDestroy() { Called.Clear(); }
    }

    /// a cultist who prays with his arms spread does not shoot (the healing animation's event would fire a sphere)
    [HarmonyPatch(typeof(Controller), nameof(Controller.WizEvent))]
    internal static class RitualNoShotPatch
    {
        static bool Prefix(Controller __instance) => !Ritual.Casters.Contains(__instance);
    }
}
