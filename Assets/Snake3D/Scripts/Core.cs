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

    public enum Mode { Classic = 0, Zen = 1, Online = 2 }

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
        public static bool TopDown { get => CamView == 2; set => CamView = value ? 2 : 0; }
        /// <summary>Camera while playing: 0 chase, 1 far, 2 top-down, 3 close.</summary>
        public static int CamView { get => Mathf.Clamp(PlayerPrefs.GetInt("camview", B("topdown", false) ? 2 : 0), 0, 3); set { PlayerPrefs.SetInt("camview", value); PlayerPrefs.Save(); } }
        public static bool Shadows { get => B("shadows", true); set => SB("shadows", value); }
        /// <summary>Classic setup: computer snakes (0 = the plain Classic game) and the match mode (0 free-for-all, 1 king of the hill, 2 last snake standing).</summary>
        public static int SoloBots { get => Mathf.Clamp(PlayerPrefs.GetInt("solobots", 0), 0, 3); set { PlayerPrefs.SetInt("solobots", Mathf.Clamp(value, 0, 3)); PlayerPrefs.Save(); } }
        /// <summary>Map chosen in the Classic setup (-1 = random).</summary>
        public static int SoloMap { get => Mathf.Clamp(PlayerPrefs.GetInt("solomap", -1), -1, Maps.All.Length - 1); set { PlayerPrefs.SetInt("solomap", value); PlayerPrefs.Save(); } }
        public static int SoloMode { get => Mathf.Clamp(PlayerPrefs.GetInt("solomode", 0), 0, 2); set { PlayerPrefs.SetInt("solomode", Mathf.Clamp(value, 0, 2)); PlayerPrefs.Save(); } }
        public static int SoloBest(int gm) => PlayerPrefs.GetInt("sbest_" + gm, 0);
        public static bool SubmitSolo(int gm, int s)
        {
            if (s <= SoloBest(gm)) return false;
            PlayerPrefs.SetInt("sbest_" + gm, s);
            PlayerPrefs.Save();
            return true;
        }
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
            new Skin("Zebra", 150, (i, t) => i % 2 == 0 ? H("F5F5F5") : H("1C1C1C")),
            new Skin("Candy Cane", 300, (i, t) => i % 2 == 0 ? H("E53935") : H("FFFFFF")),
            new Skin("Bee", 400, (i, t) => (i / 2) % 2 == 0 ? H("FDD835") : H("212121")),
            new Skin("Mint Chip", 600, (i, t) => Hash(i) < 0.3f ? H("5D4037") : H("A5E8C8")),
            new Skin("Tiger", 850, (i, t) => i % 3 == 0 ? H("1A1A1A") : Color.Lerp(H("FF8F00"), H("FFB74D"), Hash(i + 7) * 0.6f)),
            new Skin("Flamingo", 1200, (i, t) => Color.Lerp(H("F48FB1"), H("FF80AB"), Mathf.PingPong(i * 0.12f, 1f))),
            new Skin("Camo", 1500, (i, t) => new[] { H("4B5320"), H("6B8E23"), H("8B7D5A"), H("3B2F1E") }[(int)(Hash(i / 2) * 3.99f)]),
            new Skin("Ice", 1800, (i, t) => Color.Lerp(H("E1F5FE"), H("81D4FA"), 0.5f + 0.5f * Mathf.Sin(i * 0.8f + t * 2f))),
            new Skin("Toxic", 2500, (i, t) => (i / 2) % 2 == 0 ? Color.Lerp(H("76FF03"), H("B2FF59"), 0.5f + 0.5f * Mathf.Sin(t * 4f + i)) : H("1B1B1B")),
            new Skin("Neon", 3000, (i, t) => i % 2 == 0 ? Color.Lerp(H("FF1493"), H("FF80C0"), 0.5f + 0.5f * Mathf.Sin(t * 6f)) : Color.Lerp(H("00E5FF"), H("80F4FF"), 0.5f + 0.5f * Mathf.Sin(t * 6f + 3f))),
            new Skin("Lava", 3500, (i, t) => Color.Lerp(H("4A0E0E"), H("FF6D00"), Mathf.Clamp01(0.5f + 0.6f * Mathf.Sin(i * 0.7f - t * 3f)))),
            new Skin("Midnight", 4500, (i, t) => Color.Lerp(H("0D1021"), H("3949AB"), Mathf.Pow(0.5f + 0.5f * Mathf.Sin(i * 0.4f - t * 2.5f), 4f))),
            new Skin("Galaxy", 6000, (i, t) => Hash(i * 3 + 1) < 0.18f ? H("FFFFFF") : Color.Lerp(H("2A0845"), H("1565C0"), 0.5f + 0.5f * Mathf.Sin(i * 0.3f - t))),
        };

        /// <summary>Stable pseudo-random 0..1 per segment (for spots, camo patches and stars).</summary>
        static float Hash(int i) { float x = Mathf.Sin(i * 12.9898f + 4.1f) * 43758.5453f; return x - Mathf.Floor(x); }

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
