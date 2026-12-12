using System;
using UnityEngine;

namespace Snake3D
{
    /// <summary>A seasonal event: for a few weeks a year, tokens appear on the maps; collecting them earns event-only items.</summary>
    public class SeasonEvent
    {
        public string id, name, token, tokens;   // tokens = plural for the HUD ("Snowflakes")
        public int m0, d0, m1, d1;                // runs from m0/d0 to m1/d1 (may wrap over New Year)
        public int[] tiers = { 10, 25, 50 };
        public Color color;

        public bool ActiveOn(DateTime t)
        {
            int v = t.Month * 100 + t.Day, a = m0 * 100 + d0, b = m1 * 100 + d1;
            return a <= b ? v >= a && v <= b : v >= a || v <= b;
        }

        /// <summary>Year the current run started (so last year's tokens don't count).</summary>
        public int SeasonYear(DateTime t) => (m0 > m1 && t.Month <= m1) ? t.Year - 1 : t.Year;

        public DateTime EndsOn(DateTime t)
        {
            int y = SeasonYear(t) + (m0 > m1 ? 1 : 0);
            return new DateTime(y, m1, d1, 23, 59, 59);
        }

        string Key => "evtok_" + id + "_" + SeasonYear(DateTime.Now);
        public int Tokens { get => PlayerPrefs.GetInt(Key, 0); set { PlayerPrefs.SetInt(Key, value); PlayerPrefs.Save(); } }
        public int DaysLeft => Mathf.Max(0, (int)Math.Ceiling((EndsOn(DateTime.Now) - DateTime.Now).TotalDays));
        public Cosmetic[] Rewards
        {
            get
            {
                var l = new System.Collections.Generic.List<Cosmetic>();
                foreach (var c in Cosmetic.All) if (c.evt == id) l.Add(c);
                return l.ToArray();
            }
        }
    }

    public static class SeasonEvents
    {
        public static readonly SeasonEvent[] All =
        {
            new SeasonEvent { id = "winter", name = "Winter Fest", token = "snowflake", tokens = "Snowflakes", m0 = 12, d0 = 1, m1 = 1, d1 = 10, color = Skins.H("81D4FA") },
            new SeasonEvent { id = "spooky", name = "Spooky Season", token = "pumpkin", tokens = "Pumpkins", m0 = 10, d0 = 15, m1 = 11, d1 = 5, color = Skins.H("FFA726") },
            new SeasonEvent { id = "spring", name = "Spring Bloom", token = "egg", tokens = "Eggs", m0 = 3, d0 = 20, m1 = 4, d1 = 25, color = Skins.H("CE93D8") },
            new SeasonEvent { id = "summer", name = "Summer Splash", token = "beach ball", tokens = "Beach balls", m0 = 7, d0 = 1, m1 = 8, d1 = 31, color = Skins.H("FFD54F") },
        };

        public static SeasonEvent ById(string id) { foreach (var e in All) if (e.id == id) return e; return null; }

        /// <summary>The event running today, or null.</summary>
        public static SeasonEvent Current { get { var now = DateTime.Now; foreach (var e in All) if (e.ActiveOn(now)) return e; return null; } }
    }
}
