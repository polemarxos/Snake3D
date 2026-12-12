using UnityEngine;

namespace Snake3D
{
    /// <summary>
    /// Classic with computer snakes. A solo match is an offline room: you are the host, the computer snakes are the
    /// room's bots, and everything else (food, orbs, respawn, +50, the clock, the ranking) is the online match code.
    /// Nothing is sent to the network and nothing counts toward the online records.
    /// </summary>
    public partial class GameManager
    {
        bool solo;
        static readonly int[] SoloModes = { 0, 2, 3 }; // free-for-all, king of the hill, last snake standing

        void OpenSoloSetup() { state = State.SoloSetup; }

        /// <summary>0 computer snakes is the plain Classic game; otherwise start a 3-minute match in the chosen mode.</summary>
        void StartSolo()
        {
            int bots = Save.SoloBots;
            if (solo || inRoom) LeaveRoom(false);
            if (bots <= 0) { StartGame(Mode.Classic); return; }
            if (string.IsNullOrEmpty(myPid)) MakePid();
            solo = true; isHost = true; inRoom = true; matchOn = false;
            roomId = "solo" + myPid; hostPid = myPid; roomName = "Solo";
            roomMode = SoloModes[Save.SoloMode];
            members.Clear(); order.Clear(); botCount = 0;
            var me = AddMember(myPid, Save.PlayerName, Mathf.Clamp(Save.Skin, 0, Skins.All.Length - 1), false);
            me.ht = Cosmetic.Equipped(CosKind.Hat); me.gl = Cosmetic.Equipped(CosKind.Glasses); me.tr = Cosmetic.Equipped(CosKind.Trail); me.pt = Cosmetic.Equipped(CosKind.Pet);
            for (int i = 0; i < bots; i++) AddBot();
            HostStart();
            if (!matchOn) { LeaveRoom(false); state = State.SoloSetup; }
        }

        void QuitSolo()
        {
            LeaveRoom(false);
            StartAttract();
        }

        void DrawSoloSetup()
        {
            if (mapPickOpen) { DrawMapPicker(); return; }
            float cx = VW / 2, bw = 520;
            Label(R(0, 60, VW, 90), "CLASSIC", sBig);
            Label(R(0, 150, VW, 40), "Play alone or against computer snakes", sSmall);

            Label(R(0, 225, VW, 44), "Computer snakes", sMid);
            float rw = bw + 140, w4 = (rw - 30) / 4f, x0 = cx - rw / 2;
            for (int i = 0; i <= 3; i++)
                if (Btn(R(x0 + i * (w4 + 10), 285, w4, 96), i.ToString(), Save.SoloBots == i ? sBtnSel : sBtn)) Save.SoloBots = i;

            bool on = Save.SoloBots > 0;
            Label(R(0, 415, VW, 44), "Game mode", sMid, on ? Color.white : Skins.H("9AA39A"));
            for (int m = 0; m < SoloModes.Length; m++)
            {
                GUIStyle st = !on ? sBtnOff : Save.SoloMode == m ? sBtnSel : sBtn;
                if (Btn(R(cx - bw / 2, 475 + m * 108, bw, 94), ModeNames[SoloModes[m]], st) && on) Save.SoloMode = m;
            }

            var info = new GUIStyle(sSmall) { fontSize = F(22), wordWrap = true };
            float iy = 475 + 3 * 108 + 6;
            if (!on)
                Label(R(40, iy, VW - 80, 80), "No computer snakes: the classic single-player game", info);
            else
            {
                int gm = SoloModes[Save.SoloMode];
                Label(R(40, iy, VW - 80, 36), ModeInfo[gm], info);
                Label(R(40, iy + 38, VW - 80, 36), gm == 3 ? "3 minutes · +50 when a snake crashes into you" : "3 minutes · back in 3 s after a crash · +50 when a snake crashes into you", info);
            }

            DrawMapRow(iy + 86);
            if (Btn(R(cx - bw / 2, iy + 196, bw, 104), "START", sBtnSel)) { Sfx.I.Play("ui", 0.5f); StartSolo(); }
            if (Btn(R(cx - 160, VH - 150, 320, 96), "BACK")) state = State.Title;
        }
    }
}
