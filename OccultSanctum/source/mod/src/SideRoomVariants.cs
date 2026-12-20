using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace OccultSanctum
{
    /// (0.44.0, the user: "the room is filled, and it is always filled the same; let there be different fillings, the
    /// way the developer makes several different rooms of one meaning") every kind of room comes in three variants: the
    /// first is the old plan (SideRoomPlans.cs, SideRoom.cs), the second and the third are here. The same kind of room
    /// does not come twice in a row in the same variant, and small things inside a variant change too.
    public static partial class SideRoom
    {
        public const int Variants = 3;
        static readonly Dictionary<string, int> lastVariant = new Dictionary<string, int>();
        /// (for the test) which kind and which variant this room must be
        internal static Func<RectInt, string> ForTest; internal static int ForceVariant = -1;

        /// the rooms of worship: there the cultists stand and pray (elsewhere they walk about)
        public static bool Holy(string role) => LookOf(role) == Look.Ritual;

        static int PickVariant(string role)
        {
            if (ForceVariant >= 0) return ForceVariant;
            int v = rnd.Next(Variants);
            if (lastVariant.TryGetValue(role, out int was) && was == v) v = (v + 1 + rnd.Next(Variants - 1)) % Variants;
            lastVariant[role] = v;
            return v;
        }

        // ------------------------------------------------------------------ short words for the plans
        static readonly string[] Prey = { "skel", "rot", "zomb" };
        static bool One(int u, int v, Action<Vector2> put) { if (!Take(u, v)) return false; put(T(u, v)); return true; }
        /// a thing two tiles long across the room (its front to the door)
        static bool Across(int u, int v, Action<Vector2> put) { if (!TakeAll((u, v), (u + 1, v))) return false; put((T(u, v) + T(u + 1, v)) / 2f); return true; }
        /// a thing two tiles long against a side wall, on both sides alike: put gets the place and the way it faces
        static bool Sides2(int v, Action<Vector2, float> put) => Sym((p, s) => put(p, SideRot(s)), (Inset(v), v), (Inset(v), v + 1));
        static bool Cage4(int u, int v, string kind)
        {
            if (!TakeAll((u, v), (u + 1, v), (u, v + 1), (u + 1, v + 1))) return false;
            Breakables.Cage(kind, (T(u, v) + T(u + 1, v + 1)) / 2f); return true;
        }
        /// a place for a cage by the left or the right wall, as far from the door as the room's shape lets it (v is its far row)
        static bool CageSpot(bool right, int far, out int u, out int v)
        {
            for (v = far; v >= 3; v--)
            {
                int i = Mathf.Max(Inset(v), Inset(v - 1)); u = right ? lat - 2 - i : i;
                if (TakeAll((u, v), (u + 1, v), (u, v - 1), (u + 1, v - 1))) return true;
            }
            u = v = 0; return false;
        }
        static void CageBy(bool right, int far, string kind) { if (CageSpot(right, far, out int u, out int v)) Breakables.Cage(kind, (T(u, v) + T(u + 1, v - 1)) / 2f); }
        static string AnyPrey() => Prey[rnd.Next(Prey.Length)];
        static void Pray(float u, float v, float lu, float lv) => Activity.Give(Cultist.Spawn(T(u, v)), Activity.Kind.Pray, T(lu, lv));
        static void Walker(float u, float v) => Activity.Give(Cultist.Spawn(T(u, v)), Activity.Kind.Roam, T(u, v));
        static void Guard(float u, float v, bool spear, bool stay)
        {
            var g = Activity.Give(spear ? Spearman.Spawn(T(u, v)) : Crossbowman.Spawn(T(u, v)), Activity.Kind.Guard, T(doorU, -2));
            if (g != null) g.Stay = stay;
        }
        /// the column of the room's first free tile at this depth (a shaped room is narrower at its ends)
        static int Inset(int v) { for (int u = 0; u < lat / 2; u++) { var t = Tl(u, v); if (Lay.Floor(t.x, t.y)) return u; } return 0; }
        static void Light(Vector2 p) { if (rnd.Next(2) == 0) Breakables.Candles(p); else Breakables.Candelabra(p); }
        static void Fire(Vector2 p) => Breakables.RedBrazier(p);
        static void TableAt(Vector2 p, float rot) => Breakables.Table(rnd.Next(2), p, rot);
        static void AnyRack(Vector2 p, float rot) { if (rnd.Next(2) == 0) Breakables.Rack(p, rot); else Breakables.RackX(p, rot); }
        static string Crate() => new[] { "Box", "Box2", "Box3" }[rnd.Next(3)];
        static string[] Kind1() => new[] { new[] { "Barrel", "BarrelAlt" }, new[] { "Box", "Box2", "Box3" }, new[] { "GroundBag" }, new[] { "Jug", "Barrel" }, new[] { "Box", "GroundBag" } }[rnd.Next(5)];
        static Mob Soldier(Vector2 p) => rnd.Next(2) == 0 ? Spearman.Spawn(p) : Crossbowman.Spawn(p);
        static void Sitter(Vector2 p, Vector2 look) => Activity.Give(Soldier(p), Activity.Kind.Sit, look);
        /// one step towards the door
        static Vector2 ToDoor => T(0, 0) - T(0, 1);

        /// things round a point of the axis: du, dv are tiles from it
        static void RingAt(int cv, Action<Vector2> put, params (float du, float dv)[] ds)
        {
            onCarpet = true;
            foreach (var (du, dv) in ds) { int u = Mathf.RoundToInt(Cu + du), v = Mathf.RoundToInt(cv + dv); if (Take(u, v)) put(T(u, v)); }
            onCarpet = false;
        }
        /// a heap of things touching one another in the middle of the room
        static void Heap(int cv, Action<Vector2> put)
        {
            onCarpet = true;
            for (int v = cv; v <= cv + 1; v++)
            {
                if (AxL == AxR) { if (v == cv) { if (Take(AxL - 1, v)) put(T(AxL - 1, v)); if (Take(AxL + 1, v)) put(T(AxL + 1, v)); } if (Take(AxL, v)) put(T(AxL, v)); }
                else { if (Take(AxL, v)) put(T(AxL, v)); if (Take(AxR, v)) put(T(AxR, v)); }
            }
            onCarpet = false;
        }
        /// a thing two tiles long standing along the axis (its two tiles one behind the other), on the middle of the room
        static bool Focal2(int v, Action<Vector2> put)
        {
            onCarpet = true;
            bool ok = AxL == AxR ? TakeAll((AxL, v), (AxL, v + 1)) : TakeAll((AxL, v), (AxR, v), (AxL, v + 1), (AxR, v + 1));
            onCarpet = false;
            if (ok) put(T(Cu, v + 0.5f));
            return ok;
        }
        /// a thing two tiles long standing across the axis, on the middle of the room
        static bool Focal2X(int v, Action<Vector2> put)
        {
            if (v < 0 || v >= dep) return false;
            onCarpet = true;
            bool ok = AxL == AxR ? TakeAll((AxL - 1, v), (AxL, v), (AxL + 1, v)) : TakeAll((AxL, v), (AxR, v));
            onCarpet = false;
            if (ok) put(T(Cu, v));
            return ok;
        }
        /// a long table down the axis with benches on both its sides; now and then a soldier sits there
        static void LongTable(int v0, int v1, bool soldiers)
        {
            for (int v = v0; v + 1 < v1; v += 2)
                if (Focal2(v, p => TableAt(p, FaceDoor + 90f)))
                    Sym((p, s) =>
                    {
                        Breakables.Bench(p, s < 0 ? FaceDoor + 90f : FaceDoor - 90f);
                        if (soldiers && rnd.Next(3) == 0) Sitter(p, T(Cu, v + 0.5f));
                    }, (AxL - 1, v), (AxL - 1, v + 1));
        }

        static bool Variant(string role, int far, int mid, int n)
        {
            int cv = Mathf.Clamp(dep / 2, 2, Mathf.Max(2, far - 1)), near = Mathf.Max(0, AxL - 2);
            bool a = n == 1;
            switch (role)
            {
                // ======================================================== the scholars
                case "library":
                    if (a)                                                  // a reading hall: rows of desks, a bench at each, all facing the lectern
                    {
                        Walk(0, far - 2, 0.5f);
                        Focal(far, p => Breakables.Lectern(p));
                        Sym((p, s) => Breakables.Candelabra(p), (near, far));
                        // (a tile from the side walls: a table touching one is turned along it) a narrow room has its desks along the walls
                        if (AxL >= 3)
                            for (int v = 3; v < far - 1; v += 3) { if (Sym((p, s) => TableAt(p, FaceDoor), (Inset(v) + 1, v), (Inset(v) + 2, v))) Sym((p, s) => Breakables.Bench(p, FaceDoor), (Inset(v) + 1, v - 1), (Inset(v) + 2, v - 1)); }
                        else
                            for (int v = 2; v + 1 < far; v += 3) if (Sides2(v, TableAt)) Sym((p, s) => Breakables.Bench(p, SideRot(s)), (Inset(v) + 1, v), (Inset(v) + 1, v + 1));
                    }
                    else                                                    // a great table in the middle, lecterns in the corners
                    {
                        if (dep >= 6) Focal2X(cv, p => TableAt(p, FaceDoor));
                        if (dep >= 7) Focal2X(cv + 1, p => TableAt(p, FaceDoor));
                        if (lat >= 8) Sym((p, s) => Breakables.Bench(p, SideRot(s)), (AxL - 2, cv), (AxL - 2, cv + 1));
                        Sym((p, s) => Breakables.Lectern(p), (Inset(far - 1), far - 1));
                        Sym((p, s) => Breakables.Lectern(p), (Inset(1), 1));
                        Focal(far, p => Breakables.Statue(p, FaceDoor));
                    }
                    Walker(Cu, far - 1); Walker(Cu, 1);
                    return true;
                case "study":
                    if (a)                                                  // two scholars: a desk against each side wall, the sign they study between them
                    {
                        Walk(0, far - 1, 0.5f);
                        Sides2(Mathf.Max(2, cv - 1), TableAt);
                        SigilAt(T(Cu, cv));
                        Focal(far, p => Breakables.Lectern(p));
                        Sym((p, s) => Breakables.SkullPile(p), (Inset(far), far));
                        Walker(Cu - 1, cv); Walker(Cu + 1, cv);
                    }
                    else                                                    // a collector: a specimen in its cage in one corner, the desk across from it
                    {
                        bool left = rnd.Next(2) == 0; int du = left ? lat - 2 : 0, wall = left ? lat - 1 : 0;
                        if (lat >= 6) CageBy(!left, far, AnyPrey());
                        Across(du, far, p => TableAt(p, FaceDoor));
                        One(wall, far - 1, p => Breakables.Lectern(p));
                        for (int v = 2; v < far - 1; v += 2) One(wall, v, p => Breakables.SkullPile(p));
                        Blood(left ? 1 : lat - 2, far - 2);
                        Walker(Cu, cv);
                    }
                    return true;
                case "scriptorium":
                    if (a)                                                  // the copyists along the walls: desk and bench, desk and bench; the master's lectern in the middle
                    {
                        for (int v = 1; v + 1 < far; v += 3)
                            if (Sides2(v, TableAt)) Sym((p, s) => Breakables.Bench(p, SideRot(s)), (Inset(v) + 1, v), (Inset(v) + 1, v + 1));
                        Focal(cv, p => Breakables.Lectern(p));
                        RingAt(cv, p => Breakables.Candles(p), (-1f, 1f), (1f, 1f));
                        Walker(Cu, 1); Walker(Cu, far - 1);
                    }
                    else                                                    // one long desk down the middle of the room, benches on both its sides
                    {
                        LongTable(2, far, false);
                        Focal(far, p => Breakables.Statue(p, FaceDoor));
                        Sym((p, s) => Light(p), (Inset(far), far));
                        Walker(Inset(cv), cv); Walker(lat - 1 - Inset(cv), cv);
                    }
                    return true;
                case "research":
                    if (a)                                                  // specimens in a row along the far wall, desks by the side walls
                    {
                        int k = 0;
                        for (int u = 0; u + 1 < lat; u += 3) Cage4(u, far - 1, k++ == 1 ? null : AnyPrey());
                        Sides2(Mathf.Max(1, cv - 2), TableAt);
                        Sym((p, s) => Breakables.Lectern(p), (AxL - 1, far - 3));
                        Blood(Cu, far - 2); Blood(Cu - 2, far - 2);
                    }
                    else                                                    // one specimen in the middle of the floor, the desks all round it
                    {
                        onCarpet = true; Cage4(AxR - 1, cv, AnyPrey()); onCarpet = false;
                        Sides2(cv, TableAt);
                        Across(AxR - 1, far, p => TableAt(p, FaceDoor));
                        Sym((p, s) => Breakables.Candelabra(p), (near, cv - 1));
                        Blood(Cu, cv - 1); Blood(Cu + 1, cv + 2);
                    }
                    foreach (var c in CagesIn().Take(2)) Activity.Give(Cultist.Spawn(T(Cu, 1)), Activity.Kind.Inspect, T(Cu, cv), (Vector2)c.transform.position);
                    return true;
                case "alchemy":
                    if (a)                                                  // the brewery: benches along both walls, one great fire in the middle
                    {
                        for (int v = 1; v + 1 < far; v += 3) Sides2(v, TableAt);
                        Focal(cv, Fire);
                        Sym((p, s) => Goods("Jug", p), (AxL - 1, cv));
                        for (int u = Inset(far); u < AxL; u++) { string g = u % 2 == 0 ? "Jug" : "Barrel"; Sym((p, s) => Goods(g, p), (u, far)); }
                        Walker(Cu, 1); Walker(Cu, far - 1);
                    }
                    else                                                    // the master's table in the middle between two fires, jugs in a heap by the far wall
                    {
                        Focal2X(cv, p => TableAt(p, FaceDoor));
                        Sym((p, s) => Fire(p), (near, cv));
                        for (int u = AxL - 2; u <= AxR + 2; u++) One(u, far, p => Goods(rnd.Next(4) == 0 ? "BarrelAlt" : "Jug", p));
                        for (int u = AxL - 1; u <= AxR + 1; u++) if (rnd.Next(3) > 0) One(u, far - 1, p => Goods("Jug", p));
                        Sym((p, s) => Furniture2("Cupboard", p, SideRot(s)), (Inset(1), 1));
                        Walker(Cu, cv - 1);
                    }
                    return true;

                // ======================================================== the faithful
                case "shrine":
                    if (a)                                                  // the idol in the middle of the floor on the sign, candles round it, the faithful before and behind
                    {
                        SigilAt(T(Cu, cv));
                        Focal(cv, p => Breakables.Statue(p, FaceDoor));
                        Sym((p, s) => Breakables.Candles(p), (AxL - 1, cv - 1)); Sym((p, s) => Breakables.Candles(p), (AxL - 1, cv + 1));
                        Sym((p, s) => Breakables.SkullPile(p), (Inset(far), far));
                        Pray(Cu, cv - 1.6f, Cu, cv); Pray(Cu, Mathf.Min(far, cv + 1.6f), Cu, cv);
                    }
                    else                                                    // three idols along the far wall, a row of candles before them
                    {
                        Focal(far, p => Breakables.Statue(p, FaceDoor));
                        Sym((p, s) => Breakables.Statue(p, FaceDoor), (Mathf.Max(Inset(far), near), far));
                        for (int u = Inset(far - 1); u < AxL; u++) Sym((p, s) => Breakables.Candles(p), (u, far - 1));
                        Pray(Cu, far - 2, Cu, far);
                        if (lat >= 6) { Pray(near, far - 2, near, far); Pray(lat - 1 - near, far - 2, lat - 1 - near, far); }
                    }
                    return true;
                case "tomb":
                    if (a)                                                  // one great tomb in the middle between four candle stands, two hooded statues over it
                    {
                        Focal(cv, p => Goods(rnd.Next(2) == 0 ? "SkeletonTombs" : "TombObjectEmpty", p));
                        Sym((p, s) => Breakables.Candelabra(p), (AxL - 1, cv - 1)); Sym((p, s) => Breakables.Candelabra(p), (AxL - 1, cv + 1));
                        Sym((p, s) => Breakables.Statue(p, FaceDoor), (AxL - 1, far));
                        for (int v = 2; v < far; v += 2) Pair2(Inset(v), v, p => Breakables.SkullPile(p));
                        Pray(Cu, Mathf.Max(0, cv - 1.8f), Cu, cv);
                    }
                    else                                                    // the dead along three walls, the middle bare but for the blood sign
                    {
                        for (int v = 1; v < far; v += 2) { string k = rnd.Next(3) == 0 ? "TombObjectEmpty" : "SkeletonTombs"; Sym((p, s) => Goods(k, p), (Inset(v), v)); }
                        for (int u = Inset(far) + 1; u < AxL; u += 2) Sym((p, s) => Goods("SkeletonTombs", p), (u, far));
                        Focal(far, p => Breakables.Candelabra(p));
                        SigilAt(T(Cu, cv)); Sym((p, s) => Breakables.Candles(p), (AxL - 1, cv));
                        Pray(Cu, Mathf.Max(0, cv - 1.2f), Cu, cv);
                    }
                    return true;
                case "sanctuary":
                    if (a)                                                  // a chapel: the altar at the far wall between two statues, two rows of candles up to it
                    {
                        if (lat < 5 || !Focal3(far, p => Breakables.Altar(p))) Focal(far, p => Breakables.Statue(p, FaceDoor));
                        Sym((p, s) => Breakables.Statue(p, FaceDoor), (Inset(far), far));
                        Walk(0, far - 1, 0.5f);
                        for (int v = 2; v < far - 1; v += 2) Sym((p, s) => Breakables.Candles(p), (Mathf.Max(0, AxL - 1), v));
                        Pray(Cu - 0.7f, far - 1.5f, Cu, far); Pray(Cu + 0.7f, far - 1.5f, Cu, far);
                    }
                    else                                                    // four statues looking in upon the blood sign, the faithful between them
                    {
                        SigilAt(T(Cu, cv));
                        foreach (int v in new[] { cv - 1, cv + 2 }) Sym((p, s) => Breakables.Statue(p, SideRot(s)), (near, v));
                        RingAt(cv, p => Breakables.Candles(p), (0f, 2f));
                        Pray(Cu - 1f, cv, Cu, cv); Pray(Cu + 1f, cv, Cu, cv);
                        if (lat * dep >= 49) Pray(Cu, cv - 1.2f, Cu, cv);
                    }
                    return true;
                case "ossuary":
                    if (a)                                                  // rows of skull heaps with ways between them, a hooded statue at the end
                    {
                        Walk(0, far - 1, 0.5f);
                        for (int v = 2; v < far; v += 2) for (int u = Inset(v); u < AxL; u += 2) Sym((p, s) => Breakables.SkullPile(p), (u, v));
                        Focal(far, p => Breakables.Statue(p, FaceDoor));
                        for (int i = 0; i < 6; i++) Floor("occ_bones_" + rnd.Next(3), R(0.5f, lat - 1.5f), R(1f, far - 0.5f));
                        Pray(Cu, far - 1.5f, Cu, far);
                    }
                    else                                                    // one great heap of bones in the middle, a candle stand at each side, the slab beyond it
                    {
                        Heap(cv, p => Breakables.SkullPile(p));
                        for (int i = 0; i < 8; i++) Floor("occ_bones_" + rnd.Next(3), Cu + R(-1.8f, 1.8f), cv + R(-1.4f, 1.8f));
                        Sym((p, s) => Breakables.Candelabra(p), (near, Mathf.Max(1, cv - 1)));
                        if (dep >= 7) Focal2X(far, p => Breakables.Sacrifice(p));
                        Pray(Cu, Mathf.Max(0, cv - 1.5f), Cu, cv); if (lat >= 8) Pray(Cu + 2.6f, cv, Cu, cv);
                    }
                    return true;
                case "summoning":
                    if (a)                                                  // the sign in a ring of candles, an offering in a cage in each far corner, three at the sign
                    {
                        SigilAt(T(Cu, cv));
                        Sym((p, s) => Breakables.Candles(p), (near, cv)); Sym((p, s) => Breakables.Candles(p), (AxL - 1, cv + 2)); Sym((p, s) => Breakables.Candles(p), (AxL - 1, cv - 2));
                        if (lat >= 7) { CageBy(false, far, AnyPrey()); CageBy(true, far, rnd.Next(2) == 0 ? AnyPrey() : null); }
                        Blood(Cu, cv);
                        Pray(Cu, cv + 1.1f, Cu, cv); Pray(Cu - 1f, cv - 0.8f, Cu, cv); Pray(Cu + 1f, cv - 0.8f, Cu, cv);
                    }
                    else                                                    // the sign before the slab of offering and two statues, fires along the way up to it
                    {
                        int sv = Mathf.Max(2, far - 2);
                        SigilAt(T(Cu, sv));
                        Focal2X(far, p => Breakables.Sacrifice(p));
                        Sym((p, s) => Breakables.Statue(p, FaceDoor), (near, far));
                        for (int v = 1; v < sv; v += 2) Sym((p, s) => Fire(p), (near, v));
                        Blood(Cu, far - 1); Blood(Cu, far);
                        Pray(Cu - 1f, sv, Cu, sv); Pray(Cu + 1f, sv, Cu, sv);
                        if (rnd.Next(2) == 0) Pray(Cu, sv - 1.2f, Cu, sv);
                    }
                    return true;
                case "gallery":
                    if (a)                                                  // two rows down the hall, an idol and a fire by turns, the great idol at the end
                    {
                        Walk(0, far - 1, 0.5f);
                        for (int v = 2; v < far; v += 2) { bool idol = v % 4 == 2; Sym((p, s) => { if (idol) Breakables.Statue(p, SideRot(s)); else Fire(p); }, (near, v)); }
                        Focal(far, p => Breakables.Statue(p, FaceDoor));
                        Pray(Cu, far - 1.5f, Cu, far); Pray(Cu, 1f, Cu, far);
                    }
                    else                                                    // the idols in the corners look to the one in the middle
                    {
                        Focal(cv, p => Breakables.Statue(p, FaceDoor));
                        Sym((p, s) => Breakables.Candles(p), (AxL - 1, cv));
                        Sym((p, s) => Breakables.Statue(p, SideRot(s)), (Inset(far - 1), far - 1));
                        Sym((p, s) => Breakables.Statue(p, SideRot(s)), (Inset(1), 1));
                        for (int u = Inset(far) + 1; u < AxL; u += 2) Sym((p, s) => Breakables.Candelabra(p), (u, far));
                        Pray(Cu, Mathf.Max(0, cv - 1.6f), Cu, cv); Pray(Cu, Mathf.Min(far - 0.5f, cv + 1.6f), Cu, cv);
                    }
                    return true;

                // ======================================================== the stores
                case "warehouse": case "store": case "pantry":
                    if (a)                                                  // rows of goods right across the room, one kind to a row, a walk down the middle
                    {
                        Walk(0, far - 1, lat >= 8 ? 1f : 0.5f);
                        for (int v = 2; v < far; v += 2)
                        {
                            var g = role == "pantry" && v % 4 == 2 ? new[] { "Jug", "GroundBag" } : Kind1(); int k = 0;
                            for (int u = Inset(v); u < AxL; u++) { string t = g[k++ % g.Length]; Sym((p, s) => Goods(t, p), (u, v)); }
                        }
                        for (int u = Inset(far); u < AxL; u++) { string h = role == "pantry" ? "BarrelAlt" : new[] { "Logs", "GroundBoxes", "GroundWoods" }[u % 3]; Sym((p, s) => Goods(h, p), (u, far)); }
                    }
                    else                                                    // heaps in the corners and one great heap in the middle, ways round it
                    {
                        var g = Kind1(); var h = Kind1(); int k = 0;
                        for (int u = 0; u < 3; u++) for (int v = 0; v < 3 - u; v++)
                        {
                            string t = g[k++ % g.Length], t2 = h[(u + v) % h.Length]; int uu = u;
                            Sym((p, s) => Goods(t, p), (Inset(far - v) + uu, far - v));
                            if (u + v > 0) Sym((p, s) => Goods(t2, p), (Inset(1 + v) + uu, 1 + v));
                        }
                        Heap(cv, p => Goods(h[k++ % h.Length], p));
                        if (role == "pantry" && Across(AxR - 1, far, p => TableAt(p, FaceDoor))) Blood(Cu, far - 1);
                    }
                    Webs(2); Dirt(1, 3);
                    Walker(Cu, 1);
                    if (role == "warehouse") Pair(Crossbowman.Spawn(T(Cu, 2)), Spearman.Spawn(T(Cu, 1)), T(Cu, 2), T(Cu, 1), T(Cu, Mathf.Max(2, far - 1)));
                    return true;

                // ======================================================== the table
                case "refectory":
                    if (a)                                                  // one long table down the middle, benches on both sides, the casks at its head
                    {
                        LongTable(2, far, true);
                        for (int u = AxL - 1; u <= AxR + 1; u++) One(u, far, p => Goods("BarrelAlt", p));
                    }
                    else                                                    // small tables round the hearth in the middle of the floor
                    {
                        Focal(cv, Fire);
                        foreach (int v in new[] { cv - 2, cv + 2 }) if (v > 1 && v < far) Sym((p, s) => TableAt(p, FaceDoor), (Inset(v) + 1, v), (Inset(v) + 2, v));
                        Sym((p, s) => { Breakables.Bench(p, SideRot(s)); if (rnd.Next(3) == 0) Sitter(p, T(Cu, cv)); }, (Inset(cv), cv), (Inset(cv), cv + 1));
                        for (int u = Inset(far); u < AxL; u += 2) Sym((p, s) => Goods("Barrel", p), (u, far));
                    }
                    Walker(Inset(1) + 1, 1); Walker(lat - 2 - Inset(far - 1), far - 1);
                    return true;
                case "council":
                    if (a)                                                  // the long table set lengthwise, the idol at its head, benches down both sides
                    {
                        LongTable(2, far - 1, false);
                        Focal(far, p => Breakables.Statue(p, FaceDoor));
                        Sym((p, s) => Fire(p), (near, far));
                    }
                    else                                                    // no table: benches in a ring round the fire, where the elders speak in turn
                    {
                        Focal(cv, Fire); SigilAt(T(Cu, cv));
                        Sym((p, s) => Breakables.Bench(p, SideRot(s)), (near, cv), (near, cv + 1));
                        Focal2X(cv + 3, p => Breakables.Bench(p, FaceDoor)); if (cv >= 4) Focal2X(cv - 2, p => Breakables.Bench(p, FaceDoor));
                        Sym((p, s) => Breakables.Statue(p, FaceDoor), (Inset(far), far));
                    }
                    Walker(Inset(cv), cv); Walker(lat - 1 - Inset(cv), cv); Walker(Cu, far - 1);
                    return true;

                // ======================================================== the soldiers
                case "barracks":
                    if (a)                                                  // a table in the middle with benches, racks along both walls
                    {
                        if (Focal2X(cv, p => TableAt(p, FaceDoor)))
                            foreach (int v in new[] { cv - 1, cv + 1 }) Focal2X(v, p => { Breakables.Bench(p, FaceDoor); if (rnd.Next(2) == 0) Sitter(p, T(Cu, cv)); });
                        for (int v = 1; v + 1 < far; v += 3) Sides2(v, AnyRack);
                        Sym((p, s) => Furniture2("Cupboard", p, FaceDoor), (Inset(far), far));
                    }
                    else                                                    // benches along the walls round a fire in the middle: the men rest by it
                    {
                        Focal(cv, Fire);
                        for (int v = 1; v + 1 < far; v += 3) Sym((p, s) => { Breakables.Bench(p, SideRot(s)); if (rnd.Next(3) == 0) Sitter(p, T(Cu, cv)); }, (Inset(v), v), (Inset(v), v + 1));
                        for (int u = Inset(far); u + 1 < AxL; u += 3) Sym((p, s) => AnyRack(p, FaceDoor), (u, far), (u + 1, far));
                        Focal(far, p => Goods("Barrel", p));
                    }
                    Guard(Cu, 1, rnd.Next(2) == 0, true); Guard(Inset(far - 1) + 1, far - 1, true, false);
                    return true;
                case "armory":
                    if (a)                                                  // racks in rows across the room with a walk between them
                    {
                        Walk(0, far - 1, 0.5f);
                        for (int v = 2; v < far; v += 2) for (int u = Inset(v); u + 1 < AxL; u += 2) Sym((p, s) => AnyRack(p, FaceDoor), (u, v), (u + 1, v));
                        for (int u = Inset(far); u < AxL; u++) Sym((p, s) => Goods(Crate(), p), (u, far));
                    }
                    else                                                    // racks along every wall, a stack of crates with bolts in the middle
                    {
                        for (int v = 1; v + 1 <= far - 1; v += 2) Sides2(v, AnyRack);
                        for (int u = Inset(far); u + 1 < AxL; u += 2) Sym((p, s) => AnyRack(p, FaceDoor), (u, far), (u + 1, far));
                        Heap(cv, p => Goods(Crate(), p));
                    }
                    Guard(Cu, 1, false, true);
                    return true;
                case "range":
                    if (a)                                                  // lanes side by side, rows of crates between them
                    {
                        var ts = new List<Vector2>();
                        for (int u = 0; u + 1 < lat; u += 3) if (Across(u, far, p => { Breakables.Target(p, FaceDoor); ts.Add(p); })) for (int v = 3; v < far; v += 2) One(u + 2, v, p => Goods("Box", p));
                        foreach (var t in ts.OrderBy(_ => rnd.Next()).Take(2)) Activity.Give(Crossbowman.Spawn(t + ToDoor * Mathf.Clamp(far - 1, 2, 5)), Activity.Kind.Shoot, t);
                    }
                    else                                                    // one target between two walls of barrels, a table or a bench for those who wait
                    {
                        Vector2 tg = default; bool has = Focal2X(far, p => { Breakables.Target(p, FaceDoor); tg = p; });
                        Walk(0, far - 1, 1f);
                        for (int v = far; v > Mathf.Max(2, far - 4); v--) Sym((p, s) => Goods("Barrel", p), (near, v));
                        bool tables = rnd.Next(2) == 0; Sides2(1, (p, rot) => { if (tables) TableAt(p, rot); else Breakables.Bench(p, rot); });
                        if (has) Activity.Give(Crossbowman.Spawn(tg + ToDoor * Mathf.Clamp(far - 1, 2, 5)), Activity.Kind.Shoot, tg);
                        Guard(Inset(0) + 1, 0, false, true);
                    }
                    return true;
                case "guardpost":
                    if (a)                                                  // the guards' table by the door, a dummy at the far wall, racks at its sides
                    {
                        if (dep >= 5 && Focal2X(2, p => TableAt(p, FaceDoor))) Focal2X(3, p => { Breakables.Bench(p, FaceDoor); if (rnd.Next(2) == 0) Sitter(p, T(Cu, 2)); });
                        Vector2 d = default;
                        if (Focal(far, p => { Breakables.Dummy(p, FaceDoor); d = p; })) Activity.Give(Spearman.Spawn(d + ToDoor * 1.3f), Activity.Kind.Train, d);
                        if (lat >= 7) Sym((p, s) => AnyRack(p, FaceDoor), (Inset(far), far), (Inset(far) + 1, far));
                    }
                    else                                                    // a watch fire in the middle, crossbow racks on both sides, the watch on its feet
                    {
                        Focal(cv, Fire);
                        Sides2(cv, (p, rot) => Breakables.RackX(p, rot));
                        Sym((p, s) => Goods("Barrel", p), (Inset(1), 1));
                        Focal2X(far, p => Breakables.Bench(p, FaceDoor));
                        Guard(Cu - 1, 1, true, true); Guard(Cu + 1, 1, false, true);
                    }
                    return true;
                case "forge":
                    if (a)                                                  // the anvil in the middle between two fires, wood stacked along the walls
                    {
                        Focal2X(cv, p => Goods("Forge_table", p));
                        Sym((p, s) => Fire(p), (near, cv));
                        for (int v = 1; v < far; v++) { string w = v % 2 == 0 ? "Logs" : "GroundWoods"; Pair2(Inset(v), v, p => Goods(w, p)); }
                        for (int u = Inset(far); u + 1 < AxL; u += 2) Sym((p, s) => AnyRack(p, FaceDoor), (u, far), (u + 1, far));
                    }
                    else                                                    // the forge at the far wall, new spears on racks along the sides, a dummy to try them on
                    {
                        Focal2X(far, p => Goods("Forge_table", p)); Sym((p, s) => Fire(p), (near, far));
                        for (int v = 1; v + 1 < far; v += 3) Sides2(v, (p, rot) => Breakables.Rack(p, rot));
                        Vector2 d = default;
                        if (dep >= 6 && Focal(cv, p => { Breakables.Dummy(p, FaceDoor); d = p; })) Activity.Give(Spearman.Spawn(d + ToDoor * 1.3f), Activity.Kind.Train, d);
                    }
                    Dirt(2, 4); Walker(Cu + 1, far - 1);
                    return true;

                // ======================================================== the prisoners
                case "cell":
                    if (a)                                                  // the cages along one wall, the jailer's table across from them
                    {
                        bool left = rnd.Next(2) == 0; int u = left ? 0 : lat - 2, o = left ? lat - 1 : 0, k = 0;
                        for (int v = 1; v + 1 <= far; v += 2) Cage4(u, v, k++ == 1 ? null : AnyPrey());
                        if (TakeAll((o, cv), (o, cv + 1))) TableAt((T(o, cv) + T(o, cv + 1)) / 2f, SideRot(left ? 1 : -1));
                        One(o, far, p => Breakables.SkullPile(p));
                        Walker(Cu, 1);
                    }
                    else                                                    // one prisoner of note: a single cage in the middle, candle stands by it, a guard who does not leave
                    {
                        onCarpet = true; Cage4(AxR - 1, cv, AnyPrey()); onCarpet = false;
                        Sym((p, s) => Breakables.Candelabra(p), (near, cv - 1)); Sym((p, s) => Breakables.Candelabra(p), (near, cv + 2));
                        Sym((p, s) => Breakables.SkullPile(p), (Inset(far), far));
                        Guard(Cu, Mathf.Max(0, cv - 1.5f), true, true); Walker(Inset(1) + 1, 1);
                    }
                    Blood(Cu, cv); Blood(R(0, lat - 1), 1);
                    return true;
                case "prison":
                    if (a)                                                  // a block of cages in the middle of the floor, a walk all round it
                    {
                        int k = 0; onCarpet = true;
                        for (int v = 2; v + 1 < far; v += 2) foreach (int u in lat >= 8 ? new[] { AxR - 2, AxR } : new[] { AxR - 1 }) Cage4(u, v, k++ % 4 == 1 ? null : AnyPrey());
                        onCarpet = false;
                        Sym((p, s) => Breakables.Candelabra(p), (Inset(far), far)); Sym((p, s) => Goods("Barrel", p), (Inset(1), 1));
                    }
                    else                                                    // the cages along the far wall and one side, the jailers' table by the door
                    {
                        bool left = rnd.Next(2) == 0; int k = 0, side = left ? 0 : lat - 2, o = left ? lat - 1 : 0;
                        for (int u = 0; u + 1 < lat; u += 2) Cage4(u, far - 1, k++ % 4 == 2 ? null : AnyPrey());
                        for (int v = 2; v + 1 < far - 2; v += 3) Cage4(side, v, AnyPrey());
                        if (TakeAll((o, 2), (o, 3))) TableAt((T(o, 2) + T(o, 3)) / 2f, SideRot(left ? 1 : -1));
                    }
                    for (int i = 0; i < 4; i++) Blood(R(1, lat - 2), R(1, far)); Webs(2);
                    Walker(Cu, 1); Walker(Inset(1) + 1, 1);
                    Pair(Spearman.Spawn(T(Cu + 1, 1)), Spearman.Spawn(T(Cu, 0)), T(Cu, 2), T(Inset(1), 1), T(lat - 1 - Inset(1), 1));
                    return true;
                case "execution":
                {
                    Vector2 block;
                    if (a)                                                  // the block at the far wall under the statues' eyes, the doomed by the side walls
                    {
                        CageBy(false, 3, AnyPrey()); CageBy(true, 3, AnyPrey());
                        Focal2X(far - 1, p => Breakables.Sacrifice(p)); block = T(Cu, far - 1);
                        Sym((p, s) => Breakables.Statue(p, FaceDoor), (near, far));
                        for (int v = 5; v < far - 1; v += 2) Pair2(Inset(v), v, p => Breakables.SkullPile(p));
                    }
                    else                                                    // the block in the middle on the blood sign, benches for those who watch, a cage in a far corner
                    {
                        SigilAt(T(Cu, cv)); Focal2X(cv, p => Breakables.Sacrifice(p)); block = T(Cu, cv);
                        Sides2(cv, (p, rot) => Breakables.Bench(p, rot));
                        CageBy(rnd.Next(2) == 0, far, AnyPrey());
                        Sym((p, s) => Fire(p), (near, 1));
                    }
                    for (int i = 0; i < 4; i++) Blood(Cu + R(-1.5f, 1.5f), (a ? far - 2 : cv - 1) + R(-.8f, .8f));
                    var doomed = CagesIn();
                    if (doomed.Length > 0)
                    {
                        var ex = Activity.Give(Cultist.Spawn(block + ToDoor * 1.4f), Activity.Kind.Execute, T(Cu, dep / 2f), block + ToDoor * 1.1f, block);
                        if (ex != null) ex.Cages = doomed;
                    }
                    Walker(Cu + 1, 1);
                    return true;
                }
            }
            return false;
        }
    }
}
