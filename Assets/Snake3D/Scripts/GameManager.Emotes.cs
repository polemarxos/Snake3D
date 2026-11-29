using System.Collections.Generic;
using UnityEngine;

namespace Snake3D
{
    /// <summary>Online quick chat: short phrases that pop up in a bubble over your snake.</summary>
    public partial class GameManager
    {
        static readonly string[] Emotes = { "Hi!", "GG", "Nice!", "Oops!", "Haha", "Watch out!" };
        readonly Dictionary<string, KeyValuePair<string, float>> bubbles = new Dictionary<string, KeyValuePair<string, float>>();
        bool emoteOpen;
        float emoteCd;

        Rect EmoteRect() => R(VW - 232, 30, 96, 96);
        Rect EmotePanelRect() => R(VW - 520, 140, 496, 184);

        /// <summary>True when a touch (screen coords, origin bottom-left) is on an on-screen button, not the playfield.</summary>
        bool OnUiButton(Vector2 screenBottomLeft)
        {
            Vector2 gui = new Vector2(screenBottomLeft.x, Screen.height - screenBottomLeft.y);
            if (PauseRect().Contains(gui)) return true;
            if (Save.Joystick && DashRect().Contains(gui)) return true;
            if (mode == Mode.Online && EmoteRect().Contains(gui)) return true;
            if (mode == Mode.Online && emoteOpen && EmotePanelRect().Contains(gui)) return true;
            return false;
        }

        void SendEmote(string pid, int i)
        {
            if (i < 0 || i >= Emotes.Length) return;
            Send(new NetMsg { k = "emo", p = pid, i = i });
            ShowBubble(pid, i);
        }

        void ShowBubble(string pid, int i)
        {
            if (i < 0 || i >= Emotes.Length) return;
            bubbles[pid] = new KeyValuePair<string, float>(Emotes[i], Time.unscaledTime + 2.6f);
            Sfx.I.Play("ui", 0.4f, 1.4f);
        }

        /// <summary>Computer snakes chat a little too (host only).</summary>
        void BotEmote(Member m, int i, float chance)
        {
            if (!isHost || m == null || !m.bot || Random.value > chance) return;
            SendEmote(m.p, i);
        }

        void DrawEmotes()
        {
            if (!matchOn && state != State.Over) return;
            // bubbles
            var bs = new GUIStyle(sText) { fontSize = F(26), fontStyle = FontStyle.Bold, wordWrap = false, alignment = TextAnchor.MiddleCenter };
            bs.normal.textColor = Skins.H("263238");
            foreach (var s in allSnakes)
            {
                if (s == null || (!s.alive && !popping.Contains(s)) || !bubbles.TryGetValue(s.id, out var b) || Time.unscaledTime > b.Value) continue;
                Vector3 sp = cam.WorldToScreenPoint(s.pos + Vector3.up * 2.2f * s.size);
                if (sp.z <= 0) continue;
                float w = (b.Key.Length * 16 + 50) * ui, h = 54 * ui;
                Rect r = new Rect(sp.x - w / 2, Screen.height - sp.y - h, w, h);
                GUI.color = new Color(1, 1, 1, 0.95f);
                GUI.Box(r, GUIContent.none, sPanel);
                GUI.color = Color.white;
                GUI.Label(r, b.Key, bs);
            }
            if (state != State.Playing) return;

            emoteCd -= Time.unscaledDeltaTime * (Event.current.type == EventType.Repaint ? 1 : 0);
            if (GUI.Button(EmoteRect(), "SAY", new GUIStyle(sBtnSmall) { fontSize = F(24) })) { Sfx.I.Play("ui", 0.5f); emoteOpen = !emoteOpen; }
            if (!emoteOpen) return;
            Rect pr = EmotePanelRect();
            GUI.Box(pr, GUIContent.none, sPanel);
            float bw = 150 * ui, bh = 72 * ui;
            for (int i = 0; i < Emotes.Length; i++)
            {
                Rect br = new Rect(pr.x + 14 * ui + (i % 3) * (bw + 10 * ui), pr.y + 14 * ui + (i / 3) * (bh + 12 * ui), bw, bh);
                if (GUI.Button(br, Emotes[i], new GUIStyle(sBtnSmall) { fontSize = F(22) }) && emoteCd <= 0f)
                {
                    SendEmote(myPid, i);
                    emoteCd = 1.5f;
                    emoteOpen = false;
                }
            }
        }
    }
}
