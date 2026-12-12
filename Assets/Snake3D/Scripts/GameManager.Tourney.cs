using System;
using System.Collections.Generic;
using UnityEngine;

namespace Snake3D
{
    /// <summary>
    /// Weekly tournament: everyone plays the same map and seed all week, with a weekly twist. Your best run goes on the
    /// TOURNEY board; when the week ends, the top 3 get coins and the Champion Crown.
    /// </summary>
    public partial class GameManager
    {
        static readonly string[] TourneyModName = { "SPEED WEEK", "GOLD RUSH", "GIANT HUNT", "PURE SKILL" };
        static readonly string[] TourneyModInfo = { "Everything moves 20% faster", "Golden apples turn up all the time", "A giant snake always comes for you", "No power-ups at all" };
        static readonly int[] TourneyPrize = { 500, 300, 150 };
        bool tourneyRun;

        static int TourneyMod => WeekKey % TourneyModName.Length;
        static int TourneyMap => (WeekKey * 7) % Maps.All.Length;
        static int TourneySeed => WeekKey * 7919 + 17;

        static int PrevWeekKey
        {
            get
            {
                var d = DateTime.Now.AddDays(-7);
                int w = System.Globalization.CultureInfo.InvariantCulture.Calendar.GetWeekOfYear(d, System.Globalization.CalendarWeekRule.FirstFourDayWeek, DayOfWeek.Monday);
                int y = d.Year;
                if (w >= 52 && d.Month == 1) y--;
                if (w == 1 && d.Month == 12) y++;
                return y * 100 + w;
            }
        }

        /// <summary>Moves last week's best aside when a new week starts.</summary>
        static void TourneyRollover()
        {
            int k = PlayerPrefs.GetInt("tw_key", 0);
            if (k != 0 && k != WeekKey)
            {
                PlayerPrefs.SetInt("tp_key", k); PlayerPrefs.SetInt("tp_best", PlayerPrefs.GetInt("tw_best", 0));
                PlayerPrefs.SetInt("tw_key", WeekKey); PlayerPrefs.SetInt("tw_best", 0);
                PlayerPrefs.Save();
            }
        }

        static int TourneyBest { get { TourneyRollover(); return PlayerPrefs.GetInt("tw_key", 0) == WeekKey ? PlayerPrefs.GetInt("tw_best", 0) : 0; } }
        static int TourneyPrevKey => PlayerPrefs.GetInt("tp_key", 0);
        static int TourneyPrevBest => PlayerPrefs.GetInt("tp_best", 0);

        static bool SubmitTourney(int score)
        {
            if (score <= TourneyBest) return false;
            PlayerPrefs.SetInt("tw_key", WeekKey); PlayerPrefs.SetInt("tw_best", score); PlayerPrefs.Save();
            return true;
        }

        static string TimeLeftInWeek()
        {
            var now = DateTime.Now;
            int days = ((int)DayOfWeek.Monday - (int)now.DayOfWeek + 7) % 7;
            if (days == 0) days = 7;
            var end = now.Date.AddDays(days);
            var left = end - now;
            return left.Days > 0 ? left.Days + "d " + left.Hours + "h left" : left.Hours + "h " + left.Minutes + "m left";
        }

        int TourneyScore(LbEntry e, int week) => e.tw == week ? e.ts : e.pw == week ? e.ps : 0;

        List<KeyValuePair<string, LbEntry>> TourneyBoard(int week)
        {
            var list = new List<KeyValuePair<string, LbEntry>>();
            foreach (var kv in lb) if (TourneyScore(kv.Value, week) > 0) list.Add(kv);
            list.Sort((a, b) => TourneyScore(b.Value, week).CompareTo(TourneyScore(a.Value, week)));
            return list;
        }

        float tourneyCheckT;

        /// <summary>When last week's board is in: if you finished top 3, collect your prize (once).</summary>
        void CheckTourneyPrize(float dt)
        {
            tourneyCheckT -= dt;
            if (tourneyCheckT > 0f) return;
            tourneyCheckT = 5f;
            int prev = PrevWeekKey;
            if (mq == null || !mq.Connected || lb.Count == 0 || PlayerPrefs.GetInt("tw_claim_" + prev, 0) == 1) return;
            var board = TourneyBoard(prev);
            int rank = board.FindIndex(k => k.Key == PlayerId);
            if (rank < 0) return;
            PlayerPrefs.SetInt("tw_claim_" + prev, 1);
            PlayerPrefs.Save();
            if (rank >= 3) return;
            Save.Coins = Save.Coins + TourneyPrize[rank];
            var crown = Cosmetic.Get(CosKind.Hat, 25);
            bool newCrown = crown != null && !crown.Owned;
            if (newCrown) crown.Buy();
            Ach.Toasts.Enqueue("<b>#" + (rank + 1) + " in last week's tournament!</b>\n+" + TourneyPrize[rank] + " coins" + (newCrown ? " + Champion Crown" : "") + " · tournament reward");
        }

        void StartTourney()
        {
            StartGame(Mode.Classic, false, true);
        }

        /// <summary>Weekly twists, applied when a tournament run starts.</summary>
        void ApplyTourneyMod()
        {
            if (!tourneyRun) return;
            if (TourneyMod == 0) snake.speed *= 1.2f;
            if (TourneyMod == 2) bossSpawnT = 25f;
        }

        bool TourneyGold => tourneyRun && TourneyMod == 1;
        bool TourneyNoPowers => tourneyRun && TourneyMod == 3;

        void DrawTourney()
        {
            float pw = Mathf.Min(660, VW - 40), px = (VW - pw) / 2, cx = VW / 2;
            Label(R(0, 30, VW, 70), "WEEKLY", new GUIStyle(sBig) { fontSize = F(54) }, Skins.H("FFE082"));
            Label(R(0, 92, VW, 70), "TOURNAMENT", new GUIStyle(sBig) { fontSize = F(54) });
            Label(R(0, 160, VW, 36), "Same map for everyone all week  ·  " + TimeLeftInWeek(), sSmall);
            // this week's map and twist
            Panel(R(px, 210, pw, 190));
            GUI.DrawTexture(R(px + 20, 225, 160, 160), MapCard(TourneyMap), ScaleMode.ScaleToFit, true);
            var dk = new GUIStyle(sText) { alignment = TextAnchor.MiddleLeft, fontSize = F(28), fontStyle = FontStyle.Bold, wordWrap = false, clipping = TextClipping.Clip };
            dk.normal.textColor = Skins.H("2E5D24");
            var dk2 = new GUIStyle(dk) { fontSize = F(22), fontStyle = FontStyle.Normal, wordWrap = true };
            dk2.normal.textColor = Skins.H("5D6B57");
            GUI.Label(R(px + 200, 222, pw - 220, 44), Maps.All[TourneyMap].name, dk);
            var tw = new GUIStyle(dk) { fontSize = F(26) }; tw.normal.textColor = Skins.H("EF6C00");
            GUI.Label(R(px + 200, 268, pw - 220, 40), TourneyModName[TourneyMod], tw);
            GUI.Label(R(px + 200, 306, pw - 220, 80), TourneyModInfo[TourneyMod], dk2);

            // top 5 this week
            var board = TourneyBoard(WeekKey);
            Panel(R(px, 420, pw, 5 * 64 + 30));
            var nm = new GUIStyle(sText) { alignment = TextAnchor.MiddleLeft, fontSize = F(26), fontStyle = FontStyle.Bold, wordWrap = false, clipping = TextClipping.Clip };
            var sc = new GUIStyle(nm) { alignment = TextAnchor.MiddleRight };
            for (int i = 0; i < Mathf.Min(5, board.Count); i++)
            {
                bool mine = board[i].Key == PlayerId;
                float y = 435 + i * 64;
                Color c = i == 0 ? Skins.H("C98A00") : i == 1 ? Skins.H("7A8A96") : i == 2 ? Skins.H("A0602A") : Skins.H("33432E");
                nm.normal.textColor = sc.normal.textColor = c;
                GUI.Label(R(px + 24, y, pw - 220, 60), (i + 1) + ".  " + board[i].Value.n + (mine ? " (you)" : ""), nm);
                GUI.Label(R(px + pw - 200, y, 176, 60), TourneyScore(board[i].Value, WeekKey).ToString("N0"), sc);
            }
            if (board.Count == 0)
            {
                var em = new GUIStyle(sText) { fontSize = F(24) }; em.normal.textColor = Skins.H("6A7A63");
                GUI.Label(R(px + 20, 440, pw - 40, 280), mq != null && mq.Connected ? "No scores yet this week.\nBe the first!" : "Connecting to the board…", em);
            }
            int myRank = board.FindIndex(k => k.Key == PlayerId);
            Label(R(0, 780, VW, 40), "Your best: " + TourneyBest.ToString("N0") + (myRank >= 0 ? "   ·   #" + (myRank + 1) : ""), sText, Skins.H("FFF59D"));
            Label(R(30, 825, VW - 60, 70), "Top 3 when the week ends win 500 / 300 / 150 coins\nand the Champion Crown", new GUIStyle(sSmall) { fontSize = F(20) });
            if (Btn(R(cx - 230, 910, 460, 110), "PLAY", sBtnSel)) StartTourney();
            if (Btn(R(cx - 160, VH - 150, 320, 96), "BACK")) state = State.Title;
        }
    }
}
