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
            snake.flick = 0f;
            snake.steer = steer;
        }

        /// <summary>Joystick drawn under the finger (joystick mode only).</summary>
        void DrawJoystickHud()
        {
            if (!Save.Joystick || state != State.Playing || snake == null || !snake.alive) return;
            EnsureDot();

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
