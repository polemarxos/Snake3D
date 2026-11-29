using System;
using UnityEngine;

namespace Snake3D
{
    /// <summary>One challenge per day: the same map, layout and goal for everyone (from the date). +500 points and a streak.</summary>
    public static class Daily
    {
        public enum Goal { Score, Apples, Length, Butterflies, Survive }

        static int KeyOf(DateTime d) => d.Year * 10000 + d.Month * 100 + d.Day;
        public static int Key => KeyOf(DateTime.Now);
        static int Yesterday => KeyOf(DateTime.Now.AddDays(-1));
        static System.Random Rng => new System.Random(Key * 7919 + 17);

        public static int Seed => Key * 31 + 7;
        public static int Map { get { var r = Rng; return r.Next(Maps.All.Length); } }

        public static Goal Kind { get { var r = Rng; r.Next(); return (Goal)r.Next(5); } }

        public static int Target
        {
            get
            {
                var r = Rng; r.Next(); r.Next();
                switch (Kind)
                {
                    case Goal.Score: return 150 + r.Next(6) * 50;     // 150–400
                    case Goal.Apples: return 15 + r.Next(5) * 5;      // 15–35
                    case Goal.Length: return 40 + r.Next(5) * 10;     // 40–80
                    case Goal.Butterflies: return 2 + r.Next(3);      // 2–4
                    default: return 90 + r.Next(4) * 30;              // 1:30–3:00
                }
            }
        }

        public static string Text
        {
            get
            {
                int t = Target;
                switch (Kind)
                {
                    case Goal.Score: return "Score " + t + " points";
                    case Goal.Apples: return "Eat " + t + " apples";
                    case Goal.Length: return "Reach length " + t;
                    case Goal.Butterflies: return "Catch " + t + " butterflies";
                    default: return "Last " + t / 60 + ":" + (t % 60).ToString("00") + " without crashing";
                }
            }
        }

        public static int Progress(int score, int apples, int length, int butterflies, float time)
        {
            switch (Kind)
            {
                case Goal.Score: return score;
                case Goal.Apples: return apples;
                case Goal.Length: return length;
                case Goal.Butterflies: return butterflies;
                default: return Mathf.FloorToInt(time);
            }
        }

        public static string ProgressText(int p) => Kind == Goal.Survive ? p / 60 + ":" + (p % 60).ToString("00") + " / " + Target / 60 + ":" + (Target % 60).ToString("00") : Mathf.Min(p, Target) + " / " + Target;

        public static bool DoneToday => PlayerPrefs.GetInt("daily_done", 0) == Key;

        public static int Streak
        {
            get
            {
                int last = PlayerPrefs.GetInt("daily_done", 0);
                return last == Key || last == Yesterday ? PlayerPrefs.GetInt("daily_streak", 0) : 0;
            }
        }

        public static int BestStreak => PlayerPrefs.GetInt("daily_best", 0);

        /// <summary>Marks today as done and returns the new streak.</summary>
        public static int Complete()
        {
            int last = PlayerPrefs.GetInt("daily_done", 0);
            int streak = last == Yesterday ? PlayerPrefs.GetInt("daily_streak", 0) + 1 : 1;
            PlayerPrefs.SetInt("daily_done", Key);
            PlayerPrefs.SetInt("daily_streak", streak);
            PlayerPrefs.SetInt("daily_best", Mathf.Max(BestStreak, streak));
            Stats.Add(Stats.Dailies);
            PlayerPrefs.Save();
            return streak;
        }
    }
}
