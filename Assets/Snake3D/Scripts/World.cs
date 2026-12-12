using System.Collections.Generic;
using UnityEngine;

namespace Snake3D
{
    public struct Obstacle
    {
        public Vector2 p;
        public float r;
        public Obstacle(Vector2 p, float r) { this.p = p; this.r = r; }
    }

    public enum FoodKind { Apple, Golden, Orb, Magnet, Shield, Double, Ghost }

    public class Food
    {
        public int id;
        public FoodKind kind;
        public Transform t;
        public Vector3 pos;
        public float born, life; // life <= 0 means forever
        public float phase;
        public float scale = 1f; // Devour: power-ups grow with your snake
    }

    public class Butterfly
    {
        public Transform t, wl, wr;
        public Vector3 pos, vel, target;
        public float born, phase;
        public bool leaving;
    }

    public class Bit
    {
        public Transform t;
        public Vector3 vel, spin;
        public float life, max, size, grav = 9f;
        public bool on;
    }

    /// <summary>The meadow: terrain, scenery, obstacles, food, butterflies and particle bits.</summary>
    public class World : MonoBehaviour
    {
        /// <summary>Devour's endless world (tens of km): skip the hedge, forest, mountains and clouds; Devour draws its own ground rings.</summary>
        public static bool Huge => R > 5000f;
        public static float R = 30f; // playable radius (Devour's town is bigger)
        /// <summary>Scenery scale: 1 on normal maps, bigger on the huge Devour world.</summary>
        public static float Big => Mathf.Max(1f, R / 60f);

        public Material mat;
        public readonly List<Obstacle> obstacles = new List<Obstacle>();
        public readonly List<Food> foods = new List<Food>();
        public readonly List<Butterfly> butterflies = new List<Butterfly>();

        Transform layoutRoot, cloudRoot;
        readonly List<Transform> clouds = new List<Transform>();
        Mesh appleMesh, goldMesh, bitMesh, wingMesh, bodyMesh, orbMesh;
        Mesh[] powerMesh = new Mesh[4];
        int nextFoodId = 1;
        readonly List<Bit> bits = new List<Bit>();
        MaterialPropertyBlock mpb;
        System.Random rng = new System.Random(7);

        public void Init()
        {
            var sh = Resources.Load<Shader>("LowPoly");
            if (sh == null) sh = Shader.Find("Snake3D/LowPoly");
            if (sh == null) sh = Shader.Find("Diffuse");
            mat = new Material(sh) { enableInstancing = true };
            mpb = new MaterialPropertyBlock();

            var mb = new MB(); Kit.Apple(mb, Matrix4x4.identity, false); appleMesh = mb.Build("apple");
            mb = new MB(); Kit.Apple(mb, Matrix4x4.identity, true); goldMesh = mb.Build("golden");
            bitMesh = Kit.Sphere(0, 0.2f, 3, 0.15f);
            orbMesh = Kit.Sphere(1, 0.05f, 21, 0.1f);
            // power-ups: magnet, shield, double points, ghost
            mb = new MB();
            Kit.Box(mb, Matrix4x4.TRS(new Vector3(-0.2f, 0.05f, 0), Quaternion.identity, Vector3.one), new Vector3(0.13f, 0.4f, 0.13f), Skins.H("E53935"));
            Kit.Box(mb, Matrix4x4.TRS(new Vector3(0.2f, 0.05f, 0), Quaternion.identity, Vector3.one), new Vector3(0.13f, 0.4f, 0.13f), Skins.H("E53935"));
            Kit.Box(mb, Matrix4x4.TRS(new Vector3(0, -0.2f, 0), Quaternion.identity, Vector3.one), new Vector3(0.53f, 0.13f, 0.13f), Skins.H("E53935"));
            Kit.Box(mb, Matrix4x4.TRS(new Vector3(-0.2f, 0.3f, 0), Quaternion.identity, Vector3.one), new Vector3(0.14f, 0.1f, 0.14f), Skins.H("E0E0E0"));
            Kit.Box(mb, Matrix4x4.TRS(new Vector3(0.2f, 0.3f, 0), Quaternion.identity, Vector3.one), new Vector3(0.14f, 0.1f, 0.14f), Skins.H("E0E0E0"));
            powerMesh[0] = mb.Build("magnet");
            mb = new MB();
            Kit.Ico(mb, Matrix4x4.Scale(Vector3.one * 0.3f), 1, Skins.H("4FC3F7"), 0.02f, 0.1f, 5);
            Kit.Ico(mb, Matrix4x4.TRS(new Vector3(0, 0, 0.22f), Quaternion.identity, new Vector3(0.14f, 0.18f, 0.08f)), 1, Color.white, 0f, 0.05f, 6);
            powerMesh[1] = mb.Build("shieldItem");
            mb = new MB();
            CosMeshes.Star(mb, Matrix4x4.identity, 0.42f, Skins.H("FFD600"));
            Kit.Box(mb, Matrix4x4.identity, new Vector3(0.18f, 0.18f, 0.08f), Skins.H("FFAB00"));
            powerMesh[2] = mb.Build("double");
            mb = new MB();
            Kit.Ico(mb, Matrix4x4.TRS(Vector3.zero, Quaternion.identity, new Vector3(0.3f, 0.38f, 0.3f)), 1, Color.white, 0.03f, 0.05f, 7);
            Kit.Cone(mb, Matrix4x4.TRS(new Vector3(0, -0.36f, 0), Quaternion.identity, Vector3.one), 8, 0.3f, 0.3f, 0.12f, Color.white, 0.05f, 8);
            Kit.Ico(mb, Matrix4x4.TRS(new Vector3(-0.1f, 0.08f, 0.26f), Quaternion.identity, Vector3.one * 0.06f), 0, Skins.H("212121"), 0f, 0f, 9);
            Kit.Ico(mb, Matrix4x4.TRS(new Vector3(0.1f, 0.08f, 0.26f), Quaternion.identity, Vector3.one * 0.06f), 0, Skins.H("212121"), 0f, 0f, 9);
            powerMesh[3] = mb.Build("ghost");

            mb = new MB();
            mb.Tri(Matrix4x4.identity, Vector3.zero, new Vector3(0.38f, 0, 0.18f), new Vector3(0.3f, 0, -0.12f), Color.white, Vector3.up);
            mb.Tri(Matrix4x4.identity, Vector3.zero, new Vector3(0.24f, 0, -0.14f), new Vector3(0.1f, 0, -0.3f), Color.white * 0.85f, Vector3.up);
            wingMesh = mb.Build("wing");
            mb = new MB(); Kit.Cone(mb, Matrix4x4.TRS(new Vector3(0, 0, -0.15f), Quaternion.Euler(90, 0, 0), Vector3.one), 4, 0.03f, 0.02f, 0.3f, Skins.H("2B2B2B")); bodyMesh = mb.Build("bfly");

            for (int i = 0; i < 260; i++)
            {
                var go = MakeObj("bit", bitMesh, transform);
                go.SetActive(false);
                bits.Add(new Bit { t = go.transform });
            }

        }

        public GameObject MakeObj(string name, Mesh mesh, Transform parent, bool shadows = true)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var mr = go.AddComponent<MeshRenderer>();
            mr.sharedMaterial = mat;
            mr.shadowCastingMode = shadows ? UnityEngine.Rendering.ShadowCastingMode.On : UnityEngine.Rendering.ShadowCastingMode.Off;
            mr.receiveShadows = true;
            return go;
        }

        public void Tint(Renderer r, Color c, float emission = 0f)
        {
            mpb.SetColor("_Color", c);
            mpb.SetFloat("_Emission", emission);
            r.SetPropertyBlock(mpb);
        }

        float Rand() => (float)rng.NextDouble();
        float Rand(float a, float b) => a + (b - a) * Rand();

        static float Hills(float x, float z)
        {
            float r = Mathf.Sqrt(x * x + z * z);
            float edge = Mathf.Clamp01((r - (R + 4f)) / (30f * Big));
            float n = Mathf.PerlinNoise(x * 0.045f + 10f, z * 0.045f + 3f) * 6f + Mathf.PerlinNoise(x * 0.12f, z * 0.12f) * 1.5f;
            float pd = new Vector2(x - PondCenter.x, z - PondCenter.z).magnitude;
            float pondFlat = Mathf.Clamp01((pd - 9f) / 10f);
            float bump = R > 100f && r < R ? 0f : Mathf.PerlinNoise(x * 0.3f, z * 0.3f) * 0.06f - 0.03f; // Devour: flat floor so 2 cm bugs sit on it
            return edge * edge * n * 1.6f * pondFlat + bump;
        }

        // ---------------- static scenery ----------------
        public Biome biome;
        public MapDef map;
        public float foodGlow;
        int builtBiome = -1;
        float builtR = -1f;
        Transform sceneryRoot;

        /// <summary>Rebuilds terrain and scenery for a landscape (only when it changes).</summary>
        void SetBiome(int index)
        {
            if (index == builtBiome && Mathf.Approximately(R, builtR)) return;
            builtBiome = index;
            builtR = R;
            biome = Maps.Biomes[index];
            DestroyWithMeshes(sceneryRoot);
            DestroyWithMeshes(cloudRoot);
            clouds.Clear();
            BuildScenery(biome);
        }

        /// <summary>Scenery meshes are unique per map, so free them with their objects.</summary>
        static void DestroyWithMeshes(Transform root)
        {
            if (root == null) return;
            foreach (var mf in root.GetComponentsInChildren<MeshFilter>(true)) if (mf.sharedMesh != null) Destroy(mf.sharedMesh);
            Destroy(root.gameObject);
        }

        Mesh obstacleMesh;

        void BuildScenery(Biome bi)
        {
            var B = bi;
            var root = new GameObject("Scenery").transform;
            root.SetParent(transform, false);
            sceneryRoot = root;

            // Terrain
            var g = new MB();
            float ext = Huge ? 826f : R > 100f ? R + 80f * Big + 60f : Mathf.Max(130f, R + 200f), step = R > 100f ? 20f : 2.6f; // huge Devour world: ground reaches under the far forest
            Color g1 = B.g1, g2 = B.g2, g3 = B.g3;
            for (float x = -ext; x < ext; x += step)
                for (float z = -ext; z < ext; z += step)
                {
                    if (x * x + z * z > (ext + 4) * (ext + 4)) continue;
                    Vector3 a = new Vector3(x, Hills(x, z), z), b = new Vector3(x + step, Hills(x + step, z), z);
                    Vector3 c = new Vector3(x + step, Hills(x + step, z + step), z + step), d = new Vector3(x, Hills(x, z + step), z + step);
                    float nz = Mathf.PerlinNoise(x * 0.08f, z * 0.08f);
                    Color ca = Color.Lerp(g3, g2, nz) * (0.92f + Rand() * 0.08f);
                    Color cb = Color.Lerp(g1, g2, nz) * (0.92f + Rand() * 0.08f);
                    ca.a = cb.a = 1f;
                    g.Tri(Matrix4x4.identity, a, c, b, ca, Vector3.up);
                    g.Tri(Matrix4x4.identity, a, d, c, cb, Vector3.up);
                }
            var ground = MakeObj("Ground", g.Build("ground"), root, false);

            if (!Huge)
            {
            // Dirt ring just inside the hedge, so the edge reads clearly
            var ring = new MB();
            int segs = R > 100f ? 240 : 96;
            for (int i = 0; i < segs; i++)
            {
                float a0 = i * Mathf.PI * 2 / segs, a1 = (i + 1) * Mathf.PI * 2 / segs;
                Vector3 i0 = new Vector3(Mathf.Cos(a0), 0, Mathf.Sin(a0)), i1 = new Vector3(Mathf.Cos(a1), 0, Mathf.Sin(a1));
                Color dc = B.path * (0.9f + Rand() * 0.1f); dc.a = 1;
                Vector3 y = Vector3.up * 0.03f;
                ring.Tri(Matrix4x4.identity, i0 * (R - 0.9f * Big) + y, i1 * (R - 0.9f * Big) + y, i1 * (R + 0.4f * Big) + y, dc, Vector3.up);
                ring.Tri(Matrix4x4.identity, i0 * (R - 0.9f * Big) + y, i1 * (R + 0.4f * Big) + y, i0 * (R + 0.4f * Big) + y, dc, Vector3.up);
            }
            MakeObj("Path", ring.Build("path"), root, false);

            // Hedge of bushes around the arena + little fence posts
            var hedge = new MB();
            int bushes = Mathf.RoundToInt(130 * R / 30f / Big);
            for (int i = 0; i < bushes; i++)
            {
                float a = i * Mathf.PI * 2 / bushes + Rand(-0.01f, 0.01f);
                Vector3 p = new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a)) * (R + (1.1f + Rand(-0.2f, 0.4f)) * Big);
                Kit.Bush(hedge, Kit.TRS(p, Rand(0, 360), Rand(0.9f, 1.3f) * Big), 100 + i, B.hedge);
            }
            MakeObj("Hedge", hedge.Build("hedge"), root);

            }

            // Grass and flowers
            var gr = new MB();
            for (int i = 0; i < B.grassCount; i++)
            {
                float a = Rand(0, Mathf.PI * 2), rr = Mathf.Sqrt(Rand()) * 75f;
                Vector3 p = new Vector3(Mathf.Cos(a) * rr, 0, Mathf.Sin(a) * rr);
                if (rr < 2.5f || InPond(p, 0.5f)) continue;
                p.y = Hills(p.x, p.z);
                Kit.Grass(gr, p, 1000 + i, B.grass);
            }
            for (int i = 0; i < (B.flowers ? 450 : 0); i++)
            {
                float a = Rand(0, Mathf.PI * 2), rr = Mathf.Sqrt(Rand()) * 55f;
                Vector3 p = new Vector3(Mathf.Cos(a) * rr, 0, Mathf.Sin(a) * rr);
                p.y = Hills(p.x, p.z);
                Kit.Flower(gr, p, 5000 + i);
            }
            var grassGo = MakeObj("Grass", gr.Build("grass"), root, false);
            if (B.grassGlow > 0f) Tint(grassGo.GetComponent<Renderer>(), Color.white, B.grassGlow);

            if (!Huge)
            {
            // Forest outside the hedge
            var forest = new MB();
            for (int i = 0; i < 260; i++)
            {
                float a = Rand(0, Mathf.PI * 2), rr = Rand(R + 4f * Big, R + 75f * Big);
                Vector3 p = new Vector3(Mathf.Cos(a) * rr, 0, Mathf.Sin(a) * rr);
                if (InPond(p, 3f)) continue;
                p.y = Hills(p.x, p.z) - 0.1f;
                float s = Rand(1f, 1.8f) * (1f + (rr - R) / (90f * Big)) * Big;
                Props.TallProp(forest, Kit.TRS(p, Rand(0, 360), s), Rand() < 0.6f ? B.tall : B.tall2, 200 + i);
            }
            for (int i = 0; i < 40; i++)
            {
                float a = Rand(0, Mathf.PI * 2), rr = Rand(R + 3f * Big, R + 50f * Big);
                Vector3 p = new Vector3(Mathf.Cos(a) * rr, 0, Mathf.Sin(a) * rr);
                p.y = Hills(p.x, p.z);
                Props.RockProp(forest, Kit.TRS(p, Rand(0, 360), 1), B.rock, 700 + i, Rand(0.6f, 2.2f) * Big);
            }
            MakeObj("Forest", forest.Build("forest"), root);

            // Pond
            var pond = new MB();
            Vector3 pc = PondCenter;
            for (int i = 0; i < 14; i++)
            {
                float a0 = i * Mathf.PI * 2 / 14, a1 = (i + 1) * Mathf.PI * 2 / 14;
                float r0 = 7f + Mathf.Sin(i * 1.7f) * 0.8f, r1 = 7f + Mathf.Sin((i + 1) * 1.7f) * 0.8f;
                Vector3 c0 = pc + new Vector3(Mathf.Cos(a0) * r0, 0, Mathf.Sin(a0) * r0 * 0.7f), c1 = pc + new Vector3(Mathf.Cos(a1) * r1, 0, Mathf.Sin(a1) * r1 * 0.7f);
                Color wc = Color.Lerp(B.pond * 0.92f, B.pond * 1.08f, Rand()); wc.a = 1;
                pond.Tri(Matrix4x4.identity, pc, c0, c1, wc, Vector3.up);
                Kit.Rock(pond, Kit.TRS(c0 + (c0 - pc).normalized * 0.4f - Vector3.up * 0.25f, 0, 1), 900 + i, Rand(0.4f, 0.8f));
            }
            for (int i = 0; i < (B.pondGlow > 0.5f ? 0 : 5); i++) // lily pads
            {
                Vector3 lp = pc + new Vector3(Rand(-4, 4), 0.02f, Rand(-2.5f, 2.5f));
                Kit.Cone(pond, Kit.TRS(lp, Rand(0, 360), 1), 7, 0.45f, 0.45f, 0.02f, Skins.H("4CAF50"));
            }
            var pondGo = MakeObj("Pond", pond.Build("pond"), root, false);
            if (B.pondGlow > 0f) Tint(pondGo.GetComponent<Renderer>(), Color.white, B.pondGlow);
            pondGo.transform.position = new Vector3(0, 0.06f, 0);

            // Mountains on the horizon
            var mtn = new MB();
            for (int i = 0; i < 26; i++)
            {
                float a = i * Mathf.PI * 2 / 26 + Rand(-0.08f, 0.08f), rr = R > 100f ? R + Rand(150f, 190f) * Big * 0.5f : Rand(150f, 175f);
                Vector3 p = new Vector3(Mathf.Cos(a) * rr, -2f, Mathf.Sin(a) * rr);
                float h = Rand(28f, 55f) * Big, rad = Rand(22f, 34f) * Big;
                Color mc = Color.Lerp(B.mountain * 0.9f, B.mountain * 1.1f, Rand()); mc.a = 1;
                if (B.flatMountains)
                {
                    h *= 0.55f;
                    Kit.Cone(mtn, Kit.TRS(p, Rand(0, 360), 1), 7, rad, rad * 0.55f, h, mc, 0.12f, 50 + i, true);
                    Kit.Cone(mtn, Kit.TRS(p + Vector3.up * h, Rand(0, 360), 1), 7, rad * 0.56f, rad * 0.5f, 0.6f, B.cap, 0.08f, 80 + i, true);
                }
                else
                {
                    Kit.Cone(mtn, Kit.TRS(p, Rand(0, 360), 1), 7, rad, 0f, h, mc, 0.12f, 50 + i, false);
                    if (B.caps && h > 38f) Kit.Cone(mtn, Kit.TRS(p + Vector3.up * h * 0.72f, Rand(0, 360), 1), 7, rad * 0.29f, 0f, h * 0.29f, B.cap, 0.05f, 80 + i, true);
                }
            }
            MakeObj("Mountains", mtn.Build("mountains"), root, false);

            }

            // Clouds
            cloudRoot = new GameObject("Clouds").transform;
            cloudRoot.SetParent(transform, false);
            for (int i = 0; i < (Huge ? 0 : 12); i++)
            {
                var cmb = new MB();
                Kit.Cloud(cmb, Matrix4x4.identity, 300 + i);
                var c = MakeObj("Cloud", cmb.Build("cloud"), cloudRoot, false);
                Tint(c.GetComponent<Renderer>(), B.cloud);
                float a = Rand(0, Mathf.PI * 2), rr = Rand(20f, R + 90f) ;
                c.transform.position = new Vector3(Mathf.Cos(a) * rr, Rand(26f, 38f) * Big, Mathf.Sin(a) * rr);
                c.transform.rotation = Quaternion.Euler(0, Rand(0, 360), 0);
                c.transform.localScale = Vector3.one * Rand(1.2f, 2.2f) * Big;
                clouds.Add(c.transform);
            }
        }

        static Vector3 PondCenter => new Vector3(-(R + 18f), 0f, R);
        static bool InPond(Vector3 p, float margin) => Vector2.Distance(new Vector2(p.x, p.z), new Vector2(PondCenter.x, PondCenter.z)) < 8f + margin;

        // ---------------- per-game layout ----------------
        MB obMB;

        /// <summary>Builds a map: its landscape (if different) and an obstacle layout from the seed.
        /// The same seed and map give the same obstacles on every phone.</summary>
        public void NewLayout(int seed, int mapIndex) => NewLayout(seed, Maps.All[Mathf.Clamp(mapIndex, 0, Maps.All.Length - 1)]);

        public void NewLayout(int seed, MapDef def)
        {
            map = def;
            SetBiome(map.biome);
            rng = new System.Random(seed);
            if (layoutRoot != null) Destroy(layoutRoot.gameObject);
            if (obstacleMesh != null) Destroy(obstacleMesh);
            layoutRoot = new GameObject("Layout").transform;
            layoutRoot.SetParent(transform, false);
            obstacles.Clear();
            ClearFood();
            ClearButterflies();
            obMB = new MB();
            float d = map.density;

            switch (map.pattern)
            {
                case Pattern.Empty:
                    break;
                case Pattern.Scatter:
                    ScatterProps(Mathf.RoundToInt((9 + rng.Next(5)) * d), Mathf.RoundToInt((7 + rng.Next(4)) * d), 2 + rng.Next(2));
                    break;
                case Pattern.Ring:
                {
                    int n = 22; float rr = 15f, off = Rand(0, 6.28f);
                    for (int i = 0; i < n; i++)
                    {
                        if (i % (n / 4) == 0 || i % (n / 4) == 1) continue; // 4 gates
                        float a = off + i * Mathf.PI * 2 / n;
                        Vector2 p = new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * rr;
                        if (i % 3 == 0) PlaceTall(p); else PlaceRock(p, Rand(0.8f, 1.2f));
                    }
                    ScatterProps(3, 4, 1, 19f);
                    break;
                }
                case Pattern.Cross:
                {
                    float off = Rand(0, 90);
                    for (int k = 0; k < 4; k++)
                    {
                        Vector2 dir = Rot(Vector2.right, (off + k * 90) * Mathf.Deg2Rad);
                        for (float t = 8f; t < R - 4f; t += 1.1f)
                            if (t < 13f || t > 16.5f) PlaceWall(dir * t); // gap halfway along each arm
                    }
                    ScatterProps(5, 3, 0);
                    break;
                }
                case Pattern.Islands:
                {
                    int n = 4 + rng.Next(2); float off = Rand(0, 6.28f);
                    for (int k = 0; k < n; k++)
                    {
                        float a = off + k * Mathf.PI * 2 / n + Rand(-0.25f, 0.25f);
                        Vector2 c = new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * Rand(14f, 19f);
                        int m = 4 + rng.Next(3);
                        for (int q = 0; q < m; q++)
                        {
                            Vector2 p = c + Rand01Circle() * 2.6f;
                            if (q % 3 == 2) PlaceRock(p, Rand(0.7f, 1.1f)); else PlaceTall(p);
                        }
                    }
                    ScatterProps(2, 3, 1);
                    break;
                }
                case Pattern.Spiral:
                {
                    float off = Rand(0, 6.28f), dir = rng.Next(2) == 0 ? 1 : -1;
                    for (float t = 0; t < 1f; t += 0.035f)
                    {
                        float rr = Mathf.Lerp(9f, R - 4f, t), a = off + dir * t * Mathf.PI * 3.2f;
                        Vector2 p = new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * rr;
                        if (rng.Next(4) == 0) PlaceTall(p); else PlaceWall(p);
                    }
                    ScatterProps(2, 2, 0);
                    break;
                }
                case Pattern.Pillars:
                {
                    float step = 7.2f, off = Rand(0, 3f);
                    for (float x = -R; x <= R; x += step)
                        for (float z = -R; z <= R; z += step)
                        {
                            Vector2 p = new Vector2(x + off, z + off) + Rand01Circle() * 0.8f;
                            if (rng.Next(2) == 0) PlaceTall(p); else PlaceRock(p, Rand(0.8f, 1.3f));
                        }
                    break;
                }
                case Pattern.Walls:
                {
                    int walls = 7, tries = 0;
                    while (walls > 0 && tries++ < 60)
                    {
                        float a = Rand(0, 6.28f), rr = Rand(9f, R - 6f), yaw = Rand(0, 6.28f), len = Rand(5f, 9f);
                        Vector2 c = new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * rr, dir = Rot(Vector2.right, yaw);
                        bool ok = true;
                        for (float t = -len / 2; t <= len / 2; t += 1.1f) if (HitObstacle(c + dir * t, 2.2f) >= 0 || (c + dir * t).magnitude < 7f) ok = false;
                        if (!ok) continue;
                        for (float t = -len / 2; t <= len / 2; t += 1.1f) PlaceWall(c + dir * t);
                        walls--;
                    }
                    ScatterProps(3, 2, 0);
                    break;
                }
                case Pattern.Rows:
                {
                    float yaw = Rand(0, 3.14f);
                    foreach (float row in new[] { -19f, -11f, 11f, 19f })
                    {
                        int k = 0;
                        for (float t = -R; t <= R; t += 1.15f, k++)
                        {
                            if ((k + (int)row + 30) % 9 >= 6) continue; // gaps to slip through
                            Vector2 p = Rot(new Vector2(t, row), yaw);
                            if (k % 4 == 0) PlaceTall(p); else PlaceWall(p);
                        }
                    }
                    ScatterProps(2, 3, 0);
                    break;
                }
            }
            obstacleMesh = obMB.Build("obstacles");
            MakeObj("Obstacles", obstacleMesh, layoutRoot);
            obMB = null;
        }

        static Vector2 Rot(Vector2 v, float a) => new Vector2(v.x * Mathf.Cos(a) - v.y * Mathf.Sin(a), v.x * Mathf.Sin(a) + v.y * Mathf.Cos(a));
        Vector2 Rand01Circle() { float a = Rand(0, 6.28f), r = Mathf.Sqrt(Rand()); return new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * r; }

        /// <summary>Obstacles stay out of the centre (start area) and the hedge, and don't overlap.</summary>
        bool CanPlace(Vector2 p, float r, float gap = 0.25f)
        {
            if (p.magnitude < 7f || p.magnitude > R - 2.5f - r) return false;
            foreach (var o in obstacles) if ((o.p - p).magnitude < o.r + r + gap) return false;
            return true;
        }

        void PlaceTall(Vector2 p)
        {
            if (!CanPlace(p, 0.55f, 0.6f)) return;
            Props.TallProp(obMB, Kit.TRS(new Vector3(p.x, 0, p.y), Rand(0, 360), 1.15f), rng.Next(3) == 0 ? biome.tall2 : biome.tall, rng.Next(100000));
            obstacles.Add(new Obstacle(p, 0.55f));
        }

        void PlaceRock(Vector2 p, float s)
        {
            if (!CanPlace(p, s * 0.9f, 0.4f)) return;
            Props.RockProp(obMB, Kit.TRS(new Vector3(p.x, 0, p.y), Rand(0, 360), 1), biome.rock, rng.Next(100000), s);
            obstacles.Add(new Obstacle(p, s * 0.9f));
            if (biome.rock == Rocky.Grey && s > 1f) obstacles.Add(new Obstacle(p + new Vector2(s * 0.8f, -s * 0.3f), s * 0.4f));
        }

        void PlaceWall(Vector2 p)
        {
            if (!CanPlace(p, 0.5f, -0.4f)) return;
            Props.WallPiece(obMB, Kit.TRS(new Vector3(p.x, 0, p.y), Rand(0, 360), 1), biome, rng.Next(100000));
            obstacles.Add(new Obstacle(p, 0.5f));
        }

        void PlaceLog(Vector2 p)
        {
            float yaw = Rand(0, 180), len = Rand(3f, 4.5f);
            Vector3 axis = Quaternion.Euler(0, yaw, 0) * Vector3.right;
            Vector2 ax = new Vector2(axis.x, axis.z);
            if (!CanPlace(p + ax * len * 0.5f, 0.4f, 1f) || !CanPlace(p - ax * len * 0.5f, 0.4f, 1f) || !CanPlace(p, 0.4f, 1f)) return;
            Vector3 w = new Vector3(p.x, 0, p.y);
            int seedObj = rng.Next(100000);
            Kit.Cone(obMB, Matrix4x4.TRS(w + Vector3.up * 0.35f - axis * len * 0.5f, Quaternion.FromToRotation(Vector3.up, axis), Vector3.one), 7, 0.38f, 0.34f, len, biome.log, 0.12f, seedObj);
            Kit.Cone(obMB, Matrix4x4.TRS(w + Vector3.up * 0.35f + axis * (len * 0.5f - 0.02f), Quaternion.FromToRotation(Vector3.up, axis), Vector3.one), 7, 0.3f, 0.3f, 0.05f, Color.Lerp(biome.log, Color.white, 0.45f), 0.05f, seedObj);
            for (float s = -len * 0.5f; s <= len * 0.5f + 0.01f; s += 0.6f)
                obstacles.Add(new Obstacle(p + ax * s, 0.4f));
        }

        /// <summary>Random trees, rocks and logs with breathing room between them.</summary>
        void ScatterProps(int trees, int rocks, int logs, float minR = 7f)
        {
            int total = trees + rocks + logs, placed = 0, attempts = 0;
            while (placed < total && attempts++ < 500)
            {
                float a = Rand(0, Mathf.PI * 2), rr = Rand(minR, R - 4f);
                Vector2 p = new Vector2(Mathf.Cos(a) * rr, Mathf.Sin(a) * rr);
                bool ok = true;
                foreach (var o in obstacles) if (Vector2.Distance(o.p, p) < o.r + 4.5f) { ok = false; break; }
                if (!ok) continue;
                int before = obstacles.Count;
                if (placed < trees) PlaceTall(p);
                else if (placed < trees + rocks) PlaceRock(p, Rand(0.8f, 1.6f));
                else PlaceLog(p);
                if (obstacles.Count > before) placed++;
            }
        }

        static Vector2 RotXZ(Vector2 v, float a) => new Vector2(v.x * Mathf.Cos(a) - v.y * Mathf.Sin(a), v.x * Mathf.Sin(a) + v.y * Mathf.Cos(a));

        /// <summary>Distance-based collision test. Returns the obstacle hit, or -1.</summary>
        public int HitObstacle(Vector2 p, float radius)
        {
            for (int i = 0; i < obstacles.Count; i++)
                if ((obstacles[i].p - p).sqrMagnitude < (obstacles[i].r + radius) * (obstacles[i].r + radius)) return i;
            return -1;
        }

        public bool Blocked(Vector2 p, float radius) => p.magnitude > R - 0.6f - radius || HitObstacle(p, radius) >= 0;

        // ---------------- food ----------------
        public void ClearFood()
        {
            foreach (var f in foods) if (f.t) Destroy(f.t.gameObject);
            foods.Clear();
        }

        public Food SpawnFood(FoodKind kind, Snake avoid, float now)
        {
            return SpawnFood(kind, avoid == null ? null : new List<Snake> { avoid }, now);
        }

        /// <summary>Random free spot: away from obstacles, snakes' heads and bodies, and other food.</summary>
        public Vector2 FreeSpot(IList<Snake> avoid, float headGap = 4f)
        {
            Vector2 p = Vector2.zero;
            for (int tries = 0; tries < 80; tries++)
            {
                float a = Rand(0, Mathf.PI * 2), rr = Mathf.Sqrt(Rand()) * (R - 2.5f);
                p = new Vector2(Mathf.Cos(a) * rr, Mathf.Sin(a) * rr);
                if (HitObstacle(p, 1.3f) >= 0) continue;
                bool bad = false;
                if (avoid != null)
                    foreach (var s in avoid)
                    {
                        if (s == null || !s.alive) continue;
                        if ((s.HeadXZ - p).magnitude < headGap || s.Touches(p, 0.9f)) { bad = true; break; }
                    }
                if (bad) continue;
                foreach (var f in foods) if ((MathX.XZ(f.pos) - p).magnitude < 3f) { bad = true; break; }
                if (bad) continue;
                break;
            }
            return p;
        }

        // ---------------- safe starts: never spawn facing a rock or the hedge ----------------
        /// <summary>How far a snake could run straight from p in direction h before hitting something (max 14).</summary>
        public float ClearAhead(Vector2 p, float h, IList<Snake> avoid, float max = 14f)
        {
            Vector2 dir = new Vector2(Mathf.Sin(h), Mathf.Cos(h));
            for (float d = 0.5f; d <= max; d += 0.5f)
            {
                Vector2 q = p + dir * d;
                if (Blocked(q, 0.8f)) return d;
                if (avoid != null) foreach (var s in avoid) if (s != null && s.alive && s.Touches(q, 0.8f)) return d;
            }
            return max;
        }

        /// <summary>The direction with the longest clear run from p.</summary>
        public float BestHeading(Vector2 p, IList<Snake> avoid, out float clear)
        {
            float best = 0f; clear = -1f;
            float off = Rand(0f, Mathf.PI * 2f);
            for (int i = 0; i < 24; i++)
            {
                float h = off + i * Mathf.PI * 2f / 24f;
                float c = ClearAhead(p, h, avoid);
                if (c > clear + 0.01f) { clear = c; best = h; }
            }
            return best;
        }

        /// <summary>A start point well away from obstacles and snakes, facing the most open direction.</summary>
        public Vector2 SafeStart(IList<Snake> avoid, bool preferCentre, out float heading)
        {
            Vector2 bestP = Vector2.zero; float bestScore = -1f; heading = 0f;
            for (int t = 0; t < 40; t++)
            {
                Vector2 p = t == 0 && preferCentre ? Vector2.zero : FreeSpot(avoid, 6f);
                if (HitObstacle(p, 2.2f) >= 0 || p.magnitude > R - 4f) continue;
                float h = BestHeading(p, avoid, out float clear);
                float score = clear;
                if (avoid != null) foreach (var s in avoid) if (s != null && s.alive) score = Mathf.Min(score, (s.HeadXZ - p).magnitude * 0.8f);
                if (score > bestScore) { bestScore = score; bestP = p; heading = h; }
                if (clear >= 10f && score >= 8f) break;
            }
            if (bestScore < 0f) heading = BestHeading(bestP, avoid, out _);
            return bestP;
        }

        public Food SpawnFood(FoodKind kind, IList<Snake> avoid, float now)
        {
            Vector2 p = FreeSpot(avoid);
            return SpawnFoodAt(kind, nextFoodId++, p, now, Color.white);
        }

        /// <summary>Creates a food item with a known id (online: the host decides ids and places).</summary>
        public Food SpawnFoodAt(FoodKind kind, int id, Vector2 p, float now, Color orbColor, float scale = 1f)
        {
            if (id >= nextFoodId) nextFoodId = id + 1;
            bool power = IsPower(kind);
            Mesh mesh = kind == FoodKind.Golden ? goldMesh : kind == FoodKind.Orb ? orbMesh : power ? powerMesh[(int)kind - (int)FoodKind.Magnet] : appleMesh;
            var go = MakeObj(kind.ToString(), mesh, layoutRoot != null ? layoutRoot : transform);
            float y = kind == FoodKind.Orb ? 0.3f : power ? 0.65f : 0.45f;
            var food = new Food { scale = scale, id = id, kind = kind, t = go.transform, pos = new Vector3(p.x, y * scale, p.y), born = now, life = kind == FoodKind.Golden ? 9f : kind == FoodKind.Orb ? 25f : power ? 12f : 0f, phase = Rand(0, 6f) };
            go.transform.position = food.pos;
            if (kind == FoodKind.Golden) Tint(go.GetComponent<Renderer>(), Color.white, 0.35f);
            if (power) Tint(go.GetComponent<Renderer>(), Color.white, 0.3f);
            if (kind == FoodKind.Orb) { Tint(go.GetComponent<Renderer>(), orbColor, 0.5f); go.transform.localScale = Vector3.one * 0.3f; }
            foods.Add(food);
            if (kind != FoodKind.Orb) Burst(food.pos, kind == FoodKind.Golden ? Skins.H("FFE082") : Skins.H("FFFFFF"), 6, 2f * scale, 0.12f * scale);
            return food;
        }

        public static bool IsPower(FoodKind k) => k >= FoodKind.Magnet;

        /// <summary>The model used for a food kind (replays draw their own copies).</summary>
        public Mesh FoodMesh(FoodKind kind) => kind == FoodKind.Golden ? goldMesh : kind == FoodKind.Orb ? orbMesh : IsPower(kind) ? powerMesh[(int)kind - (int)FoodKind.Magnet] : appleMesh;

        public bool HasPower()
        {
            foreach (var f in foods) if (IsPower(f.kind)) return true;
            return false;
        }

        public Food FoodById(int id)
        {
            foreach (var f in foods) if (f.id == id) return f;
            return null;
        }

        public int NewFoodId() => nextFoodId++;

        public void RemoveFood(Food f)
        {
            foods.Remove(f);
            if (f.t) Destroy(f.t.gameObject);
        }

        // ---------------- butterflies ----------------
        public void ClearButterflies()
        {
            foreach (var b in butterflies) if (b.t) Destroy(b.t.gameObject);
            butterflies.Clear();
        }

        public void SpawnButterfly(float now)
        {
            float a = Rand(0, Mathf.PI * 2);
            var go = new GameObject("Butterfly");
            go.transform.SetParent(layoutRoot != null ? layoutRoot : transform, false);
            Color[] cols = { Skins.H("FF9800"), Skins.H("29B6F6"), Skins.H("EC407A"), Skins.H("FFEB3B"), Skins.H("AB47BC") };
            Color col = cols[rng.Next(cols.Length)];
            MakeObj("body", bodyMesh, go.transform, false);
            var wl = MakeObj("wingL", wingMesh, go.transform, false).transform;
            var wr = MakeObj("wingR", wingMesh, go.transform, false).transform;
            wr.localScale = new Vector3(-1, 1, 1);
            Tint(wl.GetComponent<Renderer>(), col, 0.25f);
            Tint(wr.GetComponent<Renderer>(), col, 0.25f);
            var b = new Butterfly
            {
                t = go.transform, wl = wl, wr = wr, born = now, phase = Rand(0, 6),
                pos = new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a)) * (R + 3f) + Vector3.up * 2.5f,
            };
            b.target = RandomAirPoint();
            butterflies.Add(b);
        }

        Vector3 RandomAirPoint()
        {
            float a = Rand(0, Mathf.PI * 2), rr = Mathf.Sqrt(Rand()) * (R - 4f);
            return new Vector3(Mathf.Cos(a) * rr, Rand(0.7f, 1.4f), Mathf.Sin(a) * rr);
        }

        public void RemoveButterfly(Butterfly b)
        {
            butterflies.Remove(b);
            if (b.t) Destroy(b.t.gameObject);
        }

        // ---------------- particles ----------------
        public void Burst(Vector3 at, Color col, int count, float speed, float size = 0.16f)
        {
            for (int i = 0; i < count; i++)
            {
                Bit b = null;
                foreach (var x in bits) if (!x.on) { b = x; break; }
                if (b == null) return;
                b.on = true;
                b.t.gameObject.SetActive(true);
                b.t.position = at;
                b.vel = new Vector3(Rand(-1, 1), Rand(0.6f, 1.6f), Rand(-1, 1)) * speed;
                b.spin = new Vector3(Rand(-400, 400), Rand(-400, 400), Rand(-400, 400));
                b.max = b.life = Rand(0.5f, 0.9f);
                b.size = size * Rand(0.7f, 1.3f);
                b.grav = 9f;
                b.t.localScale = Vector3.one * b.size;
                Tint(b.t.GetComponent<Renderer>(), col, 0.2f);
            }
        }

        /// <summary>A single slow particle for cosmetic trails. rise &lt; 0 falls, &gt; 0 floats up.</summary>
        public void Puff(Vector3 at, Color col, float size, float rise, float life, float glow)
        {
            Bit b = null;
            foreach (var x in bits) if (!x.on) { b = x; break; }
            if (b == null) return;
            b.on = true;
            b.t.gameObject.SetActive(true);
            b.t.position = at;
            b.vel = new Vector3(Rand(-0.3f, 0.3f), rise, Rand(-0.3f, 0.3f));
            b.spin = new Vector3(Rand(-200, 200), Rand(-200, 200), Rand(-200, 200));
            b.max = b.life = life * Rand(0.8f, 1.2f);
            b.size = size * Rand(0.8f, 1.2f);
            b.grav = rise < 0 ? 1.5f : 0f;
            b.t.localScale = Vector3.one * b.size;
            Tint(b.t.GetComponent<Renderer>(), col, glow);
        }

        // ---------------- per-frame ----------------
        public void Tick(float dt, float now, bool gameplay)
        {
            foreach (var c in clouds)
            {
                c.position += new Vector3(0.6f, 0, 0.25f) * dt;
                c.position += new Vector3(0.6f, 0, 0.25f) * dt * (Big - 1f);
                if (c.position.x > R + 100f) c.position -= new Vector3(2f * R + 200f, 0, R * 0.8f);
            }

            for (int i = foods.Count - 1; i >= 0; i--)
            {
                var f = foods[i];
                float age = now - f.born;
                float pop = Mathf.Clamp01(age * 4f);
                float s = pop < 1 ? Mathf.Sin(pop * Mathf.PI * 0.5f) * 1.15f : 1f;
                if (f.kind == FoodKind.Golden) s *= 1.15f;
                if (f.kind == FoodKind.Orb) s *= 0.3f;
                f.t.localScale = Vector3.one * s * f.scale;
                f.t.position = f.pos + Vector3.up * (Mathf.Sin(now * 2.5f + f.phase) * 0.12f * f.scale);
                f.t.rotation = Quaternion.Euler(0, now * 60f + f.phase * 50f, 0);
                if (f.kind == FoodKind.Apple && foodGlow > 0.01f) Tint(f.t.GetComponent<Renderer>(), Color.white, foodGlow);
                if (f.life > 0)
                {
                    float left = f.life - age;
                    if (left < 2.5f) f.t.gameObject.SetActive(Mathf.Repeat(left, 0.3f) > 0.12f);
                    if (left <= 0) { if (f.kind == FoodKind.Golden) Burst(f.pos, Skins.H("FFE082"), 8, 2.5f, 0.1f); RemoveFood(f); }
                }
            }

            for (int i = butterflies.Count - 1; i >= 0; i--)
            {
                var b = butterflies[i];
                float age = now - b.born;
                if (age > 16f) b.leaving = true;
                if (b.leaving && b.target.magnitude < R + 10f)
                    b.target = new Vector3(b.pos.x, 0, b.pos.z).normalized * (R + 20f) + Vector3.up * 5f;
                if (!b.leaving && (b.target - b.pos).magnitude < 1.2f) b.target = RandomAirPoint();
                Vector3 want = (b.target - b.pos).normalized * 3.2f;
                want += new Vector3(Mathf.Sin(now * 3.1f + b.phase), Mathf.Sin(now * 5.3f + b.phase) * 0.8f, Mathf.Cos(now * 2.7f + b.phase)) * 1.5f;
                b.vel = Vector3.Lerp(b.vel, want, MathX.Damp(2.5f, dt));
                b.pos += b.vel * dt;
                b.pos.y = Mathf.Max(0.5f, b.pos.y);
                b.t.position = b.pos;
                if (Rand() < dt * 7f) Puff(b.pos + Vector3.down * 0.1f, Color.Lerp(Color.white, Skins.H("FFF59D"), Rand()), 0.07f, -0.3f, 0.7f, 1f); // sparkle trail so they're easy to spot
                Vector3 flat = new Vector3(b.vel.x, 0, b.vel.z);
                if (flat.sqrMagnitude > 0.01f) b.t.rotation = Quaternion.Slerp(b.t.rotation, Quaternion.LookRotation(flat), MathX.Damp(6f, dt));
                float flap = Mathf.Sin(now * 22f + b.phase) * 55f;
                b.wl.localRotation = Quaternion.Euler(0, 0, flap);
                b.wr.localRotation = Quaternion.Euler(0, 0, -flap);
                if (b.leaving && new Vector2(b.pos.x, b.pos.z).magnitude > R + 15f) RemoveButterfly(b);
            }

            foreach (var b in bits)
            {
                if (!b.on) continue;
                b.life -= dt;
                if (b.life <= 0) { b.on = false; b.t.gameObject.SetActive(false); continue; }
                b.vel += Vector3.down * b.grav * dt;
                Vector3 p = b.t.position + b.vel * dt;
                if (p.y < 0.05f) { p.y = 0.05f; b.vel = new Vector3(b.vel.x * 0.6f, -b.vel.y * 0.4f, b.vel.z * 0.6f); }
                b.t.position = p;
                b.t.Rotate(b.spin * dt);
                b.t.localScale = Vector3.one * b.size * Mathf.Clamp01(b.life / b.max * 1.5f);
            }
        }
    }
}
