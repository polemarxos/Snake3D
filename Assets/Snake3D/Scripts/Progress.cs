using System;
using System.Collections.Generic;
using UnityEngine;

namespace Snake3D
{
    /// <summary>Lifetime stats, achievements and the unlock rules for cosmetics.</summary>
    public static class Stats
    {
        static int G(string k) => PlayerPrefs.GetInt("st_" + k, 0);
        static void S(string k, int v) { PlayerPrefs.SetInt("st_" + k, v); }
        public static void Add(string k, int n = 1) { S(k, G(k) + n); }
        public static int Get(string k) => G(k);
        public static void Flush() => PlayerPrefs.Save();

        // keys
        public const string Points = "points", Golden = "golden", Butterflies = "bfly", Dashes = "dash", Kills = "kills",
            OnlineGames = "ogames", OnlineWins = "owins", Powers = "powers", ShieldSaves = "shields", Dailies = "dailies", Bosses = "bosses",
            DevourEats = "deveats", Skyscrapers = "skyscr", People = "people", SnakesEaten = "snakeeat", DevourWins = "devwins", Planets = "planets", BlackHoles = "blackholes";
        public static int Apples => Save.TotalApples;
        public static int Games => Save.Games;
    }

    /// <summary>What happened in the current game (achievement checks read these).</summary>
    public static class Run
    {
        public static int score, maxLen, maxCombo, butterflies, apples;
        public static float classicTime, maxDevSize;
        public static bool online, onlineFinished, onlineWon, crashedOnline;
        public static void Reset(bool isOnline)
        {
            score = 0; maxLen = 0; maxCombo = 1; classicTime = 0f; butterflies = 0; apples = 0; maxDevSize = 0f;
            online = isOnline; onlineFinished = onlineWon = crashedOnline = false;
        }
    }

    public class AchDef
    {
        public readonly string id, name, desc;
        readonly Func<bool> test;
        readonly Func<int> prog;
        public readonly int goal;
        public AchDef(string id, string name, string desc, Func<bool> test, Func<int> prog = null, int goal = 0)
        { this.id = id; this.name = name; this.desc = desc; this.test = test; this.prog = prog; this.goal = goal; }
        public bool Test() => test();
        public string Progress => prog == null || goal <= 0 ? "" : Mathf.Min(prog(), goal) + " / " + goal;
        /// <summary>0..1 progress toward a counted award, or -1 if it has no counter.</summary>
        public float Frac => prog == null || goal <= 0 ? -1f : Mathf.Clamp01(prog() / (float)goal);
    }

    public static class Ach
    {
        public static readonly AchDef[] All =
        {
            new AchDef("bite", "First Bite", "Eat an apple", () => Stats.Apples >= 1),
            new AchDef("hungry", "Hungry", "Eat 100 apples", () => Stats.Apples >= 100, () => Stats.Apples, 100),
            new AchDef("glutton", "Glutton", "Eat 1,000 apples", () => Stats.Apples >= 1000, () => Stats.Apples, 1000),
            new AchDef("len50", "Long Boy", "Reach length 50 in one game", () => Run.maxLen >= 50),
            new AchDef("len100", "Anaconda", "Reach length 100 in one game", () => Run.maxLen >= 100),
            new AchDef("len200", "Titanoboa", "Reach length 200 in one game", () => Run.maxLen >= 200),
            new AchDef("gold1", "Golden Touch", "Eat a golden apple", () => Stats.Get(Stats.Golden) >= 1),
            new AchDef("gold25", "Gold Rush", "Eat 25 golden apples", () => Stats.Get(Stats.Golden) >= 25, () => Stats.Get(Stats.Golden), 25),
            new AchDef("bfly1", "Butterfly Net", "Catch a butterfly", () => Stats.Get(Stats.Butterflies) >= 1),
            new AchDef("bfly25", "Collector", "Catch 25 butterflies", () => Stats.Get(Stats.Butterflies) >= 25, () => Stats.Get(Stats.Butterflies), 25),
            new AchDef("combo5", "Combo Master", "Reach a x5 combo", () => Run.maxCombo >= 5),
            new AchDef("s100", "Century", "Score 100 in one game", () => Run.score >= 100),
            new AchDef("s500", "High Roller", "Score 500 in one game", () => Run.score >= 500),
            new AchDef("s1000", "Legend", "Score 1,000 in one game", () => Run.score >= 1000),
            new AchDef("dash50", "Speed Demon", "Eat 40 apples in one Classic game", () => Run.apples >= 40),
            new AchDef("marathon", "Marathon", "Last 3 minutes in Classic", () => Run.classicTime >= 180f),
            new AchDef("odebut", "Online Debut", "Finish an online match", () => Stats.Get(Stats.OnlineGames) >= 1),
            new AchDef("champ", "Champion", "Win an online match", () => Stats.Get(Stats.OnlineWins) >= 1),
            new AchDef("champ10", "Meadow King", "Win 10 online matches", () => Stats.Get(Stats.OnlineWins) >= 10, () => Stats.Get(Stats.OnlineWins), 10),
            new AchDef("hunter", "Hunter", "Make 10 snakes crash into you", () => Stats.Get(Stats.Kills) >= 10, () => Stats.Get(Stats.Kills), 10),
            new AchDef("survivor", "Untouchable", "Finish an online match without crashing", () => Run.onlineFinished && !Run.crashedOnline),
            new AchDef("regular", "Regular", "Play 25 games", () => Stats.Games >= 25, () => Stats.Games, 25),
            new AchDef("daily1", "Daily Doer", "Finish a daily challenge", () => Stats.Get(Stats.Dailies) >= 1),
            new AchDef("daily7", "Dedicated", "Finish the daily challenge 7 days in a row", () => Daily.BestStreak >= 7, () => Daily.BestStreak, 7),
            new AchDef("power10", "Power Hungry", "Collect 10 power-ups", () => Stats.Get(Stats.Powers) >= 10, () => Stats.Get(Stats.Powers), 10),
            new AchDef("shield1", "Close Call", "Let a shield save you", () => Stats.Get(Stats.ShieldSaves) >= 1),
            new AchDef("slayer", "Giant Slayer", "Make a giant snake crash", () => Stats.Get(Stats.Bosses) >= 1),
            new AchDef("slayer5", "Monster Hunter", "Defeat 5 giant snakes", () => Stats.Get(Stats.Bosses) >= 5, () => Stats.Get(Stats.Bosses), 5),
            new AchDef("pts10k", "Point Hoarder", "Earn 10,000 points in total", () => Stats.Get(Stats.Points) >= 10000, () => Stats.Get(Stats.Points), 10000),
        };

        public static bool Has(string id) => PlayerPrefs.GetInt("ach_" + id, 0) == 1;
        public static int Count { get { int n = 0; foreach (var a in All) if (Has(a.id)) n++; return n; } }
        public static AchDef ById(string id) { foreach (var a in All) if (a.id == id) return a; return null; }

        /// <summary>Newly earned achievements wait here for their on-screen toast.</summary>
        public static readonly Queue<string> Toasts = new Queue<string>();

        /// <summary>Checks every achievement; call after anything that could earn one.</summary>
        public static void Evaluate()
        {
            bool any = false;
            foreach (var a in All)
            {
                if (Has(a.id) || !a.Test()) continue;
                PlayerPrefs.SetInt("ach_" + a.id, 1);
                any = true;
                Save.Coins = Save.Coins + 25;
                string msg = "<b>" + a.name + "</b>  +25 coins";
                foreach (var c in Cosmetic.All) if (c.ach == a.id) msg += "\nUnlocked: " + c.name;
                Toasts.Enqueue(msg);
            }
            if (any) PlayerPrefs.Save();
        }
    }

    public enum CosKind { Hat, Glasses, Trail, Pet }

    public class Cosmetic
    {
        public readonly CosKind kind;
        public readonly int index;      // 1-based within its kind (0 = none)
        public readonly string name, ach;
        public readonly int points;
        public string evt;               // event-only reward (e.g. "winter"): can't be bought, only earned during that event
        public Cosmetic(CosKind k, int i, string n, int pts, string ach = null) { kind = k; index = i; name = n; points = pts; this.ach = ach; }
        static Cosmetic Ev(CosKind k, int i, string n, string evt) => new Cosmetic(k, i, n, 0) { evt = evt };

        public bool Unlocked => Owned || (evt == null && (ach != null ? Ach.Has(ach) : Stats.Get(Stats.Points) >= points));
        public bool Owned => PlayerPrefs.GetInt("own_" + kind + "_" + index, 0) == 1;
        public int Price => (kind == CosKind.Hat ? 150 : kind == CosKind.Glasses ? 120 : kind == CosKind.Pet ? 250 : 180) + index * (kind == CosKind.Trail ? 45 : kind == CosKind.Pet ? 60 : 40);
        public void Buy() { PlayerPrefs.SetInt("own_" + kind + "_" + index, 1); PlayerPrefs.Save(); }
        public string Need => evt == "weekly" ? "Top 3 in a weekly tournament" : evt != null ? SeasonEvents.ById(evt).name + " reward" : ach != null ? "Award: " + Ach.ById(ach).name : points.ToString("N0") + " total points";

        public static readonly Cosmetic[] All =
        {
            new Cosmetic(CosKind.Hat, 1, "Party Hat", 300),
            new Cosmetic(CosKind.Hat, 2, "Top Hat", 1500),
            new Cosmetic(CosKind.Hat, 3, "Chef Hat", 0, "glutton"),
            new Cosmetic(CosKind.Hat, 4, "Crown", 0, "s1000"),
            new Cosmetic(CosKind.Hat, 5, "Cowboy Hat", 0, "hunter"),
            new Cosmetic(CosKind.Hat, 6, "Viking Helmet", 0, "champ"),
            new Cosmetic(CosKind.Hat, 7, "Wizard Hat", 5000),
            new Cosmetic(CosKind.Hat, 8, "Propeller Cap", 0, "dash50"),
            new Cosmetic(CosKind.Hat, 9, "Flower Crown", 0, "bfly25"),
            new Cosmetic(CosKind.Hat, 10, "Halo", 0, "survivor"),
            new Cosmetic(CosKind.Hat, 11, "Laurel Wreath", 0, "daily7"),
            new Cosmetic(CosKind.Hat, 12, "Beanie", 0, "daily1"),
            new Cosmetic(CosKind.Hat, 13, "Dragon Horns", 0, "slayer"),
            new Cosmetic(CosKind.Hat, 14, "Pirate Hat", 0, "len50"),
            new Cosmetic(CosKind.Hat, 15, "Santa Hat", 2500),
            new Cosmetic(CosKind.Hat, 16, "Baseball Cap", 0, "bite"),
            new Cosmetic(CosKind.Hat, 17, "Space Helmet", 30000),
            new Cosmetic(CosKind.Hat, 18, "Bunny Ears", 0, "hungry"),
            new Cosmetic(CosKind.Hat, 19, "Graduation Cap", 0, "regular"),
            new Cosmetic(CosKind.Hat, 20, "Unicorn Horn", 20000),

            new Cosmetic(CosKind.Glasses, 1, "Round Glasses", 150),
            new Cosmetic(CosKind.Glasses, 2, "Sunglasses", 800),
            new Cosmetic(CosKind.Glasses, 3, "Heart Glasses", 0, "combo5"),
            new Cosmetic(CosKind.Glasses, 4, "Star Shades", 0, "len100"),
            new Cosmetic(CosKind.Glasses, 5, "Monocle", 0, "s500"),
            new Cosmetic(CosKind.Glasses, 6, "Ski Goggles", 0, "marathon"),
            new Cosmetic(CosKind.Glasses, 7, "3D Glasses", 3000),
            new Cosmetic(CosKind.Glasses, 8, "Aviators", 0, "shield1"),
            new Cosmetic(CosKind.Glasses, 9, "Cat-Eye Glasses", 400),
            new Cosmetic(CosKind.Glasses, 10, "Nerd Glasses", 0, "s100"),
            new Cosmetic(CosKind.Glasses, 11, "Cyber Visor", 9000),
            new Cosmetic(CosKind.Glasses, 12, "Eye Patch", 5000),
            new Cosmetic(CosKind.Glasses, 13, "Swim Goggles", 0, "bfly1"),
            new Cosmetic(CosKind.Glasses, 14, "Steampunk Goggles", 7000),
            new Cosmetic(CosKind.Glasses, 15, "Pixel Shades", 0, "pts10k"),
            new Cosmetic(CosKind.Glasses, 16, "Funny Nose", 2000),
            new Cosmetic(CosKind.Glasses, 17, "Diamond Shades", 0, "champ10"),
            new Cosmetic(CosKind.Glasses, 18, "Flower Shades", 1000),
            new Cosmetic(CosKind.Glasses, 19, "Bandit Mask", 4000),
            new Cosmetic(CosKind.Glasses, 20, "Masquerade Mask", 15000),

            new Cosmetic(CosKind.Trail, 1, "Leaves", 600),
            new Cosmetic(CosKind.Trail, 2, "Sparkles", 0, "gold1"),
            new Cosmetic(CosKind.Trail, 3, "Bubbles", 0, "odebut"),
            new Cosmetic(CosKind.Trail, 4, "Fire", 0, "gold25"),
            new Cosmetic(CosKind.Trail, 5, "Hearts", 4000),
            new Cosmetic(CosKind.Trail, 6, "Rainbow", 0, "len200"),
            new Cosmetic(CosKind.Trail, 7, "Stars", 0, "power10"),
            new Cosmetic(CosKind.Trail, 8, "Shadow Smoke", 0, "slayer5"),
            new Cosmetic(CosKind.Trail, 9, "Snowflakes", 200),
            new Cosmetic(CosKind.Trail, 10, "Music Notes", 1200),
            new Cosmetic(CosKind.Trail, 11, "Lightning", 11000),
            new Cosmetic(CosKind.Trail, 12, "Bubblegum", 2200),
            new Cosmetic(CosKind.Trail, 13, "Confetti", 3500),
            new Cosmetic(CosKind.Trail, 14, "Toxic Glow", 6000),
            new Cosmetic(CosKind.Trail, 15, "Galaxy", 35000),
            new Cosmetic(CosKind.Trail, 16, "Petals", 800),
            new Cosmetic(CosKind.Trail, 17, "Gold Coins", 9000),
            new Cosmetic(CosKind.Trail, 18, "Ink", 12000),
            new Cosmetic(CosKind.Trail, 19, "Lava", 16000),
            new Cosmetic(CosKind.Trail, 20, "Aurora", 25000),

            new Cosmetic(CosKind.Pet, 1, "Chick", 300),
            new Cosmetic(CosKind.Pet, 2, "Kitten", 1000),
            new Cosmetic(CosKind.Pet, 3, "Puppy", 2000),
            new Cosmetic(CosKind.Pet, 4, "Frog", 600),
            new Cosmetic(CosKind.Pet, 5, "Fox", 3000),
            new Cosmetic(CosKind.Pet, 6, "Bumblebee", 4000),
            new Cosmetic(CosKind.Pet, 7, "Butterfly", 5000),
            new Cosmetic(CosKind.Pet, 8, "Owl", 6000),
            new Cosmetic(CosKind.Pet, 9, "Turtle", 800),
            new Cosmetic(CosKind.Pet, 10, "Hamster", 1500),
            new Cosmetic(CosKind.Pet, 11, "Robot", 10000),
            new Cosmetic(CosKind.Pet, 12, "Baby Dragon", 20000),

            // seasonal event rewards (only earned by collecting event tokens)
            Ev(CosKind.Hat, 21, "Reindeer Antlers", "winter"),
            Ev(CosKind.Trail, 21, "Candy Canes", "winter"),
            Ev(CosKind.Pet, 13, "Penguin", "winter"),
            Ev(CosKind.Hat, 22, "Witch Hat", "spooky"),
            Ev(CosKind.Glasses, 21, "Skull Mask", "spooky"),
            Ev(CosKind.Pet, 14, "Ghost", "spooky"),
            Ev(CosKind.Hat, 23, "Eggshell Hat", "spring"),
            Ev(CosKind.Trail, 22, "Butterflies", "spring"),
            Ev(CosKind.Pet, 15, "Bunny", "spring"),
            Ev(CosKind.Hat, 24, "Straw Hat", "summer"),
            Ev(CosKind.Glasses, 22, "Snorkel Mask", "summer"),
            Ev(CosKind.Pet, 16, "Crab", "summer"),
            Ev(CosKind.Hat, 25, "Champion Crown", "weekly"),
            Ev(CosKind.Hat, 26, "Heart Headband", "valentine"),
            Ev(CosKind.Trail, 23, "Love Hearts", "valentine"),
            Ev(CosKind.Pet, 17, "Teddy Bear", "valentine"),
            Ev(CosKind.Hat, 27, "Easter Candle", "easter"),
            Ev(CosKind.Trail, 24, "Red Eggs", "easter"),
            Ev(CosKind.Pet, 18, "Lamb", "easter"),
        };

        public static List<Cosmetic> Of(CosKind k)
        {
            var l = new List<Cosmetic>();
            foreach (var c in All) if (c.kind == k) l.Add(c);
            return l;
        }

        public static Cosmetic Get(CosKind k, int index)
        {
            foreach (var c in All) if (c.kind == k && c.index == index) return c;
            return null;
        }

        static string Key(CosKind k) => "eq_" + k;
        public static int Equipped(CosKind k)
        {
            int i = PlayerPrefs.GetInt(Key(k), 0);
            var c = Get(k, i);
            return c != null && c.Unlocked ? i : 0;
        }
        public static void Equip(CosKind k, int i) { PlayerPrefs.SetInt(Key(k), i); PlayerPrefs.Save(); }
    }
}
