using System.Collections.Generic;
using UnityEngine;

namespace Snake3D
{
    /// <summary>Seasonal events in play: tokens to pick up on the map, a HUD counter, the event screen, and event weather.</summary>
    public partial class GameManager
    {
        class EvToken { public Transform t; public Vector2 p; public float life, phase; }
        readonly List<EvToken> evTokens = new List<EvToken>();
        float evTokenT;
        int runTokens;

        SeasonEvent CurEvent => SeasonEvents.Current;

        void EventReset()
        {
            foreach (var k in evTokens) if (k.t != null) Destroy(k.t.gameObject);
            evTokens.Clear();
            evTokenT = Random.Range(5f, 9f);
            runTokens = 0;
        }

        /// <summary>Event weather: snow at Winter Fest, fireflies in Spooky Season, petals in Spring Bloom (most of the time).</summary>
        Wx EventWeather(Wx w)
        {
            var e = CurEvent;
            if (e == null) return w;
            if (e.id == "winter" && Random.value < 0.6f) return Wx.Snow;
            if (e.id == "spooky" && Random.value < 0.5f) return Wx.Fireflies;
            if ((e.id == "spring" || e.id == "valentine" || e.id == "easter") && Random.value < 0.5f) return Wx.Petals;
            return w;
        }

        /// <summary>During an event: a token turns up every 12-20 s (only you see yours); touch it to collect.</summary>
        void EventTick(float dt, Snake me)
        {
            var e = CurEvent;
            if (e == null || me == null) return;
            for (int i = evTokens.Count - 1; i >= 0; i--)
            {
                var k = evTokens[i];
                k.life -= dt;
                float blink = k.life < 3f && Mathf.Repeat(k.life * 5f, 1f) < 0.4f ? 0f : 1f;
                k.t.localScale = Vector3.one * Mathf.Min(1f, (25f - k.life) * 4f) * blink;
                k.t.position = new Vector3(k.p.x, 0.55f + Mathf.Sin(clock * 2.5f + k.phase) * 0.12f, k.p.y);
                k.t.rotation = Quaternion.Euler(0, clock * 90f + k.phase * 50f, 0);
                if (me.alive && (me.HeadXZ - k.p).magnitude < 0.9f) { CollectToken(e, k); Destroy(k.t.gameObject); evTokens.RemoveAt(i); continue; }
                if (k.life <= 0f) { Destroy(k.t.gameObject); evTokens.RemoveAt(i); }
            }
            if (!me.alive) return;
            evTokenT -= dt;
            if (evTokenT <= 0f)
            {
                evTokenT = Random.Range(12f, 20f);
                if (evTokens.Count < 2)
                {
                    Vector2 p = world.FreeSpot(null);
                    var go = world.MakeObj("Token", CosMeshes.Token(e.id), transform, true);
                    world.Tint(go.GetComponent<Renderer>(), Color.white, 0.25f);
                    evTokens.Add(new EvToken { t = go.transform, p = p, life = 25f, phase = Random.value * 6f });
                    world.Burst(new Vector3(p.x, 0.5f, p.y), e.color, 8, 2f, 0.1f);
                }
            }
        }

        void CollectToken(SeasonEvent e, EvToken k)
        {
            int before = e.Tokens, after = before + 1;
            e.Tokens = after;
            runTokens++;
            world.Burst(new Vector3(k.p.x, 0.5f, k.p.y), e.color, 14, 3f, 0.12f);
            AddPopup(new Vector3(k.p.x, 0.8f, k.p.y), e.token.ToUpper() + " +1", e.color, 1.1f);
            Sfx.I.Play("gold", 0.6f, 1.2f);
            var rewards = e.Rewards;
            for (int i = 0; i < e.tiers.Length && i < rewards.Length; i++)
                if (before < e.tiers[i] && after >= e.tiers[i] && !rewards[i].Owned)
                {
                    rewards[i].Buy();
                    Ach.Toasts.Enqueue("<b>" + rewards[i].name + "</b>\n" + e.name + " reward");
                }
        }

        void DrawEventHud()
        {
            var e = CurEvent;
            if (e == null) return;
            var st = new GUIStyle(sSmall) { alignment = TextAnchor.MiddleRight, fontSize = F(22), fontStyle = FontStyle.Bold, wordWrap = false };
            Label(R(VW - 330, 210, 306, 36), e.tokens + " " + runTokens, st, e.color);
        }

        /// <summary>Title-screen banner for the running event (tap to see rewards).</summary>
        void DrawEventBanner(float y)
        {
            var e = CurEvent;
            if (e == null) return;
            float w = 600, x = (VW - w) / 2;
            int got = e.Tokens, goal = e.tiers[e.tiers.Length - 1];
            var st = new GUIStyle(sBtnSmall) { fontSize = F(22) };
            if (Btn(R(x, y, w, 72), e.name.ToUpper() + "   " + Mathf.Min(got, goal) + "/" + goal + " " + e.tokens.ToLower() + "   ·   " + e.DaysLeft + " days left", st)) state = State.Event;
            GUI.color = e.color;
            GUI.DrawTexture(R(x + 8, y + 62, (w - 16) * Mathf.Clamp01(got / (float)goal), 6), tWhite);
            GUI.color = Color.white;
        }

        void DrawEventScreen()
        {
            var e = CurEvent;
            if (e == null) { state = State.Title; return; }
            float pw = Mathf.Min(660, VW - 40), px = (VW - pw) / 2, cx = VW / 2;
            Label(R(0, 40, VW, 90), e.name.ToUpper(), new GUIStyle(sBig) { fontSize = F(60) }, e.color);
            Label(R(40, 130, VW - 80, 80), "Collect " + e.tokens.ToLower() + " that appear on the map in any game.\nOnly during the event: " + e.DaysLeft + " days left.", sSmall);
            int got = e.Tokens, goal = e.tiers[e.tiers.Length - 1];
            Panel(R(px, 230, pw, 40));
            GUI.color = e.color; GUI.DrawTexture(R(px + 6, 236, (pw - 12) * Mathf.Clamp01(got / (float)goal), 28), tWhite); GUI.color = Color.white;
            Label(R(px, 230, pw, 40), Mathf.Min(got, goal) + " / " + goal, new GUIStyle(sSmall) { fontSize = F(22), fontStyle = FontStyle.Bold });
            var rewards = e.Rewards;
            var name = new GUIStyle(sText) { alignment = TextAnchor.MiddleLeft, fontSize = F(28), fontStyle = FontStyle.Bold, wordWrap = false };
            var sub = new GUIStyle(sSmall) { alignment = TextAnchor.MiddleLeft, fontSize = F(20), wordWrap = false };
            for (int i = 0; i < rewards.Length && i < e.tiers.Length; i++)
            {
                var c = rewards[i];
                Rect r = R(px, 300 + i * 150, pw, 135);
                GUI.Box(r, GUIContent.none, c.Owned ? sBtnSel : sBtnOff);
                Rect ir = new Rect(r.x + 12 * ui, r.y + 12 * ui, 110 * ui, 110 * ui);
                GUI.color = new Color(0, 0, 0, 0.18f); GUI.DrawTexture(ir, tDot); GUI.color = c.Owned ? Color.white : new Color(0.7f, 0.7f, 0.7f, 0.9f);
                if (c.kind == CosKind.Trail) DrawTrailIcon(ir, c.index); else { var tex = Icon(c); if (tex != null) GUI.DrawTexture(ir, tex, ScaleMode.ScaleToFit, true); }
                GUI.color = Color.white;
                Label(new Rect(r.x + 140 * ui, r.y + 14 * ui, r.width - 150 * ui, 50 * ui), c.name, name);
                string kind = c.kind == CosKind.Pet ? "Pet" : c.kind == CosKind.Trail ? "Trail" : c.kind == CosKind.Hat ? "Hat" : "Glasses";
                Label(new Rect(r.x + 140 * ui, r.y + 70 * ui, r.width - 150 * ui, 40 * ui), c.Owned ? kind + " · yours! Wear it in the wardrobe" : kind + " · at " + e.tiers[i] + " " + e.tokens.ToLower(), sub, c.Owned ? Skins.H("FFF59D") : Color.white);
            }
            var others = new System.Text.StringBuilder("Other events: ");
            bool first = true;
            foreach (var o in SeasonEvents.All)
            {
                if (o == e) continue;
                others.Append(first ? "" : ", ").Append(o.name).Append(" (").Append(o.When).Append(")");
                first = false;
            }
            Label(R(40, 760, VW - 80, 110), others.ToString() + ".", new GUIStyle(sSmall) { fontSize = F(19) });
            if (Btn(R(cx - 160, VH - 150, 320, 96), "BACK")) state = State.Title;
        }
    }
}
