using System;
using System.Collections.Generic;
using System.Globalization;
using UnityEngine;

namespace Snake3D
{
    [Serializable] public class LbEntry { public string n; public int c, o, wk, ws, v, tw, ts, pw, ps; }

    /// <summary>
    /// Leaderboard on the Games Hub server: every player keeps one retained message
    /// (bg/meadowsnake/lb/&lt;player id&gt;) with their bests; everyone reads them all.
    /// </summary>
    public partial class GameManager
    {
        readonly Dictionary<string, LbEntry> lb = new Dictionary<string, LbEntry>();
        bool lbDirty = true;
        int ranksTab;
        static readonly string[] RankTabs = { "TOURNEY", "THIS WEEK", "ALL-TIME", "ONLINE" };

        public static int WeekKey
        {
            get
            {
                var d = DateTime.Now;
                int w = CultureInfo.InvariantCulture.Calendar.GetWeekOfYear(d, CalendarWeekRule.FirstFourDayWeek, DayOfWeek.Monday);
                int y = d.Year;
                if (w >= 52 && d.Month == 1) y--;
                if (w == 1 && d.Month == 12) y++;
                return y * 100 + w;
            }
        }

        static int WeekBest => PlayerPrefs.GetInt("wk_key", 0) == WeekKey ? PlayerPrefs.GetInt("wk_best", 0) : 0;

        static void SubmitWeek(int score)
        {
            if (score <= WeekBest) return;
            PlayerPrefs.SetInt("wk_key", WeekKey);
            PlayerPrefs.SetInt("wk_best", score);
            PlayerPrefs.Save();
        }

        static string PlayerId
        {
            get
            {
                string id = PlayerPrefs.GetString("lb_id", "");
                if (id.Length < 8)
                {
                    const string a = "abcdefghjkmnpqrstuvwxyz23456789";
                    var sb = new System.Text.StringBuilder();
                    for (int i = 0; i < 10; i++) sb.Append(a[UnityEngine.Random.Range(0, a.Length)]);
                    id = sb.ToString();
                    PlayerPrefs.SetString("lb_id", id); PlayerPrefs.Save();
                }
                return id;
            }
        }

        /// <summary>After a game: remember the week's best and send it (connecting quietly if needed).</summary>
        void ScoreForRanks(int score)
        {
            SubmitWeek(score);
            lbDirty = true;
            EnsureNet();
        }

        void EnsureNet()
        {
            if (mq == null || mq.state == Mqtt.St.Failed || mq.state == Mqtt.St.Idle)
            {
                if (string.IsNullOrEmpty(myPid)) MakePid();
                Connect();
            }
        }

        void PublishLb()
        {
            if (mq == null || !mq.Connected) { lbDirty = true; return; }
            if (Save.Best(Mode.Classic) <= 0 && Save.Best(Mode.Online) <= 0) { lbDirty = false; return; }
            var e = new LbEntry { n = Save.PlayerName, c = Save.Best(Mode.Classic), o = Save.Best(Mode.Online), wk = WeekKey, ws = WeekBest, v = 1, tw = WeekKey, ts = TourneyBest, pw = TourneyPrevKey, ps = TourneyPrevBest };
            mq.Publish(Base + "lb/" + PlayerId, JsonUtility.ToJson(e), true);
            lb[PlayerId] = e;
            lbDirty = false;
        }

        bool RouteLb(string topic, string text)
        {
            if (!topic.StartsWith(Base + "lb/")) return false;
            string id = topic.Substring((Base + "lb/").Length);
            if (string.IsNullOrEmpty(text)) { lb.Remove(id); return true; }
            var e = JsonUtility.FromJson<LbEntry>(text);
            if (e != null && e.v == 1 && !string.IsNullOrEmpty(e.n)) lb[id] = e;
            return true;
        }

        int LbScore(LbEntry e)
        {
            switch (ranksTab)
            {
                case 0: return TourneyScore(e, WeekKey);
                case 1: return e.wk == WeekKey ? e.ws : 0;
                case 2: return e.c;
                default: return e.o;
            }
        }

        void DrawRanks()
        {
            float pw = Mathf.Min(680, VW - 30), px = (VW - pw) / 2;
            Label(R(0, 24, VW, 80), "RANKS", sBig);
            string status = mq == null ? "" : mq.state == Mqtt.St.Connecting ? "Connecting…" : mq.state == Mqtt.St.Failed ? "Can't reach the server" : lb.Count + " players";
            Label(R(0, 104, VW, 36), status, sSmall, Skins.H("FFF59D"));
            float tw = (pw - 24) / 4f;
            var tabSt = new GUIStyle(sBtnSmall) { fontSize = F(20) };
            var tabSel = new GUIStyle(sBtnSel) { fontSize = F(20) };
            for (int t = 0; t < RankTabs.Length; t++)
                if (Btn(R(px + t * (tw + 8), 150, tw, 70), RankTabs[t], ranksTab == t ? tabSel : tabSt)) ranksTab = t;

            var list = new List<KeyValuePair<string, LbEntry>>();
            foreach (var kv in lb) if (LbScore(kv.Value) > 0) list.Add(kv);
            list.Sort((a, b) => LbScore(b.Value).CompareTo(LbScore(a.Value)));
            string me = PlayerId;

            float top = 240, rowH = 76;
            int rows = 10;
            Panel(R(px, top, pw, rows * rowH + 24));
            var nm = new GUIStyle(sText) { alignment = TextAnchor.MiddleLeft, fontSize = F(28), fontStyle = FontStyle.Bold, wordWrap = false, clipping = TextClipping.Clip };
            var sc = new GUIStyle(nm) { alignment = TextAnchor.MiddleRight };
            for (int i = 0; i < Mathf.Min(rows, list.Count); i++)
            {
                bool mine = list[i].Key == me;
                float y = top + 12 + i * rowH;
                if (mine) { GUI.color = new Color(1f, 0.85f, 0.4f, 0.35f); GUI.DrawTexture(R(px + 10, y, pw - 20, rowH - 4), tWhite); GUI.color = Color.white; }
                Color c = i == 0 ? Skins.H("C98A00") : i == 1 ? Skins.H("7A8A96") : i == 2 ? Skins.H("A0602A") : Skins.H("33432E");
                nm.normal.textColor = sc.normal.textColor = c;
                GUI.Label(R(px + 24, y, 70, rowH), (i + 1) + ".", nm);
                nm.normal.textColor = Skins.H("33432E");
                GUI.Label(R(px + 90, y, pw - 290, rowH), list[i].Value.n + (mine ? " (you)" : ""), nm);
                GUI.Label(R(px + pw - 200, y, 176, rowH), LbScore(list[i].Value).ToString("N0"), sc);
            }
            if (list.Count == 0)
            {
                var em = new GUIStyle(sText) { fontSize = F(26) };
                em.normal.textColor = Skins.H("6A7A63");
                GUI.Label(R(px + 20, top + 20, pw - 40, rows * rowH - 20), mq != null && mq.Connected ? "No scores yet.\nPlay a game to be the first!" : "", em);
            }
            int myRank = list.FindIndex(k => k.Key == me);
            if (myRank >= rows) Label(R(0, top + rows * rowH + 40, VW, 44), "You: #" + (myRank + 1) + "  ·  " + LbScore(list[myRank].Value).ToString("N0"), sText, Skins.H("FFF59D"));
            else if (myRank < 0) Label(R(0, top + rows * rowH + 40, VW, 44), ranksTab <= 1 ? "Play this week to get on the board" : "Play to get on the board", sSmall);
            if (mq != null && mq.state == Mqtt.St.Failed && Btn(R(VW / 2 - 160, VH - 260, 320, 90), "TRY AGAIN", sBtnSmall)) Connect();
            if (Btn(R(VW / 2 - 160, VH - 140, 320, 96), "BACK")) state = State.Title;
        }
    }
}
