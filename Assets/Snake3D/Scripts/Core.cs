using System;
using UnityEngine;

namespace Snake3D
{
    public static class GameInfo
    {
        public const string Name = "Meadow Snake";
        public const string Tagline = "Slither. Snack. Don't bite yourself.";
    }

    /// <summary>Starts the game automatically in any scene: no scene setup or prefabs needed.</summary>
    public static class Boot
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Start()
        {
            if (GameManager.Instance != null) return;
            new GameObject(GameInfo.Name).AddComponent<GameManager>();
        }
    }

    public enum Mode { Classic = 0, Zen = 1, Online = 2, Devour = 3 }

    public static class Save
    {
        public static int Best(Mode m) => PlayerPrefs.GetInt("best_" + (int)m, 0);

        public static bool SubmitScore(Mode m, int s)
        {
            if (s <= Best(m)) return false;
            PlayerPrefs.SetInt("best_" + (int)m, s);
            PlayerPrefs.Save();
            return true;
        }

        static bool B(string k, bool def) => PlayerPrefs.GetInt(k, def ? 1 : 0) == 1;
        static void SB(string k, bool v) { PlayerPrefs.SetInt(k, v ? 1 : 0); PlayerPrefs.Save(); }

        public static bool Sound { get => B("snd", true); set => SB("snd", value); }
        public static bool Music { get => B("mus", true); set => SB("mus", value); }
        public static bool Vibrate { get => B("vib", true); set => SB("vib", value); }
        public static bool TopDown { get => B("topdown", false); set => SB("topdown", value); }
        public static int DevZoom { get => Mathf.Clamp(PlayerPrefs.GetInt("devzoom", 0), 0, 2); set { PlayerPrefs.SetInt("devzoom", value); PlayerPrefs.Save(); } }
        public static bool Shadows { get => B("shadows", true); set => SB("shadows", value); }
        public static bool Joystick { get => B("joystick", true); set => SB("joystick", value); }
        public static bool DayNight { get => B("daynight", true); set => SB("daynight", value); }
        public static string PlayerName
        {
            get
            {
                string n = PlayerPrefs.GetString("pname", "");
                if (string.IsNullOrEmpty(n)) { n = "Snake" + UnityEngine.Random.Range(100, 1000); PlayerPrefs.SetString("pname", n); PlayerPrefs.Save(); }
                return n;
            }
            set { PlayerPrefs.SetString("pname", value); PlayerPrefs.Save(); }
        }
        public static int Skin { get => PlayerPrefs.GetInt("skin", 0); set { PlayerPrefs.SetInt("skin", value); PlayerPrefs.Save(); } }
        /// <summary>Coins: earned from every game (score / 10), daily challenges and awards; spent in the Wardrobe.</summary>
        public static int Coins { get => PlayerPrefs.GetInt("coins", 0); set { PlayerPrefs.SetInt("coins", Mathf.Max(0, value)); PlayerPrefs.Save(); } }
        public static int Games { get => PlayerPrefs.GetInt("games", 0); set { PlayerPrefs.SetInt("games", value); PlayerPrefs.Save(); } }
        public static int TotalApples { get => PlayerPrefs.GetInt("apples", 0); set { PlayerPrefs.SetInt("apples", value); PlayerPrefs.Save(); } }

        /// <summary>Skins unlock from the best score in either mode.</summary>
        public static int BestAny => Mathf.Max(Best(Mode.Online), Mathf.Max(Best(Mode.Classic), Best(Mode.Zen)));
    }

    public class Skin
    {
        public readonly string name;
        public readonly int need;
        readonly Func<int, float, Color> col;
        public Skin(string n, int need, Func<int, float, Color> c) { name = n; this.need = need; col = c; }
        public Color Seg(int i, float t) => col(i, t);
        public bool Unlocked => Owned || Save.BestAny >= need;
        public int index;
        public bool Owned => need == 0 || PlayerPrefs.GetInt("own_skin_" + name, 0) == 1;
        public int Price => 100 + need / 3;
        public void Buy() { PlayerPrefs.SetInt("own_skin_" + name, 1); PlayerPrefs.Save(); }
    }

    public static class Skins
    {
        public static Color H(string hex)
        {
            ColorUtility.TryParseHtmlString("#" + hex, out var c);
            return c;
        }

        public static readonly Skin[] All =
        {
            new Skin("Meadow", 0, (i, t) => (i / 2) % 2 == 0 ? H("5DBB3F") : H("8FD94E")),
            new Skin("Coral", 100, (i, t) => { int b = (i / 2) % 4; return b == 0 ? H("E8453C") : b == 1 ? H("F7D24A") : b == 2 ? H("262626") : H("F7D24A"); }),
            new Skin("Sunset", 250, (i, t) => Color.Lerp(H("FF9B3D"), H("B23A8A"), Mathf.PingPong(i * 0.07f, 1f))),
            new Skin("Python", 500, (i, t) => ((i * 7) % 5) < 2 ? H("5E4426") : H("D1A95E")),
            new Skin("Ocean", 750, (i, t) => Color.Lerp(H("1E88E5"), H("7FE3F0"), 0.5f + 0.5f * Mathf.Sin(i * 0.5f))),
            new Skin("Rainbow", 1000, (i, t) => Color.HSVToRGB(Mathf.Repeat(i * 0.03f - t * 0.25f, 1f), 0.65f, 0.97f)),
            new Skin("Golden", 2000, (i, t) => Color.Lerp(H("E9B320"), H("FFF2A8"), 0.5f + 0.5f * Mathf.Sin(i * 0.6f - t * 5f))),
        };

        public static Skin Current
        {
            get
            {
                int s = Mathf.Clamp(Save.Skin, 0, All.Length - 1);
                return All[s].Unlocked ? All[s] : All[0];
            }
        }
    }

    public static class Haptics
    {
        public static void Buzz()
        {
#if UNITY_ANDROID && !UNITY_EDITOR
            if (Save.Vibrate) Handheld.Vibrate();
#endif
        }
    }

    public static class MathX
    {
        public static Vector3 Dir(float heading) => new Vector3(Mathf.Sin(heading), 0f, Mathf.Cos(heading));
        public static Vector2 XZ(Vector3 v) => new Vector2(v.x, v.z);
        public static float Damp(float rate, float dt) => 1f - Mathf.Exp(-rate * dt);
    }
}
