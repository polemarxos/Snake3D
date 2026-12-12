using System.Collections.Generic;
using UnityEngine;

namespace Snake3D
{
    /// <summary>Classic setup: pick a map (or random). Each map gets a little drawn card: its ground and sky colours and the shape of its obstacles.</summary>
    public partial class GameManager
    {
        bool mapPickOpen;
        int mapPage;
        readonly Dictionary<int, Texture2D> mapCards = new Dictionary<int, Texture2D>();

        Texture2D MapCard(int idx)
        {
            if (mapCards.TryGetValue(idx, out var t)) return t;
            const int n = 128;
            t = new Texture2D(n, n, TextureFormat.RGBA32, false) { filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp };
            var px = new Color32[n * n];
            if (idx < 0)
            {
                // "random": a rainbow pie
                for (int y = 0; y < n; y++) for (int x = 0; x < n; x++)
                {
                    float dx = x - n / 2f, dy = y - n / 2f, r = Mathf.Sqrt(dx * dx + dy * dy) / (n / 2f);
                    float a = Mathf.Repeat(Mathf.Atan2(dy, dx) / (Mathf.PI * 2f), 1f);
                    px[y * n + x] = r > 0.95f ? new Color32(0, 0, 0, 0) : (Color32)Color.HSVToRGB(Mathf.Floor(a * 8f) / 8f, 0.55f, 0.95f);
                }
            }
            else
            {
                var def = Maps.All[idx];
                var b = Maps.Biomes[Mathf.Clamp(def.biome, 0, Maps.Biomes.Length - 1)];
                var rnd = new System.Random(idx * 31 + 7);
                var blobs = Glyph(def.pattern, rnd);
                for (int y = 0; y < n; y++) for (int x = 0; x < n; x++)
                {
                    float u = (x + 0.5f) / n * 2f - 1f, v = (y + 0.5f) / n * 2f - 1f, r = Mathf.Sqrt(u * u + v * v);
                    Color c;
                    if (r > 0.97f) c = new Color(0, 0, 0, 0);
                    else if (r > 0.86f) c = b.hedge;
                    else
                    {
                        float noise = Mathf.PerlinNoise(x * 0.09f + idx, y * 0.09f);
                        c = Color.Lerp(b.g1, b.g2, noise);
                        foreach (var o in blobs)
                            if ((new Vector2(u, v) - o).sqrMagnitude < 0.0045f) { c = Color.Lerp(b.mountain, Color.black, 0.25f); break; }
                    }
                    px[y * n + x] = c;
                }
            }
            t.SetPixels32(px);
            t.Apply();
            mapCards[idx] = t;
            return t;
        }

        static float RD(System.Random r) => (float)r.NextDouble();

        /// <summary>Rough obstacle positions (in -0.8..0.8) that look like each map pattern.</summary>
        static List<Vector2> Glyph(Pattern p, System.Random r)
        {
            var l = new List<Vector2>();
            switch (p)
            {
                case Pattern.Scatter: for (int i = 0; i < 16; i++) { float a = RD(r) * 6.28f, rr = 0.2f + RD(r) * 0.6f; l.Add(new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * rr); } break;
                case Pattern.Ring: for (int i = 0; i < 22; i++) { if (i % 5 == 0) continue; float a = i * 6.28f / 22; l.Add(new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * 0.5f); } break;
                case Pattern.Cross: for (int k = 0; k < 4; k++) for (int i = 2; i < 8; i++) { float a = k * 1.571f + 0.4f; l.Add(new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * i * 0.1f); } break;
                case Pattern.Islands: for (int k = 0; k < 5; k++) { float a = k * 1.256f, cx = Mathf.Cos(a) * 0.5f, cy = Mathf.Sin(a) * 0.5f; for (int i = 0; i < 5; i++) l.Add(new Vector2(cx + (RD(r) - 0.5f) * 0.18f, cy + (RD(r) - 0.5f) * 0.18f)); } break;
                case Pattern.Spiral: for (int i = 0; i < 26; i++) { float a = i * 0.45f, rr = 0.12f + i * 0.026f; l.Add(new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * rr); } break;
                case Pattern.Pillars: for (int x = -2; x <= 2; x++) for (int y = -2; y <= 2; y++) if ((x + y) % 2 == 0 && !(x == 0 && y == 0)) l.Add(new Vector2(x, y) * 0.26f); break;
                case Pattern.Walls: for (int k = -1; k <= 1; k++) for (int i = -4; i <= 4; i++) if (i != (k == 0 ? 0 : k * 3)) l.Add(k % 2 == 0 ? new Vector2(i * 0.1f, k * 0.38f) : new Vector2(k * 0.38f, i * 0.1f)); break;
                case Pattern.Rows: for (int y = -2; y <= 2; y++) for (int x = -5; x <= 5; x++) if (x != 0) l.Add(new Vector2(x * 0.12f, y * 0.24f)); break;
            }
            return l;
        }

        /// <summary>Map row in the Classic setup: shows the choice; tap to open the picker.</summary>
        void DrawMapRow(float y)
        {
            float bw = 520, cx = VW / 2;
            int sel = Save.SoloMap;
            Rect r = R(cx - bw / 2, y, bw, 96);
            if (GUI.Button(r, GUIContent.none, sBtn)) { mapPickOpen = true; mapPage = Mathf.Max(0, (sel + 1) / 9); Sfx.I.Play("ui", 0.5f); }
            GUI.DrawTexture(new Rect(r.x + 10 * ui, r.y + 8 * ui, 80 * ui, 80 * ui), MapCard(sel), ScaleMode.ScaleToFit, true);
            Label(new Rect(r.x + 104 * ui, r.y, r.width - 120 * ui, r.height), "Map: " + (sel < 0 ? "Random" : Maps.All[sel].name), new GUIStyle(sText) { alignment = TextAnchor.MiddleLeft, fontSize = F(28), fontStyle = FontStyle.Bold, wordWrap = false, clipping = TextClipping.Clip });
        }

        void DrawMapPicker()
        {
            GUI.color = new Color(0, 0, 0, 0.55f); GUI.DrawTexture(new Rect(0, 0, Screen.width, Screen.height), tWhite); GUI.color = Color.white;
            Label(R(0, 50, VW, 80), "PICK A MAP", sBig);
            int total = Maps.All.Length + 1, per = 9, pages = (total + per - 1) / per;
            mapPage = Mathf.Clamp(mapPage, 0, pages - 1);
            float cw = 200, chh = 250, gx = (VW - (cw * 3 + 2 * 16)) / 2, gy = 160;
            var nm = new GUIStyle(sSmall) { fontSize = F(19), fontStyle = FontStyle.Bold, wordWrap = true, alignment = TextAnchor.UpperCenter };
            for (int k = 0; k < per; k++)
            {
                int i = mapPage * per + k;
                if (i >= total) break;
                int idx = i - 1;
                Rect r = R(gx + (k % 3) * (cw + 16), gy + (k / 3) * (chh + 16), cw, chh);
                if (GUI.Button(r, GUIContent.none, Save.SoloMap == idx ? sBtnSel : sBtn)) { Save.SoloMap = idx; mapPickOpen = false; Sfx.I.Play("ui", 0.5f); }
                GUI.DrawTexture(new Rect(r.x + 15 * ui, r.y + 12 * ui, 170 * ui, 170 * ui), MapCard(idx), ScaleMode.ScaleToFit, true);
                Label(new Rect(r.x + 6 * ui, r.y + 186 * ui, r.width - 12 * ui, 60 * ui), idx < 0 ? "Random" : Maps.All[idx].name, nm);
            }
            float by = gy + 3 * (chh + 16) + 10;
            if (mapPage > 0 && Btn(R(gx, by, 150, 90), "<", sBtnSmall)) mapPage--;
            if (mapPage < pages - 1 && Btn(R(VW - gx - 150, by, 150, 90), ">", sBtnSmall)) mapPage++;
            Label(R(0, by + 20, VW, 50), (mapPage + 1) + " / " + pages, sSmall);
            if (Btn(R(VW / 2 - 160, VH - 150, 320, 96), "CLOSE")) mapPickOpen = false;
        }
    }
}
