using System;
using System.Collections.Generic;
using UnityEngine;

namespace Snake3D
{
    /// <summary>
    /// Devour beyond the city: one endless world that keeps zooming out as you grow.
    /// Countryside (farms, trains) → the big world (factories, stadiums, bridges, airports, mountains, a sea with ships
    /// and oil rigs) with planes, balloons, blimps, clouds and storms overhead → space (satellites, stations, asteroids,
    /// comets, moons, planets, suns and black holes). Everything is modelled at its in-game size in metres (design = s).
    /// </summary>
    public partial class GameManager
    {
        const float CityEnd = 850f, CountryRoad = 1600f, Rail = 2400f, CountryEnd = 3000f, SeaStart = 5200f, SeaEnd = 6800f, BigEnd = 9000f;

        static EdDef D(EdKind k, string n, float s, float radF, int zone, int count, int move = 0, float speed = 0, float len = 0, float alt = 0, float glow = 0, float spin = 0)
            => new EdDef(k, n, s, radF, s, zone, count, 0, move, speed, len) { alt = alt, glow = glow, spin = spin };

        static readonly EdDef[] CosmosDefs =
        {
            // countryside (zone 3)
            D(EdKind.Sheep, "Sheep", 1.2f, 0.4f, 3, 600, 1, 0.5f, 10f),
            D(EdKind.Cow, "Cow", 2.5f, 0.4f, 3, 700, 1, 0.4f, 12f),
            D(EdKind.Horse, "Horse", 2.6f, 0.35f, 3, 300, 1, 1.6f, 25f),
            D(EdKind.Tractor, "Tractor", 5f, 0.35f, 3, 250, 1, 2.5f, 40f),
            D(EdKind.Truck, "Truck", 10f, 0.25f, 3, 120, 2, 20f, CountryRoad),
            D(EdKind.Barn, "Barn", 18f, 0.4f, 3, 220),
            D(EdKind.Silo, "Silo", 25f, 0.14f, 3, 180),
            D(EdKind.Windmill, "Windmill", 45f, 0.08f, 3, 120),
            D(EdKind.Train, "Train", 90f, 0.1f, 3, 12, 2, 32f, Rail),
            // the big world (zone 4) and the sea (zone 7)
            D(EdKind.Factory, "Factory", 110f, 0.35f, 4, 160),
            D(EdKind.Ship, "Ship", 160f, 0.1f, 7, 60, 1, 6f, 600f),
            D(EdKind.OilRig, "Oil rig", 230f, 0.25f, 7, 40),
            D(EdKind.Stadium, "Stadium", 300f, 0.45f, 4, 50),
            D(EdKind.Bridge, "Bridge", 400f, 0.05f, 4, 40),
            D(EdKind.Airport, "Airport", 700f, 0.3f, 4, 25),
            D(EdKind.Mountain, "Mountain", 1500f, 0.45f, 4, 40),
            // in the sky (zone 6 low: over the city and countryside, zone 8 high: over the big world)
            D(EdKind.Helicopter, "Helicopter", 15f, 0.4f, 6, 150, 3, 30f, 250f, 90f),
            D(EdKind.Balloon, "Hot-air balloon", 20f, 0.3f, 6, 120, 3, 4f, 120f, 140f),
            D(EdKind.Plane, "Plane", 60f, 0.4f, 6, 80, 3, 70f, 1000f, 220f),
            D(EdKind.Plane, "Plane", 60f, 0.4f, 8, 80, 3, 70f, 1000f, 220f),
            D(EdKind.Blimp, "Blimp", 80f, 0.4f, 6, 40, 3, 10f, 500f, 280f),
            D(EdKind.Cloud, "Cloud", 300f, 0.45f, 8, 120, 3, 6f, 900f, 600f),
            D(EdKind.Storm, "Storm", 1500f, 0.45f, 8, 25, 3, 10f, 2500f, 2000f),
            // space (zone 5)
            D(EdKind.Satellite, "Satellite", 300f, 0.35f, 5, 300, 4, spin: 6f),
            D(EdKind.Station, "Space station", 600f, 0.4f, 5, 150, 4, spin: 4f),
            D(EdKind.Asteroid, "Asteroid", 1200f, 0.5f, 5, 300, 4, spin: 8f),
            D(EdKind.Comet, "Comet", 2500f, 0.25f, 5, 120, 3, 400f, 9000f, 0f, 0.35f),
            D(EdKind.Moon, "Moon", 5000f, 0.5f, 5, 50, 4, spin: 3f),
            D(EdKind.Planet, "Planet", 9000f, 0.5f, 5, 30, 4, spin: 2f),
            D(EdKind.RingPlanet, "Ringed planet", 14000f, 0.5f, 5, 15, 4, spin: 1.5f),
            D(EdKind.Sun, "Sun", 25000f, 0.5f, 5, 4, 4, glow: 1f, spin: 1f),
            D(EdKind.BlackHole, "Black hole", 45000f, 0.45f, 5, 2, 4, glow: 0.9f, spin: 6f),
        };

        static void CosmosZone(int zone, out float r0, out float r1)
        {
            switch (zone)
            {
                case 3: r0 = CityEnd + 10f; r1 = CountryEnd - 20f; break;
                case 4: r0 = CountryEnd + 40f; r1 = BigEnd - 200f; break;
                case 5: r0 = BigEnd + 1000f; r1 = DevR - 1000f; break;
                case 6: r0 = ZoneCity; r1 = CountryEnd; break;
                case 7: r0 = SeaStart + 120f; r1 = SeaEnd - 120f; break;
                default: r0 = CountryEnd; r1 = BigEnd; break; // 8
            }
        }

        static float LaneOffset(float roadR) => roadR == Rail ? 0f : roadR == CountryRoad ? 4f : 3.75f;

        /// <summary>The area that suits a snake of this size (where it respawns and where bots roam).</summary>
        static int ZoneForSize(float size) => size < 0.6f ? 0 : size < 6f ? 1 : size < 60f ? 2 : size < 200f ? 3 : size < 2000f ? 4 : 5;

        static string ZoneName(float r) => r < ZoneGarden ? "THE GARDEN" : r < ZoneCity ? "THE SUBURBS" : r < CityEnd ? "THE CITY" : r < CountryEnd ? "THE COUNTRYSIDE"
            : r < SeaStart ? "THE BIG WORLD" : r < SeaEnd ? "THE SEA" : r < BigEnd ? "THE BIG WORLD" : "SPACE";

        static string Plural(EdDef d)
        {
            switch (d.k)
            {
                case EdKind.Human: return "People";
                case EdKind.Mouse: return "Mice";
                case EdKind.Sheep: return "Sheep";
                case EdKind.Factory: return "Factories";
            }
            return d.name.EndsWith("s") || d.name.EndsWith("h") ? d.name + "es" : d.name + "s";
        }

        // ---------------- ground beyond the city ----------------
        void BuildOuterGround()
        {
            var mb = new MB();
            Color field = Skins.H("9CCC65"), land = Skins.H("6E9F3A"), road = Skins.H("55595E"), rail = Skins.H("6D4C41"), sea = Skins.H("1E6FC0"), space = Skins.H("0B0B1C");
            const float y = 0.01f;
            Ring(mb, CityEnd, CountryRoad - 8f, y, field, 0.22f, 720);
            Ring(mb, CountryRoad - 8f, CountryRoad + 8f, y, road, 0.03f, 720);
            Ring(mb, CountryRoad + 8f, Rail - 3f, y, field, 0.22f, 720);
            Ring(mb, Rail - 3f, Rail + 3f, y, rail, 0.05f, 720);
            Ring(mb, Rail + 3f, CountryEnd, y, field, 0.22f, 720);
            world.MakeObj("Country", mb.Build("country"), devRoot, false);
            mb = new MB();
            Ring(mb, CountryEnd, SeaStart, y, land, 0.2f, 720);
            Ring(mb, SeaStart, SeaEnd, y, sea, 0.08f, 720);
            Ring(mb, SeaEnd, BigEnd, y, land, 0.2f, 720);
            Ring(mb, BigEnd, DevR, y, space, 0.5f, 720);
            world.MakeObj("BigWorld", mb.Build("bigworld"), devRoot, false);
        }

        // ---------------- leaving the sky: space colours and stars ----------------
        Transform stars;

        void DevourSky()
        {
            if (!devActive || cam == null) return;
            float r = new Vector2(cam.transform.position.x, cam.transform.position.z).magnitude;
            float t = Mathf.Max(Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(BigEnd * 0.9f, BigEnd * 1.3f, r)),
                                snake != null ? Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(1500f, 9000f, snake.size)) : 0f);
            Color spaceCol = new Color(0.01f, 0.01f, 0.035f);
            cam.backgroundColor = Color.Lerp(daySky, spaceCol, t);
            RenderSettings.fogColor = cam.backgroundColor;
            RenderSettings.fog = t < 0.6f;
            if (t > 0.15f)
            {
                if (stars == null) stars = MakeStars();
                stars.gameObject.SetActive(true);
                stars.position = cam.transform.position;
                stars.localScale = Vector3.one * cam.farClipPlane * 0.7f;
            }
            else if (stars != null) stars.gameObject.SetActive(false);
        }

        Transform MakeStars()
        {
            var mb = new MB();
            var rng = new System.Random(7);
            for (int i = 0; i < 1400; i++)
            {
                Vector3 d = new Vector3((float)rng.NextDouble() * 2f - 1f, (float)rng.NextDouble() * 1.2f - 0.2f, (float)rng.NextDouble() * 2f - 1f).normalized;
                float sz = 0.0025f + (float)rng.NextDouble() * 0.004f;
                Color c = Color.Lerp(Color.white, i % 7 == 0 ? Skins.H("FFE082") : Skins.H("B3E5FC"), (float)rng.NextDouble() * 0.5f);
                Kit.Box(mb, Matrix4x4.TRS(d, Quaternion.LookRotation(d), Vector3.one), Vector3.one * sz, c);
            }
            var go = world.MakeObj("Stars", mb.Build("stars"), devRoot, false);
            world.Tint(go.GetComponent<Renderer>(), Color.white, 1f);
            return go.transform;
        }

        // ---------------- models ----------------
        /// <summary>A piece of a model: still (mode 0) or moving (1 swing with the walk, 2 wheel, 3 wag, 4 spins with time at amp deg/s).</summary>
        class PartSpec { public Action<MB> build; public int mode; public Vector3 pivot, axis; public float amp, phase, freq = 1f, radius = 1f; }

        static PartSpec Still(Action<MB> b) => new PartSpec { build = b };

        static void BoxAt(MB mb, float x, float y, float z, float sx, float sy, float sz, Color c, float ry = 0) => Kit.Box(mb, ET(x, y, z, ry), new Vector3(sx, sy, sz), c);
        static void IcoAt(MB mb, float x, float y, float z, float sx, float sy, float sz, Color c, int sub = 1, float jit = 0f, int seed = 1) => Kit.Ico(mb, ET(x, y, z, 0, sx, sy, sz), sub, c, jit, 0.08f, seed);
        static void Wheel(MB mb, float x, float y, float z, float r, float w) => Kit.Cone(mb, Matrix4x4.TRS(new Vector3(x + Mathf.Sign(x) * w * 0.5f, y, z), Quaternion.Euler(0, 0, 90), Vector3.one), 10, r, r, w, Skins.H("212121"));

        static void Annulus(MB mb, Matrix4x4 m, float r0, float r1, int n, Color c, float var, int seed)
        {
            var r = new System.Random(seed);
            for (int i = 0; i < n; i++)
            {
                float a0 = i * Mathf.PI * 2 / n, a1 = (i + 1) * Mathf.PI * 2 / n;
                Vector3 i0 = new Vector3(Mathf.Cos(a0), 0, Mathf.Sin(a0)), i1 = new Vector3(Mathf.Cos(a1), 0, Mathf.Sin(a1));
                Color cc = c * (1f - (float)r.NextDouble() * var); cc.a = 1;
                mb.Tri(m, i0 * r0, i1 * r0, i1 * r1, cc, Vector3.up);
                mb.Tri(m, i0 * r0, i1 * r1, i0 * r1, cc, Vector3.up);
            }
        }

        static void Legs4(List<PartSpec> l, float hx, float hz, float top, float w, Color c, float amp)
        {
            for (int sg = -1; sg <= 1; sg += 2)
                for (int fb = -1; fb <= 1; fb += 2)
                {
                    float x = sg * hx, z = fb * hz;
                    l.Add(new PartSpec { build = mb => BoxAt(mb, x, top * 0.5f, z, w, top, w, c), mode = 1, pivot = new Vector3(x, top, z), axis = Vector3.right, amp = amp, phase = sg * fb > 0 ? 0f : Mathf.PI });
                }
        }

        static List<PartSpec> CosmosSpecs(EdKind k, int v)
        {
            var l = new List<PartSpec>();
            var rnd = new System.Random((int)k * 97 + v);
            Color[] paint = { Skins.H("C62828"), Skins.H("1565C0"), Skins.H("2E7D32"), Skins.H("F9A825"), Skins.H("6A1B9A"), Skins.H("EEEEEE") };
            switch (k)
            {
                case EdKind.Sheep:
                    l.Add(Still(mb => { IcoAt(mb, 0, 0.65f, 0, 0.42f, 0.36f, 0.6f, Skins.H("F5F5F0"), 1, 0.1f, 3); IcoAt(mb, 0, 0.75f, 0.62f, 0.16f, 0.18f, 0.22f, Skins.H("3E2723")); }));
                    Legs4(l, 0.2f, 0.32f, 0.42f, 0.09f, Skins.H("3E2723"), 30f);
                    break;
                case EdKind.Cow:
                {
                    Color hide = v == 2 ? Skins.H("8D6E63") : Color.white;
                    l.Add(Still(mb =>
                    {
                        BoxAt(mb, 0, 1.15f, 0, 0.9f, 0.85f, 1.9f, hide);
                        BoxAt(mb, 0.46f, 1.2f, 0.3f, 0.02f, 0.4f, 0.5f, Skins.H("212121")); BoxAt(mb, -0.46f, 1.1f, -0.4f, 0.02f, 0.35f, 0.6f, Skins.H("212121"));
                        BoxAt(mb, 0, 1.58f, -0.3f, 0.6f, 0.02f, 0.6f, Skins.H("212121"));
                        BoxAt(mb, 0, 1.35f, 1.15f, 0.45f, 0.45f, 0.55f, hide);
                        BoxAt(mb, 0, 1.22f, 1.45f, 0.4f, 0.25f, 0.12f, Skins.H("F8BBD0"));
                        for (int sg = -1; sg <= 1; sg += 2) Kit.Cone(mb, ET(sg * 0.18f, 1.57f, 1.1f), 5, 0.05f, 0f, 0.22f, Skins.H("FFF8E1"));
                        IcoAt(mb, 0, 0.62f, -0.4f, 0.18f, 0.12f, 0.18f, Skins.H("F8BBD0"));
                    }));
                    Legs4(l, 0.3f, 0.7f, 0.75f, 0.18f, hide, 25f);
                    l.Add(new PartSpec { build = mb => BoxAt(mb, 0, 1.1f, -0.97f, 0.05f, 0.7f, 0.05f, hide), mode = 3, pivot = new Vector3(0, 1.45f, -0.95f), axis = Vector3.forward, amp = 15f, freq = 3f });
                    break;
                }
                case EdKind.Horse:
                {
                    Color c = new[] { Skins.H("6D4C41"), Skins.H("3E2723"), Skins.H("D7CCC8") }[v], mane = c * 0.5f;
                    l.Add(Still(mb =>
                    {
                        BoxAt(mb, 0, 1.35f, 0, 0.6f, 0.7f, 1.5f, c);
                        Kit.Box(mb, Matrix4x4.TRS(new Vector3(0, 1.8f, 0.8f), Quaternion.Euler(-35, 0, 0), Vector3.one), new Vector3(0.35f, 0.9f, 0.4f), c);
                        BoxAt(mb, 0, 2.2f, 1.15f, 0.3f, 0.3f, 0.6f, c);
                        Kit.Box(mb, Matrix4x4.TRS(new Vector3(0, 1.95f, 0.72f), Quaternion.Euler(-35, 0, 0), Vector3.one), new Vector3(0.1f, 0.9f, 0.2f), mane);
                    }));
                    Legs4(l, 0.2f, 0.55f, 1.0f, 0.14f, c, 30f);
                    l.Add(new PartSpec { build = mb => BoxAt(mb, 0, 1.2f, -0.85f, 0.12f, 0.7f, 0.12f, mane), mode = 3, pivot = new Vector3(0, 1.55f, -0.78f), axis = Vector3.forward, amp = 12f, freq = 2.5f });
                    break;
                }
                case EdKind.Tractor:
                {
                    Color c = new[] { Skins.H("2E7D32"), Skins.H("C62828"), Skins.H("1565C0") }[v];
                    l.Add(Still(mb =>
                    {
                        BoxAt(mb, 0, 1.3f, 0.4f, 1.3f, 1.0f, 2.6f, c);
                        BoxAt(mb, 0, 2.3f, -0.6f, 1.4f, 1.4f, 1.4f, Skins.H("90CAF9"));
                        BoxAt(mb, 0, 3.05f, -0.6f, 1.5f, 0.1f, 1.5f, c);
                        Kit.Cone(mb, ET(0.4f, 1.8f, 1.1f), 6, 0.08f, 0.08f, 1.2f, Skins.H("424242"));
                    }));
                    for (int sg = -1; sg <= 1; sg += 2)
                    {
                        float x = sg * 0.85f;
                        l.Add(new PartSpec { build = mb => { Wheel(mb, x, 0.9f, -0.8f, 0.9f, 0.5f); BoxAt(mb, x + Mathf.Sign(x) * 0.52f, 0.9f, -0.8f, 0.03f, 1.1f, 0.3f, Skins.H("F9A825")); }, mode = 2, pivot = new Vector3(0, 0.9f, -0.8f), axis = Vector3.right, radius = 0.9f });
                        l.Add(new PartSpec { build = mb => { Wheel(mb, x * 0.9f, 0.5f, 1.4f, 0.5f, 0.35f); BoxAt(mb, x * 0.9f + Mathf.Sign(x) * 0.37f, 0.5f, 1.4f, 0.03f, 0.6f, 0.2f, Skins.H("F9A825")); }, mode = 2, pivot = new Vector3(0, 0.5f, 1.4f), axis = Vector3.right, radius = 0.5f });
                    }
                    break;
                }
                case EdKind.Truck:
                {
                    Color c = paint[v * 2 % paint.Length];
                    l.Add(Still(mb =>
                    {
                        BoxAt(mb, 0, 1.8f, 4.0f, 2.4f, 2.6f, 2.0f, c);
                        BoxAt(mb, 0, 2.4f, 5.01f, 2.0f, 0.9f, 0.05f, Skins.H("90CAF9"));
                        BoxAt(mb, 0, 2.3f, -1.0f, 2.5f, 3.2f, 7.8f, v == 1 ? Skins.H("EEEEEE") : paint[(v * 2 + 3) % paint.Length]);
                    }));
                    foreach (float z in new[] { 4.0f, -2.6f, -4.2f })
                        for (int sg = -1; sg <= 1; sg += 2)
                        {
                            float x = sg * 1.05f, zz = z;
                            l.Add(new PartSpec { build = mb => { Wheel(mb, x, 0.55f, zz, 0.55f, 0.4f); BoxAt(mb, x + Mathf.Sign(x) * 0.42f, 0.55f, zz, 0.03f, 0.7f, 0.2f, Skins.H("9E9E9E")); }, mode = 2, pivot = new Vector3(0, 0.55f, zz), axis = Vector3.right, radius = 0.55f });
                        }
                    break;
                }
                case EdKind.Barn:
                    l.Add(Still(mb =>
                    {
                        BoxAt(mb, 0, 4f, 0, 12f, 8f, 18f, Skins.H("B71C1C"));
                        for (int sg = -1; sg <= 1; sg += 2) Kit.Box(mb, Matrix4x4.TRS(new Vector3(sg * 3.2f, 9.6f, 0), Quaternion.Euler(0, 0, -sg * 38f), Vector3.one), new Vector3(8.6f, 0.4f, 18.6f), Skins.H("4E342E"));
                        BoxAt(mb, 0, 9.5f, 9.01f, 5.5f, 3f, 0.1f, Skins.H("B71C1C"));
                        BoxAt(mb, 0, 3f, 9.03f, 5f, 6f, 0.1f, Skins.H("FAFAFA"));
                        BoxAt(mb, 0, 3f, 9.06f, 4.4f, 5.4f, 0.1f, Skins.H("8D2A1C"));
                    }));
                    break;
                case EdKind.Silo:
                    l.Add(Still(mb =>
                    {
                        Kit.Cone(mb, Matrix4x4.identity, 12, 3.5f, 3.5f, 21f, Skins.H("B0BEC5"), 0.05f);
                        for (int i = 1; i < 6; i++) Kit.Cone(mb, ET(0, i * 3.6f, 0), 12, 3.55f, 3.55f, 0.3f, Skins.H("78909C"), 0.02f);
                        IcoAt(mb, 0, 21f, 0, 3.5f, 2.8f, 3.5f, Skins.H("CFD8DC"));
                    }));
                    break;
                case EdKind.Windmill:
                    l.Add(Still(mb =>
                    {
                        Kit.Cone(mb, Matrix4x4.identity, 8, 3.2f, 1.6f, 36f, Skins.H("EEEEEE"), 0.04f);
                        BoxAt(mb, 0, 37f, 0.5f, 2.6f, 2.6f, 5.5f, Skins.H("E0E0E0"));
                    }));
                    l.Add(new PartSpec
                    {
                        build = mb => { for (int i = 0; i < 3; i++) Kit.Box(mb, Matrix4x4.TRS(new Vector3(0, 37f, 3.4f), Quaternion.Euler(0, 0, i * 120f), Vector3.one) * Matrix4x4.Translate(new Vector3(0, 9.5f, 0)), new Vector3(1.4f, 18f, 0.3f), Color.white); IcoAt(mb, 0, 37f, 3.5f, 0.9f, 0.9f, 0.9f, Skins.H("BDBDBD")); },
                        mode = 4, pivot = new Vector3(0, 37f, 3.4f), axis = Vector3.forward, amp = 40f
                    });
                    break;
                case EdKind.Train:
                    l.Add(Still(mb =>
                    {
                        BoxAt(mb, 0, 2.3f, 37f, 3.2f, 4.2f, 15f, Skins.H("C62828"));
                        BoxAt(mb, 0, 3.4f, 44.6f, 2.6f, 1.2f, 0.1f, Skins.H("90CAF9"));
                        float[] zs = { 20f, 2f, -16f, -34f };
                        for (int i = 0; i < zs.Length; i++)
                        {
                            BoxAt(mb, 0, 2.2f, zs[i], 3.1f, 3.8f, 17f, i % 2 == 0 ? Skins.H("ECEFF1") : Skins.H("CFD8DC"));
                            for (int sg = -1; sg <= 1; sg += 2) BoxAt(mb, sg * 1.56f, 2.8f, zs[i], 0.05f, 0.8f, 15f, Skins.H("90CAF9"));
                            BoxAt(mb, 0, 4.15f, zs[i], 3.2f, 0.15f, 17f, Skins.H("546E7A"));
                        }
                    }));
                    break;
                case EdKind.Factory:
                    l.Add(Still(mb =>
                    {
                        BoxAt(mb, 0, 15f, 0, 80f, 30f, 60f, Skins.H("90A4AE"));
                        for (int i = 0; i < 4; i++) Kit.Box(mb, Matrix4x4.TRS(new Vector3(-30f + i * 20f, 33f, 0), Quaternion.Euler(0, 0, 25), Vector3.one), new Vector3(20f, 1.5f, 60f), Skins.H("607D8B"));
                        for (int i = 0; i < 2; i++) { Kit.Cone(mb, ET(22f + i * 14f, 30f, -18f), 8, 4f, 3f, 42f, Skins.H("8D6E63")); IcoAt(mb, 22f + i * 14f, 78f + i * 6f, -18f, 9f, 6f, 9f, Skins.H("BDBDBD"), 1, 0.2f, 5 + i); }
                        BoxAt(mb, 0, 10f, 30.1f, 70f, 6f, 0.3f, Skins.H("90CAF9"));
                    }));
                    break;
                case EdKind.Ship:
                {
                    Color hull = new[] { Skins.H("8E2A1E"), Skins.H("1A237E"), Skins.H("263238") }[v];
                    l.Add(Still(mb =>
                    {
                        BoxAt(mb, 0, 6f, -4f, 24f, 12f, 136f, hull);
                        Kit.Box(mb, Matrix4x4.TRS(new Vector3(0, 6f, 64f), Quaternion.Euler(0, 45, 0), Vector3.one), new Vector3(17f, 12f, 17f), hull);
                        BoxAt(mb, 0, 12.3f, 0, 23f, 0.6f, 140f, Skins.H("6D4C41"));
                        var r = new System.Random(v + 11);
                        for (int i = 0; i < 9; i++) for (int j = -1; j <= 1; j++) BoxAt(mb, j * 7f, 15.5f + r.Next(2) * 2.6f, -30f + i * 9.5f, 6.5f, 6f, 9f, paint[r.Next(paint.Length)]);
                        BoxAt(mb, 0, 22f, -55f, 20f, 18f, 12f, Color.white);
                        BoxAt(mb, 0, 28f, -49f, 18f, 3f, 0.3f, Skins.H("90CAF9"));
                        Kit.Cone(mb, ET(0, 31f, -60f), 8, 3f, 3f, 10f, Skins.H("212121"));
                    }));
                    break;
                }
                case EdKind.OilRig:
                    l.Add(Still(mb =>
                    {
                        for (int sg = -1; sg <= 1; sg += 2) for (int fb = -1; fb <= 1; fb += 2) Kit.Cone(mb, ET(sg * 45f, 0, fb * 45f), 8, 6f, 5f, 80f, Skins.H("F9A825"));
                        BoxAt(mb, 0, 85f, 0, 120f, 10f, 120f, Skins.H("78909C"));
                        BoxAt(mb, -30f, 100f, -30f, 40f, 20f, 40f, Color.white);
                        Kit.Cone(mb, ET(25f, 90f, 25f), 4, 14f, 2f, 110f, Skins.H("C62828"), 0.05f, 1, false);
                        Kit.Cone(mb, ET(-40f, 90.1f, 35f), 16, 18f, 18f, 0.5f, Skins.H("2E7D32"));
                        Kit.Box(mb, Matrix4x4.TRS(new Vector3(50f, 110f, -30f), Quaternion.Euler(0, 0, 35), Vector3.one), new Vector3(70f, 3f, 3f), Skins.H("FFB300"));
                    }));
                    break;
                case EdKind.Stadium:
                    l.Add(Still(mb =>
                    {
                        BoxAt(mb, 0, 0.6f, 0, 170f, 1.2f, 110f, Skins.H("43A047"));
                        BoxAt(mb, 0, 1.25f, 0, 1.2f, 0.1f, 110f, Color.white);
                        Kit.Cone(mb, ET(0, 1.2f, 0), 16, 14f, 14f, 0.1f, Color.white, 0f, 1, false);
                        int n = 36;
                        for (int i = 0; i < n; i++)
                        {
                            float a = i * Mathf.PI * 2f / n;
                            Vector3 p = new Vector3(Mathf.Cos(a) * 128f, 18f, Mathf.Sin(a) * 92f);
                            Quaternion q = Quaternion.LookRotation(new Vector3(-p.x, 0, -p.z)) * Quaternion.Euler(-35, 0, 0);
                            Kit.Box(mb, Matrix4x4.TRS(p, q, Vector3.one), new Vector3(24f, 3f, 40f), i % 2 == 0 ? Skins.H("1565C0") : Skins.H("1976D2"));
                            Kit.Box(mb, Matrix4x4.TRS(new Vector3(Mathf.Cos(a) * 150f, 18f, Mathf.Sin(a) * 110f), Quaternion.LookRotation(new Vector3(-p.x, 0, -p.z)), Vector3.one), new Vector3(28f, 36f, 4f), Skins.H("ECEFF1"));
                        }
                    }));
                    break;
                case EdKind.Bridge:
                    l.Add(Still(mb =>
                    {
                        BoxAt(mb, 0, 30f, 0, 24f, 4f, 400f, Skins.H("78909C"));
                        BoxAt(mb, 0, 32.1f, 0, 1f, 0.2f, 400f, Color.white);
                        for (int fb = -1; fb <= 1; fb += 2)
                        {
                            BoxAt(mb, 0, 14f, fb * 100f, 20f, 28f, 8f, Skins.H("9E9E9E"));
                            for (int sg = -1; sg <= 1; sg += 2)
                            {
                                BoxAt(mb, sg * 11f, 55f, fb * 100f, 3f, 70f, 4f, Skins.H("C62828"));
                                for (int c = 1; c <= 4; c++)
                                {
                                    Vector3 top = new Vector3(sg * 11f, 88f, fb * 100f), deck = new Vector3(sg * 11f, 32f, fb * 100f + c * 22f * (c % 2 == 0 ? 1 : -1));
                                    Vector3 mid = (top + deck) * 0.5f, dir = deck - top;
                                    Kit.Box(mb, Matrix4x4.TRS(mid, Quaternion.LookRotation(dir), Vector3.one), new Vector3(0.4f, 0.4f, dir.magnitude), Skins.H("ECEFF1"));
                                }
                            }
                        }
                    }));
                    break;
                case EdKind.Airport:
                    l.Add(Still(mb =>
                    {
                        BoxAt(mb, 0, 0.4f, 0, 60f, 0.8f, 700f, Skins.H("37474F"));
                        for (int i = 0; i < 20; i++) BoxAt(mb, 0, 0.85f, -330f + i * 34f, 1.5f, 0.1f, 16f, Color.white);
                        Kit.Box(mb, Matrix4x4.TRS(new Vector3(-90f, 0.39f, 60f), Quaternion.Euler(0, 55, 0), Vector3.one), new Vector3(50f, 0.78f, 480f), Skins.H("455A64"));
                        BoxAt(mb, 160f, 12f, -60f, 80f, 24f, 220f, Skins.H("B0BEC5"));
                        BoxAt(mb, 120f, 12f, -60f, 0.5f, 18f, 210f, Skins.H("90CAF9"));
                        Kit.Cone(mb, ET(200f, 0, 140f), 8, 6f, 5f, 60f, Skins.H("ECEFF1"));
                        Kit.Cone(mb, ET(200f, 60f, 140f), 8, 11f, 13f, 9f, Skins.H("4FC3F7"));
                    }));
                    break;
                case EdKind.Mountain:
                    l.Add(Still(mb =>
                    {
                        Kit.Cone(mb, Matrix4x4.identity, 7, 750f, 0f, 1000f, Skins.H("8D8070"), 0.15f, 3 + v, false);
                        Kit.Cone(mb, ET(0, 650f, 0), 7, 262f, 0f, 350f, Color.white, 0.05f, 4 + v, false);
                        Kit.Cone(mb, ET(380f, 0, 220f, 30), 6, 420f, 0f, 560f, Skins.H("7D7062"), 0.15f, 5 + v, false);
                    }));
                    break;
                case EdKind.Helicopter:
                {
                    Color c = paint[(v * 2 + 1) % paint.Length];
                    l.Add(Still(mb =>
                    {
                        IcoAt(mb, 0, 2.6f, 1f, 1.6f, 1.5f, 2.6f, c);
                        IcoAt(mb, 0, 2.9f, 2.6f, 1.2f, 1.0f, 1.2f, Skins.H("90CAF9"));
                        BoxAt(mb, 0, 2.9f, -4.6f, 0.4f, 0.4f, 8f, c);
                        BoxAt(mb, 0, 3.6f, -8.4f, 0.2f, 1.8f, 1.2f, c);
                        for (int sg = -1; sg <= 1; sg += 2) BoxAt(mb, sg * 1.1f, 0.3f, 1f, 0.2f, 0.2f, 4.6f, Skins.H("424242"));
                    }));
                    l.Add(new PartSpec { build = mb => { BoxAt(mb, 0, 4.4f, 1f, 14f, 0.1f, 0.5f, Skins.H("212121")); BoxAt(mb, 0, 4.4f, 1f, 0.5f, 0.1f, 14f, Skins.H("212121")); }, mode = 4, pivot = new Vector3(0, 4.4f, 1f), axis = Vector3.up, amp = 900f });
                    break;
                }
                case EdKind.Balloon:
                    l.Add(Still(mb =>
                    {
                        Color a = paint[v % paint.Length], b = paint[(v + 3) % paint.Length];
                        for (int i = 0; i < 6; i++) Kit.Ico(mb, Matrix4x4.TRS(new Vector3(0, 13f, 0), Quaternion.Euler(0, i * 30f, 0), new Vector3(7f, 8f, 1.2f)), 1, i % 2 == 0 ? a : b, 0f, 0.05f, i);
                        IcoAt(mb, 0, 13f, 0, 6.6f, 7.8f, 6.6f, a);
                        BoxAt(mb, 0, 1.2f, 0, 2.4f, 1.6f, 2.4f, Skins.H("8D6E63"));
                        for (int sg = -1; sg <= 1; sg += 2) for (int fb = -1; fb <= 1; fb += 2) BoxAt(mb, sg * 1.3f, 3.6f, fb * 1.3f, 0.08f, 4f, 0.08f, Skins.H("5D4037"));
                    }));
                    break;
                case EdKind.Plane:
                {
                    Color tail = paint[v * 2 % paint.Length];
                    l.Add(Still(mb =>
                    {
                        Kit.Cone(mb, Matrix4x4.TRS(new Vector3(0, 6f, -29f), Quaternion.Euler(90, 0, 0), Vector3.one), 10, 3f, 3f, 54f, Color.white, 0.03f);
                        IcoAt(mb, 0, 6f, 25f, 3f, 3f, 4.5f, Color.white);
                        Kit.Cone(mb, Matrix4x4.TRS(new Vector3(0, 6.5f, -29f), Quaternion.Euler(-90, 0, 0), Vector3.one), 10, 3f, 0.8f, 6f, Color.white, 0.03f);
                        BoxAt(mb, 0, 5.5f, 2f, 58f, 0.8f, 9f, Skins.H("CFD8DC"));
                        BoxAt(mb, 0, 11f, -29f, 0.6f, 9f, 6f, tail);
                        BoxAt(mb, 0, 7f, -30f, 18f, 0.5f, 4f, Skins.H("CFD8DC"));
                        for (int sg = -1; sg <= 1; sg += 2) Kit.Cone(mb, Matrix4x4.TRS(new Vector3(sg * 12f, 4f, 2f), Quaternion.Euler(90, 0, 0), Vector3.one), 8, 1.6f, 1.6f, 6f, Skins.H("90A4AE"));
                        BoxAt(mb, 0, 7.2f, 12f, 0.2f, 0.8f, 30f, Skins.H("1565C0"));
                    }));
                    break;
                }
                case EdKind.Blimp:
                    l.Add(Still(mb =>
                    {
                        IcoAt(mb, 0, 14f, 0, 13f, 13f, 40f, v == 1 ? Skins.H("FFD54F") : Skins.H("CFD8DC"), 2);
                        for (int i = 0; i < 4; i++) Kit.Box(mb, Matrix4x4.TRS(new Vector3(0, 14f, -34f), Quaternion.Euler(0, 0, i * 90f), Vector3.one) * Matrix4x4.Translate(new Vector3(0, 8f, 0)), new Vector3(0.8f, 10f, 9f), Skins.H("1565C0"));
                        BoxAt(mb, 0, 0.8f, 6f, 4f, 3f, 12f, Skins.H("ECEFF1"));
                    }));
                    break;
                case EdKind.Cloud:
                    l.Add(Still(mb =>
                    {
                        for (int i = 0; i < 8; i++)
                        {
                            float rr = 40f + (float)rnd.NextDouble() * 50f;
                            IcoAt(mb, -120f + i * 34f + (float)rnd.NextDouble() * 20f, (float)rnd.NextDouble() * 30f, (float)rnd.NextDouble() * 80f - 40f, rr, rr * 0.6f, rr, Color.white, 1, 0.12f, 20 + i);
                        }
                    }));
                    break;
                case EdKind.Storm:
                    l.Add(Still(mb =>
                    {
                        for (int i = 0; i < 10; i++)
                        {
                            float rr = 220f + (float)rnd.NextDouble() * 220f;
                            IcoAt(mb, -600f + i * 130f, (float)rnd.NextDouble() * 150f, (float)rnd.NextDouble() * 500f - 250f, rr, rr * 0.55f, rr, Skins.H("455A64"), 1, 0.12f, 40 + i);
                        }
                        for (int b = 0; b < 3; b++)
                        {
                            Vector3 p = new Vector3(-300f + b * 300f, -150f, 0);
                            for (int s = 0; s < 6; s++)
                            {
                                Vector3 q = p + new Vector3((float)rnd.NextDouble() * 160f - 80f, -280f, 0);
                                Kit.Box(mb, Matrix4x4.TRS((p + q) * 0.5f, Quaternion.LookRotation(q - p), Vector3.one), new Vector3(14f, 14f, (q - p).magnitude), Skins.H("FFF59D"));
                                p = q;
                            }
                        }
                    }));
                    break;
                case EdKind.Satellite:
                    l.Add(Still(mb =>
                    {
                        BoxAt(mb, 0, 180f, 0, 60f, 60f, 80f, Skins.H("FFB300"));
                        for (int sg = -1; sg <= 1; sg += 2) { BoxAt(mb, sg * 115f, 180f, 0, 150f, 4f, 55f, Skins.H("1A237E")); BoxAt(mb, sg * 45f, 180f, 0, 30f, 6f, 6f, Skins.H("9E9E9E")); }
                        Kit.Cone(mb, Matrix4x4.TRS(new Vector3(0, 180f, 40f), Quaternion.Euler(90, 0, 0), Vector3.one), 12, 6f, 32f, 14f, Color.white, 0.03f, 1, false);
                    }));
                    break;
                case EdKind.Station:
                    l.Add(Still(mb =>
                    {
                        Kit.Cone(mb, Matrix4x4.TRS(new Vector3(0, 360f, -220f), Quaternion.Euler(90, 0, 0), Vector3.one), 10, 40f, 40f, 440f, Skins.H("ECEFF1"));
                        int n = 24;
                        for (int i = 0; i < n; i++)
                        {
                            float a = i * Mathf.PI * 2f / n;
                            Kit.Box(mb, Matrix4x4.TRS(new Vector3(Mathf.Cos(a) * 250f, 360f, Mathf.Sin(a) * 250f), Quaternion.Euler(0, -a * Mathf.Rad2Deg, 0), Vector3.one), new Vector3(30f, 30f, 70f), Skins.H("CFD8DC"));
                        }
                        for (int sg = -1; sg <= 1; sg += 2) { BoxAt(mb, sg * 130f, 360f, 0, 260f, 8f, 8f, Skins.H("9E9E9E")); BoxAt(mb, sg * 320f, 360f, -120f, 140f, 4f, 260f, Skins.H("1A237E")); }
                    }));
                    break;
                case EdKind.Asteroid:
                    l.Add(Still(mb =>
                    {
                        IcoAt(mb, 0, 600f, 0, 600f, 520f, 580f, new[] { Skins.H("6D6158"), Skins.H("5D5550"), Skins.H("7A6A5A") }[v], 1, 0.28f, 30 + v);
                        for (int i = 0; i < 6; i++)
                        {
                            Vector3 d = new Vector3((float)rnd.NextDouble() * 2 - 1, (float)rnd.NextDouble(), (float)rnd.NextDouble() * 2 - 1).normalized;
                            Kit.Ico(mb, Matrix4x4.TRS(new Vector3(0, 600f, 0) + d * 540f, Quaternion.LookRotation(d), new Vector3(110f, 110f, 25f)), 1, Skins.H("3E3530"), 0f, 0.05f, i);
                        }
                    }));
                    break;
                case EdKind.Comet:
                    l.Add(Still(mb =>
                    {
                        IcoAt(mb, 0, 700f, 0, 500f, 450f, 480f, Skins.H("B3E5FC"), 1, 0.25f, 8);
                        Kit.Cone(mb, Matrix4x4.TRS(new Vector3(0, 700f, -250f), Quaternion.Euler(-90, 0, 0), Vector3.one), 10, 430f, 0f, 2300f, Skins.H("80DEEA"), 0.1f, 1, false);
                    }));
                    break;
                case EdKind.Moon:
                    l.Add(Still(mb =>
                    {
                        IcoAt(mb, 0, 2600f, 0, 2500f, 2500f, 2500f, Skins.H("9E9E9E"), 2, 0.03f, 9);
                        for (int i = 0; i < 12; i++)
                        {
                            Vector3 d = new Vector3((float)rnd.NextDouble() * 2 - 1, (float)rnd.NextDouble() * 1.4f - 0.3f, (float)rnd.NextDouble() * 2 - 1).normalized;
                            float cr = 250f + (float)rnd.NextDouble() * 400f;
                            Kit.Ico(mb, Matrix4x4.TRS(new Vector3(0, 2600f, 0) + d * 2440f, Quaternion.LookRotation(d), new Vector3(cr, cr, 90f)), 1, Skins.H("707070"), 0f, 0.05f, i);
                        }
                    }));
                    break;
                case EdKind.Planet:
                    l.Add(Still(mb =>
                    {
                        Color baseC = new[] { Skins.H("1E88E5"), Skins.H("D84315"), Skins.H("4DD0E1") }[v];
                        Color patch = new[] { Skins.H("43A047"), Skins.H("8D2F15"), Skins.H("E0F7FA") }[v];
                        IcoAt(mb, 0, 4700f, 0, 4500f, 4500f, 4500f, baseC, 2, 0.01f, 10);
                        for (int i = 0; i < 14; i++)
                        {
                            Vector3 d = new Vector3((float)rnd.NextDouble() * 2 - 1, (float)rnd.NextDouble() * 2 - 1, (float)rnd.NextDouble() * 2 - 1).normalized;
                            float cr = 700f + (float)rnd.NextDouble() * 1300f;
                            Kit.Ico(mb, Matrix4x4.TRS(new Vector3(0, 4700f, 0) + d * 4380f, Quaternion.LookRotation(d), new Vector3(cr, cr * 0.8f, 260f)), 1, i % 4 == 3 && v == 0 ? Color.white : patch, 0.1f, 0.08f, i);
                        }
                    }));
                    break;
                case EdKind.RingPlanet:
                    l.Add(Still(mb =>
                    {
                        Color c = new[] { Skins.H("E0B070"), Skins.H("C9A27A"), Skins.H("B39DDB") }[v];
                        IcoAt(mb, 0, 7200f, 0, 7000f, 6500f, 7000f, c, 2, 0.01f, 12);
                        for (int i = -2; i <= 2; i++) Kit.Cone(mb, ET(0, 7200f + i * 1800f - 300f, 0), 20, Mathf.Sqrt(Mathf.Max(0f, 49e6f - (i * 1800f) * (i * 1800f))) + 30f, Mathf.Sqrt(Mathf.Max(0f, 49e6f - (i * 1800f) * (i * 1800f))) + 30f, 500f, c * 0.8f, 0.05f, i + 5, false);
                        Annulus(mb, Matrix4x4.TRS(new Vector3(0, 7200f, 0), Quaternion.Euler(20, 0, 0), Vector3.one), 9000f, 13500f, 64, Skins.H("D7C29E"), 0.25f, 13);
                    }));
                    break;
                case EdKind.Sun:
                    l.Add(Still(mb =>
                    {
                        IcoAt(mb, 0, 13000f, 0, 12500f, 12500f, 12500f, Skins.H("FFB300"), 2, 0.02f, 14);
                        for (int i = 0; i < 10; i++)
                        {
                            Vector3 d = new Vector3((float)rnd.NextDouble() * 2 - 1, (float)rnd.NextDouble() * 2 - 1, (float)rnd.NextDouble() * 2 - 1).normalized;
                            Kit.Ico(mb, Matrix4x4.TRS(new Vector3(0, 13000f, 0) + d * 12300f, Quaternion.LookRotation(d), new Vector3(2500f, 2500f, 900f)), 1, Skins.H("FF6F00"), 0.2f, 0.1f, i);
                        }
                    }));
                    break;
                case EdKind.BlackHole:
                    l.Add(Still(mb =>
                    {
                        IcoAt(mb, 0, 23000f, 0, 9000f, 9000f, 9000f, Skins.H("050505"), 2, 0f, 15);
                        Annulus(mb, Matrix4x4.TRS(new Vector3(0, 23000f, 0), Quaternion.Euler(15, 0, 0), Vector3.one), 10500f, 16000f, 72, Skins.H("FFD54F"), 0.2f, 16);
                        Annulus(mb, Matrix4x4.TRS(new Vector3(0, 23000f, 0), Quaternion.Euler(15, 0, 0), Vector3.one), 16000f, 22000f, 72, Skins.H("FF6F00"), 0.3f, 17);
                    }));
                    break;
            }
            return l;
        }

        static bool CosmosAnimated(EdKind k) => k == EdKind.Sheep || k == EdKind.Cow || k == EdKind.Horse || k == EdKind.Tractor || k == EdKind.Truck || k == EdKind.Windmill || k == EdKind.Helicopter;

        /// <summary>The whole model in one mesh (used far away and for still things).</summary>
        static void CosmosMesh(MB mb, EdKind k, int v)
        {
            foreach (var p in CosmosSpecs(k, v)) p.build(mb);
        }

        /// <summary>The model in moving pieces, for close-up animation.</summary>
        static EdPart[] CosmosParts(EdKind k, int v, string key)
        {
            if (!CosmosAnimated(k)) return null;
            var specs = CosmosSpecs(k, v);
            var arr = new EdPart[specs.Count];
            for (int i = 0; i < specs.Count; i++)
            {
                var sp = specs[i];
                var mb = new MB();
                sp.build(mb);
                arr[i] = Part(mb, key + i, sp.mode, sp.pivot, sp.axis, sp.amp, sp.phase, sp.freq, sp.radius);
            }
            return arr;
        }
    }
}
