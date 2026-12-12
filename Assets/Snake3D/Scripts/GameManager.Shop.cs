using System;
using System.Collections.Generic;
using UnityEngine;

namespace Snake3D
{
    /// <summary>Shop: a free lucky-wheel spin every day (more for coins) and three half-price deals that change daily.</summary>
    public partial class GameManager
    {
        static readonly int[] WheelCoins = { 25, 100, 50, 250, 40, 150, 75, -1 };   // -1 = a random item
        static readonly int[] WheelWeight = { 20, 10, 18, 4, 20, 7, 15, 6 };
        static readonly string[] WheelText = { "25", "100", "50", "250", "40", "150", "75", "GIFT" };
        const int SpinPrice = 100;
        Texture2D wheelTex;
        float wheelAngle, wheelFrom, wheelTo, spinT = -1f;
        int spinResult, lastTickSeg;

        static string Today => DateTime.Now.ToString("yyyyMMdd");
        static bool FreeSpinReady => PlayerPrefs.GetString("spinday", "") != Today;

        Texture2D WheelTexture()
        {
            if (wheelTex != null) return wheelTex;
            const int n = 256;
            wheelTex = new Texture2D(n, n, TextureFormat.RGBA32, false) { filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp };
            Color[] cols = { Skins.H("EF5350"), Skins.H("FFCA28"), Skins.H("66BB6A"), Skins.H("42A5F5"), Skins.H("AB47BC"), Skins.H("FF7043"), Skins.H("26C6DA"), Skins.H("EC407A") };
            var px = new Color32[n * n];
            for (int y = 0; y < n; y++)
                for (int x = 0; x < n; x++)
                {
                    float dx = x - n / 2f + 0.5f, dy = (n - 1 - y) - n / 2f + 0.5f; // dy grows downward like the GUI
                    float r = Mathf.Sqrt(dx * dx + dy * dy) / (n / 2f);
                    Color c;
                    if (r > 1f) c = new Color(0, 0, 0, 0);
                    else if (r > 0.94f) c = Color.white;
                    else if (r < 0.14f) c = Skins.H("FFF8E1");
                    else
                    {
                        float a = Mathf.Repeat(Mathf.Atan2(dx, -dy) * Mathf.Rad2Deg, 360f); // clockwise from the top
                        int seg = Mathf.FloorToInt(a / 45f) % 8;
                        float edge = Mathf.Repeat(a, 45f);
                        c = edge < 0.8f || edge > 44.2f ? Color.white : cols[seg];
                    }
                    if (r > 0.98f && r <= 1f) c.a = Mathf.Clamp01((1f - r) * 50f);
                    px[y * n + x] = c;
                }
            wheelTex.SetPixels32(px);
            wheelTex.Apply();
            return wheelTex;
        }

        void StartSpin(bool paid)
        {
            if (spinT >= 0f) return;
            if (paid)
            {
                if (Save.Coins < SpinPrice) { Note("Need " + (SpinPrice - Save.Coins) + " more coins", 2f); return; }
                Save.Coins = Save.Coins - SpinPrice;
            }
            else { PlayerPrefs.SetString("spinday", Today); PlayerPrefs.Save(); }
            int total = 0; foreach (var w in WheelWeight) total += w;
            int pick = UnityEngine.Random.Range(0, total), seg = 0;
            for (; seg < 7; seg++) { pick -= WheelWeight[seg]; if (pick < 0) break; }
            spinResult = seg;
            float centre = seg * 45f + 22.5f + UnityEngine.Random.Range(-14f, 14f);
            float target = Mathf.Repeat(-centre, 360f);
            wheelFrom = wheelAngle;
            wheelTo = wheelAngle + 360f * 5f + Mathf.Repeat(target - Mathf.Repeat(wheelAngle, 360f), 360f);
            spinT = 0f;
            Sfx.I.Play("ui", 0.6f);
        }

        void TickSpin(float dt)
        {
            if (spinT < 0f) return;
            spinT += dt;
            float k = Mathf.Clamp01(spinT / 3.6f);
            float e = 1f - Mathf.Pow(1f - k, 3f);
            wheelAngle = Mathf.Lerp(wheelFrom, wheelTo, e);
            int segNow = Mathf.FloorToInt(Mathf.Repeat(-wheelAngle, 360f) / 45f);
            if (segNow != lastTickSeg) { lastTickSeg = segNow; Sfx.I.Play("tick", 0.35f, 1.3f); }
            if (k >= 1f) { spinT = -1f; GiveSpin(spinResult); }
        }

        void GiveSpin(int seg)
        {
            int coins = WheelCoins[seg];
            if (coins < 0)
            {
                var locked = new List<Cosmetic>();
                foreach (var c in Cosmetic.All) if (c.evt == null && !c.Unlocked) locked.Add(c);
                if (locked.Count > 0)
                {
                    var c = locked[UnityEngine.Random.Range(0, locked.Count)];
                    c.Buy();
                    Ach.Toasts.Enqueue("<b>" + c.name + "</b>\nfrom the lucky wheel");
                    Sfx.I.Play("best", 0.7f);
                    return;
                }
                coins = 300;
            }
            Save.Coins = Save.Coins + coins;
            Note("You won " + coins + " coins!", 2.5f);
            Sfx.I.Play("gold", 0.7f);
        }

        /// <summary>Today's 3 half-price deals (picked once a day from items you don't have yet).</summary>
        List<Cosmetic> TodaysDeals()
        {
            var deals = new List<Cosmetic>();
            if (PlayerPrefs.GetString("dealday", "") != Today)
            {
                var pool = new List<Cosmetic>();
                foreach (var c in Cosmetic.All) if (c.evt == null && !c.Unlocked) pool.Add(c);
                var rng = new System.Random(Today.GetHashCode());
                var ids = new List<string>();
                for (int i = 0; i < 3 && pool.Count > 0; i++) { int j = rng.Next(pool.Count); ids.Add(pool[j].kind + ":" + pool[j].index); pool.RemoveAt(j); }
                PlayerPrefs.SetString("dealday", Today);
                PlayerPrefs.SetString("dealids", string.Join(",", ids.ToArray()));
                PlayerPrefs.Save();
            }
            foreach (var s in PlayerPrefs.GetString("dealids", "").Split(','))
            {
                var p = s.Split(':');
                if (p.Length == 2 && Enum.TryParse(p[0], out CosKind k) && int.TryParse(p[1], out int idx)) { var c = Cosmetic.Get(k, idx); if (c != null) deals.Add(c); }
            }
            return deals;
        }

        void DrawShop()
        {
            float pw = Mathf.Min(660, VW - 40), px = (VW - pw) / 2, cx = VW / 2;
            Label(R(0, 30, VW, 80), "SHOP", sBig);
            Label(R(0, 108, VW, 36), "Coins <b>" + Save.Coins.ToString("N0") + "</b>", sSmall, Skins.H("FFE082"));

            // lucky wheel
            float wr = 190, wcy = 160 + wr;
            Rect wrect = R(cx - wr, wcy - wr, wr * 2, wr * 2);
            Vector2 pivot = new Vector2(cx * ui, wcy * ui);
            var m0 = GUI.matrix;
            GUIUtility.RotateAroundPivot(wheelAngle, pivot);
            GUI.DrawTexture(wrect, WheelTexture());
            GUI.matrix = m0;
            var segSt = new GUIStyle(sMid) { fontSize = F(30), alignment = TextAnchor.MiddleCenter };
            for (int i = 0; i < 8; i++)
            {
                float a = i * 45f + 22.5f + wheelAngle;
                GUIUtility.RotateAroundPivot(a, pivot);
                Label(R(cx - 60, wcy - wr * 0.78f, 120, 50), WheelText[i], segSt, Color.white);
                GUI.matrix = m0;
            }
            Label(R(cx - 40, wcy - wr - 46, 80, 70), "▼", new GUIStyle(sBig) { fontSize = F(56), alignment = TextAnchor.MiddleCenter }, Skins.H("FFFFFF"));
            bool free = FreeSpinReady;
            float by = wcy + wr + 20;
            if (spinT < 0f && Btn(R(cx - 220, by, 440, 90), free ? "SPIN  ·  FREE TODAY" : "SPIN  ·  " + SpinPrice + " COINS", free ? sBtnSel : sBtn)) StartSpin(!free);

            // daily deals
            float dy = by + 120;
            var span = DateTime.Today.AddDays(1) - DateTime.Now;
            Label(R(0, dy, VW, 40), "TODAY'S DEALS  ·  HALF PRICE  ·  new in " + (int)span.TotalHours + "h " + span.Minutes + "m", new GUIStyle(sSmall) { fontSize = F(22), fontStyle = FontStyle.Bold }, Skins.H("FFF59D"));
            var name = new GUIStyle(sText) { alignment = TextAnchor.MiddleLeft, fontSize = F(26), fontStyle = FontStyle.Bold, wordWrap = false, clipping = TextClipping.Clip };
            var sub = new GUIStyle(sSmall) { alignment = TextAnchor.MiddleLeft, fontSize = F(20), wordWrap = false };
            var deals = TodaysDeals();
            if (deals.Count == 0) Label(R(40, dy + 50, VW - 80, 60), "You own everything - no deals left!", sSmall);
            for (int i = 0; i < deals.Count; i++)
            {
                var c = deals[i];
                Rect r = R(px, dy + 50 + i * 104, pw, 94);
                int price = Mathf.Max(1, c.Price / 2);
                string key = "deal" + c.kind + c.index;
                if (GUI.Button(r, GUIContent.none, c.Unlocked ? sBtnSel : sBtn) && !c.Unlocked && TryBuy(key, price, c.name)) c.Buy();
                Rect ir = new Rect(r.x + 8 * ui, r.y + 7 * ui, 80 * ui, 80 * ui);
                GUI.color = new Color(0, 0, 0, 0.18f); GUI.DrawTexture(ir, tDot); GUI.color = Color.white;
                if (c.kind == CosKind.Trail) DrawTrailIcon(ir, c.index); else { var tex = Icon(c); if (tex != null) GUI.DrawTexture(ir, tex, ScaleMode.ScaleToFit, true); }
                string kind = c.kind == CosKind.Pet ? "Pet" : c.kind == CosKind.Trail ? "Trail" : c.kind == CosKind.Hat ? "Hat" : "Glasses";
                Label(new Rect(r.x + 100 * ui, r.y + 4 * ui, r.width - 110 * ui, 44 * ui), c.name + "  ·  " + kind, name);
                Label(new Rect(r.x + 100 * ui, r.y + 50 * ui, r.width - 110 * ui, 36 * ui),
                    c.Unlocked ? "Yours! Wear it in the wardrobe" : buyKey == key && Time.unscaledTime < buyUntil ? "Tap again: buy for " + price : "<b>" + price + "</b> coins  (was " + c.Price + ")", sub, c.Unlocked ? Skins.H("FFF59D") : Skins.H("FFE082"));
            }
            if (Btn(R(cx - 160, VH - 150, 320, 96), "BACK") && spinT < 0f) state = State.Title;
        }
    }
}
