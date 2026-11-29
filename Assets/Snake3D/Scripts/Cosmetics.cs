using System.Collections.Generic;
using UnityEngine;

namespace Snake3D
{
    /// <summary>Low-poly hats and glasses, built in the snake head's local space (top of head ≈ y 0.4, eyes at z ≈ 0.3).</summary>
    public static class CosMeshes
    {
        static readonly Dictionary<string, Mesh> cache = new Dictionary<string, Mesh>();
        static Color H(string h) => Skins.H(h);
        static Matrix4x4 M(float x, float y, float z, float rx = 0, float ry = 0, float rz = 0, float sx = 1, float sy = 1, float sz = 1)
            => Matrix4x4.TRS(new Vector3(x, y, z), Quaternion.Euler(rx, ry, rz), new Vector3(sx, sy, sz));

        /// <summary>A flat ring of small boxes facing +Z (for glasses) or +Y (flat=true).</summary>
        static void Ring(MB mb, Matrix4x4 m, float r, float thick, int segs, Color c, bool flat = false)
        {
            for (int i = 0; i < segs; i++)
            {
                float a = (i + 0.5f) * Mathf.PI * 2f / segs;
                float len = 2f * Mathf.PI * r / segs * 1.08f;
                Vector3 p = flat ? new Vector3(Mathf.Cos(a) * r, 0, Mathf.Sin(a) * r) : new Vector3(Mathf.Cos(a) * r, Mathf.Sin(a) * r, 0);
                Quaternion q = flat ? Quaternion.Euler(0, -a * Mathf.Rad2Deg, 0) : Quaternion.Euler(0, 0, a * Mathf.Rad2Deg);
                Kit.Box(mb, m * Matrix4x4.TRS(p, q, Vector3.one), flat ? new Vector3(thick, thick, len) : new Vector3(thick, len, thick), c);
            }
        }

        /// <summary>Flat disc (lens) facing +Z.</summary>
        static void Disc(MB mb, Matrix4x4 m, float r, int segs, Color c)
        {
            for (int i = 0; i < segs; i++)
            {
                float a0 = i * Mathf.PI * 2f / segs, a1 = (i + 1) * Mathf.PI * 2f / segs;
                mb.Tri(m, Vector3.zero, new Vector3(Mathf.Cos(a0) * r, Mathf.Sin(a0) * r, 0), new Vector3(Mathf.Cos(a1) * r, Mathf.Sin(a1) * r, 0), c, Vector3.forward);
            }
        }

        public static void Star(MB mb, Matrix4x4 m, float r, Color c)
        {
            for (int i = 0; i < 5; i++)
            {
                float a = Mathf.PI / 2 + i * Mathf.PI * 2 / 5, b = a + Mathf.PI / 5, d = a - Mathf.PI / 5;
                Vector3 tip = new Vector3(Mathf.Cos(a), Mathf.Sin(a), 0) * r;
                Vector3 i1 = new Vector3(Mathf.Cos(b), Mathf.Sin(b), 0) * r * 0.42f, i2 = new Vector3(Mathf.Cos(d), Mathf.Sin(d), 0) * r * 0.42f;
                mb.Tri(m, tip, i1, i2, c, Vector3.forward);
                mb.Tri(m, Vector3.zero, i1, i2, c, Vector3.forward);
            }
        }

        static void Heart(MB mb, Matrix4x4 m, float r, Color c)
        {
            Kit.Ico(mb, m * M(-r * 0.5f, r * 0.25f, 0, 0, 0, 0, r * 0.6f, r * 0.6f, 0.05f), 1, c, 0, 0.05f, 3);
            Kit.Ico(mb, m * M(r * 0.5f, r * 0.25f, 0, 0, 0, 0, r * 0.6f, r * 0.6f, 0.05f), 1, c, 0, 0.05f, 4);
            mb.Tri(m, new Vector3(-r * 1.05f, r * 0.15f, 0), new Vector3(r * 1.05f, r * 0.15f, 0), new Vector3(0, -r * 1.0f, 0), c, Vector3.forward);
        }

        public static Mesh Hat(int i)
        {
            string key = "hat" + i;
            if (cache.TryGetValue(key, out var mesh)) return mesh;
            var mb = new MB();
            switch (i)
            {
                case 1: // party hat
                    Kit.Cone(mb, M(0, 0.3f, -0.02f, -12), 8, 0.2f, 0f, 0.46f, H("EC407A"), 0.15f, 11);
                    Kit.Ico(mb, M(0, 0.74f, -0.12f, 0, 0, 0, 0.07f, 0.07f, 0.07f), 1, H("FFEB3B"), 0.1f, 0.1f, 12);
                    Kit.Cone(mb, M(0, 0.36f, -0.03f, -12), 8, 0.185f, 0.15f, 0.06f, H("29B6F6"), 0.05f, 13, false);
                    break;
                case 2: // top hat
                    Kit.Cone(mb, M(0, 0.33f, -0.02f, -8), 10, 0.34f, 0.34f, 0.03f, H("222222"), 0.08f, 21);
                    Kit.Cone(mb, M(0, 0.35f, -0.02f, -8), 10, 0.2f, 0.21f, 0.4f, H("2B2B2B"), 0.08f, 22);
                    Kit.Cone(mb, M(0, 0.37f, -0.02f, -8), 10, 0.205f, 0.21f, 0.08f, H("C62828"), 0.05f, 23, false);
                    break;
                case 3: // chef hat
                    Kit.Cone(mb, M(0, 0.32f, -0.02f, -6), 10, 0.21f, 0.23f, 0.22f, Color.white, 0.05f, 31);
                    Kit.Ico(mb, M(0, 0.6f, -0.05f, 0, 0, 0, 0.3f, 0.2f, 0.3f), 1, Color.white, 0.15f, 0.08f, 32);
                    break;
                case 4: // crown
                    Kit.Cone(mb, M(0, 0.33f, 0f), 10, 0.22f, 0.23f, 0.12f, H("FFC107"), 0.1f, 41, false);
                    for (int k = 0; k < 5; k++)
                    {
                        float a = k * Mathf.PI * 2 / 5;
                        Kit.Cone(mb, M(Mathf.Cos(a) * 0.2f, 0.45f, Mathf.Sin(a) * 0.2f), 4, 0.06f, 0f, 0.14f, H("FFD54F"), 0.1f, 42 + k);
                        Kit.Ico(mb, M(Mathf.Cos(a) * 0.22f, 0.39f, Mathf.Sin(a) * 0.22f, 0, 0, 0, 0.035f, 0.035f, 0.035f), 0, k % 2 == 0 ? H("E53935") : H("1E88E5"), 0, 0, 47 + k);
                    }
                    break;
                case 5: // cowboy hat
                    Kit.Ico(mb, M(0, 0.36f, -0.02f, -6, 0, 0, 0.5f, 0.05f, 0.46f), 1, H("8D5A2B"), 0.05f, 0.1f, 51);
                    Kit.Cone(mb, M(0, 0.36f, -0.02f, -6), 8, 0.2f, 0.15f, 0.24f, H("9C6634"), 0.1f, 52);
                    Kit.Cone(mb, M(0, 0.38f, -0.02f, -6), 8, 0.205f, 0.19f, 0.05f, H("3E2723"), 0.05f, 53, false);
                    break;
                case 6: // viking helmet
                    Kit.Ico(mb, M(0, 0.26f, 0f, 0, 0, 0, 0.36f, 0.3f, 0.38f), 1, H("9E9E9E"), 0.03f, 0.1f, 61);
                    Kit.Cone(mb, M(0, 0.27f, 0f), 12, 0.37f, 0.37f, 0.05f, H("795548"), 0.08f, 62, false);
                    Kit.Cone(mb, M(0.3f, 0.36f, 0, 0, 0, -60), 6, 0.07f, 0f, 0.32f, H("FFF8E1"), 0.08f, 63);
                    Kit.Cone(mb, M(-0.3f, 0.36f, 0, 0, 0, 60), 6, 0.07f, 0f, 0.32f, H("FFF8E1"), 0.08f, 64);
                    break;
                case 7: // wizard hat
                    Kit.Cone(mb, M(0, 0.34f, -0.02f, -8), 12, 0.38f, 0.38f, 0.025f, H("3949AB"), 0.08f, 71);
                    Kit.Cone(mb, M(0, 0.35f, -0.02f, -20), 8, 0.22f, 0f, 0.72f, H("3F51B5"), 0.12f, 72);
                    Star(mb, M(0.12f, 0.6f, 0.18f, -10, 20, 0), 0.08f, H("FFEB3B"));
                    Star(mb, M(-0.1f, 0.5f, 0.2f, -10, -20, 0), 0.06f, H("FFF59D"));
                    break;
                case 8: // propeller cap (blades are a separate spinning mesh)
                    Kit.Ico(mb, M(0, 0.28f, 0f, 0, 0, 0, 0.34f, 0.24f, 0.36f), 1, H("E53935"), 0.02f, 0.08f, 81);
                    Kit.Box(mb, M(0, 0.3f, 0.3f, 10), new Vector3(0.36f, 0.03f, 0.22f), H("1E88E5"));
                    Kit.Cone(mb, M(0, 0.48f, 0f), 5, 0.025f, 0.025f, 0.14f, H("FFEB3B"), 0f, 82);
                    break;
                case 9: // flower crown
                    Ring(mb, M(0, 0.36f, 0f), 0.24f, 0.04f, 12, H("558B2F"), true);
                    Color[] fc = { H("F48FB1"), H("FFFFFF"), H("FFD54F"), H("CE93D8"), H("FF8A65") };
                    for (int k = 0; k < 7; k++)
                    {
                        float a = k * Mathf.PI * 2 / 7;
                        Vector3 p = new Vector3(Mathf.Cos(a) * 0.24f, 0.39f, Mathf.Sin(a) * 0.24f);
                        for (int q = 0; q < 5; q++)
                        {
                            float b = q * Mathf.PI * 2 / 5;
                            Kit.Ico(mb, M(p.x + Mathf.Cos(b) * 0.04f, p.y + 0.01f, p.z + Mathf.Sin(b) * 0.04f, 0, 0, 0, 0.035f, 0.02f, 0.035f), 0, fc[k % fc.Length], 0, 0.05f, 90 + q);
                        }
                        Kit.Ico(mb, M(p.x, p.y + 0.025f, p.z, 0, 0, 0, 0.025f, 0.025f, 0.025f), 0, H("FBC02D"), 0, 0, 99);
                    }
                    break;
                case 10: // halo
                    Ring(mb, M(0, 0.62f, -0.05f, -8), 0.2f, 0.04f, 16, H("FFE082"), true);
                    break;
                case 11: // laurel wreath
                    for (int k = 0; k < 14; k++)
                    {
                        float a = k * Mathf.PI * 2 / 14;
                        if (Mathf.Abs(Mathf.DeltaAngle(a * Mathf.Rad2Deg, 90)) < 30) continue; // open at the front
                        Vector3 p = new Vector3(Mathf.Cos(a) * 0.27f, 0.34f, Mathf.Sin(a) * 0.27f);
                        Kit.Ico(mb, M(p.x, p.y, p.z, 0, -a * Mathf.Rad2Deg + 30, 25, 0.06f, 0.025f, 0.12f), 0, k % 2 == 0 ? H("7CB342") : H("C0CA33"), 0, 0.05f, 110 + k);
                    }
                    break;
                case 13: // dragon horns
                    for (int s = -1; s <= 1; s += 2)
                    {
                        Kit.Cone(mb, M(0.18f * s, 0.3f, -0.05f, -25, 0, -28 * s), 6, 0.08f, 0.05f, 0.22f, H("4E342E"), 0.08f, 131);
                        Kit.Cone(mb, M(0.27f * s, 0.49f, -0.13f, -55, 0, -45 * s), 6, 0.05f, 0f, 0.26f, H("D7CCC8"), 0.08f, 132);
                    }
                    for (int k = 0; k < 4; k++) Kit.Cone(mb, M(0, 0.36f - k * 0.04f, -0.12f - k * 0.13f, -60, 0, 0), 4, 0.05f, 0f, 0.12f, H("B71C1C"), 0.05f, 133 + k);
                    break;
                case 12: // beanie
                    Kit.Ico(mb, M(0, 0.3f, -0.02f, -8, 0, 0, 0.34f, 0.26f, 0.36f), 1, H("E53935"), 0.03f, 0.08f, 121);
                    Kit.Cone(mb, M(0, 0.28f, -0.02f, -8), 12, 0.35f, 0.35f, 0.09f, H("FFFFFF"), 0.05f, 122, false);
                    Kit.Ico(mb, M(0, 0.6f, -0.08f, 0, 0, 0, 0.1f, 0.1f, 0.1f), 1, Color.white, 0.2f, 0.08f, 123);
                    break;
            }
            mesh = mb.Build(key);
            cache[key] = mesh;
            return mesh;
        }

        /// <summary>Spinning part for hats that have one (propeller), or null.</summary>
        public static Mesh HatSpinner(int i)
        {
            if (i != 8) return null;
            string key = "prop";
            if (cache.TryGetValue(key, out var mesh)) return mesh;
            var mb = new MB();
            Kit.Box(mb, Matrix4x4.TRS(new Vector3(0.12f, 0, 0), Quaternion.Euler(12, 0, 0), Vector3.one), new Vector3(0.24f, 0.015f, 0.07f), H("FFEB3B"));
            Kit.Box(mb, Matrix4x4.TRS(new Vector3(-0.12f, 0, 0), Quaternion.Euler(-12, 0, 0), Vector3.one), new Vector3(0.24f, 0.015f, 0.07f), H("43A047"));
            mesh = mb.Build(key);
            cache[key] = mesh;
            return mesh;
        }

        public static Mesh Glasses(int i)
        {
            string key = "gl" + i;
            if (cache.TryGetValue(key, out var mesh)) return mesh;
            var mb = new MB();
            float ex = 0.27f, ey = 0.21f, ez = 0.43f; // in front of the eyes
            Color dark = H("212121");
            switch (i)
            {
                case 1: // round glasses
                    for (int s = -1; s <= 1; s += 2) Ring(mb, M(ex * s, ey, ez, 0, 20 * s, 0), 0.14f, 0.025f, 12, dark);
                    Kit.Box(mb, M(0, ey + 0.02f, ez + 0.03f), new Vector3(0.28f, 0.025f, 0.025f), dark);
                    break;
                case 2: // sunglasses
                    for (int s = -1; s <= 1; s += 2) Kit.Box(mb, M(ex * s, ey, ez, 0, 20 * s, 0), new Vector3(0.26f, 0.16f, 0.03f), H("101418"));
                    Kit.Box(mb, M(0, ey + 0.05f, ez + 0.04f), new Vector3(0.3f, 0.03f, 0.03f), H("101418"));
                    for (int s = -1; s <= 1; s += 2) Kit.Box(mb, M(0.36f * s, ey + 0.04f, 0.25f, 0, 70 * s, 0), new Vector3(0.025f, 0.025f, 0.3f), H("101418"));
                    break;
                case 3: // heart glasses
                    for (int s = -1; s <= 1; s += 2) Heart(mb, M(ex * s, ey, ez, 0, 20 * s, 0), 0.13f, H("EC407A"));
                    Kit.Box(mb, M(0, ey + 0.03f, ez + 0.03f), new Vector3(0.26f, 0.025f, 0.025f), H("AD1457"));
                    break;
                case 4: // star shades
                    for (int s = -1; s <= 1; s += 2) Star(mb, M(ex * s, ey, ez, 0, 20 * s, 0), 0.17f, H("FFCA28"));
                    Kit.Box(mb, M(0, ey + 0.03f, ez + 0.03f), new Vector3(0.24f, 0.025f, 0.025f), H("F57F17"));
                    break;
                case 5: // monocle (right eye) with chain
                    Ring(mb, M(ex, ey, ez, 0, 20, 0), 0.14f, 0.03f, 14, H("FFC107"));
                    Disc(mb, M(ex, ey, ez - 0.005f, 0, 20, 0), 0.13f, 12, H("E3F2FD"));
                    for (int k = 0; k < 6; k++) Kit.Box(mb, M(ex + 0.1f + k * 0.015f, ey - 0.12f - k * 0.05f, ez - 0.03f - k * 0.04f, 30, 0, 10), new Vector3(0.015f, 0.05f, 0.015f), H("FFC107"));
                    break;
                case 6: // ski goggles
                    Kit.Box(mb, M(0, ey, ez - 0.02f), new Vector3(0.72f, 0.2f, 0.06f), H("FF7043"));
                    Kit.Box(mb, M(0, ey, ez + 0.015f), new Vector3(0.64f, 0.14f, 0.02f), H("4FC3F7"));
                    Kit.Box(mb, M(0, ey + 0.02f, -0.02f), new Vector3(0.6f, 0.08f, 0.62f), H("263238"));
                    break;
                case 8: // aviators
                    for (int s = -1; s <= 1; s += 2)
                    {
                        Kit.Ico(mb, M(ex * s, ey - 0.01f, ez, 0, 20 * s, 0, 0.14f, 0.12f, 0.02f), 1, H("37474F"), 0, 0.05f, 81);
                        Ring(mb, M(ex * s, ey - 0.01f, ez + 0.005f, 0, 20 * s, 0), 0.135f, 0.02f, 12, H("FFC107"));
                    }
                    Kit.Box(mb, M(0, ey + 0.06f, ez + 0.03f), new Vector3(0.28f, 0.02f, 0.02f), H("FFC107"));
                    break;
                case 7: // 3D glasses
                    Kit.Box(mb, M(0, ey, ez - 0.01f), new Vector3(0.66f, 0.2f, 0.03f), Color.white);
                    Kit.Box(mb, M(-ex, ey, ez + 0.01f), new Vector3(0.22f, 0.13f, 0.02f), H("E53935"));
                    Kit.Box(mb, M(ex, ey, ez + 0.01f), new Vector3(0.22f, 0.13f, 0.02f), H("1E88E5"));
                    break;
            }
            mesh = mb.Build(key);
            cache[key] = mesh;
            return mesh;
        }

        /// <summary>One puff of a trail: colour, size, upward drift, glow.</summary>
        public static void TrailPuff(World w, Vector3 at, int trail, float t, float k = 1f)
        {
            switch (trail)
            {
                case 1: w.Puff(at, Color.Lerp(Skins.H("7CB342"), Skins.H("C0CA33"), Random.value), 0.13f * k, -1.2f * k, 0.9f, 0f); break;
                case 2: w.Puff(at + Random.insideUnitSphere * k * 0.2f, Color.Lerp(Color.white, Skins.H("FFF176"), Random.value), 0.09f * k, 0.6f * k, 0.6f, 1f); break;
                case 3: w.Puff(at, Skins.H("B3E5FC"), 0.14f * k, 1.4f * k, 1.1f, 0.4f); break;
                case 4: w.Puff(at, Color.Lerp(Skins.H("FF6F00"), Skins.H("FFD54F"), Random.value), 0.15f * k, 2.2f * k, 0.5f, 1f); break;
                case 5: w.Puff(at, Skins.H("F06292"), 0.13f * k, 1.0f * k, 0.9f, 0.5f); break;
                case 6: w.Puff(at, Color.HSVToRGB(Mathf.Repeat(t * 0.6f, 1f), 0.7f, 1f), 0.13f * k, 0.3f * k, 0.9f, 0.6f); break;
                case 8: w.Puff(at, Color.Lerp(Skins.H("212121"), Skins.H("5D4037"), Random.value), 0.17f * k, 0.7f * k, 0.9f, 0f); break;
                case 7: w.Puff(at + Random.insideUnitSphere * k * 0.3f, Random.value < 0.5f ? Skins.H("FFD54F") : Skins.H("FFFFFF"), 0.1f * k, 0.2f * k, 1.2f, 1f); break;
            }
        }
    }
}
