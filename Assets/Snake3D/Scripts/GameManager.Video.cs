using System.Collections;
using UnityEngine;

namespace Snake3D
{
    /// <summary>
    /// Trailer footage, build server only (branch "video"): "-video &lt;folder&gt;" plays a staged tour on autopilot
    /// (can't crash, offline) while VideoRecorder saves every frame and its sound.
    /// </summary>
    public partial class GameManager
    {
        VideoRecorder vrec;

        bool VideoInit()
        {
            string dir = VideoRecorder.Arg();
            if (dir == null) return false;
            shotsMode = true;
            Snake.NoFlash = true;
            Save.PlayerName = "You";
            Save.Coins = 2350;
            Save.Sound = true; Save.Music = true;
            Skins.All[3].Buy(); Save.Skin = 3;
            Wear(CosKind.Hat, 4); Wear(CosKind.Glasses, 2); Wear(CosKind.Trail, 2); Wear(CosKind.Pet, 2);
            Save.CamView = 0;
            Save.Joystick = true;
            vrec = VideoRecorder.Begin(dir);
            StartCoroutine(VideoTour());
            return true;
        }

        IEnumerator VideoPlay(string mark, int map, int view, int grow, float secs, int bots = 0)
        {
            Save.SoloMap = map;
            Save.CamView = view;
            shotsAuto = true;
            if (bots > 0) { Save.SoloBots = bots; Save.SoloMode = 0; StartSolo(); }
            else StartGame(Mode.Classic);
            yield return VideoRecorder.Secs(2.6f);   // past the countdown
            if (snake != null) snake.Grow(grow);
            apples += grow; score += grow * 14 + 30;
            popups.Clear();
            vrec.Mark(mark);
            yield return VideoRecorder.Secs(secs);
            if (bots > 0) QuitSolo();
            shotsAuto = false;
        }

        IEnumerator VideoTour()
        {
            yield return VideoRecorder.Secs(1.5f);
            StartAttract();
            yield return VideoRecorder.Secs(1f);
            vrec.Mark("title");
            yield return VideoRecorder.Secs(2.5f);

            yield return VideoPlay("meadow", 0, 0, 14, 7f);
            yield return VideoPlay("bots", 13, 1, 8, 6f, 3);
            yield return VideoPlay("mushroom", 19, 0, 26, 4f);
            yield return VideoPlay("beach", 17, 1, 20, 4f);
            yield return VideoPlay("fjord", 5, 2, 34, 4f);
            yield return VideoPlay("lava", 9, 0, 22, 4f);
            yield return VideoPlay("night", 15, 1, 24, 4f);
            Save.CamView = 0;

            StartAttract();
            wardTab = 4;
            state = State.Skins;
            vrec.Mark("wardrobe");
            yield return VideoRecorder.Secs(3f);
            StartAttract();
            vrec.Mark("title2");
            yield return VideoRecorder.Secs(2f);
            yield return vrec.Finish();
        }
    }
}
