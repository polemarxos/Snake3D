using System.Collections.Generic;
using UnityEngine;

namespace Snake3D
{
    public enum EdKind { Ant, Ladybug, Beetle, Cricket, Worm, Mouse, Frog, Mushroom, Flower, Bird, Rat, Rabbit, Cat, Dog, Human, Mailbox, Bike, Bench, Lamp, Car, Tree, House, Bus, Shop, Apartment, Tower, Skyscraper,
        Sheep, Cow, Horse, Tractor, Truck, Barn, Silo, Windmill, Train, Factory, Ship, OilRig, Stadium, Bridge, Airport, Mountain,
        Helicopter, Balloon, Plane, Blimp, Cloud, Storm, Satellite, Station, Asteroid, Comet, Moon, Planet, RingPlanet, Sun, BlackHole }

    /// <summary>
    /// One kind of edible thing. s = real-world-ish size in metres (mouse 0.1, person 1.7, house 10, skyscraper 60).
    /// design = the size its mesh was modelled at (instances are scaled by s/design).
    /// count &gt; 0: placed once over its zone. weight &gt; 0: a small critter streamed around small snakes.
    /// move: 0 still, 1 strolls a loop, 2 drives round a ring road (len = road radius), 3 flies circles (len = circle radius).
    /// </summary>
    public class EdDef
    {
        public EdKind k; public string name; public float s, rad, design; public int zone, count; public float weight; public int move; public float speed, len;
        public bool hop;
        public float alt;      // flying things: height above the ground (they pass over small snakes)
        public float glow;     // always glows (sun, comets, black hole disk)
        public float spin;     // degrees per second turning in place (space things)
        public EdDef(EdKind k, string n, float s, float radF, float design, int zone, int count, float weight, int move = 0, float speed = 0, float len = 0, bool hop = false)
        { this.k = k; name = n; this.s = s; rad = s * radF; this.design = design; this.zone = zone; this.count = count; this.weight = weight; this.move = move; this.speed = speed; this.len = len; this.hop = hop; }
        public float Scale => s / design;
        /// <summary>Little critters are drawn bigger than they "are" so you can actually see them.</summary>
        public float Look => s < 0.06f ? 1.8f : s < 0.2f ? 1.35f : 1f;
    }

    /// <summary>A moving piece of an animated object. Swing: rocks around axis by amp degrees with the walk;
    /// spin: turns with distance (wheels); wag: rocks with time (tails).</summary>
    public class EdPart
    {
        public Mesh mesh; public Vector3 pivot, axis; public float amp, phase, freq = 1f; public int mode; // 0 still, 1 swing, 2 spin, 3 wag
        public float radius = 1f;
    }

    public class Edible
    {
        public int id, variant; public EdDef d; public Mesh mesh;
        public Vector2 basePos, p, face; public float dirA, phase, ringR; public int ringSign = 1;
        public Matrix4x4 m;
        public long cell;
        public float walk, moveAmt; // metres walked so far (drives legs/wheels) and how much it is moving right now (0..1)
        public bool moving;
        public bool pulled; public float pullD0; // being sucked toward a snake's mouth by a magnet
        public EdPart[] parts;      // moving pieces (legs, arms, wings, wheels) for close-up animation
    }

    /// <summary>
    /// Devour: a huge garden → suburb → city world (about 850 m across). You start just bigger than a mouse.
    /// Eat anything smaller to grow; bounce off what's still too big. A bigger snake swallows a smaller one whole.
    /// 10 minutes, biggest snake wins. Objects are drawn with GPU instancing; tiny critters are streamed
    /// around small snakes from a deterministic grid, so every phone sees the same ones.
    /// </summary>
    public partial class GameManager
    {
        const float DevR = 100000f, DevTime = 900f, EatRatio = 0.95f, StartSize = 0.12f, GrowK = 0.45f;
        const float ZoneGarden = 160f, ZoneCity = 440f, RoadSub = 300f, RoadCity = 640f;
        const float GridCell = 16f, CritCell = 3f, CritEpoch = 120f;
        const float SwallowRatio = 1.05f, MinPreyRatio = 0.25f, DevProtect = 5f, KeepOnDeath = 0.5f;

        /// <summary>Can a snake of size a swallow one of size b? It must be clearly bigger, but b must be at least a quarter of a (too small to bother).</summary>
        static bool CanSwallow(float a, float b) => a > b * SwallowRatio && b >= a * MinPreyRatio;

        static EdDef[] allDefs;
        /// <summary>Every edible kind: the garden-to-city ones plus the countryside, big stuff, sky and space.</summary>
        static EdDef[] EdDefs { get { if (allDefs == null) { var l = new List<EdDef>(BaseDefs); l.AddRange(CosmosDefs); allDefs = l.ToArray(); } return allDefs; } }
        static readonly EdDef[] BaseDefs =
        {
            // streamed critters (weight)
            new EdDef(EdKind.Ant, "Ant", 0.02f, 0.5f, 0.25f, -1, 0, 5f, 1, 0.05f, 0.3f),
            new EdDef(EdKind.Ladybug, "Ladybug", 0.025f, 0.5f, 0.3f, -1, 0, 1f, 1, 0.03f, 0.2f),
            new EdDef(EdKind.Beetle, "Beetle", 0.04f, 0.5f, 0.4f, -1, 0, 2f, 1, 0.06f, 0.4f),
            new EdDef(EdKind.Cricket, "Cricket", 0.05f, 0.5f, 0.05f, -1, 0, 1.5f, 1, 0.25f, 0.6f, true),
            new EdDef(EdKind.Worm, "Worm", 0.08f, 0.35f, 0.08f, -1, 0, 1f, 1, 0.02f, 0.2f),
            new EdDef(EdKind.Mouse, "Mouse", 0.1f, 0.45f, 0.1f, -1, 0, 1.2f, 1, 0.5f, 2f),
            new EdDef(EdKind.Frog, "Frog", 0.12f, 0.45f, 0.7f, -1, 0, 0.5f, 1, 0.3f, 1f, true),
            new EdDef(EdKind.Mushroom, "Mushroom", 0.15f, 0.5f, 0.5f, -1, 0, 0.5f),
            new EdDef(EdKind.Flower, "Flower", 0.1f, 0.4f, 0.35f, -1, 0, 1f),
            // placed once over the world (about 1.7 km across: 4x the old area, roomier between obstacles)
            new EdDef(EdKind.Bird, "Bird", 0.2f, 0.45f, 0.2f, 0, 800, 0, 1, 1f, 6f),
            new EdDef(EdKind.Rat, "Rat", 0.25f, 0.45f, 0.25f, 0, 250, 0, 1, 0.8f, 4f),
            new EdDef(EdKind.Rat, "Rat", 0.25f, 0.45f, 0.25f, 1, 500, 0, 1, 0.8f, 4f),
            new EdDef(EdKind.Rabbit, "Rabbit", 0.4f, 0.45f, 0.4f, 0, 500, 0, 1, 1.2f, 6f, true),
            new EdDef(EdKind.Cat, "Cat", 0.5f, 0.45f, 0.9f, 0, 300, 0, 1, 1f, 8f),
            new EdDef(EdKind.Cat, "Cat", 0.5f, 0.45f, 0.9f, 1, 900, 0, 1, 1f, 8f),
            new EdDef(EdKind.Dog, "Dog", 0.7f, 0.45f, 1.1f, 0, 200, 0, 1, 1.4f, 10f),
            new EdDef(EdKind.Dog, "Dog", 0.7f, 0.45f, 1.1f, 1, 900, 0, 1, 1.4f, 10f),
            new EdDef(EdKind.Human, "Person", 1.7f, 0.25f, 1.4f, 1, 1600, 0, 1, 1.3f, 20f),
            new EdDef(EdKind.Human, "Person", 1.7f, 0.25f, 1.4f, 2, 600, 0, 1, 1.3f, 20f),
            new EdDef(EdKind.Mailbox, "Mailbox", 1.3f, 0.3f, 1.3f, 1, 250, 0),
            new EdDef(EdKind.Bike, "Bike", 1.8f, 0.4f, 1.5f, 1, 250, 0),
            new EdDef(EdKind.Bench, "Bench", 2f, 0.45f, 1.6f, 1, 250, 0),
            new EdDef(EdKind.Lamp, "Street lamp", 4f, 0.08f, 1.2f, 1, 220, 0),
            new EdDef(EdKind.Car, "Car", 4.5f, 0.32f, 2.8f, 1, 140, 0, 2, 12f, RoadSub),
            new EdDef(EdKind.Tree, "Tree", 7f, 0.25f, 2.4f, 1, 450, 0),
            new EdDef(EdKind.House, "House", 10f, 0.35f, 4.5f, 1, 650, 0),
            new EdDef(EdKind.Car, "Car", 4.5f, 0.32f, 2.8f, 2, 200, 0, 2, 14f, RoadCity),
            new EdDef(EdKind.Bus, "Bus", 12f, 0.3f, 4f, 2, 70, 0, 2, 10f, RoadCity),
            new EdDef(EdKind.Shop, "Shop", 14f, 0.35f, 5f, 2, 300, 0),
            new EdDef(EdKind.Apartment, "Apartment block", 20f, 0.25f, 5.4f, 2, 220, 0),
            new EdDef(EdKind.Tower, "Tower", 30f, 0.23f, 7f, 2, 130, 0),
            new EdDef(EdKind.Skyscraper, "Skyscraper", 60f, 0.22f, 9f, 2, 60, 0),
        };

        // placed objects (static + movers)
        readonly List<Edible> edibles = new List<Edible>();
        readonly List<Edible> movers = new List<Edible>();
        readonly List<Edible> giants = new List<Edible>();   // 100 m and up (checked one by one; there are few)
        readonly List<Edible> statics = new List<Edible>();  // the small still things that live in the grid
        readonly Dictionary<int, Edible> edById = new Dictionary<int, Edible>();
        readonly Dictionary<long, List<Edible>> grid = new Dictionary<long, List<Edible>>(); // static objects by cell
        readonly HashSet<int> devEaten = new HashSet<int>(); // critters regenerate deterministically, so remember what's gone
        // streamed critters
        class CritCellData { public int epoch; public List<Edible> list = new List<Edible>(); }
        readonly Dictionary<long, CritCellData> crit = new Dictionary<long, CritCellData>();
        float critScanT;
        int devSeed;

        Transform devRoot;
        float devT, devLeft;
        bool devActive;
        readonly List<Snake> soloSnakes = new List<Snake>();
        readonly Dictionary<Snake, float> soloRespawn = new Dictionary<Snake, float>();
        readonly List<Snake> devPopping = new List<Snake>();
        readonly Dictionary<Snake, float> segAcc = new Dictionary<Snake, float>();
        List<KeyValuePair<string, int>> devRanking;
        string lastZone;
        float bounceCd;
        static readonly Dictionary<string, Mesh> edMesh = new Dictionary<string, Mesh>();
        readonly List<Edible> nearBuf = new List<Edible>();

        bool IsDevour => (mode == Mode.Devour) || (mode == Mode.Online && roomMode == 4);

        static long Key(int x, int y) => ((long)x << 32) ^ (uint)y;
        static int Cell(float v, float size) => Mathf.FloorToInt(v / size);

        // ---------------- world ----------------
        void LoadDevour(int seed)
        {
            ClearDevour();
            World.R = DevR;
            world.NewLayout(seed, Maps.DevourMap);
            SetWeather(Wx.None);
            StoreBaseLight(world.biome);
            devActive = true;
            devSeed = seed;
            devT = 0f;
            devRoot = new GameObject("Devour").transform;
            devRoot.SetParent(transform, false);
            BuildZones();
            var rng = new System.Random(seed);
            MakeAnchors(rng);
            int id = 1;
            foreach (var d in EdDefs)
                for (int i = 0; i < d.count; i++) PlaceEdible(d, rng, id++);
            DevPowersReset();
        }

        void ClearDevour()
        {
            devActive = false;
            edibles.Clear(); movers.Clear(); giants.Clear(); ggrid.Clear(); statics.Clear(); edById.Clear(); grid.Clear(); crit.Clear(); devEaten.Clear(); regrow.Clear(); pulling.Clear(); devAll = null; brains.Clear(); devRelax = false; devShieldT = 0f;
            if (devRoot != null) Destroy(devRoot.gameObject);
            devRoot = null;
            foreach (var s in soloSnakes) if (s != null && s != snake) Destroy(s.gameObject);
            soloSnakes.Clear(); soloRespawn.Clear(); devPopping.Clear(); segAcc.Clear();
            World.R = 30f;
            if (cam != null) cam.nearClipPlane = 0.3f;
            RenderSettings.fog = true;
            QualitySettings.shadowDistance = 40f;
            stars = null;
        }

        static float R01(System.Random r) => (float)r.NextDouble();

        static void ZoneRange(int zone, out float r0, out float r1)
        {
            if (zone == 0) { r0 = 2f; r1 = ZoneGarden - 4f; }
            else if (zone == 1) { r0 = ZoneGarden + 4f; r1 = ZoneCity - 5f; }
            else if (zone == 2) { r0 = ZoneCity + 5f; r1 = CityEnd - 12f; }
            else CosmosZone(zone, out r0, out r1);
        }

        static bool OnRoad(float rr, float pad) => Mathf.Abs(rr - RoadSub) < 6f + pad || Mathf.Abs(rr - RoadCity) < 9f + pad || OnCountryLines(rr, pad);

        void PlaceEdible(EdDef d, System.Random rng, int id)
        {
            float r0 = 0f, r1 = 0f;
            if (d.zone < 10) ZoneRange(d.zone, out r0, out r1);
            Vector2 p = Vector2.zero; float ang = 0f;
            bool ok = false;
            for (int tries = 0; tries < 30 && !ok; tries++)
            {
                ang = R01(rng) * Mathf.PI * 2f;
                float rr = Mathf.Sqrt(Mathf.Lerp(r0 * r0, r1 * r1, R01(rng)));
                if (d.zone >= 10)
                {
                    if (!ClusterSpot(d.zone, rng, out var cp)) return;
                    rr = cp.magnitude; ang = Mathf.Atan2(cp.y, cp.x);
                }
                if ((d.zone == 4 || d.zone >= 10) && InSea(rr, d.rad)) continue; // land things stay out of the sea
                if (d.move == 2) rr = d.len + (R01(rng) < 0.5f ? -1f : 1f) * LaneOffset(d.len);
                else if (OnRoad(rr, d.rad)) continue;
                p = new Vector2(Mathf.Cos(ang), Mathf.Sin(ang)) * rr;
                ok = (d.move != 0 && d.move != 4) || FreeOfStatics(p, d.rad + 0.5f);
            }
            float dirA = R01(rng) * 6.28f, phase = R01(rng) * 10f; int variant = rng.Next(3);
            if (!ok) return;
            var e = NewEdible(d, id, p, dirA, phase, variant);
            if (d.move == 2) { e.ringR = p.magnitude; e.phase = ang; e.ringSign = p.magnitude < d.len ? 1 : -1; }
            AddEdible(e);
        }

        bool FreeOfStatics(Vector2 p, float r)
        {
            nearBuf.Clear();
            GiantsNear(p, r, nearBuf);
            foreach (var o in nearBuf) if ((o.p - p).magnitude < o.d.rad + r) return false;
            if (r > 80f) return true; // giants only sit beyond the city, where small things are few
            int cx = Cell(p.x, GridCell), cy = Cell(p.y, GridCell);
            int span = Mathf.CeilToInt((r + 15f) / GridCell);
            for (int x = cx - span; x <= cx + span; x++)
                for (int y = cy - span; y <= cy + span; y++)
                    if (grid.TryGetValue(Key(x, y), out var l))
                        foreach (var o in l) if ((o.p - p).magnitude < o.d.rad + r) return false;
            return true;
        }

        Edible NewEdible(EdDef d, int id, Vector2 p, float dirA, float phase, int variant)
        {
            var e = new Edible { id = id, d = d, basePos = p, p = p, dirA = dirA, phase = phase, variant = variant, mesh = EdMeshFor(d.k, variant), parts = EdPartsFor(d.k, variant) };
            e.m = Matrix4x4.TRS(new Vector3(p.x, 0, p.y), Quaternion.Euler(0, dirA * Mathf.Rad2Deg, 0), Vector3.one * d.Scale * d.Look);
            return e;
        }

        void AddEdible(Edible e)
        {
            edibles.Add(e); edById[e.id] = e;
            if (e.d.move != 0 && e.d.move != 4) { movers.Add(e); return; }
            if (e.d.s >= 100f) { giants.Add(e); GiantAdd(e); return; }
            statics.Add(e);
            e.cell = Key(Cell(e.p.x, GridCell), Cell(e.p.y, GridCell));
            if (!grid.TryGetValue(e.cell, out var l)) grid[e.cell] = l = new List<Edible>();
            l.Add(e);
        }

        /// <summary>Removes an object by id wherever it lives (placed, moving or streamed critter) and remembers it as eaten.</summary>
        void RemoveEdibleId(int id, bool burst)
        {
            devEaten.Add(id);
            if (edById.TryGetValue(id, out var e)) RemoveEdible(e, burst);
        }

        void RemoveEdible(Edible e, bool burst)
        {
            if (e == null) return;
            devEaten.Add(e.id);
            if (burst) world.Burst(new Vector3(e.p.x, 0.3f * e.d.s, e.p.y), Skins.H("FFF3E0"), Mathf.Clamp(Mathf.RoundToInt(6 + e.d.s), 4, 26), 2f * Mathf.Max(0.05f, e.d.s), 0.12f * Mathf.Max(0.08f, e.d.s));
            edById.Remove(e.id);
            if (e.d.weight > 0f)
            {
                foreach (var c in crit.Values) if (c.list.Remove(e)) break;
                return;
            }
            edibles.Remove(e);
            if (e.d.move != 0 && e.d.move != 4) movers.Remove(e);
            else if (e.d.s >= 100f) { giants.Remove(e); GiantRemove(e); }
            else { statics.Remove(e); if (grid.TryGetValue(e.cell, out var l)) l.Remove(e); }
            regrow.Add(new KeyValuePair<float, Edible>(devT + RegrowTime, e));
        }

        // ---------------- food grows back ----------------
        const float RegrowTime = 90f;
        readonly List<KeyValuePair<float, Edible>> regrow = new List<KeyValuePair<float, Edible>>();

        /// <summary>Eaten animals, cars and buildings come back in the same place after ~90 s (later if a snake is right on top).</summary>
        void RegrowTick()
        {
            for (int i = regrow.Count - 1; i >= 0; i--)
            {
                if (regrow[i].Key > devT) continue;
                var e = regrow[i].Value;
                regrow.RemoveAt(i);
                if (edById.ContainsKey(e.id)) continue;
                bool blocked = false;
                if (devAll != null)
                    foreach (var s in devAll)
                        if (s != null && s.alive && (s.HeadXZ - e.p).magnitude < e.d.rad + HeadR(s) + 1f) { blocked = true; break; }
                if (blocked) { regrow.Add(new KeyValuePair<float, Edible>(devT + 5f, e)); continue; }
                devEaten.Remove(e.id);
                e.pulled = false;
                if (e.d.move == 0)
                {
                    e.p = e.basePos; // a magnet may have dragged it away before it was eaten
                    e.m = Matrix4x4.TRS(new Vector3(e.p.x, 0, e.p.y), Quaternion.Euler(0, e.dirA * Mathf.Rad2Deg, 0), Vector3.one * e.d.Scale * e.d.Look);
                }
                AddEdible(e);
                if (e.d.s >= 0.5f) world.Puff(new Vector3(e.p.x, 0.2f * e.d.s, e.p.y), Skins.H("C5E1A5"), 0.25f * e.d.s, 0.3f * e.d.s, 0.6f, 0.3f);
            }
        }

        // ---------------- streamed critters ----------------
        static float CritRadius(float size) => Mathf.Clamp(size * 70f, 6f, 16f);

        /// <summary>Critter cells around every small snake (≤ 1.5 m): same content on every phone (seeded by cell + time window).</summary>
        void StreamCritters(List<Snake> snakes)
        {
            critScanT -= Time.deltaTime;
            if (critScanT > 0f) return;
            critScanT = 0.25f;
            int epoch = Mathf.FloorToInt(devT / CritEpoch);
            var keep = new HashSet<long>();
            foreach (var s in snakes)
            {
                if (s == null || s.size > 1.5f) continue;
                float rr = CritRadius(s.size);
                int cx = Cell(s.pos.x, CritCell), cy = Cell(s.pos.z, CritCell), span = Mathf.CeilToInt(rr / CritCell);
                for (int x = cx - span; x <= cx + span; x++)
                    for (int y = cy - span; y <= cy + span; y++)
                    {
                        long k = Key(x, y);
                        keep.Add(k);
                        if (crit.TryGetValue(k, out var c) && c.epoch == epoch) continue;
                        if (c != null) foreach (var e in c.list) edById.Remove(e.id);
                        crit[k] = GenCritCell(x, y, epoch);
                    }
            }
            var drop = new List<long>();
            foreach (var kv in crit) if (!keep.Contains(kv.Key)) drop.Add(kv.Key);
            foreach (var k in drop) { foreach (var e in crit[k].list) edById.Remove(e.id); crit.Remove(k); }
        }

        float critWeightSum = -1f;

        CritCellData GenCritCell(int x, int y, int epoch)
        {
            var c = new CritCellData { epoch = epoch };
            float cxm = (x + 0.5f) * CritCell, cym = (y + 0.5f) * CritCell;
            float rr = new Vector2(cxm, cym).magnitude;
            if (rr > CityEnd - 3f || OnRoad(rr, 0f)) return c;
            if (critWeightSum < 0f) { critWeightSum = 0f; foreach (var d in EdDefs) critWeightSum += d.weight; }
            int h = (x * 73856093) ^ (y * 19349663) ^ (epoch * 83492791) ^ devSeed;
            var rng = new System.Random(h);
            int n = rr < ZoneGarden ? 7 : rr < ZoneCity ? 4 : 2;
            int cellIndex = (x + 300) * 600 + (y + 300); // < 375k for the 1.7 km world
            for (int i = 0; i < n; i++)
            {
                int id = 10_000_000 + (epoch % 300) * 6_000_000 + cellIndex * 16 + i;
                float pick = R01(rng) * critWeightSum;
                EdDef d = EdDefs[0];
                foreach (var dd in EdDefs) { if (dd.weight <= 0f) continue; pick -= dd.weight; if (pick <= 0f) { d = dd; break; } }
                Vector2 p = new Vector2(x * CritCell + R01(rng) * CritCell, y * CritCell + R01(rng) * CritCell);
                float dirA = R01(rng) * 6.28f, phase = R01(rng) * 10f; int variant = rng.Next(3);
                if (devEaten.Contains(id)) continue;
                var e = NewEdible(d, id, p, dirA, phase, variant);
                c.list.Add(e);
                edById[id] = e;
            }
            return c;
        }

        // ---------------- motion ----------------
        /// <summary>
        /// Walkers stroll round a little loop (so they turn smoothly instead of flipping), stopping now and then to look around.
        /// Vehicles drive round their ring road. Everything is worked out from the clock, so every phone agrees.
        /// </summary>
        void MoveOne(Edible e, float dt)
        {
            if (e.pulled) return; // the magnet is moving it
            var d = e.d;
            Vector2 p, face;
            if (d.move == 1)
            {
                float speed = d.speed * (0.8f + 0.15f * e.variant);
                float walkT = Mathf.Min(d.len * 1.5f / speed, 5f + e.variant * 2f), pause = 1.2f + e.variant * 0.7f;
                float T = e.phase * 7f + devT, cyc = walkT + pause;
                float k = Mathf.Floor(T / cyc), r = T - k * cyc;
                e.moving = r < walkT;
                float dist = (k * walkT + Mathf.Min(r, walkT)) * speed;
                float a = d.len * 0.5f, b = d.len * 0.3f;
                float per = 2f * Mathf.PI * Mathf.Sqrt((a * a + b * b) * 0.5f);
                float th = 2f * Mathf.PI * dist / per * (e.variant == 1 ? -1f : 1f);
                float ca = Mathf.Cos(e.dirA), sa = Mathf.Sin(e.dirA);
                Vector2 lp = new Vector2(a * Mathf.Cos(th), b * Mathf.Sin(th));
                Vector2 lt = new Vector2(-a * Mathf.Sin(th), b * Mathf.Cos(th)) * (e.variant == 1 ? -1f : 1f);
                p = e.basePos + new Vector2(lp.x * ca - lp.y * sa, lp.x * sa + lp.y * ca);
                face = new Vector2(lt.x * ca - lt.y * sa, lt.x * sa + lt.y * ca).normalized;
                if (!e.moving) { float look = Mathf.Sin(r * 2.2f) * 0.6f; face = new Vector2(face.x * Mathf.Cos(look) - face.y * Mathf.Sin(look), face.x * Mathf.Sin(look) + face.y * Mathf.Cos(look)); }
                if (p.magnitude > DevR - 3f) p = p.normalized * (DevR - 3f);
                e.walk = dist;
            }
            else if (d.move == 3)
            {
                // flying: circles round its spot, banking into the turn, bobbing a little
                float dir = e.variant == 1 ? -1f : 1f;
                float a = e.phase + dir * d.speed * devT / d.len;
                p = e.basePos + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * d.len;
                face = new Vector2(-Mathf.Sin(a), Mathf.Cos(a)) * dir;
                e.moving = true; e.walk = d.speed * devT; e.moveAmt = 1f;
                e.p = p; e.face = face;
                float sc3 = d.Scale * d.Look;
                var rot3 = Quaternion.LookRotation(new Vector3(face.x, 0, face.y)) * Quaternion.Euler(0, 0, -12f * dir);
                e.m = Matrix4x4.TRS(new Vector3(p.x, d.alt + Mathf.Sin(devT * 0.8f + e.phase) * d.s * 0.05f, p.y), rot3, Vector3.one * sc3);
                return;
            }
            else
            {
                float a = e.phase + e.ringSign * d.speed * devT / e.ringR;
                p = new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * e.ringR;
                face = new Vector2(-Mathf.Sin(a), Mathf.Cos(a)) * e.ringSign;
                e.moving = true;
                e.walk = d.speed * devT;
            }
            e.moveAmt = Mathf.MoveTowards(e.moveAmt, e.moving ? 1f : 0f, dt * 4f);
            e.p = p; e.face = face;
            // whole-body motion for small animals (hop, waddle, wriggle); bigger ones animate their legs up close
            float stride = Mathf.Max(0.01f, d.s * 0.9f);
            float step = e.walk / stride * Mathf.PI * 2f;
            float y = 0f, roll = 0f, sz = 1f;
            if (d.hop) y = Mathf.Abs(Mathf.Sin(step * 0.5f)) * d.s * 0.45f * e.moveAmt;
            else if (d.k == EdKind.Worm) sz = 1f + Mathf.Sin(step) * 0.15f * e.moveAmt;
            else if (d.k == EdKind.Mouse || d.k == EdKind.Rat || d.k == EdKind.Beetle || d.k == EdKind.Ant || d.k == EdKind.Ladybug) { roll = Mathf.Sin(step) * 7f * e.moveAmt; y = Mathf.Abs(Mathf.Sin(step)) * d.s * 0.06f * e.moveAmt; }
            else if (d.move == 1) y = Mathf.Abs(Mathf.Sin(step)) * d.s * 0.03f * e.moveAmt;          // gentle walking bob
            else y = Mathf.Sin(devT * 9f + e.phase) * d.s * 0.006f;                                    // engines rumble
            var rot = Quaternion.LookRotation(new Vector3(face.x, 0, face.y)) * Quaternion.Euler(0, 0, roll);
            float sc = d.Scale * d.Look;
            e.m = Matrix4x4.TRS(new Vector3(p.x, y, p.y), rot, new Vector3(sc, sc, sc * sz));
        }

        int moveRR;

        /// <summary>Movers near the camera update every frame; far ones take turns (an eighth per frame).</summary>
        void MoveEdibles()
        {
            float dt = Time.deltaTime;
            Vector3 cp = cam != null ? cam.transform.position : Vector3.zero;
            float nearR = 120f + (snake != null ? snake.size * 30f : 0f), nr2 = nearR * nearR;
            moveRR = (moveRR + 1) & 7;
            for (int i = 0; i < movers.Count; i++)
            {
                var e = movers[i];
                float dx = e.basePos.x - cp.x, dz = e.basePos.y - cp.z, d2 = dx * dx + dz * dz;
                bool close = d2 < 14400f || (d2 < nr2 && e.d.s * e.d.s * 62500f > d2); // near, or big enough to see
                if (close || e.d.move == 2 || e.d.move == 3) MoveOne(e, dt);
                else if ((i & 7) == moveRR) MoveOne(e, dt * 8f);
            }
            foreach (var c in crit.Values) foreach (var e in c.list) if (e.d.move != 0) MoveOne(e, dt);
        }

        // ---------------- drawing (GPU instancing) ----------------
        readonly Dictionary<Mesh, List<Matrix4x4>> drawLists = new Dictionary<Mesh, List<Matrix4x4>>();
        readonly Dictionary<Mesh, List<float>> drawGlow = new Dictionary<Mesh, List<float>>();
        readonly float[] glowBuf = new float[1023];
        readonly Vector4[] tintBuf = MakeWhite();
        MaterialPropertyBlock drawMpb;
        Material devMat;

        /// <summary>Fallback for phones without GPU instancing: draw each visible object on its own.</summary>
        void DrawOneByOne(Material mat)
        {
            foreach (var kv in drawLists)
            {
                var glow = drawGlow[kv.Key];
                for (int i = 0; i < kv.Value.Count; i++)
                {
                    drawMpb.Clear();
                    drawMpb.SetColor("_Color", Color.white);
                    drawMpb.SetFloat("_Emission", glow[i]);
                    Graphics.DrawMesh(kv.Key, kv.Value[i], mat, 0, null, 0, drawMpb, drawShadow[kv.Key] && Save.Shadows);
                }
            }
        }
        float drawEatSize;

        static Vector4[] MakeWhite() { var a = new Vector4[1023]; for (int i = 0; i < a.Length; i++) a[i] = Vector4.one; return a; }
        readonly Dictionary<Mesh, bool> drawShadow = new Dictionary<Mesh, bool>();
        readonly Matrix4x4[] drawBuf = new Matrix4x4[1023];

        void DevourRender()
        {
            if (!devActive || cam == null) return;
            foreach (var l in drawLists.Values) l.Clear();
            foreach (var l in drawGlow.Values) l.Clear();
            drawEatSize = snake != null ? snake.size * EatRatio : 0f;
            if (drawMpb == null) drawMpb = new MaterialPropertyBlock();
            foreach (var l in fadeLists.Values) l.Clear();
            Vector3 cp = cam.transform.position;
            float far = cam.farClipPlane;
            fadeOn = snake != null && SystemInfo.supportsInstancing && FadeMat() != null;
            if (fadeOn) fadeTo = snake.pos + Vector3.up * 0.45f * snake.size;
            foreach (var e in edibles) Queue(e, cp, far);
            foreach (var c in crit.Values) foreach (var e in c.list) Queue(e, cp, far);
            if (devMat == null)
            {
                var asset = Resources.Load<Material>("LowPolyInstanced"); // ships with instancing variants kept
                devMat = asset != null ? new Material(asset) { enableInstancing = true } : world.mat;
            }
            var mat = devMat;
            if (!SystemInfo.supportsInstancing) { DrawOneByOne(mat); return; }
            foreach (var kv in drawLists)
            {
                var list = kv.Value;
                if (list.Count == 0) continue;
                var shadows = drawShadow[kv.Key] && Save.Shadows ? UnityEngine.Rendering.ShadowCastingMode.On : UnityEngine.Rendering.ShadowCastingMode.Off;
                for (int i = 0; i < list.Count; i += 1023)
                {
                    int n = Mathf.Min(1023, list.Count - i);
                    list.CopyTo(i, drawBuf, 0, n);
                    drawGlow[kv.Key].CopyTo(i, glowBuf, 0, n);
                    drawMpb.Clear();
                    drawMpb.SetVectorArray("_Color", tintBuf);
                    drawMpb.SetFloatArray("_Emission", glowBuf);
                    Graphics.DrawMeshInstanced(kv.Key, 0, mat, drawBuf, n, drawMpb, shadows, true);
                }
            }
            if (!fadeOn) return;
            foreach (var kv in fadeLists)
            {
                var list = kv.Value;
                for (int i = 0; i < list.Count; i += 1023)
                {
                    int n = Mathf.Min(1023, list.Count - i);
                    list.CopyTo(i, drawBuf, 0, n);
                    drawMpb.Clear();
                    drawMpb.SetVectorArray("_Color", fadeTint);
                    drawMpb.SetFloatArray("_Emission", zeroBuf);
                    Graphics.DrawMeshInstanced(kv.Key, 0, fadeMat, drawBuf, n, drawMpb, UnityEngine.Rendering.ShadowCastingMode.Off, false);
                }
            }
        }

        // ---------------- see-through: things between the camera and your snake fade out ----------------
        readonly Dictionary<Mesh, List<Matrix4x4>> fadeLists = new Dictionary<Mesh, List<Matrix4x4>>();
        readonly Vector4[] fadeTint = MakeTint(new Vector4(1f, 1f, 1f, 0.28f));
        readonly float[] zeroBuf = new float[1023];
        Material fadeMat; bool fadeTried, fadeOn; Vector3 fadeTo;

        static Vector4[] MakeTint(Vector4 c) { var a = new Vector4[1023]; for (int i = 0; i < a.Length; i++) a[i] = c; return a; }

        Material FadeMat()
        {
            if (fadeMat != null || fadeTried) return fadeMat;
            fadeTried = true;
            var asset = Resources.Load<Material>("LowPolyFadeInstanced");
            if (asset != null) fadeMat = new Material(asset) { enableInstancing = true };
            return fadeMat;
        }

        static float HeightOf(EdDef d) => d.alt + d.s * (d.k == EdKind.Skyscraper ? 2.2f : d.k == EdKind.Tower ? 1.4f : d.k == EdKind.Lamp ? 0.8f : 1.2f);

        /// <summary>Does this object stand between the camera and the snake's head?</summary>
        bool BlocksView(Edible e, Vector3 cp)
        {
            if (e.d.s < snake.size * 0.6f) return false; // small things never really hide you
            Vector2 a = new Vector2(cp.x, cp.z), ab = new Vector2(fadeTo.x - cp.x, fadeTo.z - cp.z);
            float L2 = ab.sqrMagnitude;
            if (L2 < 1e-6f) return false;
            float t = Vector2.Dot(e.p - a, ab) / L2;
            if (t <= 0f || t >= 0.97f) return false;
            float r = e.d.rad + 0.4f * snake.size;
            if ((a + ab * t - e.p).sqrMagnitude > r * r) return false;
            return Mathf.Lerp(cp.y, fadeTo.y, t) < HeightOf(e.d) + 0.2f * snake.size;
        }

        void Queue(Edible e, Vector3 cp, float far)
        {
            float dx = e.p.x - cp.x, dz = e.p.y - cp.z;
            float dist = Mathf.Sqrt(dx * dx + dz * dz + cp.y * cp.y * 0.25f);
            if (dist > far || e.d.s / Mathf.Max(0.01f, dist) < 0.004f) return; // too far or too tiny to see
            if (fadeOn && BlocksView(e, cp))
            {
                if (!fadeLists.TryGetValue(e.mesh, out var fl)) fadeLists[e.mesh] = fl = new List<Matrix4x4>();
                fl.Add(e.m);
                return;
            }
            // things you can eat right now glow softly (pulsing), so food stands out from the grass
            float glow = e.d.s <= drawEatSize ? 0.28f + 0.14f * Mathf.Sin(Time.time * 5f + e.phase) : 0f;
            glow = Mathf.Max(glow, e.d.glow);
            if (e.d.spin != 0f) { AddDraw(e.mesh, e.m * Matrix4x4.Rotate(Quaternion.Euler(0, Time.time * e.d.spin + e.phase * 40f, 0)), glow, true); return; }
            if (e.parts != null && dist < 25f + 30f * e.d.s)
            {
                // close up: legs, arms, wings and wheels move
                float step = e.walk / Mathf.Max(0.01f, e.d.s * 0.9f) * Mathf.PI * 2f;
                foreach (var pt in e.parts)
                {
                    Matrix4x4 m = e.m;
                    if (pt.mode != 0)
                    {
                        float ang = pt.mode == 1 ? pt.amp * Mathf.Sin(step * pt.freq + pt.phase) * e.moveAmt
                                  : pt.mode == 2 ? e.walk / (pt.radius * e.d.Scale) * Mathf.Rad2Deg
                                  : pt.mode == 3 ? pt.amp * Mathf.Sin(Time.time * pt.freq + pt.phase + e.phase)
                                  : Time.time * pt.amp + e.phase * 50f; // 4: spins with time (rotors, windmill blades)
                        m = e.m * Matrix4x4.Translate(pt.pivot) * Matrix4x4.Rotate(Quaternion.AngleAxis(ang, pt.axis)) * Matrix4x4.Translate(-pt.pivot);
                    }
                    AddDraw(pt.mesh, m, glow, e.d.s >= 1.5f);
                }
                return;
            }
            AddDraw(e.mesh, e.m, glow, e.d.s >= 1.5f);
        }

        void AddDraw(Mesh mesh, Matrix4x4 m, float glow, bool shadow)
        {
            if (!drawLists.TryGetValue(mesh, out var l)) { drawLists[mesh] = l = new List<Matrix4x4>(); drawGlow[mesh] = new List<float>(); drawShadow[mesh] = shadow; }
            l.Add(m);
            drawGlow[mesh].Add(glow);
        }

        // ---------------- growth / eating ----------------
        List<Snake> devAll;  // the snakes in the current round (solo or online), for catch-up growth and the leader

        Snake DevLeader()
        {
            Snake best = null;
            if (devAll != null) foreach (var o in devAll) if (o != null && o.alive && (best == null || o.size > best.size)) best = o;
            return best;
        }

        /// <summary>Catch-up: the smaller you are next to the biggest snake, the more a bite grows you (up to 2x); the leader grows a bit slower.</summary>
        float CatchUp(Snake s)
        {
            var lead = DevLeader();
            if (lead == null || lead == s) return devAll != null && devAll.Count > 1 ? 0.85f : 1f;
            return Mathf.Clamp(Mathf.Sqrt(lead.size / Mathf.Max(0.05f, s.size)), 1f, 2f);
        }

        void GrowBy(Snake s, float eaten)
        {
            s.size = Mathf.Sqrt(s.size * s.size + GrowK * CatchUp(s) * (s.doubleT > 0f ? 2f : 1f) * eaten * eaten) + 0.01f * eaten;
            float acc = (segAcc.TryGetValue(s, out var a) ? a : 0f) + Mathf.Clamp01(eaten / s.size) * 1.2f;
            int add = Mathf.FloorToInt(acc);
            segAcc[s] = acc - add;
            if (add > 0 && s.Length < 45) s.Grow(Mathf.Min(add, 45 - s.Length));
            s.Bite();
        }

        static float HeadR(Snake s) => 0.38f * s.size;
        /// <summary>Heavy giants: speed grows much slower than size, so smaller snakes can keep up and dodge.</summary>
        static float DevSpeed(float size) => size <= 10f ? 0.6f + 2.3f * Mathf.Pow(size, 0.4f) : 6.38f * Mathf.Pow(size / 10f, 0.75f); // giants keep up with their world
        /// <summary>Turning: small snakes are nimble, giants turn wide. Never tighter than ~2 body widths, so a snake only
        /// bites its tail when it really curls back into itself.</summary>
        static float DevTurn(float size) => Mathf.Min(Mathf.Clamp(Mathf.Pow(0.5f / size, 0.2f), 0.55f, 1.3f), DevSpeed(size) / (2.2f * size * Snake.TurnRate));
        static readonly float[] ZoomSteps = { 1.5f, 2.2f, 3.2f };
        static readonly string[] ZoomNames = { "NEAR", "FAR", "MAX" };
        float DevZoomMul => ZoomSteps[Save.DevZoom];

        /// <summary>Collects things that might touch a point: static objects (grid), movers and critters.</summary>
        void Near(Vector2 h, float r)
        {
            nearBuf.Clear();
            int cx = Cell(h.x, GridCell), cy = Cell(h.y, GridCell), span = Mathf.CeilToInt((r + 14f) / GridCell);
            if (span > 10)
            {
                // huge reach: checking every small thing is cheaper than walking thousands of grid cells
                foreach (var e in statics) if (Mathf.Abs(e.p.x - h.x) < r + e.d.rad && Mathf.Abs(e.p.y - h.y) < r + e.d.rad) nearBuf.Add(e);
            }
            else
                for (int x = cx - span; x <= cx + span; x++)
                    for (int y = cy - span; y <= cy + span; y++)
                        if (grid.TryGetValue(Key(x, y), out var l)) nearBuf.AddRange(l);
            GiantsNear(h, r, nearBuf);
            foreach (var e in movers) if (Mathf.Abs(e.p.x - h.x) < r + e.d.rad && Mathf.Abs(e.p.y - h.y) < r + e.d.rad) nearBuf.Add(e);
            if (crit.Count == 0 || r > 60f) return;
            int ccx = Cell(h.x, CritCell), ccy = Cell(h.y, CritCell), cs = Mathf.CeilToInt(r / CritCell) + 1;
            for (int x = ccx - cs; x <= ccx + cs; x++)
                for (int y = ccy - cs; y <= ccy + cs; y++)
                    if (crit.TryGetValue(Key(x, y), out var c)) nearBuf.AddRange(c.list);
        }

        /// <summary>Head against world objects: eat the biggest thing small enough, bounce off the rest. Returns what was eaten (or null).</summary>
        Edible DevourContacts(Snake s)
        {
            Vector2 h = s.HeadXZ;
            float hr = HeadR(s);
            Near(h, hr * 4f + 2f);
            Edible eat = null;
            foreach (var e in nearBuf)
            {
                bool can = e.d.s <= s.size * EatRatio;
                float reach = e.d.rad + hr;
                Vector2 dv = h - e.p;
                if (dv.sqrMagnitude > reach * reach) continue;
                if (can) { if (eat == null || e.d.s > eat.d.s) eat = e; continue; }
                if (e.d.alt > 0.9f * s.size) continue; // flying high above you: no bump
                if (s.ghostT > 0f) continue; // ghost: glide through things that are too big
                Vector2 n = dv.sqrMagnitude > 1e-6f ? dv.normalized : -new Vector2(Mathf.Sin(s.heading), Mathf.Cos(s.heading));
                SlideAlong(s, n); // glide round obstacles instead of bouncing back
                s.pos = new Vector3(e.p.x + n.x * (reach + 0.02f * s.size), 0, e.p.y + n.y * (reach + 0.02f * s.size));
                if (s == snake && bounceCd <= 0f) { bounceCd = 0.8f; Sfx.I.Play("tick", 0.4f, 0.6f); Note("Too big to eat yet: " + e.d.name + " needs size " + SizeText(e.d.s / EatRatio), 1.6f); }
            }
            return eat;
        }

        /// <summary>Snake vs snake: a much bigger head swallows the other snake; otherwise bounce.</summary>
        Snake DevourSnakeContact(Snake s, List<Snake> all)
        {
            if (s.protect > 0f) return null;
            Vector2 h = s.HeadXZ;
            foreach (var o in all)
            {
                if (o == null || o == s || !o.alive) continue;
                if (s.ghostT > 0f || o.ghostT > 0f) continue; // ghosts pass through snakes
                float hh = HeadR(s) + HeadR(o);
                bool touch = (o.HeadXZ - h).sqrMagnitude < hh * hh || o.NearBody(h, HeadR(s) + 0.36f * o.size, 0);
                if (!touch) continue;
                if (o.protect > 0f)
                {
                    if (s == snake && bounceCd <= 0f && CanSwallow(s.size, o.size)) { bounceCd = 1f; Note(o.displayName + " just came back - safe while blinking", 1.4f); }
                    continue;
                }
                if (CanSwallow(s.size, o.size))
                {
                    if (devRelax && o == snake) continue; // Relax: nobody can eat you
                    if (o.shield)
                    {
                        if (s == snake && bounceCd <= 0f) { bounceCd = 1f; Note(o.displayName + " has a shield!", 1.4f); }
                        continue;
                    }
                    return o;
                }
                if (o.size < s.size * MinPreyRatio || s.size < o.size * MinPreyRatio) continue; // far apart in size: slide past each other
                s.DeflectFrom(-new Vector2(Mathf.Sin(s.heading), Mathf.Cos(s.heading)));
                s.protect = 0.35f;
                if (s == snake && bounceCd <= 0f) { bounceCd = 0.6f; Note(o.displayName + " is too big to swallow!", 1.4f); }
                return null;
            }
            return null;
        }

        /// <summary>Turns the snake to run along the surface it hit (keeps most of its direction), so obstacles don't stop you dead.</summary>
        static void SlideAlong(Snake s, Vector2 n)
        {
            Vector2 d = new Vector2(Mathf.Sin(s.heading), Mathf.Cos(s.heading));
            float dot = Vector2.Dot(d, n);
            if (dot >= 0f) return;
            Vector2 t = d - n * dot;
            if (t.sqrMagnitude < 0.04f) t = new Vector2(-n.y, n.x) * (Vector2.Dot(new Vector2(-n.y, n.x), d) >= 0f ? 1f : -1f);
            s.heading = Mathf.Atan2(t.x, t.y);
            s.selfSafeT = 1.5f;
        }

        // ---------------- magnet ----------------
        readonly List<Edible> pulling = new List<Edible>();

        /// <summary>How far the magnet reaches: grows with the snake (1.6 m at 12 cm, 6 m at 1 m, 51 m at 10 m).</summary>
        static float MagnetRange(float size) => 1f + size * 5f;

        /// <summary>While the magnet is on, everything you could eat within range flies into your mouth.</summary>
        void MagnetTick(Snake s, float dt, bool online)
        {
            if (s == null || !s.alive) { foreach (var e in pulling) e.pulled = false; pulling.Clear(); return; }
            Vector2 h = s.HeadXZ;
            if (s.magnetT > 0f)
            {
                float rng = MagnetRange(s.size), r2 = rng * rng;
                Near(h, rng);
                foreach (var e in nearBuf)
                    if (!e.pulled && e.d.s <= s.size * EatRatio && (e.p - h).sqrMagnitude < r2)
                    { e.pulled = true; e.pullD0 = Mathf.Max(0.01f, (e.p - h).magnitude); pulling.Add(e); }
            }
            Vector2 fwd = new Vector2(Mathf.Sin(s.heading), Mathf.Cos(s.heading));
            Vector2 mouth = h + fwd * 0.3f * s.size;
            float mouthY = 0.45f * s.size;
            for (int i = pulling.Count - 1; i >= 0; i--)
            {
                var e = pulling[i];
                if (!edById.ContainsKey(e.id)) { e.pulled = false; pulling.RemoveAt(i); continue; }
                Vector2 to = mouth - e.p;
                float d = to.magnitude;
                float step = ((3f + 6f * s.size) + d * 4f) * dt; // speeds up the closer... and the bigger you are
                if (d <= step || d < HeadR(s) * 0.8f)
                {
                    pulling.RemoveAt(i);
                    int id = e.id;
                    DevEat(s, e);
                    if (online) { if (isHost) Send(new NetMsg { k = "edx", fd = new[] { id }, p = s.id }); else Send(new NetMsg { k = "ed", i = id, p = s.id }); }
                    continue;
                }
                e.p += to / d * step;
                float t = 1f - Mathf.Clamp01(d / e.pullD0);           // 0 at start, 1 at the mouth
                float y = Mathf.Lerp(0f, mouthY, t) + Mathf.Sin(t * Mathf.PI) * 0.3f * s.size;
                float sc = e.d.Scale * e.d.Look * Mathf.Lerp(1f, 0.45f, t);
                e.m = Matrix4x4.TRS(new Vector3(e.p.x, y, e.p.y), Quaternion.Euler(t * 200f, Time.time * 400f + e.phase * 50f, 0), Vector3.one * sc);
            }
        }

        static string SizeText(float s) => s < 1f ? Mathf.RoundToInt(s * 100f) + " cm" : s < 1000f ? s.ToString(s < 10f ? "0.0" : "0") + " m" : (s / 1000f).ToString(s < 10000f ? "0.0" : "0") + " km";

        string NextUnlock(float size)
        {
            EdDef best = null;
            foreach (var d in EdDefs) if (d.s > size * EatRatio && (best == null || d.s < best.s)) best = d;
            if (best == null) return "you can eat everything!";
            string n = Plural(best);
            return n + " at " + SizeText(best.s / EatRatio);
        }

        // ---------------- computer snakes ----------------
        /// <summary>
        /// A computer snake's "mind". Bots play like people: they only notice what's in front of them (and a little to the
        /// sides), react after a short delay, stick with a choice for a while, steer a bit sloppily, sometimes get distracted,
        /// and now and then miss a danger or bite their own tail. Each bot has its own skill.
        /// </summary>
        class BotBrain
        {
            public float skill, thinkT, fleeT, wanderT, chaseT, noise;
            public Vector2 target, wanderDir;
            public Edible food; public Snake prey, threat;
        }
        readonly Dictionary<Snake, BotBrain> brains = new Dictionary<Snake, BotBrain>();

        BotBrain Brain(Snake s)
        {
            if (!brains.TryGetValue(s, out var b))
            {
                // the same bot keeps its skill after respawning (keyed by name)
                var r = new System.Random((s.displayName ?? "bot").GetHashCode() ^ devSeed);
                b = new BotBrain { skill = 0.55f + (float)r.NextDouble() * 0.35f, noise = (float)r.NextDouble() * 100f, target = s.HeadXZ };
                brains[s] = b;
            }
            return b;
        }

        /// <summary>Can this bot see point p? Wide view in front, only very close things behind.</summary>
        static bool BotSees(Snake s, Vector2 p, float range)
        {
            Vector2 to = p - s.HeadXZ;
            float d = to.magnitude;
            if (d > range) return false;
            if (d < range * 0.25f) return true;
            Vector2 fwd = new Vector2(Mathf.Sin(s.heading), Mathf.Cos(s.heading));
            return Vector2.Dot(fwd, to / Mathf.Max(0.001f, d)) > -0.2f; // about 200 degrees of view
        }

        void DevBotSteer(Snake s, List<Snake> all)
        {
            var b = Brain(s);
            float dt = Time.deltaTime;
            Vector2 h = s.HeadXZ;
            Vector2 fwd = new Vector2(Mathf.Sin(s.heading), Mathf.Cos(s.heading));
            b.thinkT -= dt; b.fleeT -= dt; b.wanderT -= dt; b.chaseT -= dt;

            if (b.thinkT <= 0f)
            {
                b.thinkT = Random.Range(0.25f, 0.6f) / b.skill;  // reaction time
                float range = Mathf.Max(2.5f, s.size * 14f) * Mathf.Lerp(0.75f, 1f, b.skill);

                // danger: only noticed if seen, and not always
                b.threat = null;
                foreach (var o in all)
                {
                    if (o == null || o == s || !o.alive || !CanSwallow(o.size, s.size)) continue;
                    float d = (o.HeadXZ - h).magnitude;
                    if (d < 5f * o.size && BotSees(s, o.HeadXZ, 6f * o.size) && Random.value < b.skill) { b.threat = o; break; }
                }
                if (b.threat != null) { b.fleeT = Random.Range(1.2f, 2.8f); b.food = null; b.prey = null; }

                if (b.fleeT <= 0f && b.wanderT <= 0f)
                {
                    if (Random.value < 0.07f) { b.wanderT = Random.Range(0.8f, 2f); b.wanderDir = Quaternion.Euler(0, 0, Random.Range(-70f, 70f)) * (Vector3)fwd; }
                    // keep the current target most of the time instead of switching every moment
                    bool keep = (b.food != null && edById.ContainsKey(b.food.id) && b.food.d.s <= s.size * EatRatio && Random.value < 0.75f)
                             || (b.prey != null && b.prey.alive && b.chaseT > 0f && CanSwallow(s.size, b.prey.size));
                    if (!keep)
                    {
                        b.food = null; b.prey = null;
                        Near(h, range);
                        float best = 0f;
                        foreach (var e in nearBuf)
                        {
                            if (e.d.s > s.size * EatRatio || !BotSees(s, e.p, range)) continue;
                            float d = (e.p - h).magnitude + s.size;
                            float v = e.d.s * e.d.s / d * Random.Range(0.5f, 1.2f); // people misjudge
                            if (v > best) { best = v; b.food = e; }
                        }
                        foreach (var o in all)
                        {
                            if (o == null || o == s || !o.alive || !CanSwallow(s.size, o.size * 1.1f) || o.protect > 0f) continue;
                            float d = (o.HeadXZ - h).magnitude;
                            if (!BotSees(s, o.HeadXZ, range)) continue;
                            float v = o.size * o.size * 1.5f / (d + s.size) * Random.Range(0.5f, 1.2f);
                            if (v > best) { best = v; b.prey = o; b.food = null; b.chaseT = Random.Range(3f, 6f); }
                        }
                    }
                }
            }

            // where to go now
            Vector2 target;
            if (b.fleeT > 0f && b.threat != null) target = h + (h - b.threat.HeadXZ).normalized * 10f * s.size + new Vector2(-fwd.y, fwd.x) * Mathf.Sin(Time.time + b.noise) * 3f * s.size;
            else if (b.wanderT > 0f) target = h + b.wanderDir * 5f * s.size;
            else if (b.prey != null && b.prey.alive) target = b.prey.HeadXZ;
            else if (b.food != null && edById.ContainsKey(b.food.id)) target = b.food.p;
            else
            {
                // nothing seen: roam toward the ring that suits this size
                float r = h.magnitude;
                ZoneRange(ZoneForSize(s.size), out float zr0, out float zr1);
                float want = (zr0 + zr1) * 0.5f;
                Vector2 dirOut = r > 0.1f ? h / r : Vector2.up;
                target = dirOut * want + new Vector2(-dirOut.y, dirOut.x) * 25f * Mathf.Sin(b.noise);
            }

            // don't run into your own body (usually...)
            Vector2 probe = h + fwd * (0.9f * s.size + s.speed * 0.35f);
            if (s.BitesSelf(probe) && Random.value < Mathf.Lerp(0.6f, 0.97f, b.skill))
            {
                Vector2 left = new Vector2(-fwd.y, fwd.x);
                target = h + (s.BitesSelf(h + (fwd + left).normalized * 1.2f * s.size) ? -left : left) * 4f * s.size;
            }

            Vector2 to = target - h;
            float desired = Mathf.Atan2(to.x, to.y);
            float diff = Mathf.DeltaAngle(s.heading * Mathf.Rad2Deg, desired * Mathf.Rad2Deg) * Mathf.Deg2Rad;
            float sloppy = (Mathf.PerlinNoise(Time.time * 0.9f, b.noise) - 0.5f) * 0.6f * (1.2f - b.skill); // hands aren't perfect
            s.steer = Mathf.Lerp(s.steer, Mathf.Clamp(diff * 1.6f + sloppy, -1f, 1f), 0.12f + 0.08f * b.skill);
        }

        /// <summary>Head ran into its own body: the snake loses half its size and half its body on the spot (no death).</summary>
        void DevSelfBite(Snake s)
        {
            float before = s.size;
            s.size = Mathf.Max(StartSize, s.size * 0.5f);
            Vector3 cut = s.Shrink(s.Length / 2);
            segAcc[s] = 0f;
            s.selfSafeT = 2f; // time to untangle
            world.Burst(cut + Vector3.up * 0.3f * before, Color.white, 14, 3f * before, 0.12f * before);
            if (s == snake)
            {
                score = Mathf.RoundToInt(s.size * 100f);
                Note("You bit your own tail! Size " + SizeText(before) + " to " + SizeText(s.size), 2.5f);
                Sfx.I.Play("die", 0.6f, 1.3f); Haptics.Buzz(); shakeT = 0.25f;
                AddPopup(s.pos + Vector3.up * s.size, "-" + SizeText(before - s.size), Skins.H("FF8A65"), 1.1f);
            }
        }

        static bool BitOwnTail(Snake s) => s.protect <= 0f && s.selfSafeT <= 0f && !s.shield && s.ghostT <= 0f && s.BitesSelf(s.HeadXZ);

        // ---------------- solo ----------------
        void StartDevourSolo(bool relax = false)
        {
            mode = Mode.Devour;
            dailyRun = false;
            LoadDevour(Random.Range(1, 1 << 20));
            devRelax = relax;
            if (snake != null) Destroy(snake.gameObject);
            snake = MakeDevSnake("me", Save.PlayerName, Skins.Current, Mathf.Clamp(Save.Skin, 0, Skins.All.Length - 1), new Vector2(0, -0.8f), 0f);
            snake.Dress(Cosmetic.Equipped(CosKind.Hat), Cosmetic.Equipped(CosKind.Glasses), Cosmetic.Equipped(CosKind.Trail));
            int nBots = Save.DevBots;
            for (int i = 0; i < nBots; i++)
            {
                float a = i * (Mathf.PI * 2f / nBots) + 0.6f;
                var b = MakeDevSnake("bot" + i, BotNames[Random.Range(0, BotNames.Length)], Skins.All[Random.Range(1, Skins.All.Length)], 0, new Vector2(Mathf.Sin(a), Mathf.Cos(a)) * 3f, a + Mathf.PI * 0.5f);
                b.isBot = true;
                if (Random.value < 0.6f) b.Dress(Random.Range(1, 21), Random.value < 0.4f ? Random.Range(1, 21) : 0, 0);
            }
            score = 0; apples = 0; combo = 1; playTime = 0f; newBest = false; unlockMsg = null;
            Run.Reset(false);
            devLeft = DevTime;
            camYaw = 0f; camLook = snake.pos;
            cam.transform.position = snake.pos + new Vector3(0, 0.5f, -0.6f);
            popups.Clear();
            readyT = 1.8f; lastCount = 4;
            touching = false; touchSteer = 0f;
            lastZone = null;
            critScanT = 0f;
            StreamCritters(soloSnakes);
            state = State.Ready;
        }

        Snake MakeDevSnake(string id, string name, Skin skin, int skinIndex, Vector2 p, float heading, float size = StartSize)
        {
            var s = new GameObject("Snake " + name).AddComponent<Snake>();
            s.transform.SetParent(transform, false);
            s.size = size;
            s.Build(world, skin, new Vector3(p.x, 0, p.y), heading, 10);
            s.id = id; s.displayName = name; s.skinIndex = skinIndex;
            s.ghost = true;      // no self-crash, walls bounce
            s.speed = DevSpeed(size); s.turnMul = DevTurn(size);
            s.protect = DevProtect;
            soloSnakes.Add(s);
            return s;
        }

        void DevourSoloTick(float dt)
        {
            devT += dt; playTime += dt;
            if (!devRelax) devLeft -= dt;
            DevPowersTick(dt);
            bounceCd -= dt;
            devAll = soloSnakes;
            RegrowTick();
            StreamCritters(soloSnakes);
            MoveEdibles();
            MagnetTick(snake, dt, false);
            foreach (var s in new List<Snake>(soloSnakes))
            {
                if (s == null) continue;
                if (!s.alive)
                {
                    if (soloRespawn.TryGetValue(s, out float at) && clock >= at) DevRespawn(s);
                    continue;
                }
                if (s == snake) ReadControls(dt); else DevBotSteer(s, soloSnakes);
                s.speed = DevSpeed(s.size); s.turnMul = DevTurn(s.size);
                s.Step(dt);
                if (BitOwnTail(s)) DevSelfBite(s);
                var e = DevourContacts(s);
                if (e != null) DevEat(s, e);
                var victim = DevourSnakeContact(s, soloSnakes);
                if (victim != null) DevGulp(s, victim);
            }
            for (int i = devPopping.Count - 1; i >= 0; i--)
                if (!devPopping[i].PopStep(dt, clock, out _)) { devPopping[i].SetVisible(false); devPopping.RemoveAt(i); }
            score = Mathf.RoundToInt(snake.size * 100f);
            Run.score = score;
            CheckZoneNote();
            if (!devRelax && devLeft <= 0f) EndDevourSolo();
        }

        void DevEat(Snake s, Edible e)
        {
            if (s.protect > 0.4f) s.protect = 0f; // spawn protection ends once you start eating
            float rel = e.d.s / Mathf.Max(0.01f, s.size);
            GrowBy(s, e.d.s);
            RemoveEdible(e, true);
            if (s != snake) return;
            Sfx.I.Play(rel > 0.6f ? "gold" : "eat", 0.6f, Mathf.Lerp(1.4f, 0.8f, Mathf.Clamp01(rel)));
            if (rel > 0.45f || e.d.s >= 4f) { AddPopup(new Vector3(e.p.x, e.d.s * 0.5f, e.p.y), e.d.name.ToUpper() + "!", Skins.H("FFD54F"), 1.1f); shakeT = Mathf.Min(0.35f, rel * 0.3f); }
            if (devRelax) return; // Relax counts nothing
            Stats.Add(Stats.DevourEats);
            if (e.d.k == EdKind.Skyscraper) Stats.Add(Stats.Skyscrapers);
            if (e.d.k == EdKind.Human) Stats.Add(Stats.People);
            if (e.d.k == EdKind.Planet || e.d.k == EdKind.RingPlanet) Stats.Add(Stats.Planets);
            if (e.d.k == EdKind.BlackHole) Stats.Add(Stats.BlackHoles);
            Run.maxDevSize = Mathf.Max(Run.maxDevSize, s.size);
        }

        /// <summary>Swallowing the biggest snake pays a bounty: an extra helping of growth.</summary>
        bool LeaderBounty(Snake eater, Snake victim)
        {
            if (DevLeader() != victim) return false;
            GrowBy(eater, victim.size * 0.7f);
            return true;
        }

        void DevGulp(Snake eater, Snake victim)
        {
            bool bounty = LeaderBounty(eater, victim);
            GrowBy(eater, victim.size);
            victim.alive = false;
            victim.ResetPop();
            devPopping.Add(victim);
            soloRespawn[victim] = clock + RespawnDelay;
            world.Burst(victim.pos + Vector3.up * 0.5f * victim.size, Color.white, 16, 4f * victim.size, 0.15f * victim.size);
            if (eater == snake)
            {
                AddPopup(victim.pos, bounty ? "LEADER BOUNTY!" : "SWALLOWED " + victim.displayName.ToUpper() + "!", Skins.H("FFAB40"), 1.3f);
                Sfx.I.Play("gold", 0.7f, 0.8f);
                if (!devRelax) Stats.Add(Stats.SnakesEaten);
            }
            else if (victim == snake)
            {
                Note("You were swallowed by " + eater.displayName + "! Back in 3", 3f);
                Sfx.I.Play("die", 0.7f);
                Haptics.Buzz();
                shakeT = 0.4f;
            }
        }

        void DevRespawn(Snake s)
        {
            soloRespawn.Remove(s);
            soloSnakes.Remove(s);
            brains.Remove(s);
            devPopping.Remove(s);
            float size = RespawnSize(s.size);
            Vector2 p = SafeDevSpot(size, soloSnakes, s, out float a);
            var n = MakeDevSnake(s.id, s.displayName, s == snake ? Skins.Current : Skins.All[Random.Range(1, Skins.All.Length)], s.skinIndex, p, a, size);
            n.isBot = s.isBot;
            n.Dress(s.hat, s.glasses, s.trail);
            if (s == snake) { snake = n; camYaw = n.heading * Mathf.Rad2Deg; camLook = n.pos; cam.transform.position = n.pos + new Vector3(0, 0.5f, -0.6f); }
            Destroy(s.gameObject);
        }

        static float RespawnSize(float old) => Mathf.Max(StartSize, old * KeepOnDeath);

        /// <summary>Where to come back: in the zone that suits your size, at the spot farthest from any snake that could swallow you.</summary>
        static Vector2 SafeDevSpot(float size, List<Snake> all, Snake self, out float heading)
        {
            int zone = ZoneForSize(size);
            ZoneRange(zone, out float r0, out float r1);
            if (zone == 0) r0 = 4f;
            Vector2 best = Vector2.up * r0; float bestD = -1f;
            for (int i = 0; i < 32; i++)
            {
                float a = Random.Range(0f, Mathf.PI * 2f);
                float rr = Mathf.Sqrt(Mathf.Lerp(r0 * r0, r1 * r1, Random.value));
                if (OnRoad(rr, size)) continue;
                Vector2 p = new Vector2(Mathf.Sin(a), Mathf.Cos(a)) * rr;
                float d = 1e9f;
                foreach (var o in all)
                {
                    if (o == null || o == self || !o.alive || !CanSwallow(o.size, size)) continue;
                    d = Mathf.Min(d, (o.HeadXZ - p).magnitude / Mathf.Max(0.1f, o.size)); // distance measured in "their" body sizes
                }
                if (d > bestD) { bestD = d; best = p; }
            }
            heading = Mathf.Atan2(-best.x, -best.y) + Random.Range(-1f, 1f); // roughly toward the middle
            return best;
        }

        void EndDevourSolo()
        {
            devRanking = new List<KeyValuePair<string, int>>();
            foreach (var s in soloSnakes) if (s != null) devRanking.Add(new KeyValuePair<string, int>(s == snake ? s.displayName + " (you)" : s.displayName, Mathf.RoundToInt(s.size * 100f)));
            devRanking.Sort((a, b) => b.Value.CompareTo(a.Value));
            newBest = Save.SubmitScore(Mode.Devour, score);
            Save.Games = Save.Games + 1;
            AddPoints(score / 10);
            bool won = soloSnakes.Count > 1 && devRanking.Count > 0 && devRanking[0].Key.EndsWith("(you)"); // a win needs someone to beat
            if (won) Stats.Add(Stats.DevourWins);
            Ach.Evaluate();
            Sfx.I.Play(won ? "best" : "tick", 0.7f);
            deathPoint = snake.pos;
            state = State.Over;
        }

        void CheckZoneNote()
        {
            if (snake == null) return;
            float r = snake.HeadXZ.magnitude;
            string z = ZoneName(r);
            if (z != lastZone) { if (lastZone != null && state == State.Playing) Note(z, 1.5f); lastZone = z; }
        }

        // ---------------- ground ----------------
        void BuildZones()
        {
            var mb = new MB();
            Ring(mb, ZoneGarden, ZoneCity, 0.02f, Skins.H("9CC97A"), 0.05f);
            Ring(mb, ZoneCity, CityEnd, 0.025f, Skins.H("7C8086"), 0.03f);
            Ring(mb, RoadSub - 6f, RoadSub + 6f, 0.035f, Skins.H("55595E"), 0.02f);
            Ring(mb, RoadCity - 9f, RoadCity + 9f, 0.035f, Skins.H("55595E"), 0.02f);
            Ring(mb, ZoneGarden - 1f, ZoneGarden + 1f, 0.03f, Skins.H("C9C9C0"), 0f);
            Ring(mb, ZoneCity - 1.5f, ZoneCity + 1.5f, 0.03f, Skins.H("C9C9C0"), 0f);
            Dashes(mb, RoadSub, 0.045f, 1.2f); Dashes(mb, RoadCity, 0.045f, 1.8f);
            world.MakeObj("Zones", mb.Build("zones"), devRoot, false);
            BuildOuterGround();
        }

        static void Ring(MB mb, float r0, float r1, float y, Color c, float var, int n = 360)
        {
            var r = new System.Random(Mathf.RoundToInt(r0 * 100));
            for (int i = 0; i < n; i++)
            {
                float a0 = i * Mathf.PI * 2 / n, a1 = (i + 1) * Mathf.PI * 2 / n;
                Vector3 i0 = new Vector3(Mathf.Cos(a0), 0, Mathf.Sin(a0)), i1 = new Vector3(Mathf.Cos(a1), 0, Mathf.Sin(a1));
                Color cc = c * (1f - (float)r.NextDouble() * var); cc.a = 1;
                Vector3 yy = Vector3.up * y;
                mb.Tri(Matrix4x4.identity, i0 * r0 + yy, i1 * r0 + yy, i1 * r1 + yy, cc, Vector3.up);
                mb.Tri(Matrix4x4.identity, i0 * r0 + yy, i1 * r1 + yy, i0 * r1 + yy, cc, Vector3.up);
            }
        }

        static void Dashes(MB mb, float r, float y, float w)
        {
            int n = Mathf.RoundToInt(r * 0.6f);
            for (int i = 0; i < n; i++)
            {
                float a = i * Mathf.PI * 2 / n;
                Kit.Box(mb, Matrix4x4.TRS(new Vector3(Mathf.Cos(a) * r, y, Mathf.Sin(a) * r), Quaternion.Euler(0, -a * Mathf.Rad2Deg, 0), Vector3.one), new Vector3(0.25f * w, 0.02f, 2.5f * w), Color.white);
            }
        }

        // ---------------- meshes (built at their "design" size, scaled per instance) ----------------
        static Matrix4x4 ET(float x, float y, float z, float ry = 0, float sx = 1, float sy = 1, float sz = 1) => Matrix4x4.TRS(new Vector3(x, y, z), Quaternion.Euler(0, ry, 0), new Vector3(sx, sy, sz));

        static readonly Dictionary<string, EdPart[]> edParts = new Dictionary<string, EdPart[]>();

        static EdPart Part(MB mb, string key, int mode = 0, Vector3 pivot = default, Vector3 axis = default, float amp = 0f, float phase = 0f, float freq = 1f, float radius = 1f)
            => new EdPart { mesh = mb.Build(key), mode = mode, pivot = pivot, axis = axis, amp = amp, phase = phase, freq = freq, radius = radius };

        /// <summary>The same models as EdMeshFor, split into moving pieces (only for people, cats, dogs, birds, cars and buses).</summary>
        static EdPart[] EdPartsFor(EdKind k, int variant)
        {
            string key = "p" + k + "_" + variant;
            if (edParts.TryGetValue(key, out var have)) return have;
            if ((int)k >= (int)EdKind.Sheep) { var cp = CosmosParts(k, variant, key); edParts[key] = cp; return cp; }
            if (k != EdKind.Human && k != EdKind.Cat && k != EdKind.Dog && k != EdKind.Bird && k != EdKind.Car && k != EdKind.Bus) return null;
            var list = new List<EdPart>();
            var r = new System.Random((int)k * 31 + variant);
            Color[] shirts = { Skins.H("E53935"), Skins.H("1E88E5"), Skins.H("FDD835"), Skins.H("43A047"), Skins.H("8E24AA"), Skins.H("FB8C00") };
            Color[] cars = { Skins.H("E53935"), Skins.H("1E88E5"), Skins.H("FAFAFA"), Skins.H("FDD835"), Skins.H("263238"), Skins.H("43A047") };
            Color skin = new[] { Skins.H("F1C27D"), Skins.H("E0AC69"), Skins.H("8D5524"), Skins.H("FFDBAC") }[r.Next(4)];
            MB mb;
            switch (k)
            {
                case EdKind.Human:
                {
                    Color shirt = shirts[variant * 2 % shirts.Length], pants = new[] { Skins.H("283593"), Skins.H("4E342E"), Skins.H("37474F") }[variant];
                    mb = new MB();
                    Kit.Box(mb, ET(0, 0.87f, 0), new Vector3(0.36f, 0.55f, 0.22f), shirt);
                    Kit.Ico(mb, ET(0, 1.3f, 0, 0, 0.15f, 0.16f, 0.15f), 1, skin, 0, 0.05f, 1);
                    Kit.Ico(mb, ET(0, 1.38f, -0.03f, 0, 0.16f, 0.1f, 0.16f), 1, new[] { Skins.H("3E2723"), Skins.H("FBC02D"), Skins.H("212121") }[variant], 0, 0.05f, 2);
                    list.Add(Part(mb, key + "b"));
                    for (int sg = -1; sg <= 1; sg += 2)
                    {
                        mb = new MB(); Kit.Box(mb, ET(sg * 0.08f, 0.3f, 0), new Vector3(0.12f, 0.6f, 0.14f), pants);
                        list.Add(Part(mb, key + "l" + sg, 1, new Vector3(sg * 0.08f, 0.6f, 0), Vector3.right, 32f, sg < 0 ? 0f : Mathf.PI));
                        mb = new MB(); Kit.Box(mb, ET(sg * 0.24f, 0.85f, 0), new Vector3(0.1f, 0.5f, 0.12f), shirt * 0.9f);
                        list.Add(Part(mb, key + "a" + sg, 1, new Vector3(sg * 0.24f, 1.08f, 0), Vector3.right, 26f, sg < 0 ? Mathf.PI : 0f));
                    }
                    break;
                }
                case EdKind.Cat:
                case EdKind.Dog:
                {
                    bool dog = k == EdKind.Dog;
                    float s = dog ? 1.25f : 1f;
                    Color fur = dog ? new[] { Skins.H("8D6E63"), Skins.H("D7CCC8"), Skins.H("3E2723") }[variant] : new[] { Skins.H("FF9800"), Skins.H("9E9E9E"), Skins.H("212121") }[variant];
                    mb = new MB();
                    Kit.Ico(mb, ET(0, 0.3f * s, 0, 0, 0.2f * s, 0.2f * s, 0.38f * s), 1, fur, 0, 0.1f, 1);
                    Kit.Ico(mb, ET(0, 0.48f * s, 0.34f * s, 0, 0.17f * s, 0.16f * s, 0.17f * s), 1, fur, 0, 0.1f, 2);
                    for (int sg = -1; sg <= 1; sg += 2)
                    {
                        if (dog) Kit.Ico(mb, ET(sg * 0.13f * s, 0.5f * s, 0.3f * s, 0, 0.05f * s, 0.12f * s, 0.07f * s), 0, fur * 0.8f, 0, 0.05f, 3);
                        else Kit.Cone(mb, ET(sg * 0.09f, 0.6f, 0.32f), 4, 0.06f, 0f, 0.12f, fur, 0.05f, 3);
                        Kit.Ico(mb, ET(sg * 0.07f * s, 0.52f * s, 0.49f * s, 0, 0.03f * s, 0.03f * s, 0.03f * s), 0, Skins.H("111111"), 0, 0, 4);
                    }
                    list.Add(Part(mb, key + "b"));
                    for (int sg = -1; sg <= 1; sg += 2)
                        for (int fb = -1; fb <= 1; fb += 2)
                        {
                            mb = new MB(); Kit.Cone(mb, ET(sg * 0.1f * s, 0f, fb * 0.22f * s), 5, 0.05f * s, 0.05f * s, 0.2f * s, fur * 0.9f, 0.05f, 5);
                            list.Add(Part(mb, key + "g" + sg + fb, 1, new Vector3(sg * 0.1f * s, 0.2f * s, fb * 0.22f * s), Vector3.right, 34f, sg * fb > 0 ? 0f : Mathf.PI));
                        }
                    mb = new MB();
                    Kit.Box(mb, Matrix4x4.TRS(new Vector3(0, 0.4f * s, -0.42f * s), Quaternion.Euler(-40, 0, 0), Vector3.one), new Vector3(0.05f, 0.05f, 0.3f) * s, fur);
                    list.Add(Part(mb, key + "t", 3, new Vector3(0, 0.32f * s, -0.32f * s), Vector3.up, dog ? 35f : 20f, 0f, dog ? 12f : 4f));
                    break;
                }
                case EdKind.Bird:
                {
                    Color c = new[] { Skins.H("6D4C41"), Skins.H("1565C0"), Skins.H("F44336") }[variant];
                    mb = new MB();
                    Kit.Ico(mb, ET(0, 0.05f, 0, 0, 0.045f, 0.045f, 0.07f), 1, c, 0, 0.08f, 1);
                    Kit.Ico(mb, ET(0, 0.09f, 0.06f, 0, 0.035f, 0.035f, 0.035f), 1, c, 0, 0.08f, 2);
                    Kit.Cone(mb, Matrix4x4.TRS(new Vector3(0, 0.09f, 0.09f), Quaternion.Euler(90, 0, 0), Vector3.one), 4, 0.01f, 0f, 0.03f, Skins.H("FFB300"));
                    Kit.Box(mb, ET(0, 0.06f, -0.09f), new Vector3(0.04f, 0.008f, 0.06f), c * 0.8f);
                    list.Add(Part(mb, key + "b"));
                    for (int sg = -1; sg <= 1; sg += 2)
                    {
                        mb = new MB(); Kit.Ico(mb, ET(sg * 0.05f, 0.07f, -0.01f, 0, 0.04f, 0.01f, 0.06f), 0, c * 0.85f, 0, 0.05f, 3);
                        list.Add(Part(mb, key + "w" + sg, 3, new Vector3(sg * 0.02f, 0.07f, 0), Vector3.forward * sg, 35f, 0f, 9f)); // flutter
                    }
                    break;
                }
                case EdKind.Car:
                case EdKind.Bus:
                {
                    bool bus = k == EdKind.Bus;
                    mb = new MB();
                    if (bus)
                    {
                        Kit.Box(mb, ET(0, 1.05f, 0), new Vector3(1.7f, 1.6f, 4.4f), Skins.H("FDD835"));
                        Kit.Box(mb, ET(0, 1.35f, 0), new Vector3(1.72f, 0.55f, 3.9f), Skins.H("90CAF9"));
                        Kit.Box(mb, ET(0, 0.45f, 0), new Vector3(1.72f, 0.1f, 4.4f), Skins.H("212121"));
                    }
                    else
                    {
                        Color c = cars[(variant * 2 + 1) % cars.Length];
                        Kit.Box(mb, ET(0, 0.48f, 0), new Vector3(1.3f, 0.5f, 2.6f), c);
                        Kit.Box(mb, ET(0, 0.9f, -0.15f), new Vector3(1.15f, 0.45f, 1.3f), c * 0.95f);
                        Kit.Box(mb, ET(0, 0.92f, 0.52f), new Vector3(1.05f, 0.35f, 0.06f), Skins.H("90CAF9"));
                        Kit.Box(mb, ET(0, 0.92f, -0.81f), new Vector3(1.05f, 0.35f, 0.06f), Skins.H("90CAF9"));
                        Kit.Box(mb, ET(0.4f, 0.55f, 1.31f), new Vector3(0.25f, 0.12f, 0.02f), Skins.H("FFF9C4"));
                        Kit.Box(mb, ET(-0.4f, 0.55f, 1.31f), new Vector3(0.25f, 0.12f, 0.02f), Skins.H("FFF9C4"));
                    }
                    list.Add(Part(mb, key + "b"));
                    float wx = bus ? 0.8f : 0.6f, wy = bus ? 0.35f : 0.28f, wz = bus ? 1.5f : 0.85f, wl = bus ? 0.25f : 0.22f;
                    for (int sg = -1; sg <= 1; sg += 2)
                        for (int fb = -1; fb <= 1; fb += 2)
                        {
                            mb = new MB();
                            Kit.Cone(mb, Matrix4x4.TRS(new Vector3(sg * wx, wy, fb * wz), Quaternion.Euler(0, 0, 90), Vector3.one), 8, wy, wy, wl, Skins.H("212121"));
                            Kit.Box(mb, Matrix4x4.TRS(new Vector3(sg * (wx + 0.01f), wy, fb * wz), Quaternion.identity, Vector3.one), new Vector3(0.03f, wy * 1.2f, wy * 0.3f), Skins.H("9E9E9E")); // hub stripe shows the spin
                            list.Add(Part(mb, key + "w" + sg + fb, 2, new Vector3(0, wy, fb * wz), Vector3.right, 0f, 0f, 1f, wy));
                        }
                    break;
                }
            }
            var arr = list.ToArray();
            edParts[key] = arr;
            return arr;
        }

        static Mesh EdMeshFor(EdKind k, int variant)
        {
            string key = k + "_" + variant;
            if (edMesh.TryGetValue(key, out var m)) return m;
            var mb = new MB();
            var r = new System.Random((int)k * 31 + variant);
            Color[] shirts = { Skins.H("E53935"), Skins.H("1E88E5"), Skins.H("FDD835"), Skins.H("43A047"), Skins.H("8E24AA"), Skins.H("FB8C00") };
            Color[] cars = { Skins.H("E53935"), Skins.H("1E88E5"), Skins.H("FAFAFA"), Skins.H("FDD835"), Skins.H("263238"), Skins.H("43A047") };
            Color[] walls = { Skins.H("FFE0B2"), Skins.H("F8BBD0"), Skins.H("C5E1A5"), Skins.H("B3E5FC"), Skins.H("FFF9C4"), Skins.H("D7CCC8") };
            Color skin = new[] { Skins.H("F1C27D"), Skins.H("E0AC69"), Skins.H("8D5524"), Skins.H("FFDBAC") }[r.Next(4)];
            switch (k)
            {
                case EdKind.Ant:
                    for (int i = 0; i < 3; i++) Kit.Ico(mb, ET(0, 0.06f, -0.09f + i * 0.09f, 0, 0.055f, 0.05f, 0.065f), 0, Skins.H("3E2723"), 0, 0.1f, i);
                    for (int i = -1; i <= 1; i++) for (int sg = -1; sg <= 1; sg += 2) Kit.Box(mb, ET(sg * 0.07f, 0.03f, i * 0.06f, sg * 20), new Vector3(0.12f, 0.012f, 0.012f), Skins.H("3E2723"));
                    break;
                case EdKind.Ladybug:
                    Kit.Ico(mb, ET(0, 0.07f, 0, 0, 0.13f, 0.08f, 0.15f), 1, Skins.H("E53935"), 0, 0.05f, 1);
                    Kit.Ico(mb, ET(0, 0.06f, 0.14f, 0, 0.07f, 0.05f, 0.05f), 0, Skins.H("212121"), 0, 0, 2);
                    for (int i = 0; i < 4; i++) Kit.Ico(mb, ET((i % 2 == 0 ? -1 : 1) * 0.06f, 0.13f, -0.06f + (i / 2) * 0.08f, 0, 0.03f, 0.015f, 0.03f), 0, Skins.H("212121"), 0, 0, 3);
                    break;
                case EdKind.Beetle:
                    Kit.Ico(mb, ET(0, 0.08f, 0, 0, 0.16f, 0.1f, 0.2f), 1, Skins.H("00695C"), 0, 0.1f, 1);
                    Kit.Ico(mb, ET(0, 0.07f, 0.2f, 0, 0.08f, 0.06f, 0.07f), 0, Skins.H("004D40"), 0, 0, 2);
                    Kit.Cone(mb, Matrix4x4.TRS(new Vector3(0, 0.08f, 0.25f), Quaternion.Euler(70, 0, 0), Vector3.one), 4, 0.02f, 0f, 0.15f, Skins.H("212121"));
                    break;
                case EdKind.Flower:
                    Kit.Flower(mb, Vector3.zero, variant * 13 + 5);
                    mb = ScaleMB(mb, 1.8f);
                    break;
                case EdKind.Mushroom:
                    Props.TallProp(mb, Matrix4x4.Scale(Vector3.one * 0.3f), Tall.Mushroom, variant + 3);
                    break;
                case EdKind.Frog:
                    Kit.Ico(mb, ET(0, 0.18f, 0, 0, 0.3f, 0.2f, 0.32f), 1, Skins.H("7CB342"), 0, 0.1f, 1);
                    for (int sg = -1; sg <= 1; sg += 2)
                    {
                        Kit.Ico(mb, ET(sg * 0.12f, 0.36f, 0.16f, 0, 0.08f, 0.08f, 0.08f), 0, Color.white, 0, 0, 2);
                        Kit.Ico(mb, ET(sg * 0.13f, 0.38f, 0.21f, 0, 0.04f, 0.04f, 0.04f), 0, Skins.H("111111"), 0, 0, 3);
                        Kit.Ico(mb, ET(sg * 0.24f, 0.08f, -0.12f, 0, 0.1f, 0.07f, 0.16f), 0, Skins.H("689F38"), 0, 0.1f, 4);
                    }
                    break;
                case EdKind.Cat:
                case EdKind.Dog:
                {
                    bool dog = k == EdKind.Dog;
                    float s = dog ? 1.25f : 1f;
                    Color fur = dog ? new[] { Skins.H("8D6E63"), Skins.H("D7CCC8"), Skins.H("3E2723") }[variant] : new[] { Skins.H("FF9800"), Skins.H("9E9E9E"), Skins.H("212121") }[variant];
                    Kit.Ico(mb, ET(0, 0.3f * s, 0, 0, 0.2f * s, 0.2f * s, 0.38f * s), 1, fur, 0, 0.1f, 1);
                    Kit.Ico(mb, ET(0, 0.48f * s, 0.34f * s, 0, 0.17f * s, 0.16f * s, 0.17f * s), 1, fur, 0, 0.1f, 2);
                    for (int sg = -1; sg <= 1; sg += 2)
                    {
                        if (dog) Kit.Ico(mb, ET(sg * 0.13f * s, 0.5f * s, 0.3f * s, 0, 0.05f * s, 0.12f * s, 0.07f * s), 0, fur * 0.8f, 0, 0.05f, 3);
                        else Kit.Cone(mb, ET(sg * 0.09f, 0.6f, 0.32f), 4, 0.06f, 0f, 0.12f, fur, 0.05f, 3);
                        Kit.Ico(mb, ET(sg * 0.07f * s, 0.52f * s, 0.49f * s, 0, 0.03f * s, 0.03f * s, 0.03f * s), 0, Skins.H("111111"), 0, 0, 4);
                        for (int fb = -1; fb <= 1; fb += 2) Kit.Cone(mb, ET(sg * 0.1f * s, 0f, fb * 0.22f * s), 5, 0.05f * s, 0.05f * s, 0.2f * s, fur * 0.9f, 0.05f, 5);
                    }
                    Kit.Box(mb, Matrix4x4.TRS(new Vector3(0, 0.4f * s, -0.42f * s), Quaternion.Euler(-40, 0, 0), Vector3.one), new Vector3(0.05f, 0.05f, 0.3f) * s, fur);
                    break;
                }
                case EdKind.Human:
                {
                    Color shirt = shirts[variant * 2 % shirts.Length], pants = new[] { Skins.H("283593"), Skins.H("4E342E"), Skins.H("37474F") }[variant];
                    Kit.Box(mb, ET(-0.08f, 0.3f, 0), new Vector3(0.12f, 0.6f, 0.14f), pants);
                    Kit.Box(mb, ET(0.08f, 0.3f, 0), new Vector3(0.12f, 0.6f, 0.14f), pants);
                    Kit.Box(mb, ET(0, 0.87f, 0), new Vector3(0.36f, 0.55f, 0.22f), shirt);
                    Kit.Box(mb, ET(-0.24f, 0.85f, 0), new Vector3(0.1f, 0.5f, 0.12f), shirt * 0.9f);
                    Kit.Box(mb, ET(0.24f, 0.85f, 0), new Vector3(0.1f, 0.5f, 0.12f), shirt * 0.9f);
                    Kit.Ico(mb, ET(0, 1.3f, 0, 0, 0.15f, 0.16f, 0.15f), 1, skin, 0, 0.05f, 1);
                    Kit.Ico(mb, ET(0, 1.38f, -0.03f, 0, 0.16f, 0.1f, 0.16f), 1, new[] { Skins.H("3E2723"), Skins.H("FBC02D"), Skins.H("212121") }[variant], 0, 0.05f, 2);
                    break;
                }
                case EdKind.Bench:
                    Kit.Box(mb, ET(0, 0.45f, 0), new Vector3(1.4f, 0.08f, 0.4f), Skins.H("8D6E63"));
                    Kit.Box(mb, ET(0, 0.75f, -0.18f), new Vector3(1.4f, 0.35f, 0.06f), Skins.H("8D6E63"));
                    for (int sg = -1; sg <= 1; sg += 2) Kit.Box(mb, ET(sg * 0.6f, 0.22f, 0), new Vector3(0.08f, 0.45f, 0.38f), Skins.H("37474F"));
                    break;
                case EdKind.Bike:
                    for (int fb = -1; fb <= 1; fb += 2)
                        for (int i = 0; i < 10; i++)
                        {
                            float a = i * Mathf.PI * 2 / 10;
                            Kit.Box(mb, Matrix4x4.TRS(new Vector3(0, 0.35f + Mathf.Sin(a) * 0.33f, fb * 0.5f + Mathf.Cos(a) * 0.33f), Quaternion.Euler(-a * Mathf.Rad2Deg, 0, 0), Vector3.one), new Vector3(0.04f, 0.04f, 0.22f), Skins.H("212121"));
                        }
                    Kit.Box(mb, Matrix4x4.TRS(new Vector3(0, 0.6f, 0), Quaternion.Euler(0, 0, 0), Vector3.one), new Vector3(0.05f, 0.05f, 0.9f), cars[variant]);
                    Kit.Box(mb, ET(0, 0.82f, -0.2f), new Vector3(0.2f, 0.05f, 0.25f), Skins.H("212121"));
                    Kit.Box(mb, ET(0, 0.9f, 0.45f), new Vector3(0.5f, 0.04f, 0.04f), Skins.H("9E9E9E"));
                    break;
                case EdKind.Mailbox:
                    Kit.Box(mb, ET(0, 0.45f, 0), new Vector3(0.08f, 0.9f, 0.08f), Skins.H("616161"));
                    Kit.Box(mb, ET(0, 1.05f, 0), new Vector3(0.4f, 0.35f, 0.55f), variant == 0 ? Skins.H("E53935") : Skins.H("1565C0"));
                    break;
                case EdKind.Lamp:
                    Kit.Cone(mb, Matrix4x4.identity, 6, 0.08f, 0.06f, 2.6f, Skins.H("37474F"));
                    Kit.Box(mb, ET(0, 2.65f, 0.15f), new Vector3(0.3f, 0.12f, 0.45f), Skins.H("37474F"));
                    Kit.Box(mb, ET(0, 2.57f, 0.18f), new Vector3(0.22f, 0.05f, 0.3f), Skins.H("FFF59D"));
                    break;
                case EdKind.Tree:
                    Kit.RoundTree(mb, Matrix4x4.Scale(Vector3.one * 0.9f), variant + 40);
                    break;
                case EdKind.Car:
                {
                    Color c = cars[(variant * 2 + 1) % cars.Length];
                    Kit.Box(mb, ET(0, 0.48f, 0), new Vector3(1.3f, 0.5f, 2.6f), c);
                    Kit.Box(mb, ET(0, 0.9f, -0.15f), new Vector3(1.15f, 0.45f, 1.3f), c * 0.95f);
                    Kit.Box(mb, ET(0, 0.92f, 0.52f), new Vector3(1.05f, 0.35f, 0.06f), Skins.H("90CAF9"));
                    Kit.Box(mb, ET(0, 0.92f, -0.81f), new Vector3(1.05f, 0.35f, 0.06f), Skins.H("90CAF9"));
                    for (int sg = -1; sg <= 1; sg += 2) for (int fb = -1; fb <= 1; fb += 2)
                        Kit.Cone(mb, Matrix4x4.TRS(new Vector3(sg * 0.6f, 0.28f, fb * 0.85f), Quaternion.Euler(0, 0, 90), Vector3.one), 8, 0.28f, 0.28f, 0.22f, Skins.H("212121"));
                    Kit.Box(mb, ET(0.4f, 0.55f, 1.31f), new Vector3(0.25f, 0.12f, 0.02f), Skins.H("FFF9C4"));
                    Kit.Box(mb, ET(-0.4f, 0.55f, 1.31f), new Vector3(0.25f, 0.12f, 0.02f), Skins.H("FFF9C4"));
                    break;
                }
                case EdKind.Bus:
                    Kit.Box(mb, ET(0, 1.05f, 0), new Vector3(1.7f, 1.6f, 4.4f), Skins.H("FDD835"));
                    Kit.Box(mb, ET(0, 1.35f, 0), new Vector3(1.72f, 0.55f, 3.9f), Skins.H("90CAF9"));
                    Kit.Box(mb, ET(0, 0.45f, 0), new Vector3(1.72f, 0.1f, 4.4f), Skins.H("212121"));
                    for (int sg = -1; sg <= 1; sg += 2) for (int fb = -1; fb <= 1; fb += 2)
                        Kit.Cone(mb, Matrix4x4.TRS(new Vector3(sg * 0.8f, 0.35f, fb * 1.5f), Quaternion.Euler(0, 0, 90), Vector3.one), 8, 0.35f, 0.35f, 0.25f, Skins.H("212121"));
                    break;
                case EdKind.House:
                {
                    Color w = walls[(variant * 2 + 1) % walls.Length];
                    Kit.Box(mb, ET(0, 1.2f, 0), new Vector3(3.2f, 2.4f, 2.8f), w);
                    Kit.Cone(mb, Matrix4x4.TRS(new Vector3(0, 2.4f, 0), Quaternion.Euler(0, 45, 0), new Vector3(1.32f, 1f, 1.17f)), 4, 2.25f, 0f, 1.6f, new[] { Skins.H("B71C1C"), Skins.H("5D4037"), Skins.H("37474F") }[variant], 0.06f, 1);
                    Kit.Box(mb, ET(0, 0.6f, 1.41f), new Vector3(0.6f, 1.2f, 0.04f), Skins.H("6D4C41"));
                    for (int sg = -1; sg <= 1; sg += 2) Kit.Box(mb, ET(sg * 0.95f, 1.5f, 1.41f), new Vector3(0.6f, 0.6f, 0.04f), Skins.H("90CAF9"));
                    Kit.Box(mb, ET(0.9f, 3.0f, -0.4f), new Vector3(0.35f, 1.0f, 0.35f), Skins.H("8D6E63"));
                    break;
                }
                case EdKind.Shop:
                {
                    Color w = walls[variant * 2 % walls.Length];
                    Kit.Box(mb, ET(0, 1.45f, 0), new Vector3(4.2f, 2.9f, 3.4f), w);
                    for (int i = 0; i < 7; i++) Kit.Box(mb, Matrix4x4.TRS(new Vector3(-1.8f + i * 0.6f, 2.0f, 1.95f), Quaternion.Euler(30, 0, 0), Vector3.one), new Vector3(0.6f, 0.05f, 0.9f), i % 2 == 0 ? Skins.H("E53935") : Color.white);
                    Kit.Box(mb, ET(0, 1.0f, 1.71f), new Vector3(3.2f, 1.4f, 0.04f), Skins.H("90CAF9"));
                    Kit.Box(mb, ET(0, 2.65f, 1.72f), new Vector3(2.4f, 0.4f, 0.05f), shirts[variant + 2]);
                    break;
                }
                case EdKind.Tower:
                    Kit.Box(mb, ET(0, 4.5f, 0), new Vector3(3.2f, 9f, 3.2f), walls[variant + 2] * 0.9f);
                    for (int f = 0; f < 8; f++) for (int sd = 0; sd < 4; sd++)
                        Kit.Box(mb, Matrix4x4.TRS(new Vector3(0, 1f + f * 1.05f, 0), Quaternion.Euler(0, sd * 90, 0), Vector3.one) * Matrix4x4.TRS(new Vector3(0, 0, 1.61f), Quaternion.identity, Vector3.one), new Vector3(2.6f, 0.45f, 0.03f), Skins.H("4F6A8A"));
                    Kit.Box(mb, ET(0, 9.15f, 0), new Vector3(3.4f, 0.3f, 3.4f), Skins.H("546E7A"));
                    break;
                case EdKind.Skyscraper:
                    Kit.Box(mb, ET(0, 8f, 0), new Vector3(4f, 16f, 4f), Skins.H("5C7FA6"));
                    for (int f = 0; f < 15; f++) for (int sd = 0; sd < 4; sd++)
                        Kit.Box(mb, Matrix4x4.TRS(new Vector3(0, 0.6f + f * 1.02f, 0), Quaternion.Euler(0, sd * 90, 0), Vector3.one) * Matrix4x4.TRS(new Vector3(0, 0, 2.01f), Quaternion.identity, Vector3.one), new Vector3(3.8f, 0.08f, 0.03f), Skins.H("B0BEC5"));
                    Kit.Box(mb, ET(0, 16.4f, 0), new Vector3(3f, 0.8f, 3f), Skins.H("455A64"));
                    Kit.Cone(mb, ET(0, 16.8f, 0), 4, 0.08f, 0.02f, 2.5f, Skins.H("B0BEC5"));
                    break;
                case EdKind.Cricket:
                    Kit.Ico(mb, ET(0, 0.008f, 0, 0, 0.006f, 0.006f, 0.02f), 1, Skins.H("7CB342"), 0, 0.1f, 1);
                    for (int sg = -1; sg <= 1; sg += 2) Kit.Box(mb, Matrix4x4.TRS(new Vector3(sg * 0.007f, 0.01f, -0.01f), Quaternion.Euler(-35, sg * 10, 0), Vector3.one), new Vector3(0.002f, 0.002f, 0.025f), Skins.H("558B2F"));
                    break;
                case EdKind.Worm:
                    for (int i = 0; i < 6; i++) Kit.Ico(mb, ET(Mathf.Sin(i * 0.9f) * 0.006f, 0.005f, -0.03f + i * 0.012f, 0, 0.006f, 0.005f, 0.008f), 0, Skins.H("E8A0A0") * (0.9f + 0.02f * i), 0, 0.05f, i);
                    break;
                case EdKind.Mouse:
                {
                    Color fur = new[] { Skins.H("9E9E9E"), Skins.H("8D6E63"), Skins.H("EEEEEE") }[variant];
                    Kit.Ico(mb, ET(0, 0.018f, 0, 0, 0.022f, 0.018f, 0.035f), 1, fur, 0, 0.08f, 1);
                    Kit.Ico(mb, ET(0, 0.02f, 0.035f, 0, 0.013f, 0.012f, 0.016f), 1, fur, 0, 0.08f, 2);
                    for (int sg = -1; sg <= 1; sg += 2) Kit.Ico(mb, ET(sg * 0.01f, 0.034f, 0.03f, 0, 0.008f, 0.009f, 0.003f), 0, Skins.H("F8BBD0"), 0, 0, 3);
                    Kit.Box(mb, Matrix4x4.TRS(new Vector3(0, 0.01f, -0.06f), Quaternion.Euler(-10, 0, 0), Vector3.one), new Vector3(0.003f, 0.003f, 0.05f), Skins.H("F48FB1"));
                    break;
                }
                case EdKind.Bird:
                {
                    Color c = new[] { Skins.H("6D4C41"), Skins.H("1565C0"), Skins.H("F44336") }[variant];
                    Kit.Ico(mb, ET(0, 0.05f, 0, 0, 0.045f, 0.045f, 0.07f), 1, c, 0, 0.08f, 1);
                    Kit.Ico(mb, ET(0, 0.09f, 0.06f, 0, 0.035f, 0.035f, 0.035f), 1, c, 0, 0.08f, 2);
                    Kit.Cone(mb, Matrix4x4.TRS(new Vector3(0, 0.09f, 0.09f), Quaternion.Euler(90, 0, 0), Vector3.one), 4, 0.01f, 0f, 0.03f, Skins.H("FFB300"));
                    for (int sg = -1; sg <= 1; sg += 2) Kit.Ico(mb, ET(sg * 0.05f, 0.07f, -0.01f, 0, 0.04f, 0.01f, 0.06f), 0, c * 0.85f, 0, 0.05f, 3);
                    Kit.Box(mb, ET(0, 0.06f, -0.09f), new Vector3(0.04f, 0.008f, 0.06f), c * 0.8f);
                    break;
                }
                case EdKind.Rat:
                    Kit.Ico(mb, ET(0, 0.04f, 0, 0, 0.05f, 0.04f, 0.09f), 1, Skins.H("6D6D6D"), 0, 0.08f, 1);
                    Kit.Ico(mb, ET(0, 0.045f, 0.09f, 0, 0.03f, 0.028f, 0.04f), 1, Skins.H("6D6D6D"), 0, 0.08f, 2);
                    Kit.Box(mb, Matrix4x4.TRS(new Vector3(0, 0.02f, -0.15f), Quaternion.Euler(-8, 0, 0), Vector3.one), new Vector3(0.008f, 0.008f, 0.14f), Skins.H("D7A6A6"));
                    break;
                case EdKind.Rabbit:
                {
                    Color c = new[] { Skins.H("BCAAA4"), Skins.H("EEEEEE"), Skins.H("8D6E63") }[variant];
                    Kit.Ico(mb, ET(0, 0.1f, 0, 0, 0.09f, 0.09f, 0.13f), 1, c, 0, 0.08f, 1);
                    Kit.Ico(mb, ET(0, 0.17f, 0.1f, 0, 0.06f, 0.06f, 0.065f), 1, c, 0, 0.08f, 2);
                    for (int sg = -1; sg <= 1; sg += 2) Kit.Ico(mb, ET(sg * 0.025f, 0.28f, 0.08f, 0, 0.018f, 0.07f, 0.012f), 0, c, 0, 0.05f, 3);
                    Kit.Ico(mb, ET(0, 0.12f, -0.13f, 0, 0.03f, 0.03f, 0.03f), 0, Color.white, 0, 0, 4);
                    break;
                }
                case EdKind.Apartment:
                    Kit.Box(mb, ET(0, 2.6f, 0), new Vector3(4.2f, 5.2f, 3.2f), walls[variant] * 0.95f);
                    for (int f = 0; f < 5; f++) for (int sd = 0; sd < 2; sd++)
                        for (int wi = 0; wi < 4; wi++)
                            Kit.Box(mb, Matrix4x4.TRS(new Vector3(0, 0.7f + f * 0.95f, 0), Quaternion.Euler(0, sd * 180, 0), Vector3.one) * Matrix4x4.TRS(new Vector3(-1.5f + wi * 1f, 0, 1.61f), Quaternion.identity, Vector3.one), new Vector3(0.55f, 0.5f, 0.03f), Skins.H("90CAF9"));
                    Kit.Box(mb, ET(0, 5.3f, 0), new Vector3(4.4f, 0.2f, 3.4f), Skins.H("8D6E63"));
                    break;
            }
            if ((int)k >= (int)EdKind.Sheep) CosmosMesh(mb, k, variant);
            m = mb.Build(key);
            edMesh[key] = m;
            return m;
        }

        /// <summary>Flowers are built at real-world size; scale a finished builder by rebuilding through a matrix.</summary>
        static MB ScaleMB(MB src, float s)
        {
            var tmp = src.Build("tmp");
            var mb = new MB();
            var v = tmp.vertices; var c = tmp.colors; var t = tmp.triangles;
            for (int i = 0; i < t.Length; i += 3)
                mb.Tri(Matrix4x4.Scale(Vector3.one * s), v[t[i]], v[t[i + 1]], v[t[i + 2]], c.Length > 0 ? c[t[i]] : Color.white, Vector3.Cross(v[t[i + 1]] - v[t[i]], v[t[i + 2]] - v[t[i]]));
            Object.Destroy(tmp);
            return mb;
        }

        // ---------------- HUD / results ----------------
        void DrawDevourHud()
        {
            Label(R(0, 30, VW, 90), "SIZE " + SizeText(snake.size), new GUIStyle(sBig) { fontSize = F(62) });
            int secs = Mathf.Max(0, Mathf.CeilToInt(devLeft));
            if (devRelax) Label(R(0, 112, VW, 44), "RELAX", sMid, Skins.H("B9F6CA"));
            else Label(R(0, 112, VW, 44), secs / 60 + ":" + (secs % 60).ToString("00"), sMid, secs <= 30 ? Skins.H("FF8A65") : Color.white);
            Label(R(20, 158, VW - 40, 36), "Next: " + NextUnlock(snake.size), new GUIStyle(sSmall) { fontSize = F(22) }, Skins.H("FFF59D"));
            var list = new List<Snake>(soloSnakes);
            list.Sort((a, b) => b.size.CompareTo(a.size));
            var row = new GUIStyle(sSmall) { alignment = TextAnchor.MiddleLeft, fontSize = F(22), fontStyle = FontStyle.Bold, wordWrap = false, clipping = TextClipping.Clip };
            for (int i = 0; i < list.Count; i++)
            {
                var s = list[i];
                Label(R(24, 210 + i * 34, 330, 34), (i + 1) + ". " + s.displayName + "  " + SizeText(s.size), row, s == snake ? Skins.H("FFF59D") : Color.white);
            }
            if (GUI.Button(PauseRect(), "II", sBtn)) { Sfx.I.Play("ui", 0.5f); state = State.Paused; }
            DevourHudExtras(soloSnakes);
            if (!snake.alive && soloRespawn.TryGetValue(snake, out float at))
                Label(R(0, VH * 0.36f, VW, 80), "Back in " + Mathf.Max(1, Mathf.CeilToInt(at - clock)), sBig);
            var tag = new GUIStyle(sSmall) { fontSize = F(22), fontStyle = FontStyle.Bold, wordWrap = false };
            foreach (var s in soloSnakes)
            {
                if (s == null || s == snake || !s.alive) continue;
                Vector3 sp = cam.WorldToScreenPoint(s.pos + Vector3.up * (1.2f * s.size + 0.4f));
                if (sp.z <= 0) continue;
                bool danger = CanSwallow(s.size, snake.size), prey = CanSwallow(snake.size, s.size);
                Label(new Rect(sp.x - 150 * ui, Screen.height - sp.y - 20 * ui, 300 * ui, 40 * ui), (DevLeader() == s ? "#1 " : "") + s.displayName + " " + SizeText(s.size), tag,
                    danger ? Skins.H("FF8A80") : prey ? Skins.H("B9F6CA") : Color.white);
            }
        }

        /// <summary>Devour HUD bits shared by solo and online: zoom button and red arrows toward snakes that can eat you.</summary>
        void DevourHudExtras(List<Snake> all)
        {
            Rect zr = R(VW - 120, 140, 96, 70);
            if (GUI.Button(zr, ZoomNames[Save.DevZoom], new GUIStyle(sBtn) { fontSize = F(22) })) { Sfx.I.Play("ui", 0.5f); Save.DevZoom = (Save.DevZoom + 1) % ZoomSteps.Length; }
            DrawPowers();
            if (snake == null || !snake.alive) return;
            var arrow = new GUIStyle(sBig) { fontSize = F(54), alignment = TextAnchor.MiddleCenter };
            Vector2 c = new Vector2(Screen.width / 2f, Screen.height / 2f);
            float edgeX = Screen.width / 2f - 50 * ui, edgeY = Screen.height / 2f - 140 * ui;
            foreach (var o in all)
            {
                if (o == null || o == snake || !o.alive || !CanSwallow(o.size, snake.size)) continue;
                float d = (o.HeadXZ - snake.HeadXZ).magnitude;
                if (d > 30f * o.size + 10f * snake.size) continue;
                Vector3 sp = cam.WorldToScreenPoint(o.pos);
                bool onScreen = sp.z > 0 && sp.x > 0 && sp.x < Screen.width && sp.y > 0 && sp.y < Screen.height;
                if (onScreen) continue;
                // direction on screen (behind the camera: flip)
                Vector2 dir = new Vector2(sp.x - c.x, sp.y - c.y);
                if (sp.z < 0) dir = -dir;
                if (dir.sqrMagnitude < 1f) dir = Vector2.down;
                dir.Normalize();
                float k = Mathf.Min(edgeX / Mathf.Max(0.001f, Mathf.Abs(dir.x)), edgeY / Mathf.Max(0.001f, Mathf.Abs(dir.y)));
                Vector2 pos = c + dir * k;
                Vector2 gui = new Vector2(pos.x, Screen.height - pos.y);
                float ang = Mathf.Atan2(dir.x, dir.y) * Mathf.Rad2Deg;   // 0 = up
                var m = GUI.matrix;
                GUIUtility.RotateAroundPivot(ang, gui);
                float pulse = 0.6f + 0.4f * Mathf.Abs(Mathf.Sin(Time.time * 6f));
                Label(new Rect(gui.x - 40 * ui, gui.y - 40 * ui, 80 * ui, 80 * ui), "▲", arrow, new Color(1f, 0.32f, 0.3f, pulse));
                GUI.matrix = m;
            }
        }

        void DrawDevourOver()
        {
            float pw = Mathf.Min(620, VW - 60), px = (VW - pw) / 2, top = VH * 0.16f;
            int place = devRanking == null ? 1 : devRanking.FindIndex(k => k.Key.EndsWith("(you)")) + 1;
            Label(R(0, top - 120, VW, 100), devRanking != null && devRanking.Count == 1 ? "YOUR SIZE" : place == 1 ? "BIGGEST SNAKE!" : place == 2 ? "2ND BIGGEST" : place == 3 ? "3RD BIGGEST" : place + "TH BIGGEST", new GUIStyle(sBig) { fontSize = F(64) }, place == 1 ? Skins.H("FFE082") : Color.white);
            int n = devRanking == null ? 0 : devRanking.Count;
            Panel(R(px, top, pw, 60 + n * 90));
            var dark = new GUIStyle(sText) { alignment = TextAnchor.MiddleLeft, fontSize = F(32), fontStyle = FontStyle.Bold, wordWrap = false, clipping = TextClipping.Clip };
            var right = new GUIStyle(dark) { alignment = TextAnchor.MiddleRight };
            for (int i = 0; i < n; i++)
            {
                bool me = devRanking[i].Key.EndsWith("(you)");
                dark.normal.textColor = right.normal.textColor = me ? Skins.H("2E7D32") : Skins.H("33432E");
                GUI.Label(R(px + 30, top + 30 + i * 90, pw - 230, 80), (i + 1) + ". " + devRanking[i].Key, dark);
                GUI.Label(R(px + pw - 200, top + 30 + i * 90, 176, 80), SizeText(devRanking[i].Value / 100f), right);
            }
            float bw = 440, cx = VW / 2, by = top + 110 + n * 90;
            if (newBest) Label(R(0, by - 40, VW, 40), "New best size!", sSmall, Skins.H("FFE082"));
            Label(R(0, by - 4, VW, 40), "Best size " + SizeText(Save.Best(Mode.Devour) / 100f), sSmall);
            if (Btn(R(cx - bw / 2, by + 50, bw, 110), "PLAY AGAIN")) StartDevourSolo();
            if (Btn(R(cx - bw / 2, by + 186, bw, 100), "MENU")) StartAttract();
        }
    }
}
namespace Snake3D
{
    /// <summary>Devour online: each phone moves its own snake and decides what it eats; eaten ids are shared so every phone removes them.
    /// Critters are generated identically on every phone from the seed, so nothing needs to be sent to refill them.</summary>
    public partial class GameManager
    {
        void DevourOnlineStep(float dt, bool playing)
        {
            if (playing) devT += dt;
            bounceCd -= dt;
            devAll = allSnakes;
            if (playing) { RegrowTick(); DevPowersTick(dt); }
            StreamCritters(allSnakes);
            MoveEdibles();
            if (playing) MagnetTick(snake, dt, true);
            foreach (var pid in new List<string>(order))
            {
                if (!members.TryGetValue(pid, out var m)) continue;
                var s = m.snake;
                if (s == null) continue;
                if (!m.Local(this)) { if (s.alive && playing) s.StepRemote(dt); continue; }
                if (!s.alive) { if (m.respawnAt > 0 && clock >= m.respawnAt) Respawn(m); continue; }
                if (!playing) continue;
                if (m.p == myPid) { if (!onlineMenuOpen) ReadControls(dt); else s.steer = 0f; }
                else DevBotSteer(s, allSnakes);
                s.speed = DevSpeed(s.size); s.turnMul = DevTurn(s.size);
                s.Step(dt);
                if (BitOwnTail(s)) DevSelfBite(s); // size and body length reach the other phones in the normal state updates
                var e = DevourContacts(s);
                if (e != null)
                {
                    int id = e.id;
                    DevEat(s, e);
                    if (isHost) Send(new NetMsg { k = "edx", fd = new[] { id }, p = m.p });
                    else Send(new NetMsg { k = "ed", i = id, p = m.p });
                }
                var v = DevourSnakeContact(s, allSnakes);
                if (v != null) OnlineGulp(s, v);
                int sz = Mathf.RoundToInt(s.size * 100f);
                if (m.p == myPid) { score = sz; Run.maxDevSize = Mathf.Max(Run.maxDevSize, s.size); } else m.score = sz;
            }
            if (playing) CheckZoneNote();
        }

        void OnlineGulp(Snake eater, Snake victim)
        {
            bool bounty = LeaderBounty(eater, victim);
            GrowBy(eater, victim.size);
            Send(new NetMsg { k = "gulp", p = victim.id, by = eater.id });
            OnGulp(victim.id, eater.id);
            if (eater == snake)
            {
                AddPopup(victim.pos, bounty ? "LEADER BOUNTY!" : "SWALLOWED " + victim.displayName.ToUpper() + "!", Skins.H("FFAB40"), 1.3f);
                Sfx.I.Play("gold", 0.7f, 0.8f);
                Stats.Add(Stats.SnakesEaten);
            }
        }

        /// <summary>Everyone: a snake was swallowed. Its own phone (or the host, for computer snakes) respawns it small.</summary>
        void OnGulp(string victim, string by)
        {
            if (!members.TryGetValue(victim, out var v) || v.snake == null) return;
            if (v.snake.alive) KillSnake(v.snake);
            if (v.Local(this) && v.respawnAt <= 0f)
            {
                v.respawnAt = clock + RespawnDelay;
                if (victim == myPid)
                {
                    string who = members.TryGetValue(by ?? "", out var k) ? k.n : "a bigger snake";
                    Note(by == victim ? "You bit your own tail! Back in 3" : "You were swallowed by " + who + "! Back in 3", 3f);
                    Sfx.I.Play("die", 0.7f);
                    Haptics.Buzz();
                    shakeT = 0.4f;
                }
            }
        }
    }
}
