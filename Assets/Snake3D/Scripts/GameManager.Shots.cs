using System.Collections;
using System.IO;
using UnityEngine;

namespace Snake3D
{
    /// <summary>
    /// Store screenshots: the desktop build started with "-shots &lt;dir&gt;" plays itself (offline, autopilot, can't crash),
    /// visits the main screens and saves 1.jpg, 2.jpg... into that folder, then quits. Used by the screenshots workflow.
    /// </summary>
    public partial class GameManager
    {
        bool shotsMode, shotsAuto;
        string shotsDir;

        void ShotsInit()
        {
            if (VideoInit()) return;   // "-video <folder>": trailer footage (GameManager.Video.cs)
            var a = System.Environment.GetCommandLineArgs();
            for (int i = 0; i < a.Length - 1; i++) if (a[i] == "-shots") shotsDir = a[i + 1];
            if (string.IsNullOrEmpty(shotsDir)) return;
            shotsMode = true;
            Directory.CreateDirectory(shotsDir);
            // a showroom profile: nice look, some coins, everything shown offline
            Save.PlayerName = "You";
            Save.Coins = 2350;
            Skins.All[3].Buy(); Save.Skin = 3;
            Wear(CosKind.Hat, 4); Wear(CosKind.Glasses, 2); Wear(CosKind.Trail, 2); Wear(CosKind.Pet, 2);
            Save.CamView = 0;
            Save.Joystick = true;
            StartCoroutine(ShotsTour());
        }

        static void Wear(CosKind k, int i) { var c = Cosmetic.Get(k, i); if (c != null) c.Buy(); Cosmetic.Equip(k, i); }

        IEnumerator ShotsTour()
        {
            int n = 0;
            Debug.Log("[Snake3D] shots tour starting");
            yield return new WaitForSecondsRealtime(4f);
            StartAttract();
            yield return new WaitForSecondsRealtime(4f);
            yield return TakeShot(++n);                                   // 1 title

            // 2 Classic on the mushroom grove, a long snake, chase camera
            yield return Play(19, 0, 26, 9f);
            yield return TakeShot(++n);

            // 3 against computer snakes in the candy garden
            Save.SoloMap = 13; Save.SoloBots = 3; Save.SoloMode = 0;
            Save.CamView = 1;
            shotsAuto = true;
            StartSolo();
            yield return new WaitForSecondsRealtime(14f);
            if (snake != null) snake.Grow(6);
            yield return new WaitForSecondsRealtime(4f);
            popups.Clear();
            yield return TakeShot(++n);
            QuitSolo();
            shotsAuto = false;

            // 4 the beach, far camera
            yield return Play(17, 1, 20, 8f);
            yield return TakeShot(++n);

            // 5 snowy fjord, top-down
            yield return Play(5, 2, 34, 8f);
            yield return TakeShot(++n);
            shotsAuto = false;
            Save.CamView = 0;

            // 6 wardrobe on the pets tab
            StartAttract();
            wardTab = 4;
            state = State.Skins;
            yield return new WaitForSecondsRealtime(4f);
            yield return TakeShot(++n);

            // 7 the event running today, or the shop
            StartAttract();
            state = SeasonEvents.Current != null ? State.Event : State.Shop;
            yield return new WaitForSecondsRealtime(3f);
            yield return TakeShot(++n);

            // 8 the shop's lucky wheel
            state = State.Shop;
            yield return new WaitForSecondsRealtime(3f);
            yield return TakeShot(++n);

            Debug.Log("[Snake3D] shots tour done: " + n + " shots");
            Application.Quit();
        }

        IEnumerator Play(int map, int view, int grow, float secs)
        {
            Save.SoloMap = map;
            Save.CamView = view;
            shotsAuto = true;
            StartGame(Mode.Classic);
            yield return new WaitForSecondsRealtime(2.5f);
            if (snake != null) snake.Grow(grow);
            // a run in progress: the HUD shows a believable score
            apples += grow; score += grow * 14 + 30;
            yield return new WaitForSecondsRealtime(secs);
            // keep the HUD tidy: no countdown, no popups mid-shot
            popups.Clear();
            yield return new WaitForSecondsRealtime(0.3f);
        }

        IEnumerator TakeShot(int n)
        {
            yield return new WaitForEndOfFrame();
            var tex = new Texture2D(Screen.width, Screen.height, TextureFormat.RGB24, false);
            tex.ReadPixels(new Rect(0, 0, Screen.width, Screen.height), 0, 0);
            tex.Apply();
            File.WriteAllBytes(Path.Combine(shotsDir, n + ".jpg"), tex.EncodeToJPG(88));
            Destroy(tex);
            Debug.Log("[Snake3D] shot " + n + " state " + state + " " + Screen.width + "x" + Screen.height);
        }

        /// <summary>Autopilot for the screenshot tour: steer like a computer snake and never crash.</summary>
        bool ShotsSteer()
        {
            if (!shotsAuto || snake == null || !snake.alive) return false;
            BotSteer(snake);
            snake.protect = 3f;
            return true;
        }
    }
}
