using System.Collections.Generic;
using UnityEngine;

namespace Snake3D
{
    public enum EdKind { Ant, Ladybug, Beetle, Flower, Mushroom, Frog, Cat, Dog, Human, Bench, Bike, Mailbox, Lamp, Tree, Car, Bus, House, Shop, Tower, Skyscraper }

    public class EdDef
    {
        public EdKind k; public string name; public float s, rad; public int zone, count, move; public float speed, len;
        public EdDef(EdKind k, string n, float s, float rad, int zone, int count, int move = 0, float speed = 0, float len = 0)
        { this.k = k; name = n; this.s = s; this.rad = rad; this.zone = zone; this.count = count; this.move = move; this.speed = speed; this.len = len; }
    }

    public class Edible
    {
        public int id; public EdDef d; public Transform t;
        public Vector2 basePos, p, face; public float dirA, phase, ringR; public int ringSign = 1;
    }

    /// <summary>
    /// Devour: a big garden → town → city world. Eat anything smaller than you to grow (ants, people, cars,
    /// houses, skyscrapers); bounce off what's still too big. A bigger snake swallows a smaller one whole.
    /// 3 minutes, biggest snake wins. Solo has 3 computer snakes; online uses the room's snakes.
    /// </summary>
    public partial class GameManager
    {
        const float DevR = 60f, DevTime = 180f, EatRatio = 0.95f, StartSize = 1f;

        static readonly EdDef[] EdDefs =
        {
            new EdDef(EdKind.Ant, "Ant", 0.25f, 0.15f, 0, 60, 1, 0.5f, 3f),
            new EdDef(EdKind.Ladybug, "Ladybug", 0.3f, 0.16f, 0, 24, 1, 0.3f, 2f),
            new EdDef(EdKind.Beetle, "Beetle", 0.4f, 0.2f, 0, 18, 1, 0.4f, 3f),
            new EdDef(EdKind.Flower, "Flower", 0.35f, 0.15f, 0, 30),
            new EdDef(EdKind.Mushroom, "Mushroom", 0.5f, 0.25f, 0, 14),
            new EdDef(EdKind.Frog, "Frog", 0.7f, 0.3f, 0, 10, 1, 1f, 3f),
            new EdDef(EdKind.Cat, "Cat", 0.9f, 0.35f, 1, 10, 1, 1.3f, 6f),
            new EdDef(EdKind.Dog, "Dog", 1.1f, 0.45f, 1, 10, 1, 1.5f, 7f),
            new EdDef(EdKind.Human, "Person", 1.4f, 0.35f, 1, 36, 1, 1f, 8f),
            new EdDef(EdKind.Bench, "Bench", 1.6f, 0.7f, 1, 10),
            new EdDef(EdKind.Bike, "Bike", 1.5f, 0.6f, 1, 8),
            new EdDef(EdKind.Mailbox, "Mailbox", 1.3f, 0.35f, 1, 10),
            new EdDef(EdKind.Lamp, "Street lamp", 1.2f, 0.25f, 1, 12),
            new EdDef(EdKind.Tree, "Tree", 2.4f, 0.8f, 1, 16),
            new EdDef(EdKind.Car, "Car", 2.8f, 1.2f, 1, 12, 2, 5f, 31f),
            new EdDef(EdKind.Bus, "Bus", 4f, 1.6f, 2, 6, 2, 4f, 50f),
            new EdDef(EdKind.House, "House", 4.5f, 2f, 2, 14),
            new EdDef(EdKind.Shop, "Shop", 5f, 2.2f, 2, 8),
            new EdDef(EdKind.Tower, "Tower", 7f, 2f, 2, 6),
            new EdDef(EdKind.Skyscraper, "Skyscraper", 9f, 2.4f, 2, 4),
        };

        readonly List<Edible> edibles = new List<Edible>();
        readonly Dictionary<int, Edible> edById = new Dictionary<int, Edible>();
        Transform devRoot;
        float devT, devLeft;
        bool devActive;
        int devNextId;
        float devRefillT;
        readonly List<Snake> soloSnakes = new List<Snake>();
        readonly Dictionary<Snake, float> soloRespawn = new Dictionary<Snake, float>();
        readonly List<Snake> devPopping = new List<Snake>();
        readonly Dictionary<Snake, float> segAcc = new Dictionary<Snake, float>();
        List<KeyValuePair<string, int>> devRanking;
        string lastZone;
        static readonly Dictionary<string, Mesh> edMesh = new Dictionary<string, Mesh>();

        bool IsDevour => (mode == Mode.Devour) || (mode == Mode.Online && roomMode == 4);

        // ---------------- world ----------------
        void LoadDevour(int seed)
        {
            ClearDevour();
            World.R = DevR;
            world.NewLayout(seed, Maps.DevourMap);
            SetWeather(Wx.None);
            StoreBaseLight(world.biome);
            devActive = true;
            devT = 0f;
            devNextId = 1;
            devRoot = new GameObject("Devour").transform;
            devRoot.SetParent(transform, false);
            BuildZones();
            var rng = new System.Random(seed);
            foreach (var d in EdDefs)
                for (int i = 0; i < d.count; i++) PlaceEdible(d, rng, devNextId++);
        }

        void ClearDevour()
        {
            devActive = false;
            foreach (var e in edibles) if (e.t) Destroy(e.t.gameObject);
            edibles.Clear(); edById.Clear();
            if (devRoot != null) Destroy(devRoot.gameObject);
            devRoot = null;
            foreach (var s in soloSnakes) if (s != null && s != snake) Destroy(s.gameObject);
            soloSnakes.Clear(); soloRespawn.Clear(); devPopping.Clear(); segAcc.Clear();
            World.R = 30f;
        }

        static float R01(System.Random r) => (float)r.NextDouble();

        void PlaceEdible(EdDef d, System.Random rng, int id)
        {
            float r0 = d.zone == 0 ? 3f : d.zone == 1 ? 22f : 43f, r1 = d.zone == 0 ? 19f : d.zone == 1 ? 39f : 57f;
            Vector2 p = Vector2.zero; float ang = 0f;
            for (int tries = 0; tries < 40; tries++)
            {
                ang = R01(rng) * Mathf.PI * 2f;
                float rr = Mathf.Sqrt(Mathf.Lerp(r0 * r0, r1 * r1, R01(rng)));
                if (d.move == 2) rr = d.len;
                else if ((rr > 28.5f && rr < 33.5f) || (rr > 47f && rr < 53f)) continue; // keep roads clear
                p = new Vector2(Mathf.Cos(ang), Mathf.Sin(ang)) * rr;
                bool ok = true;
                if (d.move == 0)
                    foreach (var o in edibles)
                        if (o.d.move == 0 && (o.basePos - p).magnitude < o.d.rad + d.rad + 0.6f) { ok = false; break; }
                if (ok) break;
            }
            SpawnEdible(d, id, p, R01(rng) * 6.28f, R01(rng) * 10f, ang, rng.Next(2) == 0 ? 1 : -1, rng.Next(3));
        }

        Edible SpawnEdible(EdDef d, int id, Vector2 p, float dirA, float phase, float ringA, int ringSign, int variant)
        {
            var go = world.MakeObj(d.name, EdMeshFor(d.k, variant), devRoot, d.s >= 2f);
            var e = new Edible { id = id, d = d, t = go.transform, basePos = p, p = p, dirA = dirA, phase = phase, ringR = d.len, ringSign = ringSign };
            if (d.move == 2) e.phase = ringA;
            go.transform.position = new Vector3(p.x, 0, p.y);
            go.transform.rotation = Quaternion.Euler(0, dirA * Mathf.Rad2Deg, 0);
            if (d.k == EdKind.Lamp) world.Tint(go.GetComponent<Renderer>(), Color.white, 0.15f);
            edibles.Add(e); edById[id] = e;
            return e;
        }

        void RemoveEdible(Edible e, bool burst)
        {
            if (e == null) return;
            if (burst) world.Burst(new Vector3(e.p.x, 0.5f, e.p.y), Skins.H("FFF3E0"), Mathf.Clamp(Mathf.RoundToInt(e.d.s * 6), 4, 30), 2f + e.d.s * 0.5f, 0.1f + e.d.s * 0.04f);
            edibles.Remove(e); edById.Remove(e.id);
            if (e.t) Destroy(e.t.gameObject);
        }

        /// <summary>Moving things (ants, people, cars…) follow paths driven by the shared match clock, so they line up on every phone.</summary>
        void MoveEdibles()
        {
            foreach (var e in edibles)
            {
                var d = e.d;
                if (d.move == 0) continue;
                Vector2 p, face;
                if (d.move == 1)
                {
                    float x = e.phase + d.speed * devT, len = d.len;
                    float off = Mathf.PingPong(x, len) - len / 2f;
                    bool fwd = (Mathf.FloorToInt(x / len) % 2) == 0;
                    Vector2 dir = new Vector2(Mathf.Cos(e.dirA), Mathf.Sin(e.dirA));
                    p = e.basePos + dir * off;
                    face = fwd ? dir : -dir;
                    if (p.magnitude > DevR - 2f) p = p.normalized * (DevR - 2f);
                }
                else
                {
                    float a = e.phase + e.ringSign * d.speed * devT / e.ringR;
                    p = new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * e.ringR;
                    face = new Vector2(-Mathf.Sin(a), Mathf.Cos(a)) * e.ringSign;
                }
                e.p = p; e.face = face;
                float hop = d.k == EdKind.Frog ? Mathf.Abs(Mathf.Sin(devT * 4f + e.phase)) * 0.3f : 0f;
                e.t.position = new Vector3(p.x, hop, p.y);
                e.t.rotation = Quaternion.LookRotation(new Vector3(face.x, 0, face.y));
            }
        }

        // ---------------- growth / eating ----------------
        void GrowBy(Snake s, float eaten)
        {
            s.size = Mathf.Sqrt(s.size * s.size + 0.25f * eaten * eaten);
            float acc = (segAcc.TryGetValue(s, out var a) ? a : 0f) + Mathf.Clamp01(eaten / s.size) * 1.2f;
            int add = Mathf.FloorToInt(acc);
            segAcc[s] = acc - add;
            if (add > 0 && s.Length < 45) s.Grow(Mathf.Min(add, 45 - s.Length));
            s.Bite();
        }

        static float HeadR(Snake s) => 0.38f * s.size;

        /// <summary>Head against world objects: eat what's small enough, bounce off the rest. Returns what was eaten (or null).</summary>
        Edible DevourContacts(Snake s)
        {
            Vector2 h = s.HeadXZ;
            float hr = HeadR(s);
            for (int i = edibles.Count - 1; i >= 0; i--)
            {
                var e = edibles[i];
                float reach = e.d.rad + hr;
                Vector2 dv = h - e.p;
                if (dv.sqrMagnitude > reach * reach) continue;
                if (e.d.s <= s.size * EatRatio) return e;
                // too big: bounce away
                Vector2 n = dv.sqrMagnitude > 1e-4f ? dv.normalized : -new Vector2(Mathf.Sin(s.heading), Mathf.Cos(s.heading));
                s.DeflectFrom(n);
                s.pos = new Vector3(e.p.x + n.x * (reach + 0.05f), 0, e.p.y + n.y * (reach + 0.05f));
                if (s == snake && bounceCd <= 0f) { bounceCd = 0.6f; Sfx.I.Play("tick", 0.4f, 0.6f); Note("Too big to eat yet: " + e.d.name + " needs size " + (e.d.s / EatRatio).ToString("0.0"), 1.6f); }
            }
            return null;
        }

        float bounceCd;

        /// <summary>Snake vs snake: a much bigger head swallows the other snake; otherwise bounce.</summary>
        Snake DevourSnakeContact(Snake s, List<Snake> all)
        {
            if (s.protect > 0f) return null;
            Vector2 h = s.HeadXZ;
            foreach (var o in all)
            {
                if (o == null || o == s || !o.alive || o.protect > 0f) continue;
                float hh = HeadR(s) + HeadR(o);
                bool touch = (o.HeadXZ - h).sqrMagnitude < hh * hh || o.NearBody(h, HeadR(s) + 0.36f * o.size, 0);
                if (!touch) continue;
                if (s.size > o.size * 1.12f) return o;
                s.DeflectFrom(-new Vector2(Mathf.Sin(s.heading), Mathf.Cos(s.heading)));
                s.protect = 0.35f;
                if (s == snake && bounceCd <= 0f) { bounceCd = 0.6f; Note(o.displayName + " is too big to swallow!", 1.4f); }
                return null;
            }
            return null;
        }

        string NextUnlock(float size)
        {
            foreach (var d in EdDefs)
                if (d.s > size * EatRatio) return (d.k == EdKind.Human ? "People" : d.name.EndsWith("s") ? d.name + "es" : d.name + "s") + " at size " + (d.s / EatRatio).ToString("0.0");
            return "you can eat everything!";
        }

        // ---------------- computer snakes ----------------
        void DevBotSteer(Snake s, List<Snake> all)
        {
            Vector2 h = s.HeadXZ;
            float best = 0f; Vector2 target = h + new Vector2(Mathf.Sin(s.heading), Mathf.Cos(s.heading)) * 5f;
            foreach (var e in edibles)
            {
                if (e.d.s > s.size * EatRatio) continue;
                float d = (e.p - h).magnitude + 0.5f;
                float v = e.d.s * e.d.s / d;
                if (v > best) { best = v; target = e.p; }
            }
            foreach (var o in all)
            {
                if (o == null || o == s || !o.alive) continue;
                float d = (o.HeadXZ - h).magnitude;
                if (o.size > s.size * 1.12f && d < 7f * o.size) { target = h + (h - o.HeadXZ).normalized * 10f; break; }           // flee
                if (s.size > o.size * 1.25f && d < 12f && o.size * o.size * 2f / d > best) { best = o.size * o.size * 2f / d; target = o.HeadXZ; } // hunt
            }
            Vector2 to = target - h;
            float desired = Mathf.Atan2(to.x, to.y);
            float diff = Mathf.DeltaAngle(s.heading * Mathf.Rad2Deg, desired * Mathf.Rad2Deg) * Mathf.Deg2Rad;
            s.steer = Mathf.Lerp(s.steer, Mathf.Clamp(diff * 2f, -1f, 1f), 0.25f);
        }

        // ---------------- solo ----------------
        void StartDevourSolo()
        {
            mode = Mode.Devour;
            dailyRun = false;
            int seed = Random.Range(1, 1 << 20);
            LoadDevour(seed);
            if (snake != null) Destroy(snake.gameObject);
            snake = MakeDevSnake("me", Save.PlayerName, Skins.Current, Mathf.Clamp(Save.Skin, 0, Skins.All.Length - 1), new Vector2(0, -6), 0f, true);
            snake.Dress(Cosmetic.Equipped(CosKind.Hat), Cosmetic.Equipped(CosKind.Glasses), Cosmetic.Equipped(CosKind.Trail));
            for (int i = 0; i < 3; i++)
            {
                float a = i * 2.09f + 0.6f;
                var b = MakeDevSnake("bot" + i, BotNames[Random.Range(0, BotNames.Length)], Skins.All[Random.Range(1, Skins.All.Length)], 0, new Vector2(Mathf.Sin(a), Mathf.Cos(a)) * 12f, a + Mathf.PI * 0.5f, false);
                b.isBot = true;
                if (Random.value < 0.6f) b.Dress(Random.Range(1, 13), Random.value < 0.4f ? Random.Range(1, 8) : 0, 0);
            }
            score = 0; apples = 0; combo = 1; playTime = 0f; newBest = false; unlockMsg = null;
            Run.Reset(false);
            devLeft = DevTime;
            devRefillT = 2f;
            camYaw = 0f; camLook = snake.pos;
            popups.Clear();
            readyT = 1.8f; lastCount = 4;
            touching = false; touchSteer = 0f;
            state = State.Ready;
        }

        Snake MakeDevSnake(string id, string name, Skin skin, int skinIndex, Vector2 p, float heading, bool mine)
        {
            var s = new GameObject("Snake " + name).AddComponent<Snake>();
            s.transform.SetParent(transform, false);
            s.size = StartSize;
            s.Build(world, skin, new Vector3(p.x, 0, p.y), heading, 10);
            s.id = id; s.displayName = name; s.skinIndex = skinIndex;
            s.ghost = true;      // no self-crash, walls bounce
            s.speed = 5f;
            s.protect = 2f;
            soloSnakes.Add(s);
            return s;
        }

        void DevourSoloTick(float dt)
        {
            devT += dt; devLeft -= dt; playTime += dt;
            bounceCd -= dt;
            MoveEdibles();
            foreach (var s in new List<Snake>(soloSnakes))
            {
                if (s == null) continue;
                if (!s.alive)
                {
                    if (soloRespawn.TryGetValue(s, out float at) && clock >= at) DevRespawn(s);
                    continue;
                }
                if (s == snake) ReadControls(dt); else DevBotSteer(s, soloSnakes);
                s.speed = 5f + Mathf.Min(s.size, 8f) * 0.55f;
                s.Step(dt);
                var e = DevourContacts(s);
                if (e != null) DevEat(s, e, true);
                var victim = DevourSnakeContact(s, soloSnakes);
                if (victim != null) DevGulp(s, victim);
            }
            for (int i = devPopping.Count - 1; i >= 0; i--)
                if (!devPopping[i].PopStep(dt, clock, out _)) { devPopping[i].SetVisible(false); devPopping.RemoveAt(i); }
            // little critters come back so small snakes always have food
            devRefillT -= dt;
            if (devRefillT <= 0f)
            {
                devRefillT = 1.5f;
                int small = 0;
                foreach (var e in edibles) if (e.d.zone == 0) small++;
                if (small < 120) PlaceEdible(EdDefs[Random.Range(0, 6)], new System.Random(Random.Range(0, 1 << 20)), devNextId++);
            }
            score = Mathf.RoundToInt(snake.size * 100f);
            Run.score = score;
            CheckZoneNote();
            if (devLeft <= 0f) EndDevourSolo();
        }

        void DevEat(Snake s, Edible e, bool local)
        {
            GrowBy(s, e.d.s);
            RemoveEdible(e, true);
            if (s != snake) return;
            Sfx.I.Play(e.d.s >= 4f ? "gold" : "eat", 0.6f, Mathf.Lerp(1.3f, 0.7f, Mathf.Clamp01(e.d.s / 9f)));
            if (e.d.s >= 2.4f) { AddPopup(new Vector3(e.p.x, e.d.s * 0.5f, e.p.y), e.d.name.ToUpper() + "!", Skins.H("FFD54F"), 1.1f + e.d.s * 0.05f); shakeT = Mathf.Min(0.5f, e.d.s * 0.05f); }
            Stats.Add(Stats.DevourEats);
            if (e.d.k == EdKind.Skyscraper) Stats.Add(Stats.Skyscrapers);
            if (e.d.k == EdKind.Human) Stats.Add(Stats.People);
            Run.maxDevSize = Mathf.Max(Run.maxDevSize, s.size);
        }

        void DevGulp(Snake eater, Snake victim)
        {
            GrowBy(eater, victim.size);
            victim.alive = false;
            victim.ResetPop();
            devPopping.Add(victim);
            soloRespawn[victim] = clock + RespawnDelay;
            world.Burst(victim.pos + Vector3.up * 0.5f * victim.size, Color.white, 16, 4f, 0.15f);
            if (eater == snake)
            {
                AddPopup(victim.pos, "SWALLOWED " + victim.displayName.ToUpper() + "!", Skins.H("FFAB40"), 1.3f);
                Sfx.I.Play("gold", 0.7f, 0.8f);
                Stats.Add(Stats.SnakesEaten);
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
            devPopping.Remove(s);
            float a = Random.Range(0f, Mathf.PI * 2f);
            Vector2 p = new Vector2(Mathf.Sin(a), Mathf.Cos(a)) * Random.Range(6f, 16f);
            var skin = s == snake ? Skins.Current : Skins.All[Mathf.Max(1, s.skinIndex)];
            var n = MakeDevSnake(s.id, s.displayName, s == snake ? skin : Skins.All[Random.Range(1, Skins.All.Length)], s.skinIndex, p, a + Mathf.PI, s == snake);
            n.isBot = s.isBot;
            n.Dress(s.hat, s.glasses, s.trail);
            if (s == snake) { snake = n; camYaw = n.heading * Mathf.Rad2Deg; }
            Destroy(s.gameObject);
        }

        void EndDevourSolo()
        {
            devRanking = new List<KeyValuePair<string, int>>();
            foreach (var s in soloSnakes) if (s != null) devRanking.Add(new KeyValuePair<string, int>(s == snake ? s.displayName + " (you)" : s.displayName, Mathf.RoundToInt(s.size * 100f)));
            devRanking.Sort((a, b) => b.Value.CompareTo(a.Value));
            newBest = Save.SubmitScore(Mode.Devour, score);
            Save.Games = Save.Games + 1;
            AddPoints(score / 2);
            bool won = devRanking.Count > 0 && devRanking[0].Key.EndsWith("(you)");
            if (won) Stats.Add(Stats.DevourWins);
            Ach.Evaluate();
            Sfx.I.Play(won ? "best" : "tick", 0.7f);
            deathPoint = snake.pos;
            state = State.Over;
        }

        void CheckZoneNote()
        {
            float r = snake.HeadXZ.magnitude;
            string z = r < 20.5f ? "THE GARDEN" : r < 41f ? "THE TOWN" : "THE CITY";
            if (z != lastZone) { if (lastZone != null && state == State.Playing) Note(z, 1.5f); lastZone = z; }
        }

        // ---------------- ground ----------------
        void BuildZones()
        {
            var mb = new MB();
            Ring(mb, 20.5f, 41f, 0.02f, Skins.H("9CC97A"), 0.05f);
            Ring(mb, 41f, 58.6f, 0.025f, Skins.H("7C8086"), 0.03f);
            Ring(mb, 28.5f, 33.5f, 0.035f, Skins.H("55595E"), 0.02f);
            Ring(mb, 47f, 53f, 0.035f, Skins.H("55595E"), 0.02f);
            Ring(mb, 20f, 20.8f, 0.03f, Skins.H("C9C9C0"), 0f);
            Ring(mb, 40.6f, 41.4f, 0.03f, Skins.H("C9C9C0"), 0f);
            Dashes(mb, 31f, 0.045f); Dashes(mb, 50f, 0.045f);
            var go = world.MakeObj("Zones", mb.Build("zones"), devRoot, false);
            _ = go;
        }

        static void Ring(MB mb, float r0, float r1, float y, Color c, float var)
        {
            int n = 140;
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

        static void Dashes(MB mb, float r, float y)
        {
            int n = Mathf.RoundToInt(r * 1.2f);
            for (int i = 0; i < n; i++)
            {
                float a = i * Mathf.PI * 2 / n;
                Kit.Box(mb, Matrix4x4.TRS(new Vector3(Mathf.Cos(a) * r, y, Mathf.Sin(a) * r), Quaternion.Euler(0, -a * Mathf.Rad2Deg, 0), Vector3.one), new Vector3(0.18f, 0.02f, 1.2f), Color.white);
            }
        }

        // ---------------- meshes ----------------
        static Matrix4x4 ET(float x, float y, float z, float ry = 0, float sx = 1, float sy = 1, float sz = 1) => Matrix4x4.TRS(new Vector3(x, y, z), Quaternion.Euler(0, ry, 0), new Vector3(sx, sy, sz));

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
            }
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
            Label(R(0, 30, VW, 90), "SIZE " + snake.size.ToString("0.0"), sBig);
            int secs = Mathf.Max(0, Mathf.CeilToInt(devLeft));
            Label(R(0, 112, VW, 44), secs / 60 + ":" + (secs % 60).ToString("00"), sMid, secs <= 15 ? Skins.H("FF8A65") : Color.white);
            Label(R(20, 158, VW - 40, 36), "Next: " + NextUnlock(snake.size), new GUIStyle(sSmall) { fontSize = F(22) }, Skins.H("FFF59D"));
            var list = new List<Snake>(soloSnakes);
            list.Sort((a, b) => b.size.CompareTo(a.size));
            var row = new GUIStyle(sSmall) { alignment = TextAnchor.MiddleLeft, fontSize = F(22), fontStyle = FontStyle.Bold, wordWrap = false, clipping = TextClipping.Clip };
            for (int i = 0; i < list.Count; i++)
            {
                var s = list[i];
                Label(R(24, 210 + i * 34, 300, 34), (i + 1) + ". " + s.displayName + "  " + s.size.ToString("0.0"), row, s == snake ? Skins.H("FFF59D") : Color.white);
            }
            if (GUI.Button(PauseRect(), "II", sBtn)) { Sfx.I.Play("ui", 0.5f); state = State.Paused; }
            if (!snake.alive && soloRespawn.TryGetValue(snake, out float at))
                Label(R(0, VH * 0.36f, VW, 80), "Back in " + Mathf.Max(1, Mathf.CeilToInt(at - clock)), sBig);
            var tag = new GUIStyle(sSmall) { fontSize = F(22), fontStyle = FontStyle.Bold, wordWrap = false };
            foreach (var s in soloSnakes)
            {
                if (s == null || s == snake || !s.alive) continue;
                Vector3 sp = cam.WorldToScreenPoint(s.pos + Vector3.up * (1.2f * s.size + 0.4f));
                if (sp.z <= 0) continue;
                bool danger = s.size > snake.size * 1.12f, prey = snake.size > s.size * 1.12f;
                Label(new Rect(sp.x - 150 * ui, Screen.height - sp.y - 20 * ui, 300 * ui, 40 * ui), s.displayName + " " + s.size.ToString("0.0"), tag,
                    danger ? Skins.H("FF8A80") : prey ? Skins.H("B9F6CA") : Color.white);
            }
        }

        void DrawDevourOver()
        {
            float pw = Mathf.Min(620, VW - 60), px = (VW - pw) / 2, top = VH * 0.16f;
            int place = devRanking == null ? 1 : devRanking.FindIndex(k => k.Key.EndsWith("(you)")) + 1;
            Label(R(0, top - 120, VW, 100), place == 1 ? "BIGGEST SNAKE!" : place == 2 ? "2ND BIGGEST" : place == 3 ? "3RD BIGGEST" : place + "TH BIGGEST", new GUIStyle(sBig) { fontSize = F(64) }, place == 1 ? Skins.H("FFE082") : Color.white);
            int n = devRanking == null ? 0 : devRanking.Count;
            Panel(R(px, top, pw, 60 + n * 90));
            var dark = new GUIStyle(sText) { alignment = TextAnchor.MiddleLeft, fontSize = F(32), fontStyle = FontStyle.Bold, wordWrap = false, clipping = TextClipping.Clip };
            var right = new GUIStyle(dark) { alignment = TextAnchor.MiddleRight };
            for (int i = 0; i < n; i++)
            {
                bool me = devRanking[i].Key.EndsWith("(you)");
                dark.normal.textColor = right.normal.textColor = me ? Skins.H("2E7D32") : Skins.H("33432E");
                GUI.Label(R(px + 30, top + 30 + i * 90, pw - 230, 80), (i + 1) + ". " + devRanking[i].Key, dark);
                GUI.Label(R(px + pw - 200, top + 30 + i * 90, 176, 80), "size " + (devRanking[i].Value / 100f).ToString("0.0"), right);
            }
            float bw = 440, cx = VW / 2, by = top + 110 + n * 90;
            if (newBest) Label(R(0, by - 40, VW, 40), "New best size!", sSmall, Skins.H("FFE082"));
            Label(R(0, by - 4, VW, 40), "Best size " + (Save.Best(Mode.Devour) / 100f).ToString("0.0"), sSmall);
            if (Btn(R(cx - bw / 2, by + 50, bw, 110), "PLAY AGAIN")) StartDevourSolo();
            if (Btn(R(cx - bw / 2, by + 186, bw, 100), "MENU")) StartAttract();
        }
    }
}

namespace Snake3D
{
    /// <summary>Devour online: the host owns world changes (removals, refills); each phone moves its own snake and decides what it eats.</summary>
    public partial class GameManager
    {
        int devHostId = 100000;

        void DevourOnlineStep(float dt, bool playing)
        {
            if (playing) devT += dt;
            bounceCd -= dt;
            MoveEdibles();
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
                s.speed = 5f + Mathf.Min(s.size, 8f) * 0.55f;
                s.Step(dt);
                var e = DevourContacts(s);
                if (e != null)
                {
                    int id = e.id;
                    DevEat(s, e, true);
                    if (isHost) Send(new NetMsg { k = "edx", fd = new[] { id }, p = m.p });
                    else Send(new NetMsg { k = "ed", i = id, p = m.p });
                }
                var v = DevourSnakeContact(s, allSnakes);
                if (v != null) OnlineGulp(s, v);
                int sz = Mathf.RoundToInt(s.size * 100f);
                if (m.p == myPid) { score = sz; Run.maxDevSize = Mathf.Max(Run.maxDevSize, s.size); } else m.score = sz;
            }
            if (playing) CheckZoneNote();
            // host keeps the garden stocked with critters
            if (isHost && playing)
            {
                devRefillT -= dt;
                if (devRefillT <= 0f)
                {
                    devRefillT = 1.5f;
                    int small = 0;
                    foreach (var e in edibles) if (e.d.zone == 0) small++;
                    if (small < 120)
                    {
                        int di = Random.Range(0, 6);
                        float a = Random.Range(0f, 6.28f), rr = Random.Range(3f, 19f);
                        Vector2 p = new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * rr;
                        int id = devHostId++;
                        SpawnEdible(EdDefs[di], id, p, p.x * 7f, p.y * 3f, 0f, 1, id % 3);
                        Send(new NetMsg { k = "eda", fa = new[] { new NetFood { i = id, t = di, x = p.x, z = p.y } } });
                    }
                }
            }
        }

        void OnlineGulp(Snake eater, Snake victim)
        {
            GrowBy(eater, victim.size);
            Send(new NetMsg { k = "gulp", p = victim.id, by = eater.id });
            OnGulp(victim.id, eater.id);
            if (eater == snake)
            {
                AddPopup(victim.pos, "SWALLOWED " + victim.displayName.ToUpper() + "!", Skins.H("FFAB40"), 1.3f);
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
                    Note("You were swallowed by " + who + "! Back in 3", 3f);
                    Sfx.I.Play("die", 0.7f);
                    Haptics.Buzz();
                    shakeT = 0.4f;
                }
            }
        }
    }
}
