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

        /// <summary>A chunky heart about 2r across, facing +z.</summary>
        public static void Heart3D(MB mb, Matrix4x4 m, float r, Color c)
        {
            for (int s = -1; s <= 1; s += 2) Kit.Ico(mb, m * M(0.45f * r * s, 0.25f * r, 0, 0, 0, 0, 0.58f * r, 0.58f * r, 0.35f * r), 1, c, 0, 0.03f, 900 + s);
            Kit.Cone(mb, m * M(0, 0.3f * r, 0, 180, 45, 0, 1, 1, 0.6f), 4, 0.82f * r, 0f, 1.15f * r, c, 0.03f, 903);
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

                case 14: // pirate tricorn
                    Kit.Cone(mb, M(0, 0.34f, -0.02f, -8, 30, 0), 3, 0.42f, 0.4f, 0.07f, H("1B1B1B"), 0.05f, 141);
                    Kit.Cone(mb, M(0, 0.35f, -0.02f, -8, 30, 0), 3, 0.43f, 0.43f, 0.02f, H("FFC107"), 0.03f, 142, false);
                    Kit.Cone(mb, M(0, 0.38f, -0.02f, -8), 8, 0.22f, 0.19f, 0.2f, H("212121"), 0.05f, 143);
                    Kit.Ico(mb, M(0, 0.48f, 0.18f, -10, 0, 0, 0.06f, 0.055f, 0.02f), 1, Color.white, 0, 0.02f, 144);
                    for (int s = -1; s <= 1; s += 2) Kit.Box(mb, M(0, 0.45f, 0.2f, 0, 0, 40 * s), new Vector3(0.14f, 0.018f, 0.015f), Color.white);
                    break;
                case 15: // santa hat
                    Kit.Cone(mb, M(0, 0.33f, -0.04f, -28), 10, 0.24f, 0.05f, 0.5f, H("D32F2F"), 0.1f, 151);
                    Kit.Cone(mb, M(0, 0.29f, -0.02f, -10), 12, 0.28f, 0.28f, 0.1f, Color.white, 0.05f, 152, false);
                    Kit.Ico(mb, M(0, 0.7f, -0.3f, 0, 0, 0, 0.09f, 0.09f, 0.09f), 1, Color.white, 0.2f, 0.05f, 153);
                    break;
                case 16: // baseball cap
                    Kit.Ico(mb, M(0, 0.3f, -0.02f, -6, 0, 0, 0.33f, 0.22f, 0.34f), 1, H("1565C0"), 0.02f, 0.06f, 161);
                    Kit.Box(mb, M(0, 0.33f, 0.33f, -8), new Vector3(0.36f, 0.03f, 0.3f), H("0D47A1"));
                    Kit.Ico(mb, M(0, 0.52f, -0.04f, 0, 0, 0, 0.035f, 0.02f, 0.035f), 0, H("0D47A1"), 0, 0, 162);
                    Star(mb, M(0, 0.4f, 0.31f, -25, 0, 0), 0.07f, Color.white);
                    break;
                case 17: // space helmet
                    Kit.Ico(mb, M(0, 0.18f, -0.04f, 0, 0, 0, 0.56f, 0.54f, 0.58f), 1, H("ECEFF1"), 0, 0.04f, 171);
                    Kit.Ico(mb, M(0, 0.22f, 0.3f, 0, 0, 0, 0.42f, 0.3f, 0.26f), 1, H("1A237E"), 0, 0.05f, 172);
                    Kit.Ico(mb, M(-0.12f, 0.3f, 0.52f, 0, 0, 0, 0.08f, 0.05f, 0.02f), 0, H("7986CB"), 0, 0, 173);
                    Kit.Cone(mb, M(0.22f, 0.6f, -0.1f, 0, 0, -15), 5, 0.02f, 0.015f, 0.25f, H("9E9E9E"), 0, 174);
                    Kit.Ico(mb, M(0.29f, 0.85f, -0.1f, 0, 0, 0, 0.045f, 0.045f, 0.045f), 0, H("FF5252"), 0, 0, 175);
                    break;
                case 18: // bunny ears
                    for (int s = -1; s <= 1; s += 2)
                    {
                        Kit.Ico(mb, M(0.13f * s, 0.62f, -0.06f, -8, 0, -10 * s, 0.075f, 0.27f, 0.04f), 1, Color.white, 0, 0.04f, 181);
                        Kit.Ico(mb, M(0.13f * s, 0.62f, -0.03f, -8, 0, -10 * s, 0.045f, 0.21f, 0.02f), 1, H("F8BBD0"), 0, 0.03f, 182);
                    }
                    Kit.Cone(mb, M(0, 0.33f, -0.03f, -8), 12, 0.25f, 0.25f, 0.04f, H("F48FB1"), 0.03f, 183, false);
                    break;
                case 19: // graduation cap
                    Kit.Cone(mb, M(0, 0.3f, -0.02f, -6), 10, 0.24f, 0.24f, 0.12f, H("212121"), 0.05f, 191);
                    Kit.Box(mb, M(0, 0.43f, -0.02f, -6, 45, 0), new Vector3(0.56f, 0.03f, 0.56f), H("1B1B1B"));
                    Kit.Ico(mb, M(0, 0.455f, -0.02f, 0, 0, 0, 0.03f, 0.02f, 0.03f), 0, H("FFC107"), 0, 0, 192);
                    Kit.Box(mb, M(0.18f, 0.44f, 0.16f, 0, 45, 0), new Vector3(0.26f, 0.012f, 0.012f), H("FFC107"));
                    Kit.Box(mb, M(0.29f, 0.36f, 0.26f), new Vector3(0.02f, 0.16f, 0.02f), H("FFC107"));
                    Kit.Ico(mb, M(0.29f, 0.27f, 0.26f, 0, 0, 0, 0.035f, 0.05f, 0.035f), 0, H("FFD54F"), 0.1f, 0.05f, 193);
                    break;
                case 20: // unicorn horn
                    Kit.Cone(mb, M(0, 0.36f, 0.14f, -22), 8, 0.075f, 0f, 0.44f, H("FFF8E1"), 0.03f, 201);
                    for (int k = 0; k < 4; k++) Kit.Cone(mb, M(0, 0.4f + k * 0.085f, 0.12f + k * 0.035f, -22), 8, 0.068f - k * 0.016f, 0.06f - k * 0.016f, 0.02f, H("F48FB1"), 0f, 202 + k, false);
                    Color[] mane = { H("EF5350"), H("FFA726"), H("FFEE58"), H("66BB6A"), H("42A5F5"), H("AB47BC") };
                    for (int k = 0; k < 6; k++) Kit.Ico(mb, M(0, 0.4f - k * 0.02f, -0.02f - k * 0.08f, 0, 0, 0, 0.07f, 0.06f, 0.07f), 1, mane[k], 0.1f, 0.05f, 210 + k);
                    break;

                case 21: // reindeer antlers
                    for (int s = -1; s <= 1; s += 2)
                    {
                        Kit.Cone(mb, M(0.16f * s, 0.32f, -0.04f, -10, 0, -25 * s), 6, 0.035f, 0.025f, 0.34f, H("6D4C41"), 0.05f, 211);
                        Kit.Cone(mb, M(0.24f * s, 0.5f, -0.04f, -10, 0, -70 * s), 5, 0.025f, 0.015f, 0.16f, H("6D4C41"), 0.05f, 212);
                        Kit.Cone(mb, M(0.27f * s, 0.6f, -0.06f, -30, 0, -10 * s), 5, 0.022f, 0.012f, 0.14f, H("795548"), 0.05f, 213);
                        Kit.Cone(mb, M(0.2f * s, 0.42f, -0.02f, 20, 0, 40 * s), 5, 0.02f, 0.01f, 0.12f, H("795548"), 0.05f, 214);
                    }
                    Kit.Ico(mb, M(0, 0.06f, 0.56f, 0, 0, 0, 0.07f, 0.07f, 0.07f), 1, H("E53935"), 0, 0.03f, 215); // red nose
                    break;
                case 22: // witch hat
                    Kit.Cone(mb, M(0, 0.32f, -0.02f, -8), 14, 0.44f, 0.44f, 0.03f, H("212121"), 0.04f, 221);
                    Kit.Cone(mb, M(0, 0.34f, -0.02f, -8), 10, 0.22f, 0.12f, 0.32f, H("2A1B3D"), 0.05f, 222);
                    Kit.Cone(mb, M(0, 0.64f, -0.07f, -30), 8, 0.12f, 0f, 0.3f, H("2A1B3D"), 0.05f, 223);
                    Kit.Cone(mb, M(0, 0.35f, -0.02f, -8), 10, 0.225f, 0.215f, 0.06f, H("7B1FA2"), 0f, 224, false);
                    Kit.Box(mb, M(0, 0.38f, 0.2f, -8), new Vector3(0.09f, 0.07f, 0.02f), H("FFC107"));
                    break;
                case 23: // eggshell hat
                    for (int k = 0; k < 8; k++)
                    {
                        float a = k * Mathf.PI * 2f / 8f;
                        Kit.Cone(mb, M(Mathf.Cos(a) * 0.2f, 0.33f, Mathf.Sin(a) * 0.2f - 0.02f, 0, -a * Mathf.Rad2Deg, 0), 3, 0.09f, 0f, k % 2 == 0 ? 0.16f : 0.11f, H("FFFDE7"), 0.05f, 230 + k);
                    }
                    Kit.Ico(mb, M(0, 0.33f, -0.02f, 0, 0, 0, 0.24f, 0.08f, 0.24f), 1, H("FFF8E1"), 0, 0.04f, 239);
                    Kit.Ico(mb, M(0, 0.44f, -0.02f, 0, 0, 0, 0.12f, 0.11f, 0.12f), 1, H("FFEB3B"), 0.05f, 0.05f, 240); // chick peeking out
                    Kit.Cone(mb, M(0, 0.45f, 0.1f, 90, 0, 0), 4, 0.025f, 0f, 0.05f, H("FF9800"));
                    for (int e = -1; e <= 1; e += 2) Kit.Ico(mb, M(0.045f * e, 0.48f, 0.1f, 0, 0, 0, 0.018f, 0.018f, 0.01f), 0, H("111111"), 0, 0, 241);
                    break;
                case 24: // straw hat
                    Kit.Cone(mb, M(0, 0.3f, -0.02f, -8), 16, 0.52f, 0.5f, 0.03f, H("E6C56E"), 0.08f, 251);
                    Kit.Cone(mb, M(0, 0.32f, -0.02f, -8), 12, 0.23f, 0.2f, 0.17f, H("D9B55A"), 0.08f, 252);
                    Kit.Cone(mb, M(0, 0.33f, -0.02f, -8), 12, 0.235f, 0.23f, 0.05f, H("E53935"), 0f, 253, false);
                    Kit.Ico(mb, M(0.2f, 0.38f, 0.1f, 0, 0, 0, 0.06f, 0.05f, 0.03f), 1, H("FFEB3B"), 0, 0.05f, 254);
                    break;
                case 26: // heart headband: a band with two hearts bobbing on springs
                    Ring(mb, M(0, 0.3f, -0.02f, 90, 0, 0), 0.25f, 0.035f, 16, H("EC407A"));
                    for (int s = -1; s <= 1; s += 2)
                    {
                        Kit.Cone(mb, M(0.15f * s, 0.36f, -0.02f, 0, 0, -18 * s), 4, 0.012f, 0.012f, 0.22f, H("BDBDBD"), 0, 260);
                        Heart3D(mb, M(0.22f * s, 0.6f, -0.02f, 0, 0, -12 * s), 0.11f, s < 0 ? H("E53935") : H("F06292"));
                    }
                    break;
                case 27: // Easter candle: white candle with a ribbon and a flame
                    Kit.Cone(mb, M(0, 0.3f, -0.02f), 8, 0.06f, 0.055f, 0.55f, H("FFFDF5"), 0.02f, 290);
                    Kit.Cone(mb, M(0, 0.42f, -0.02f), 8, 0.065f, 0.065f, 0.06f, H("FFD54F"), 0, 291, false);
                    Kit.Box(mb, M(0.04f, 0.38f, 0.07f, 0, 0, 25), new Vector3(0.05f, 0.14f, 0.01f), H("E53935"));
                    Kit.Box(mb, M(-0.04f, 0.38f, 0.07f, 0, 0, -25), new Vector3(0.05f, 0.14f, 0.01f), H("1E88E5"));
                    Kit.Ico(mb, M(0, 0.3f, -0.02f, 0, 0, 0, 0.17f, 0.03f, 0.17f), 1, H("FFD54F"), 0, 0.03f, 292); // drip guard
                    Kit.Cone(mb, M(0, 0.85f, -0.02f), 3, 0.006f, 0.006f, 0.04f, H("212121"), 0, 293);
                    Kit.Ico(mb, M(0, 0.93f, -0.02f, 0, 0, 0, 0.045f, 0.08f, 0.045f), 1, H("FFB300"), 0, 0.05f, 294);
                    Kit.Ico(mb, M(0, 0.91f, -0.02f, 0, 0, 0, 0.025f, 0.045f, 0.025f), 0, H("FFF59D"), 0, 0, 295);
                    break;
                case 25: // champion crown: tall gold crown with a velvet cap and a big gem
                    Kit.Ico(mb, M(0, 0.4f, 0f, 0, 0, 0, 0.22f, 0.16f, 0.22f), 1, H("8E24AA"), 0.05f, 0.05f, 261);
                    Kit.Cone(mb, M(0, 0.32f, 0f), 14, 0.25f, 0.27f, 0.16f, H("FFB300"), 0.08f, 262, false);
                    Kit.Cone(mb, M(0, 0.31f, 0f), 14, 0.255f, 0.255f, 0.04f, Color.white, 0.04f, 263, false);
                    for (int k = 0; k < 7; k++)
                    {
                        float a = k * Mathf.PI * 2 / 7;
                        Kit.Cone(mb, M(Mathf.Cos(a) * 0.23f, 0.47f, Mathf.Sin(a) * 0.23f), 4, 0.065f, 0f, 0.2f, H("FFD54F"), 0.08f, 264 + k);
                        Kit.Ico(mb, M(Mathf.Cos(a) * 0.235f, 0.68f, Mathf.Sin(a) * 0.235f, 0, 0, 0, 0.03f, 0.03f, 0.03f), 0, H("FFF8E1"), 0, 0, 271 + k);
                    }
                    Kit.Ico(mb, M(0, 0.4f, 0.26f, 0, 0, 0, 0.06f, 0.07f, 0.03f), 0, H("E53935"), 0, 0, 280);
                    Kit.Ico(mb, M(0, 0.6f, 0f, 0, 0, 0, 0.06f, 0.06f, 0.06f), 0, H("FFD54F"), 0, 0, 281);
                    Kit.Cone(mb, M(0, 0.64f, 0f), 4, 0.02f, 0.02f, 0.12f, H("FFD54F"), 0, 282);
                    Kit.Box(mb, M(0, 0.72f, 0f), new Vector3(0.1f, 0.025f, 0.025f), H("FFD54F"));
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

                case 9: // cat-eye glasses
                    for (int s = -1; s <= 1; s += 2)
                    {
                        Ring(mb, M(ex * s, ey, ez, 0, 20 * s, 8 * s, 1.25f, 0.78f, 1f), 0.13f, 0.03f, 12, H("AD1457"));
                        Kit.Cone(mb, M(0.43f * s, ey + 0.09f, ez - 0.06f, 0, 0, -50 * s), 4, 0.035f, 0f, 0.1f, H("EC407A"), 0, 91);
                        Kit.Ico(mb, M(0.4f * s, ey + 0.08f, ez - 0.02f, 0, 0, 0, 0.02f, 0.02f, 0.02f), 0, Color.white, 0, 0, 92);
                    }
                    Kit.Box(mb, M(0, ey + 0.02f, ez + 0.03f), new Vector3(0.26f, 0.025f, 0.025f), H("AD1457"));
                    break;
                case 10: // nerd glasses (taped)
                    for (int s = -1; s <= 1; s += 2)
                    {
                        Matrix4x4 f = M(ex * s, ey, ez, 0, 20 * s, 0);
                        Kit.Box(mb, f * M(0, 0.1f, 0), new Vector3(0.28f, 0.05f, 0.04f), H("111111"));
                        Kit.Box(mb, f * M(0, -0.1f, 0), new Vector3(0.28f, 0.05f, 0.04f), H("111111"));
                        Kit.Box(mb, f * M(0.12f, 0, 0), new Vector3(0.05f, 0.24f, 0.04f), H("111111"));
                        Kit.Box(mb, f * M(-0.12f, 0, 0), new Vector3(0.05f, 0.24f, 0.04f), H("111111"));
                    }
                    Kit.Box(mb, M(0, ey, ez + 0.04f), new Vector3(0.2f, 0.05f, 0.04f), H("111111"));
                    Kit.Box(mb, M(0, ey, ez + 0.065f), new Vector3(0.07f, 0.1f, 0.02f), Color.white);
                    break;
                case 11: // cyber visor
                    Kit.Box(mb, M(0, ey, ez - 0.01f), new Vector3(0.78f, 0.14f, 0.04f), H("263238"));
                    Kit.Box(mb, M(0, ey, ez + 0.015f), new Vector3(0.7f, 0.06f, 0.02f), H("00E5FF"));
                    for (int s = -1; s <= 1; s += 2) Kit.Box(mb, M(0.4f * s, ey, 0.25f, 0, 70 * s, 0), new Vector3(0.04f, 0.1f, 0.32f), H("263238"));
                    break;
                case 12: // eye patch
                    Kit.Ico(mb, M(ex, ey, ez - 0.01f, 0, 20, 0, 0.15f, 0.13f, 0.03f), 1, H("111111"), 0, 0.03f, 121);
                    for (int k = 0; k < 7; k++)
                    {
                        float a = Mathf.Lerp(0.3f, 2.9f, k / 6f);
                        Kit.Box(mb, M(Mathf.Cos(a) * 0.4f, ey + 0.05f + Mathf.Sin(a) * 0.15f, Mathf.Sin(a) * 0.38f - 0.05f, 0, -a * Mathf.Rad2Deg + 90, -25), new Vector3(0.025f, 0.025f, 0.2f), H("111111"));
                    }
                    break;
                case 13: // swim goggles
                    for (int s = -1; s <= 1; s += 2)
                    {
                        Kit.Ico(mb, M(ex * s, ey, ez, 0, 20 * s, 0, 0.13f, 0.1f, 0.04f), 1, H("26C6DA"), 0, 0.03f, 131);
                        Ring(mb, M(ex * s, ey, ez + 0.01f, 0, 20 * s, 0, 1.3f, 1f, 1f), 0.1f, 0.025f, 12, H("FF7043"));
                    }
                    Ring(mb, M(0, ey + 0.02f, -0.02f), 0.42f, 0.03f, 20, H("1E88E5"), true);
                    break;
                case 14: // steampunk goggles
                    for (int s = -1; s <= 1; s += 2)
                    {
                        Kit.Cone(mb, M(ex * s, ey, ez - 0.04f, 90, 20 * s, 0), 10, 0.13f, 0.11f, 0.09f, H("B8860B"), 0.08f, 141, false);
                        Disc(mb, M(ex * s, ey, ez + 0.03f, 0, 20 * s, 0), 0.11f, 10, H("FFB300"));
                        Ring(mb, M(ex * s, ey, ez + 0.045f, 0, 20 * s, 0), 0.115f, 0.02f, 10, H("8D6E63"));
                    }
                    Ring(mb, M(0, ey, -0.03f), 0.43f, 0.06f, 20, H("5D4037"), true);
                    break;
                case 15: // pixel shades
                    Kit.Box(mb, M(0, ey + 0.07f, ez + 0.02f), new Vector3(0.74f, 0.05f, 0.03f), H("111111"));
                    for (int s = -1; s <= 1; s += 2)
                        for (int px = 0; px < 3; px++)
                            for (int py = 0; py < 2; py++)
                            {
                                if (py == 1 && px == (s < 0 ? 0 : 2)) continue;
                                bool shine = px == 1 && py == 0;
                                Kit.Box(mb, M(ex * s + (px - 1) * 0.07f, ey + 0.02f - py * 0.07f, ez + 0.02f), new Vector3(0.068f, 0.068f, 0.03f), shine ? Color.white : H("111111"));
                            }
                    break;
                case 16: // funny nose glasses
                    for (int s = -1; s <= 1; s += 2) Ring(mb, M(ex * s, ey, ez, 0, 20 * s, 0), 0.13f, 0.035f, 12, H("111111"));
                    Kit.Box(mb, M(0, ey + 0.02f, ez + 0.03f), new Vector3(0.26f, 0.03f, 0.03f), H("111111"));
                    for (int s = -1; s <= 1; s += 2) Kit.Box(mb, M(ex * s, ey + 0.18f, ez, 0, 20 * s, 8 * s), new Vector3(0.26f, 0.05f, 0.04f), H("111111"));
                    Kit.Ico(mb, M(0, ey - 0.1f, ez + 0.1f, 0, 0, 0, 0.1f, 0.12f, 0.12f), 1, H("F4A3A3"), 0, 0.05f, 161);
                    for (int s = -1; s <= 1; s += 2) Kit.Box(mb, M(0.09f * s, ey - 0.22f, ez + 0.08f, 0, 0, 12 * s), new Vector3(0.18f, 0.06f, 0.04f), H("111111"));
                    break;
                case 17: // diamond shades
                    for (int s = -1; s <= 1; s += 2)
                    {
                        Kit.Box(mb, M(ex * s, ey, ez - 0.005f, 0, 20 * s, 45), new Vector3(0.2f, 0.2f, 0.02f), H("CFD8DC"));
                        Kit.Box(mb, M(ex * s, ey, ez + 0.01f, 0, 20 * s, 45), new Vector3(0.16f, 0.16f, 0.02f), H("80DEEA"));
                        Kit.Box(mb, M(ex * s - 0.03f, ey + 0.04f, ez + 0.025f, 0, 20 * s, 45), new Vector3(0.04f, 0.04f, 0.01f), Color.white);
                    }
                    Kit.Box(mb, M(0, ey + 0.02f, ez + 0.03f), new Vector3(0.22f, 0.025f, 0.025f), H("CFD8DC"));
                    break;
                case 18: // flower shades
                    for (int s = -1; s <= 1; s += 2)
                    {
                        Matrix4x4 f = M(ex * s, ey, ez, 0, 20 * s, 0);
                        Disc(mb, f, 0.08f, 10, H("3E2723"));
                        for (int k = 0; k < 6; k++)
                        {
                            float a = k * Mathf.PI * 2f / 6f;
                            Kit.Ico(mb, f * M(Mathf.Cos(a) * 0.12f, Mathf.Sin(a) * 0.12f, -0.01f, 0, 0, a * Mathf.Rad2Deg, 0.065f, 0.045f, 0.02f), 0, k % 2 == 0 ? H("FFEB3B") : H("FFB300"), 0, 0.03f, 181 + k);
                        }
                    }
                    Kit.Box(mb, M(0, ey + 0.02f, ez + 0.03f), new Vector3(0.16f, 0.025f, 0.025f), H("66BB6A"));
                    break;
                case 19: // bandit mask
                    Kit.Box(mb, M(0, ey, ez + 0.02f), new Vector3(0.16f, 0.15f, 0.03f), H("111111"));
                    for (int s = -1; s <= 1; s += 2)
                    {
                        Kit.Box(mb, M(0.44f * s, ey, ez - 0.06f, 0, 30 * s, 0), new Vector3(0.12f, 0.15f, 0.03f), H("111111"));
                        Kit.Box(mb, M(ex * s, ey + 0.11f, ez, 0, 20 * s, 0), new Vector3(0.3f, 0.05f, 0.03f), H("111111"));
                        Kit.Box(mb, M(ex * s, ey - 0.11f, ez, 0, 20 * s, 0), new Vector3(0.3f, 0.05f, 0.03f), H("111111"));
                        Kit.Box(mb, M(0.5f * s, ey + 0.02f, -0.1f, 0, 60 * s, -20 * s), new Vector3(0.04f, 0.05f, 0.25f), H("111111"));
                    }
                    break;
                case 20: // masquerade mask
                    Kit.Ico(mb, M(0, ey + 0.02f, ez - 0.01f, 0, 0, 0, 0.44f, 0.15f, 0.04f), 1, H("6A1B9A"), 0, 0.05f, 201);
                    for (int s = -1; s <= 1; s += 2)
                    {
                        Ring(mb, M(ex * s, ey, ez + 0.03f, 0, 20 * s, 0, 1.2f, 0.8f, 1f), 0.09f, 0.025f, 12, H("FFC107"));
                        Disc(mb, M(ex * s, ey, ez + 0.035f, 0, 20 * s, 0), 0.07f, 10, H("1B1B1B"));
                    }
                    for (int k = 0; k < 3; k++) Kit.Ico(mb, M(0.42f + k * 0.03f, ey + 0.2f + k * 0.05f, ez - 0.05f, 0, 0, -20 - k * 15, 0.035f, 0.16f, 0.015f), 1, new[] { H("E040FB"), H("7C4DFF"), H("FF4081") }[k], 0.05f, 0.05f, 205 + k);
                    break;

                case 21: // skull mask
                    Kit.Ico(mb, M(0, ey - 0.02f, ez - 0.02f, 0, 0, 0, 0.42f, 0.24f, 0.06f), 1, H("F5F5F5"), 0.05f, 0.04f, 211);
                    for (int s = -1; s <= 1; s += 2) Disc(mb, M(ex * s, ey, ez + 0.035f, 0, 20 * s, 0), 0.085f, 8, H("111111"));
                    Kit.Cone(mb, M(0, ey - 0.12f, ez + 0.04f, 90, 0, 180), 3, 0.04f, 0f, 0.02f, H("111111"));
                    for (int k = -2; k <= 2; k++) Kit.Box(mb, M(k * 0.05f, ey - 0.19f, ez + 0.02f), new Vector3(0.012f, 0.05f, 0.012f), H("424242"));
                    break;
                case 22: // snorkel mask
                    Kit.Ico(mb, M(0, ey, ez, 0, 0, 0, 0.42f, 0.17f, 0.05f), 1, H("80DEEA"), 0, 0.03f, 221);
                    Ring(mb, M(0, ey, ez + 0.03f, 0, 0, 0, 2.1f, 0.85f, 1f), 0.2f, 0.03f, 16, H("FF6F00"));
                    Ring(mb, M(0, ey + 0.02f, -0.02f), 0.43f, 0.04f, 20, H("212121"), true);
                    Kit.Cone(mb, M(0.4f, ey - 0.05f, 0.2f, 0, 0, -8), 8, 0.035f, 0.035f, 0.55f, H("FFEB3B"), 0f, 222);
                    Kit.Cone(mb, M(0.4f, ey + 0.5f, 0.2f, 0, 0, -8), 8, 0.045f, 0.045f, 0.05f, H("FF6F00"), 0f, 223);
                    break;
            }
            mesh = mb.Build(key);
            cache[key] = mesh;
            return mesh;
        }

        /// <summary>One puff of a trail: colour, size, upward drift, glow.</summary>

        // ---------------- pets: a little friend that follows your snake (built facing +Z, feet at y = 0, about 0.4 tall) ----------------
        public static bool PetFlies(int i) => i == 6 || i == 7 || i == 12 || i == 14 || i == 11;

        /// <summary>Wings that flap (bee, butterfly, dragon, owl's not), built separately so they can move.</summary>
        public static Mesh PetWings(int i)
        {
            if (i != 6 && i != 7 && i != 12) return null;
            string key = "petw" + i;
            if (cache.TryGetValue(key, out var mesh)) return mesh;
            var mb = new MB();
            for (int s = -1; s <= 1; s += 2)
            {
                if (i == 6) Kit.Ico(mb, M(0.1f * s, 0.05f, -0.02f, 0, 0, 25 * s, 0.11f, 0.02f, 0.07f), 0, H("E1F5FE"), 0, 0.03f, 1);
                else if (i == 7)
                {
                    Kit.Ico(mb, M(0.13f * s, 0.04f, 0.04f, 0, 0, 10 * s, 0.13f, 0.015f, 0.1f), 0, H("FF7043"), 0, 0.05f, 2);
                    Kit.Ico(mb, M(0.11f * s, 0.02f, -0.08f, 0, 0, 10 * s, 0.09f, 0.015f, 0.07f), 0, H("7E57C2"), 0, 0.05f, 3);
                }
                else
                {
                    Kit.Ico(mb, M(0.16f * s, 0.06f, -0.04f, 0, 0, 20 * s, 0.16f, 0.015f, 0.09f), 0, H("FFB300"), 0, 0.05f, 4);
                    Kit.Box(mb, M(0.12f * s, 0.07f, -0.03f, 0, 0, 20 * s), new Vector3(0.22f, 0.02f, 0.02f), H("2E7D32"));
                }
            }
            mesh = mb.Build(key);
            cache[key] = mesh;
            return mesh;
        }

        public static Mesh Pet(int i)
        {
            string key = "pet" + i;
            if (cache.TryGetValue(key, out var mesh)) return mesh;
            var mb = new MB();
            Color blk = H("111111");
            switch (i)
            {
                case 1: // chick
                    Kit.Ico(mb, M(0, 0.17f, 0, 0, 0, 0, 0.16f, 0.15f, 0.16f), 1, H("FFEB3B"), 0.03f, 0.05f, 1);
                    Kit.Ico(mb, M(0, 0.33f, 0.04f, 0, 0, 0, 0.1f, 0.1f, 0.1f), 1, H("FFEB3B"), 0.03f, 0.05f, 2);
                    Kit.Cone(mb, M(0, 0.32f, 0.13f, 90, 0, 0), 4, 0.03f, 0f, 0.07f, H("FF9800"));
                    for (int s = -1; s <= 1; s += 2) { Kit.Ico(mb, M(0.045f * s, 0.36f, 0.12f, 0, 0, 0, 0.018f, 0.018f, 0.01f), 0, blk, 0, 0, 3); Kit.Ico(mb, M(0.15f * s, 0.18f, -0.02f, 0, 0, 30 * s, 0.03f, 0.08f, 0.07f), 0, H("FBC02D"), 0, 0.05f, 4); Kit.Box(mb, M(0.05f * s, 0.02f, 0.02f), new Vector3(0.02f, 0.05f, 0.06f), H("FF9800")); }
                    Kit.Ico(mb, M(0, 0.43f, 0.02f, 0, 0, 0, 0.02f, 0.05f, 0.02f), 0, H("FBC02D"), 0, 0, 5);
                    break;
                case 2: // kitten
                case 3: // puppy
                case 5: // fox
                {
                    Color fur = i == 2 ? H("FFA726") : i == 3 ? H("A1887F") : H("F4511E");
                    Kit.Ico(mb, M(0, 0.15f, -0.02f, 0, 0, 0, 0.11f, 0.1f, 0.17f), 1, fur, 0.03f, 0.05f, 1);
                    Kit.Ico(mb, M(0, 0.3f, 0.12f, 0, 0, 0, 0.12f, 0.11f, 0.11f), 1, fur, 0.03f, 0.05f, 2);
                    for (int s = -1; s <= 1; s += 2)
                    {
                        if (i == 3) Kit.Ico(mb, M(0.11f * s, 0.28f, 0.1f, 0, 0, 15 * s, 0.03f, 0.09f, 0.05f), 0, H("6D4C41"), 0, 0.05f, 3);
                        else Kit.Cone(mb, M(0.07f * s, 0.38f, 0.11f, 0, 0, -12 * s), 4, 0.045f, 0f, 0.09f, fur, 0.05f, 3);
                        Kit.Ico(mb, M(0.045f * s, 0.32f, 0.22f, 0, 0, 0, 0.02f, 0.025f, 0.01f), 0, blk, 0, 0, 4);
                        for (int fb = -1; fb <= 1; fb += 2) Kit.Box(mb, M(0.06f * s, 0.04f, fb * 0.09f), new Vector3(0.04f, 0.08f, 0.04f), fur * 0.9f);
                    }
                    Kit.Ico(mb, M(0, 0.28f, 0.23f, 0, 0, 0, 0.025f, 0.02f, 0.015f), 0, i == 2 ? H("F48FB1") : blk, 0, 0, 5);
                    if (i == 5)
                    {
                        Kit.Ico(mb, M(0, 0.26f, 0.19f, 0, 0, 0, 0.06f, 0.04f, 0.05f), 0, Color.white, 0, 0.03f, 6);
                        Kit.Ico(mb, M(0, 0.2f, -0.24f, -30, 0, 0, 0.07f, 0.07f, 0.14f), 1, fur, 0.03f, 0.05f, 7);
                        Kit.Ico(mb, M(0, 0.26f, -0.34f, -30, 0, 0, 0.04f, 0.04f, 0.05f), 0, Color.white, 0, 0.03f, 8);
                    }
                    else Kit.Box(mb, M(0, 0.24f, -0.2f, -40, 0, 0), new Vector3(0.03f, 0.03f, 0.16f), fur);
                    break;
                }
                case 4: // frog
                    Kit.Ico(mb, M(0, 0.12f, 0, 0, 0, 0, 0.16f, 0.11f, 0.16f), 1, H("7CB342"), 0.03f, 0.05f, 1);
                    for (int s = -1; s <= 1; s += 2) { Kit.Ico(mb, M(0.08f * s, 0.24f, 0.08f, 0, 0, 0, 0.05f, 0.05f, 0.05f), 0, Color.white, 0, 0, 2); Kit.Ico(mb, M(0.085f * s, 0.25f, 0.12f, 0, 0, 0, 0.025f, 0.025f, 0.02f), 0, blk, 0, 0, 3); Kit.Ico(mb, M(0.15f * s, 0.04f, -0.06f, 0, 0, 0, 0.06f, 0.04f, 0.09f), 0, H("689F38"), 0, 0.05f, 4); }
                    Kit.Box(mb, M(0, 0.12f, 0.155f), new Vector3(0.12f, 0.012f, 0.01f), H("33691E"));
                    break;
                case 6: // bumblebee (flies; wings separate)
                    for (int k = 0; k < 3; k++) Kit.Ico(mb, M(0, 0.05f, -0.06f + k * 0.06f, 0, 0, 0, 0.08f, 0.075f, 0.05f), 1, k == 1 ? blk : H("FDD835"), 0, 0.04f, k);
                    Kit.Ico(mb, M(0, 0.06f, 0.1f, 0, 0, 0, 0.06f, 0.06f, 0.05f), 1, blk, 0, 0.03f, 4);
                    Kit.Cone(mb, M(0, 0.05f, -0.12f, -90, 0, 0), 4, 0.02f, 0f, 0.05f, blk);
                    for (int s = -1; s <= 1; s += 2) Kit.Box(mb, M(0.025f * s, 0.13f, 0.12f, 0, 0, 20 * s), new Vector3(0.008f, 0.06f, 0.008f), blk);
                    break;
                case 7: // butterfly (flies; wings separate)
                    Kit.Ico(mb, M(0, 0.04f, 0, 0, 0, 0, 0.025f, 0.025f, 0.12f), 0, H("3E2723"), 0, 0, 1);
                    for (int s = -1; s <= 1; s += 2) Kit.Box(mb, M(0.02f * s, 0.07f, 0.12f, 30, 0, 20 * s), new Vector3(0.006f, 0.006f, 0.07f), H("3E2723"));
                    break;
                case 8: // owl
                    Kit.Ico(mb, M(0, 0.2f, 0, 0, 0, 0, 0.15f, 0.2f, 0.14f), 1, H("8D6E63"), 0.03f, 0.05f, 1);
                    Kit.Ico(mb, M(0, 0.18f, 0.08f, 0, 0, 0, 0.1f, 0.13f, 0.08f), 1, H("D7CCC8"), 0, 0.04f, 2);
                    for (int s = -1; s <= 1; s += 2)
                    {
                        Disc(mb, M(0.055f * s, 0.3f, 0.13f), 0.05f, 10, H("FFF59D"));
                        Disc(mb, M(0.055f * s, 0.3f, 0.135f), 0.025f, 8, blk);
                        Kit.Cone(mb, M(0.09f * s, 0.38f, 0.02f, 0, 0, -20 * s), 4, 0.03f, 0f, 0.07f, H("6D4C41"));
                        Kit.Ico(mb, M(0.14f * s, 0.18f, -0.01f, 0, 0, 10 * s, 0.03f, 0.12f, 0.08f), 0, H("6D4C41"), 0, 0.05f, 3);
                    }
                    Kit.Cone(mb, M(0, 0.25f, 0.13f, 110, 0, 0), 4, 0.02f, 0f, 0.05f, H("FFB300"));
                    break;
                case 9: // turtle
                    Kit.Ico(mb, M(0, 0.1f, 0, 0, 0, 0, 0.17f, 0.1f, 0.2f), 1, H("558B2F"), 0.04f, 0.1f, 1);
                    for (int k = 0; k < 5; k++) Kit.Ico(mb, M(Mathf.Cos(k * 1.26f) * 0.08f, 0.17f, Mathf.Sin(k * 1.26f) * 0.1f, 0, 0, 0, 0.05f, 0.03f, 0.05f), 0, H("8BC34A"), 0, 0.05f, 2 + k);
                    Kit.Ico(mb, M(0, 0.08f, 0.23f, 0, 0, 0, 0.06f, 0.055f, 0.07f), 1, H("AED581"), 0, 0.04f, 8);
                    for (int s = -1; s <= 1; s += 2) { Kit.Ico(mb, M(0.03f * s, 0.11f, 0.28f, 0, 0, 0, 0.012f, 0.012f, 0.01f), 0, blk, 0, 0, 9); for (int fb = -1; fb <= 1; fb += 2) Kit.Ico(mb, M(0.14f * s, 0.04f, fb * 0.12f, 0, 0, 0, 0.05f, 0.03f, 0.04f), 0, H("AED581"), 0, 0.04f, 10); }
                    break;
                case 10: // hamster
                    Kit.Ico(mb, M(0, 0.13f, 0, 0, 0, 0, 0.15f, 0.13f, 0.17f), 1, H("FFCC80"), 0.03f, 0.05f, 1);
                    Kit.Ico(mb, M(0, 0.11f, 0.08f, 0, 0, 0, 0.11f, 0.08f, 0.1f), 1, Color.white, 0, 0.03f, 2);
                    for (int s = -1; s <= 1; s += 2) { Kit.Ico(mb, M(0.08f * s, 0.25f, 0.05f, 0, 0, 0, 0.04f, 0.04f, 0.02f), 0, H("F8BBD0"), 0, 0, 3); Kit.Ico(mb, M(0.05f * s, 0.18f, 0.16f, 0, 0, 0, 0.018f, 0.018f, 0.01f), 0, blk, 0, 0, 4); }
                    Kit.Ico(mb, M(0, 0.14f, 0.18f, 0, 0, 0, 0.015f, 0.012f, 0.01f), 0, H("F06292"), 0, 0, 5);
                    break;
                case 11: // robot (hovers)
                    Kit.Box(mb, M(0, 0.1f, 0), new Vector3(0.2f, 0.16f, 0.18f), H("B0BEC5"));
                    Kit.Box(mb, M(0, 0.25f, 0.01f), new Vector3(0.18f, 0.13f, 0.16f), H("CFD8DC"));
                    Kit.Box(mb, M(0, 0.26f, 0.095f), new Vector3(0.13f, 0.06f, 0.01f), H("263238"));
                    for (int s = -1; s <= 1; s += 2) { Kit.Box(mb, M(0.035f * s, 0.26f, 0.1f), new Vector3(0.03f, 0.025f, 0.01f), H("00E5FF")); Kit.Box(mb, M(0.13f * s, 0.11f, 0), new Vector3(0.04f, 0.1f, 0.05f), H("90A4AE")); }
                    Kit.Box(mb, M(0, 0.37f, 0), new Vector3(0.012f, 0.1f, 0.012f), H("78909C"));
                    Kit.Ico(mb, M(0, 0.43f, 0, 0, 0, 0, 0.025f, 0.025f, 0.025f), 0, H("FF5252"), 0, 0, 6);
                    Kit.Cone(mb, M(0, -0.02f, 0), 8, 0.06f, 0.09f, 0.03f, H("FFAB00"));
                    break;
                case 12: // baby dragon (flies; wings separate)
                    Kit.Ico(mb, M(0, 0.12f, 0, 0, 0, 0, 0.12f, 0.12f, 0.16f), 1, H("43A047"), 0.03f, 0.05f, 1);
                    Kit.Ico(mb, M(0, 0.11f, 0.05f, 0, 0, 0, 0.08f, 0.09f, 0.1f), 1, H("C5E1A5"), 0, 0.03f, 2);
                    Kit.Ico(mb, M(0, 0.24f, 0.14f, 0, 0, 0, 0.1f, 0.09f, 0.11f), 1, H("43A047"), 0.03f, 0.05f, 3);
                    for (int s = -1; s <= 1; s += 2) { Kit.Cone(mb, M(0.05f * s, 0.31f, 0.1f, -30, 0, -10 * s), 4, 0.025f, 0f, 0.07f, H("FFF8E1")); Kit.Ico(mb, M(0.045f * s, 0.27f, 0.23f, 0, 0, 0, 0.02f, 0.025f, 0.01f), 0, blk, 0, 0, 4); }
                    Kit.Box(mb, M(0, 0.1f, -0.2f, -20, 0, 0), new Vector3(0.04f, 0.04f, 0.16f), H("388E3C"));
                    Kit.Cone(mb, M(0, 0.14f, -0.28f, -70, 0, 0), 4, 0.04f, 0f, 0.07f, H("FFB300"));
                    for (int k = 0; k < 3; k++) Kit.Cone(mb, M(0, 0.23f - k * 0.02f, 0.02f - k * 0.08f, -20, 0, 0), 4, 0.025f, 0f, 0.05f, H("FFB300"));
                    break;
                case 13: // penguin
                    Kit.Ico(mb, M(0, 0.18f, 0, 0, 0, 0, 0.13f, 0.18f, 0.12f), 1, H("263238"), 0.02f, 0.04f, 1);
                    Kit.Ico(mb, M(0, 0.16f, 0.06f, 0, 0, 0, 0.09f, 0.14f, 0.07f), 1, Color.white, 0, 0.03f, 2);
                    for (int s = -1; s <= 1; s += 2) { Kit.Ico(mb, M(0.04f * s, 0.29f, 0.11f, 0, 0, 0, 0.018f, 0.02f, 0.01f), 0, blk, 0, 0, 3); Kit.Ico(mb, M(0.13f * s, 0.16f, 0, 0, 0, 15 * s, 0.025f, 0.1f, 0.05f), 0, H("263238"), 0, 0.03f, 4); Kit.Box(mb, M(0.05f * s, 0.01f, 0.05f), new Vector3(0.05f, 0.02f, 0.08f), H("FF9800")); }
                    Kit.Cone(mb, M(0, 0.26f, 0.12f, 90, 0, 0), 4, 0.025f, 0f, 0.06f, H("FF9800"));
                    Kit.Cone(mb, M(0, 0.33f, 0, -10, 0, 0), 8, 0.1f, 0.1f, 0.03f, H("E53935"), 0, 5, false); // scarf
                    break;
                case 14: // ghost (floats)
                    Kit.Ico(mb, M(0, 0.2f, 0, 0, 0, 0, 0.14f, 0.16f, 0.13f), 1, H("F5F5F5"), 0.02f, 0.03f, 1);
                    for (int k = 0; k < 5; k++) { float a = k * 1.256f; Kit.Cone(mb, M(Mathf.Cos(a) * 0.09f, 0.08f, Mathf.Sin(a) * 0.09f, 180, 0, 0), 4, 0.05f, 0f, 0.08f, H("EEEEEE")); }
                    for (int s = -1; s <= 1; s += 2) Kit.Ico(mb, M(0.05f * s, 0.24f, 0.12f, 0, 0, 0, 0.025f, 0.035f, 0.01f), 0, blk, 0, 0, 2);
                    Kit.Ico(mb, M(0, 0.17f, 0.125f, 0, 0, 0, 0.03f, 0.025f, 0.01f), 0, blk, 0, 0, 3);
                    break;
                case 15: // bunny
                    Kit.Ico(mb, M(0, 0.13f, -0.02f, 0, 0, 0, 0.12f, 0.12f, 0.15f), 1, Color.white, 0.03f, 0.04f, 1);
                    Kit.Ico(mb, M(0, 0.27f, 0.08f, 0, 0, 0, 0.09f, 0.09f, 0.09f), 1, Color.white, 0.03f, 0.04f, 2);
                    for (int s = -1; s <= 1; s += 2) { Kit.Ico(mb, M(0.04f * s, 0.42f, 0.04f, -10, 0, -8 * s, 0.025f, 0.1f, 0.015f), 0, Color.white, 0, 0.03f, 3); Kit.Ico(mb, M(0.04f * s, 0.42f, 0.055f, -10, 0, -8 * s, 0.012f, 0.07f, 0.008f), 0, H("F8BBD0"), 0, 0, 4); Kit.Ico(mb, M(0.035f * s, 0.29f, 0.16f, 0, 0, 0, 0.015f, 0.018f, 0.01f), 0, blk, 0, 0, 5); }
                    Kit.Ico(mb, M(0, 0.15f, -0.17f, 0, 0, 0, 0.05f, 0.05f, 0.05f), 0, Color.white, 0.1f, 0.03f, 6);
                    Kit.Ico(mb, M(0, 0.26f, 0.17f, 0, 0, 0, 0.015f, 0.012f, 0.01f), 0, H("F06292"), 0, 0, 7);
                    break;
                case 17: // teddy bear hugging a heart
                    Color tb = H("A1887F");
                    Kit.Ico(mb, M(0, 0.14f, 0, 0, 0, 0, 0.13f, 0.14f, 0.12f), 1, tb, 0.03f, 0.05f, 1);
                    Kit.Ico(mb, M(0, 0.32f, 0.02f, 0, 0, 0, 0.11f, 0.1f, 0.1f), 1, tb, 0.03f, 0.05f, 2);
                    Kit.Ico(mb, M(0, 0.29f, 0.11f, 0, 0, 0, 0.05f, 0.04f, 0.03f), 1, H("D7CCC8"), 0, 0.03f, 3);
                    Kit.Ico(mb, M(0, 0.31f, 0.14f, 0, 0, 0, 0.018f, 0.014f, 0.01f), 0, blk, 0, 0, 4);
                    for (int s = -1; s <= 1; s += 2)
                    {
                        Kit.Ico(mb, M(0.08f * s, 0.42f, 0.01f, 0, 0, 0, 0.04f, 0.04f, 0.025f), 1, H("8D6E63"), 0, 0.03f, 5);
                        Kit.Ico(mb, M(0.04f * s, 0.35f, 0.1f, 0, 0, 0, 0.013f, 0.016f, 0.01f), 0, blk, 0, 0, 6);
                        Kit.Ico(mb, M(0.07f * s, 0.04f, 0.05f, 0, 0, 0, 0.05f, 0.04f, 0.06f), 1, tb, 0, 0.04f, 7);
                    }
                    Heart3D(mb, M(0, 0.15f, 0.13f), 0.06f, H("E53935"));
                    break;
                case 18: // lamb
                    for (int k = 0; k < 7; k++)
                    {
                        float a = k * Mathf.PI * 2 / 7;
                        Kit.Ico(mb, M(Mathf.Cos(a) * 0.08f, 0.17f + (k % 2) * 0.03f, Mathf.Sin(a) * 0.1f - 0.02f, 0, 0, 0, 0.08f, 0.08f, 0.08f), 1, H("FAFAFA"), 0.04f, 0.04f, 10 + k);
                    }
                    Kit.Ico(mb, M(0, 0.2f, 0, 0, 0, 0, 0.13f, 0.11f, 0.15f), 1, Color.white, 0.04f, 0.04f, 1);
                    Kit.Ico(mb, M(0, 0.25f, 0.16f, 0, 0, 0, 0.065f, 0.075f, 0.075f), 1, H("4E342E"), 0.02f, 0.04f, 2);
                    Kit.Ico(mb, M(0, 0.32f, 0.14f, 0, 0, 0, 0.06f, 0.04f, 0.05f), 1, H("FAFAFA"), 0.04f, 0.03f, 3);
                    for (int s = -1; s <= 1; s += 2)
                    {
                        Kit.Ico(mb, M(0.07f * s, 0.27f, 0.15f, 0, 0, -50 * s, 0.045f, 0.02f, 0.025f), 0, H("5D4037"), 0, 0, 4);
                        Kit.Ico(mb, M(0.025f * s, 0.27f, 0.225f, 0, 0, 0, 0.013f, 0.013f, 0.01f), 0, Color.white, 0, 0, 5);
                        for (int f = -1; f <= 1; f += 2) Kit.Cone(mb, M(0.06f * s, 0f, 0.06f * f), 5, 0.022f, 0.02f, 0.11f, H("4E342E"), 0, 6);
                    }
                    break;
                case 16: // crab
                    Kit.Ico(mb, M(0, 0.1f, 0, 0, 0, 0, 0.17f, 0.08f, 0.12f), 1, H("E53935"), 0.03f, 0.05f, 1);
                    for (int s = -1; s <= 1; s += 2)
                    {
                        Kit.Box(mb, M(0.045f * s, 0.19f, 0.08f), new Vector3(0.015f, 0.08f, 0.015f), H("C62828"));
                        Kit.Ico(mb, M(0.045f * s, 0.24f, 0.08f, 0, 0, 0, 0.025f, 0.025f, 0.025f), 0, Color.white, 0, 0, 2);
                        Kit.Ico(mb, M(0.045f * s, 0.245f, 0.1f, 0, 0, 0, 0.012f, 0.012f, 0.008f), 0, blk, 0, 0, 3);
                        Kit.Ico(mb, M(0.2f * s, 0.12f, 0.12f, 0, 0, 0, 0.06f, 0.05f, 0.06f), 1, H("EF5350"), 0, 0.04f, 4);
                        Kit.Cone(mb, M(0.22f * s, 0.15f, 0.16f, 60, 0, 0), 3, 0.03f, 0f, 0.07f, H("C62828"));
                        for (int k = -1; k <= 1; k++) Kit.Box(mb, M(0.17f * s, 0.04f, k * 0.06f, 0, 0, 40 * s), new Vector3(0.12f, 0.015f, 0.015f), H("C62828"));
                    }
                    break;
            }
            mesh = mb.Build(key);
            cache[key] = mesh;
            return mesh;
        }

        /// <summary>Event token shown on the map (snowflake, pumpkin, egg or beach ball), about 0.5 across.</summary>
        public static Mesh Token(string evt)
        {
            string key = "tok_" + evt;
            if (cache.TryGetValue(key, out var mesh)) return mesh;
            var mb = new MB();
            switch (evt)
            {
                case "winter":
                    for (int k = 0; k < 3; k++)
                    {
                        Kit.Box(mb, M(0, 0, 0, 0, 0, k * 60), new Vector3(0.05f, 0.5f, 0.05f), H("E3F2FD"));
                        for (int s = -1; s <= 1; s += 2)
                            for (int e = -1; e <= 1; e += 2)
                                Kit.Box(mb, M(0, 0, 0, 0, 0, k * 60) * M(0, 0.16f * s, 0, 0, 0, 45 * e) * M(0, 0.05f * s, 0), new Vector3(0.035f, 0.1f, 0.035f), H("BBDEFB"));
                    }
                    Kit.Ico(mb, M(0, 0, 0, 0, 0, 0, 0.07f, 0.07f, 0.07f), 0, Color.white, 0, 0, 1);
                    break;
                case "spooky":
                    Kit.Ico(mb, M(0, 0, 0, 0, 0, 0, 0.24f, 0.19f, 0.24f), 1, H("FB8C00"), 0.06f, 0.08f, 1);
                    Kit.Cone(mb, M(0, 0.17f, 0, 0, 0, 10), 5, 0.035f, 0.03f, 0.1f, H("33691E"));
                    for (int s = -1; s <= 1; s += 2) Kit.Cone(mb, M(0.08f * s, 0.05f, 0.21f, -90, 0, 0), 3, 0.045f, 0f, 0.02f, H("3E2723"));
                    Kit.Box(mb, M(0, -0.06f, 0.22f), new Vector3(0.14f, 0.03f, 0.02f), H("3E2723"));
                    break;
                case "valentine":
                    Heart3D(mb, M(0, -0.05f, 0), 0.22f, H("E53935"));
                    Heart3D(mb, M(0.05f, 0.02f, 0.06f), 0.08f, H("F8BBD0"));
                    break;
                case "easter":
                    Kit.Ico(mb, M(0, 0, 0, 0, 0, 0, 0.17f, 0.23f, 0.17f), 1, H("C62828"), 0.02f, 0.04f, 1);
                    Kit.Ico(mb, M(-0.06f, 0.09f, 0.11f, 0, 0, 0, 0.035f, 0.05f, 0.02f), 0, H("FFCDD2"), 0, 0, 2);
                    break;
                case "spring":
                    Kit.Ico(mb, M(0, 0, 0, 0, 0, 0, 0.17f, 0.23f, 0.17f), 1, H("CE93D8"), 0.02f, 0.03f, 1);
                    Kit.Cone(mb, M(0, -0.02f, 0), 10, 0.172f, 0.172f, 0.06f, H("FFF59D"), 0, 2, false);
                    Kit.Cone(mb, M(0, 0.1f, 0), 10, 0.14f, 0.14f, 0.035f, H("80DEEA"), 0, 3, false);
                    break;
                default: // summer beach ball
                    Color[] bc = { H("E53935"), Color.white, H("1E88E5"), Color.white, H("FDD835"), Color.white };
                    for (int k = 0; k < 6; k++) Kit.Ico(mb, M(0, 0, 0, 0, k * 30, 0, 0.22f, 0.22f, 0.04f), 1, bc[k], 0, 0, k);
                    break;
            }
            mesh = mb.Build(key);
            cache[key] = mesh;
            return mesh;
        }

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

                case 9: w.Puff(at + Random.insideUnitSphere * k * 0.25f, Random.value < 0.5f ? Color.white : Skins.H("B3E5FC"), 0.08f * k, -0.5f * k, 1.4f, 0.3f); break;
                case 10: w.Puff(at + Random.insideUnitSphere * k * 0.15f, Random.value < 0.5f ? Skins.H("7E57C2") : Skins.H("42A5F5"), 0.1f * k, 1.2f * k, 1f, 0.3f); break;
                case 11: w.Puff(at + Random.insideUnitSphere * k * 0.35f, Skins.H("FFF59D"), 0.07f * k, 0f, 0.25f, 1f); break;
                case 12: w.Puff(at, Skins.H("F48FB1"), 0.2f * k, 0.4f * k, 1.3f, 0.1f); break;
                case 13: w.Puff(at + Random.insideUnitSphere * k * 0.3f, Color.HSVToRGB(Random.value, 0.75f, 1f), 0.07f * k, -1.6f * k, 1f, 0.2f); break;
                case 14: w.Puff(at, Color.Lerp(Skins.H("76FF03"), Skins.H("33691E"), Random.value * 0.6f), 0.14f * k, 0.8f * k, 0.9f, 0.7f); break;
                case 15: w.Puff(at + Random.insideUnitSphere * k * 0.25f, Color.Lerp(Skins.H("311B92"), Skins.H("00B0FF"), Random.value), 0.12f * k, 0.2f * k, 1.4f, 0.9f); break;
                case 16: w.Puff(at + Random.insideUnitSphere * k * 0.2f, Random.value < 0.6f ? Skins.H("F8BBD0") : Color.white, 0.1f * k, -0.8f * k, 1.6f, 0f); break;
                case 17: w.Puff(at, Skins.H("FFD54F"), 0.11f * k, -1.4f * k, 0.8f, 0.6f); break;
                case 18: w.Puff(at, Color.Lerp(Skins.H("1A237E"), Skins.H("000000"), Random.value), 0.16f * k, -0.3f * k, 1.2f, 0f); break;
                case 19: w.Puff(at, Color.Lerp(Skins.H("D50000"), Skins.H("FF6D00"), Random.value), 0.16f * k, -2f * k, 0.7f, 0.9f); break;
                case 20: w.Puff(at, Color.HSVToRGB(Mathf.Lerp(0.35f, 0.8f, Mathf.PingPong(t * 0.3f, 1f)), 0.7f, 1f), 0.14f * k, 0.9f * k, 1.3f, 0.8f); break;

                case 21: w.Puff(at + Random.insideUnitSphere * k * 0.2f, Random.value < 0.5f ? Skins.H("E53935") : Color.white, 0.1f * k, 0.2f * k, 1.2f, 0.3f); break;
                case 22: w.Puff(at + Random.insideUnitSphere * k * 0.3f, Color.HSVToRGB(new[] { 0.08f, 0.55f, 0.85f, 0.15f }[Random.Range(0, 4)], 0.7f, 1f), 0.11f * k, 1.0f * k, 1.4f, 0.4f); break;
                case 23: w.Puff(at + Random.insideUnitSphere * k * 0.25f, Random.value < 0.5f ? Skins.H("E53935") : Skins.H("F48FB1"), 0.12f * k, 1.3f * k, 1.3f, 0.6f); break;
                case 24: w.Puff(at + Random.insideUnitSphere * k * 0.2f, Random.value < 0.75f ? Skins.H("C62828") : Skins.H("FFD54F"), 0.13f * k, -0.6f * k, 1.2f, 0.3f); break;
            }
        }
    }
}
