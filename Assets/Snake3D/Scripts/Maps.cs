using UnityEngine;

namespace Snake3D
{
    public enum Tall { Pine, Round, Autumn, SnowPine, Cactus, DeadTree, Willow, Lollipop, Palm, Mushroom, Blossom }
    public enum Rocky { Grey, Pumpkin, Ice, Sandstone, Lava, Mossy, Gumdrop, BeachRock }
    public enum Pattern { Scatter, Ring, Cross, Islands, Spiral, Pillars, Walls, Rows, Empty }

    /// <summary>Look of a map: ground, sky, light, props.</summary>
    public class Biome
    {
        public string name;
        public Color g1, g2, g3, grass, sky, sun, ambSky, ambEq, ambGround, hedge, path, pond, mountain, cap, cloud, log;
        public float sunI = 1.05f, pondGlow, grassGlow;
        public bool flowers = true, caps = true, flatMountains;
        public int grassCount = 2600;
        public Tall tall, tall2;
        public Rocky rock;
    }

    public class MapDef
    {
        public string name;
        public int biome;
        public Pattern pattern;
        public float density = 1f;
        public MapDef(string n, int b, Pattern p, float d = 1f) { name = n; biome = b; pattern = p; density = d; }
    }

    public static class Maps
    {
        static Color H(string h) => Skins.H(h);

        public static readonly Biome[] Biomes =
        {
            new Biome { name = "Meadow", g1 = H("78C04A"), g2 = H("9AD15A"), g3 = H("5FA63E"), grass = H("5EA83C"), sky = H("9CD2EE"), sun = H("FFF1D6"),
                ambSky = H("9FC4E0"), ambEq = H("8DB08A"), ambGround = H("5E7A4A"), hedge = H("4C9A3C"), path = H("C8A26B"), pond = H("4BB4E0"),
                mountain = H("7A98A6"), cap = Color.white, cloud = Color.white, log = H("8B5E3C"), tall = Tall.Pine, tall2 = Tall.Round, rock = Rocky.Grey },
            new Biome { name = "Autumn", g1 = H("A9B046"), g2 = H("C2B252"), g3 = H("8E9A3C"), grass = H("A08F3A"), sky = H("EBCB9E"), sun = H("FFE1B0"),
                ambSky = H("E3C49C"), ambEq = H("B59A6A"), ambGround = H("6E5A3A"), hedge = H("B5652E"), path = H("A9784A"), pond = H("5A9FC0"),
                mountain = H("9A7E6A"), cap = H("F3E6D8"), cloud = H("FFF3E0"), log = H("7A4A2A"), tall = Tall.Autumn, tall2 = Tall.Pine, rock = Rocky.Pumpkin },
            new Biome { name = "Snow", g1 = H("CAD8E4"), g2 = H("D6E2EC"), g3 = H("BCCCDA"), grass = H("C9D8E2"), sky = H("BCD0E2"), sun = H("FFFFFF"), sunI = 0.95f,
                ambSky = H("C8DCEE"), ambEq = H("B8C8D6"), ambGround = H("9AA8B4"), hedge = H("6F9A84"), path = H("B8D4E8"), pond = H("A8D8F0"), pondGlow = 0.1f,
                mountain = H("B4C6D4"), cap = Color.white, cloud = Color.white, log = H("6E4B2E"), flowers = false, grassCount = 900, tall = Tall.SnowPine, tall2 = Tall.SnowPine, rock = Rocky.Ice },
            new Biome { name = "Desert", g1 = H("D2A868"), g2 = H("DBB67A"), g3 = H("C09456"), grass = H("B8A25A"), sky = H("E8C894"), sun = H("FFE8C0"), sunI = 1.15f,
                ambSky = H("F0D2A6"), ambEq = H("D6B488"), ambGround = H("A88A5E"), hedge = H("9BAA5A"), path = H("C79A5C"), pond = H("3FB8C8"),
                mountain = H("C9875A"), cap = H("D99A66"), cloud = H("FFF8EC"), log = H("9C7A54"), flowers = false, grassCount = 700, caps = false, flatMountains = true,
                tall = Tall.Cactus, tall2 = Tall.Palm, rock = Rocky.Sandstone },
            new Biome { name = "Volcano", g1 = H("6A5850"), g2 = H("7E685C"), g3 = H("58483F"), grass = H("6E6A3A"), sky = H("8C5A4A"), sun = H("FFB37A"), sunI = 0.95f,
                ambSky = H("8A5A50"), ambEq = H("6A4A40"), ambGround = H("3A2A26"), hedge = H("4A4A3A"), path = H("3A302C"), pond = H("FF6A1A"), pondGlow = 0.9f,
                mountain = H("4A3A36"), cap = H("FF7A2A"), cloud = H("7A6A66"), log = H("2E2622"), flowers = false, grassCount = 600, tall = Tall.DeadTree, tall2 = Tall.DeadTree, rock = Rocky.Lava },
            new Biome { name = "Swamp", g1 = H("5E7F45"), g2 = H("6E8C4E"), g3 = H("4E6C3A"), grass = H("4E7A36"), sky = H("A9BFA2"), sun = H("E8F0D0"), sunI = 0.9f,
                ambSky = H("9AB096"), ambEq = H("7A9070"), ambGround = H("4A5A40"), hedge = H("3E5E32"), path = H("6E5E3E"), pond = H("5E7E5A"),
                mountain = H("6A7E6A"), cap = H("DDE6D6"), cloud = H("E6EEE0"), log = H("5A4630"), tall = Tall.Willow, tall2 = Tall.Mushroom, rock = Rocky.Mossy },
            new Biome { name = "Candy", g1 = H("E29CC0"), g2 = H("EAB0CE"), g3 = H("94D2B6"), grass = H("6CC8A0"), sky = H("EFB2D4"), sun = H("FFFFFF"),
                ambSky = H("FFD0EA"), ambEq = H("E8C8F0"), ambGround = H("C89AC0"), hedge = H("FF8AC0"), path = H("FFFFFF"), pond = H("8AD8FF"), pondGlow = 0.2f,
                mountain = H("D8A8F0"), cap = Color.white, cloud = Color.white, log = H("C8865A"), tall = Tall.Lollipop, tall2 = Tall.Lollipop, rock = Rocky.Gumdrop },
            new Biome { name = "Night", g1 = H("3E6E46"), g2 = H("4A7E50"), g3 = H("345E3C"), grass = H("3E7A44"), sky = H("1B2648"), sun = H("9FB4FF"), sunI = 0.45f,
                ambSky = H("2A3A6A"), ambEq = H("2A3E4A"), ambGround = H("1A2420"), hedge = H("2E5A3A"), path = H("6A6A8A"), pond = H("3A5A9A"), pondGlow = 0.25f,
                mountain = H("2A3450"), cap = H("C8D4F0"), cloud = H("4A5070"), log = H("4A3A2A"), grassGlow = 0.12f, tall = Tall.Pine, tall2 = Tall.Round, rock = Rocky.Grey },
            new Biome { name = "Beach", g1 = H("D6BA84"), g2 = H("DEC692"), g3 = H("C6A872"), grass = H("A8C060"), sky = H("86CAE6"), sun = H("FFF6E0"), sunI = 1.15f,
                ambSky = H("A6DCF0"), ambEq = H("D8D0A8"), ambGround = H("A89A70"), hedge = H("6AAE4A"), path = H("FFFFFF"), pond = H("2EC4D6"),
                mountain = H("6AA6A0"), cap = Color.white, cloud = Color.white, log = H("A68A64"), flowers = false, grassCount = 900, tall = Tall.Palm, tall2 = Tall.Palm, rock = Rocky.BeachRock },
            new Biome { name = "Mushroom", g1 = H("7FB06A"), g2 = H("92BE78"), g3 = H("6A9C5A"), grass = H("6EA858"), sky = H("BCAEE0"), sun = H("FFF0F8"),
                ambSky = H("C0B0E0"), ambEq = H("9AA890"), ambGround = H("5A6A4E"), hedge = H("5A8A4A"), path = H("B89A7A"), pond = H("7AB8E8"), grassGlow = 0.05f,
                mountain = H("8A86AA"), cap = Color.white, cloud = Color.white, log = H("7A5A3A"), tall = Tall.Mushroom, tall2 = Tall.Mushroom, rock = Rocky.Mossy },
            new Biome { name = "Blossom", g1 = H("88C068"), g2 = H("9ACC78"), g3 = H("74AE58"), grass = H("7CBE5A"), sky = H("F4CCDA"), sun = H("FFF4F0"),
                ambSky = H("F4D4E0"), ambEq = H("C8D0B0"), ambGround = H("7A8A60"), hedge = H("5EA84A"), path = H("E8C8B0"), pond = H("7AC8F0"),
                mountain = H("A8A0C0"), cap = Color.white, cloud = Color.white, log = H("8B5E3C"), tall = Tall.Blossom, tall2 = Tall.Round, rock = Rocky.Grey },
            // 11: Devour's garden-town-city (not in the random map list)
            new Biome { name = "Town", g1 = H("78C04A"), g2 = H("8CCB55"), g3 = H("66B040"), grass = H("5EA83C"), sky = H("9CD2EE"), sun = H("FFF1D6"),
                ambSky = H("9FC4E0"), ambEq = H("8DB08A"), ambGround = H("5E7A4A"), hedge = H("4C9A3C"), path = H("B8B8B0"), pond = H("4BB4E0"),
                mountain = H("7A98A6"), cap = Color.white, cloud = Color.white, log = H("8B5E3C"), grassCount = 1400, tall = Tall.Round, tall2 = Tall.Pine, rock = Rocky.Grey },
        };


        public static readonly MapDef[] All =
        {
            new MapDef("Sunny Meadow", 0, Pattern.Scatter),
            new MapDef("Stone Circle", 0, Pattern.Ring),
            new MapDef("Orchard Rows", 0, Pattern.Rows),
            new MapDef("Autumn Woods", 1, Pattern.Scatter, 1.3f),
            new MapDef("Pumpkin Patch", 1, Pattern.Pillars),
            new MapDef("Frozen Fjord", 2, Pattern.Islands),
            new MapDef("Ice Maze", 2, Pattern.Walls),
            new MapDef("Dune Sea", 3, Pattern.Scatter, 0.8f),
            new MapDef("Canyon Cross", 3, Pattern.Cross),
            new MapDef("Lava Fields", 4, Pattern.Scatter),
            new MapDef("Ember Spiral", 4, Pattern.Spiral),
            new MapDef("Misty Bog", 5, Pattern.Islands),
            new MapDef("Willow Walls", 5, Pattern.Walls),
            new MapDef("Candy Garden", 6, Pattern.Scatter),
            new MapDef("Gumdrop Ring", 6, Pattern.Ring),
            new MapDef("Moonlit Glade", 7, Pattern.Scatter),
            new MapDef("Midnight Spiral", 7, Pattern.Spiral),
            new MapDef("Palm Beach", 8, Pattern.Scatter, 0.9f),
            new MapDef("Tide Pools", 8, Pattern.Pillars),
            new MapDef("Toadstool Grove", 9, Pattern.Scatter, 1.2f),
            new MapDef("Fairy Ring", 9, Pattern.Ring),
            new MapDef("Blossom Valley", 10, Pattern.Scatter),
            new MapDef("Cherry Cross", 10, Pattern.Cross),
            new MapDef("Garden Rows", 10, Pattern.Rows),
        };

        public static int Random() => UnityEngine.Random.Range(0, All.Length);
        /// <summary>The map picked in the Classic setup, or a random one.</summary>
        public static int Chosen() => Save.SoloMap >= 0 ? Save.SoloMap : Random();
    }

    /// <summary>Low-poly props for the different landscapes.</summary>
    public static class Props
    {
        static Color H(string h) => Skins.H(h);
        static float R01(System.Random r) => (float)r.NextDouble();

        public static void TallProp(MB mb, Matrix4x4 m, Tall t, int seed)
        {
            var r = new System.Random(seed);
            switch (t)
            {
                case Tall.Pine: Kit.PineTree(mb, m, seed); break;
                case Tall.Round: Kit.RoundTree(mb, m, seed); break;
                case Tall.Autumn: RoundTree(mb, m, seed, R01(r) < 0.5f ? H("E0662A") : R01(r) < 0.5f ? H("F2A33A") : H("C2402E")); break;
                case Tall.Blossom: RoundTree(mb, m, seed, R01(r) < 0.6f ? H("F8B4CC") : H("FFD6E4")); break;
                case Tall.SnowPine:
                {
                    float s = 0.85f + R01(r) * 0.5f;
                    Kit.Cone(mb, m * Matrix4x4.Scale(Vector3.one * s), 6, 0.28f, 0.2f, 1.1f, H("5E4A3A"), 0.1f, seed);
                    for (int i = 0; i < 3; i++)
                    {
                        float y = 0.8f + i * 0.85f, rad = 1.5f - i * 0.38f;
                        var tm = m * Matrix4x4.TRS(new Vector3(0, y * s, 0), Quaternion.Euler(0, i * 23, 0), Vector3.one * s);
                        Kit.Cone(mb, tm, 7, rad, 0f, 1.5f, H("2F6E4A"), 0.15f, seed + i);
                        Kit.Cone(mb, tm * Matrix4x4.TRS(new Vector3(0, 0.75f, 0), Quaternion.identity, Vector3.one), 7, rad * 0.52f, 0f, 0.76f, Color.white, 0.05f, seed + i + 9);
                    }
                    break;
                }
                case Tall.Cactus:
                {
                    Color g = Color.Lerp(H("4E9A4A"), H("6AAE52"), R01(r));
                    float h = 2f + R01(r) * 0.8f;
                    Kit.Cone(mb, m, 7, 0.32f, 0.3f, h, g, 0.12f, seed);
                    Kit.Ico(mb, m * Matrix4x4.TRS(new Vector3(0, h, 0), Quaternion.identity, Vector3.one * 0.3f), 1, g, 0f, 0.1f, seed);
                    for (int s = -1; s <= 1; s += 2)
                    {
                        if (R01(r) < 0.25f) continue;
                        float ay = 0.8f + R01(r) * 0.6f;
                        Kit.Cone(mb, m * Matrix4x4.TRS(new Vector3(0.25f * s, ay, 0), Quaternion.Euler(0, 0, -90 * s), Vector3.one), 6, 0.17f, 0.17f, 0.45f, g, 0.1f, seed + s);
                        Kit.Cone(mb, m * Matrix4x4.TRS(new Vector3(0.68f * s, ay - 0.05f, 0), Quaternion.identity, Vector3.one), 6, 0.17f, 0.15f, 0.7f, g, 0.1f, seed + s + 3);
                        Kit.Ico(mb, m * Matrix4x4.TRS(new Vector3(0.68f * s, ay + 0.65f, 0), Quaternion.identity, Vector3.one * 0.15f), 0, g, 0f, 0.1f, seed);
                    }
                    if (R01(r) < 0.4f) Kit.Ico(mb, m * Matrix4x4.TRS(new Vector3(0, h + 0.28f, 0), Quaternion.identity, Vector3.one * 0.12f), 0, H("F06292"), 0f, 0f, seed);
                    break;
                }
                case Tall.DeadTree:
                {
                    Color c = Color.Lerp(H("2E2622"), H("4A3E36"), R01(r));
                    Kit.Cone(mb, m, 6, 0.32f, 0.12f, 2.6f, c, 0.12f, seed);
                    for (int i = 0; i < 4; i++)
                    {
                        float yaw = i * 90 + R01(r) * 40, y = 1.2f + i * 0.35f;
                        Kit.Cone(mb, m * Matrix4x4.TRS(new Vector3(0, y, 0), Quaternion.Euler(0, yaw, 55), Vector3.one), 5, 0.08f, 0.02f, 1.0f - i * 0.12f, c, 0.1f, seed + i);
                    }
                    if (R01(r) < 0.5f) Kit.Ico(mb, m * Matrix4x4.TRS(new Vector3(0, 0.1f, 0), Quaternion.identity, new Vector3(0.6f, 0.15f, 0.6f)), 0, H("FF7A2A"), 0f, 0.2f, seed);
                    break;
                }
                case Tall.Willow:
                {
                    Kit.Cone(mb, m, 6, 0.35f, 0.25f, 1.8f, H("5A4630"), 0.1f, seed);
                    Color g = Color.Lerp(H("5E7E3A"), H("7A9A4A"), R01(r));
                    Kit.Ico(mb, m * Matrix4x4.TRS(new Vector3(0, 2.4f, 0), Quaternion.identity, new Vector3(1.8f, 1.0f, 1.8f)), 1, g, 0.2f, 0.18f, seed);
                    for (int i = 0; i < 9; i++)
                    {
                        float a = i * Mathf.PI * 2 / 9;
                        Kit.Cone(mb, m * Matrix4x4.TRS(new Vector3(Mathf.Cos(a) * 1.5f, 2.3f, Mathf.Sin(a) * 1.5f), Quaternion.Euler(180, 0, 0), Vector3.one), 5, 0.22f, 0.02f, 1.3f + R01(r) * 0.5f, g * 0.92f, 0.15f, seed + i);
                    }
                    break;
                }
                case Tall.Lollipop:
                {
                    Color[] cs = { H("FF5C8A"), H("FFB13B"), H("7C6CFF"), H("3CC8A0"), H("FF7043") };
                    Color c1 = cs[r.Next(cs.Length)], c2 = Color.white;
                    Kit.Cone(mb, m, 6, 0.07f, 0.07f, 2.1f, Color.white, 0.03f, seed);
                    var dm = m * Matrix4x4.TRS(new Vector3(0, 2.6f, -0.1f), Quaternion.Euler(90, 0, 0), Vector3.one);
                    Kit.Cone(mb, dm, 12, 0.75f, 0.75f, 0.2f, c1, 0.05f, seed);
                    Kit.Cone(mb, dm * Matrix4x4.TRS(new Vector3(0, -0.01f, 0), Quaternion.identity, Vector3.one), 12, 0.5f, 0.5f, 0.22f, c2, 0.02f, seed + 1);
                    Kit.Cone(mb, dm * Matrix4x4.TRS(new Vector3(0, -0.02f, 0), Quaternion.identity, Vector3.one), 12, 0.26f, 0.26f, 0.24f, c1, 0.02f, seed + 2);
                    break;
                }
                case Tall.Palm:
                {
                    float lean = (R01(r) - 0.5f) * 0.6f;
                    Vector3 p = Vector3.zero;
                    for (int i = 0; i < 7; i++)
                    {
                        Kit.Cone(mb, m * Matrix4x4.TRS(p, Quaternion.Euler(0, 0, -lean * 30 * i / 6f), Vector3.one), 6, 0.26f - i * 0.015f, 0.24f - i * 0.015f, 0.5f, i % 2 == 0 ? H("A57C52") : H("8C6440"), 0.06f, seed + i);
                        p += new Vector3(lean * 0.12f * i, 0.48f, 0);
                    }
                    for (int i = 0; i < 7; i++)
                    {
                        float a = i * Mathf.PI * 2 / 7 + R01(r) * 0.3f;
                        Vector3 d = new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a));
                        Vector3 side = new Vector3(-d.z, 0, d.x) * 0.3f;
                        Vector3 mid = p + d * 1.1f + Vector3.up * 0.25f, tip = p + d * 2.1f - Vector3.up * 0.5f;
                        Color g = Color.Lerp(H("3E9A3A"), H("5CB848"), R01(r));
                        mb.Tri(m, p, mid + side, mid - side, g, Vector3.up);
                        mb.Tri(m, mid + side, tip, mid - side, g * 0.9f, Vector3.up);
                    }
                    for (int i = 0; i < 3; i++)
                        Kit.Ico(mb, m * Matrix4x4.TRS(p + new Vector3(Mathf.Cos(i * 2.1f) * 0.22f, -0.15f, Mathf.Sin(i * 2.1f) * 0.22f), Quaternion.identity, Vector3.one * 0.14f), 0, H("6D4C2F"), 0f, 0.1f, seed + i);
                    break;
                }
                case Tall.Mushroom:
                {
                    float s = 0.8f + R01(r) * 0.6f;
                    Color capC = R01(r) < 0.6f ? H("E53935") : R01(r) < 0.5f ? H("8E6CE0") : H("F59E2A");
                    Kit.Cone(mb, m * Matrix4x4.Scale(Vector3.one * s), 7, 0.32f, 0.26f, 1.5f, H("F5EEE0"), 0.06f, seed);
                    var cm = m * Matrix4x4.TRS(new Vector3(0, 1.5f * s, 0), Quaternion.identity, new Vector3(1.35f, 0.75f, 1.35f) * s);
                    Kit.Ico(mb, cm, 1, capC, 0.05f, 0.1f, seed);
                    for (int i = 0; i < 7; i++)
                    {
                        float a = i * 0.9f + R01(r), up = 0.45f + R01(r) * 0.45f;
                        Vector3 d = new Vector3(Mathf.Cos(a) * Mathf.Sqrt(1 - up * up), up, Mathf.Sin(a) * Mathf.Sqrt(1 - up * up));
                        Kit.Ico(mb, cm * Matrix4x4.TRS(d * 0.98f, Quaternion.identity, new Vector3(0.14f, 0.2f, 0.14f)), 0, Color.white, 0f, 0.05f, seed + i);
                    }
                    break;
                }
            }
        }

        static void RoundTree(MB mb, Matrix4x4 m, int seed, Color foliage)
        {
            var r = new System.Random(seed);
            float s = 0.85f + R01(r) * 0.45f;
            Kit.Cone(mb, m * Matrix4x4.Scale(Vector3.one * s), 6, 0.25f, 0.18f, 1.8f, H("7A5232"), 0.1f, seed);
            Kit.Ico(mb, m * Matrix4x4.TRS(new Vector3(0, 2.6f * s, 0), Quaternion.identity, new Vector3(1.5f, 1.3f, 1.5f) * s), 1, foliage, 0.22f, 0.2f, seed);
            Kit.Ico(mb, m * Matrix4x4.TRS(new Vector3(0.7f * s, 2.1f * s, 0.2f * s), Quaternion.identity, Vector3.one * 0.9f * s), 1, foliage, 0.25f, 0.2f, seed + 5);
            Kit.Ico(mb, m * Matrix4x4.TRS(new Vector3(-0.6f * s, 2.2f * s, -0.3f * s), Quaternion.identity, Vector3.one * 0.85f * s), 1, foliage, 0.25f, 0.2f, seed + 9);
        }

        /// <summary>A rock-like obstacle of roughly the given size.</summary>
        public static void RockProp(MB mb, Matrix4x4 m, Rocky k, int seed, float size)
        {
            var r = new System.Random(seed);
            switch (k)
            {
                case Rocky.Grey: Kit.Rock(mb, m, seed, size); break;
                case Rocky.Mossy:
                    Kit.Rock(mb, m, seed, size);
                    Kit.Ico(mb, m * Matrix4x4.TRS(new Vector3(0, size * 0.62f, 0), Quaternion.identity, new Vector3(size * 0.7f, size * 0.18f, size * 0.6f)), 1, H("5E8A3A"), 0.2f, 0.15f, seed);
                    break;
                case Rocky.Sandstone:
                    Kit.Ico(mb, m * Matrix4x4.TRS(new Vector3(0, size * 0.3f, 0), Quaternion.Euler(0, seed % 90, 0), new Vector3(size, size * 0.6f, size * 0.85f)), 1, H("D49A62"), 0.18f, 0.12f, seed);
                    Kit.Ico(mb, m * Matrix4x4.TRS(new Vector3(0.1f, size * 0.75f, 0), Quaternion.Euler(0, seed % 70, 0), new Vector3(size * 0.75f, size * 0.4f, size * 0.65f)), 1, H("E0AE76"), 0.18f, 0.12f, seed + 1);
                    break;
                case Rocky.BeachRock:
                    Kit.Ico(mb, m * Matrix4x4.TRS(new Vector3(0, size * 0.3f, 0), Quaternion.Euler(0, seed % 90, 0), new Vector3(size, size * 0.65f, size * 0.9f)), 1, H("A8A49A"), 0.25f, 0.15f, seed);
                    for (int i = 0; i < 2; i++)
                        Kit.Ico(mb, m * Matrix4x4.TRS(new Vector3(size * (0.6f + i * 0.3f), 0.08f, size * (0.5f - i)), Quaternion.Euler(0, i * 60, 0), new Vector3(0.18f, 0.06f, 0.14f)), 0, i == 0 ? H("FF8A80") : H("FFF3E0"), 0f, 0.1f, seed + i);
                    break;
                case Rocky.Pumpkin:
                {
                    float s = size * 0.9f;
                    Color o = Color.Lerp(H("F57C00"), H("FF9800"), R01(r));
                    for (int i = 0; i < 6; i++)
                    {
                        float a = i * Mathf.PI * 2 / 6;
                        Kit.Ico(mb, m * Matrix4x4.TRS(new Vector3(Mathf.Cos(a) * s * 0.28f, s * 0.42f, Mathf.Sin(a) * s * 0.28f), Quaternion.Euler(0, -a * Mathf.Rad2Deg, 0), new Vector3(s * 0.4f, s * 0.42f, s * 0.28f)), 1, o, 0.03f, 0.1f, seed + i);
                    }
                    Kit.Cone(mb, m * Matrix4x4.TRS(new Vector3(0, s * 0.78f, 0), Quaternion.Euler(0, 0, 12), Vector3.one), 5, 0.06f, 0.04f, 0.25f, H("5D6B2E"), 0.05f, seed);
                    break;
                }
                case Rocky.Ice:
                    for (int i = 0; i < 4; i++)
                    {
                        float a = i * 1.6f + seed % 7, tilt = i == 0 ? 0 : 25;
                        Color c = Color.Lerp(H("B3E5FC"), H("E1F5FE"), R01(r));
                        Kit.Cone(mb, m * Matrix4x4.TRS(new Vector3(Mathf.Cos(a) * size * 0.3f * (i > 0 ? 1 : 0), 0, Mathf.Sin(a) * size * 0.3f * (i > 0 ? 1 : 0)), Quaternion.Euler(tilt * Mathf.Sin(a), 0, tilt * Mathf.Cos(a)), Vector3.one),
                            5, size * (i == 0 ? 0.42f : 0.26f), 0f, size * (i == 0 ? 2f : 1.2f), c, 0.08f, seed + i);
                    }
                    break;
                case Rocky.Lava:
                    Kit.Ico(mb, m * Matrix4x4.TRS(new Vector3(0, size * 0.33f, 0), Quaternion.Euler(0, seed % 90, 0), new Vector3(size, size * 0.7f, size * 0.9f)), 1, H("2B2422"), 0.3f, 0.15f, seed);
                    for (int i = 0; i < 4; i++)
                        Kit.Ico(mb, m * Matrix4x4.TRS(new Vector3((R01(r) - 0.5f) * size, size * (0.2f + R01(r) * 0.5f), (R01(r) - 0.5f) * size), Quaternion.identity, Vector3.one * size * 0.18f), 0, H("FF7A1A"), 0f, 0.1f, seed + i);
                    break;
                case Rocky.Gumdrop:
                {
                    Color[] cs = { H("FF5C8A"), H("FFD54F"), H("7CE0A0"), H("8AB4FF"), H("C58AFF") };
                    Kit.Ico(mb, m * Matrix4x4.TRS(new Vector3(0, size * 0.4f, 0), Quaternion.identity, new Vector3(size * 0.9f, size * 0.85f, size * 0.9f)), 1, cs[r.Next(cs.Length)], 0.05f, 0.08f, seed);
                    for (int i = 0; i < 8; i++)
                    {
                        float a = R01(r) * 6.28f, up = 0.3f + R01(r) * 0.6f;
                        Vector3 d = new Vector3(Mathf.Cos(a) * Mathf.Sqrt(1 - up * up), up, Mathf.Sin(a) * Mathf.Sqrt(1 - up * up));
                        Kit.Ico(mb, m * Matrix4x4.TRS(new Vector3(0, size * 0.4f, 0) + Vector3.Scale(d, new Vector3(size * 0.9f, size * 0.85f, size * 0.9f)), Quaternion.identity, Vector3.one * 0.06f), 0, Color.white, 0f, 0f, seed + i);
                    }
                    break;
                }
            }
        }

        /// <summary>A short wall piece (bush, ice block, candy...) used for walls and rows.</summary>
        public static void WallPiece(MB mb, Matrix4x4 m, Biome b, int seed)
        {
            if (b.rock == Rocky.Ice || b.rock == Rocky.Lava || b.rock == Rocky.Sandstone || b.rock == Rocky.BeachRock || b.rock == Rocky.Gumdrop)
                RockProp(mb, m, b.rock, seed, 0.65f);
            else
            {
                var r = new System.Random(seed);
                Color g = Color.Lerp(b.hedge, b.hedge * 1.2f, R01(r)); g.a = 1;
                Kit.Ico(mb, m * Matrix4x4.TRS(new Vector3(0, 0.45f, 0), Quaternion.identity, new Vector3(0.75f, 0.65f, 0.75f)), 1, g, 0.22f, 0.2f, seed);
            }
        }
    }
}
