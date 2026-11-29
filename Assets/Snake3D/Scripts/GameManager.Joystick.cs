using UnityEngine;

namespace Snake3D
{
    /// <summary>
    /// Floating joystick: put a finger down anywhere and drag; the snake turns to face that way
    /// (relative to the camera view when the finger went down; the camera still turns with the snake).
    /// </summary>
    public partial class GameManager
    {
        Vector2 jsOrigin, jsVec;
        bool jsActive;
        float jsRefYaw; // camera direction when the finger went down: the joystick stays tied to that view while held

        float JsRadius => Screen.height * 0.075f;

        void ReadJoystick(float dt)
        {
            bool down = PointerDown(out Vector2 p);
            if (down && !touching)
            {
                touching = true;
                ignoreTouch = OnUiButton(p);
                jsOrigin = p;
                jsVec = Vector2.zero;
                jsRefYaw = camYaw;
            }
            if (down && touching && !ignoreTouch)
            {
                Vector2 v = p - jsOrigin;
                float rad = JsRadius;
                if (v.magnitude > rad) { jsOrigin = p - v.normalized * rad; v = p - jsOrigin; } // the base follows a long drag
                jsVec = v / rad;
                jsActive = true;
            }
            if (!down) { touching = false; jsActive = false; jsVec = Vector2.zero; }

            float steer = 0f;
            if (jsActive && jsVec.magnitude > 0.22f)
            {
                float desired = Mathf.Atan2(jsVec.x, jsVec.y) + jsRefYaw * Mathf.Deg2Rad;
                float diff = Mathf.DeltaAngle(snake.heading * Mathf.Rad2Deg, desired * Mathf.Rad2Deg) * Mathf.Deg2Rad;
                steer = Mathf.Clamp(diff * 3.5f, -1f, 1f);
            }
            if (Input.GetKey(KeyCode.A) || Input.GetKey(KeyCode.LeftArrow)) steer = -1f;
            if (Input.GetKey(KeyCode.D) || Input.GetKey(KeyCode.RightArrow)) steer = 1f;
            if (Input.GetKeyDown(KeyCode.Space) || Input.GetKeyDown(KeyCode.W) || Input.GetKeyDown(KeyCode.UpArrow)) DoBoost();
            snake.flick = 0f;
            snake.steer = steer;
        }

        Rect DashRect() => R(VW - 210, VH - 250, 180, 180);

        /// <summary>Joystick on the finger + round DASH button (joystick mode only).</summary>
        void DrawJoystickHud()
        {
            if (!Save.Joystick || state != State.Playing || snake == null || !snake.alive) return;
            EnsureDot();
            // dash button
            Rect dr = DashRect();
            float cd = Mathf.Clamp01(1f - snake.boostCD / 3.5f);
            GUI.color = new Color(0, 0, 0, 0.3f); GUI.DrawTexture(dr, tDot);
            float inner = dr.width * (0.55f + 0.4f * cd);
            GUI.color = cd >= 1f ? new Color(1f, 0.92f, 0.35f, 0.9f) : new Color(1, 1, 1, 0.45f);
            GUI.DrawTexture(new Rect(dr.center.x - inner / 2, dr.center.y - inner / 2, inner, inner), tDot);
            GUI.color = Color.white;
            var ds = new GUIStyle(sText) { fontSize = F(30), fontStyle = FontStyle.Bold };
            ds.normal.textColor = cd >= 1f ? Skins.H("5D4037") : Skins.H("455A64");
            GUI.Label(dr, "DASH", ds);
            if (GUI.Button(dr, GUIContent.none, GUIStyle.none)) DoBoost();

            if (!jsActive) return;
            float rad = JsRadius;
            Vector2 o = new Vector2(jsOrigin.x, Screen.height - jsOrigin.y);
            GUI.color = new Color(1, 1, 1, 0.22f);
            GUI.DrawTexture(new Rect(o.x - rad, o.y - rad, rad * 2, rad * 2), tDot);
            Vector2 k = o + new Vector2(jsVec.x, -jsVec.y) * rad;
            float kr = rad * 0.45f;
            GUI.color = new Color(1, 1, 1, 0.75f);
            GUI.DrawTexture(new Rect(k.x - kr, k.y - kr, kr * 2, kr * 2), tDot);
            GUI.color = Color.white;
        }
    }
}
