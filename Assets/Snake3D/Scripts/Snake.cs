using System.Collections.Generic;
using UnityEngine;

namespace Snake3D
{
    /// <summary>
    /// Smooth-steering snake. The head moves freely; body segments follow the exact path the head
    /// travelled, spaced evenly along it, so the body traces every curve like a real snake.
    /// </summary>
    public class Snake : MonoBehaviour
    {
        public const float Spacing = 0.4f;
        public const float SegR = 0.4f;
        public const float TurnRate = 3.1f; // rad/s at full steer
        public float turnMul = 1f;
        public float selfSafeT;           // Devour: after a bounce the head may swing back over the neck; that is not a tail bite        // Devour: small snakes turn sharper, giants wider

        public World world;
        public float heading;
        public Vector3 pos;
        public float speed = 5.5f;
        public float steer;          // -1..1, continuous input
        public float flick;          // remaining radians of a queued swipe turn
        public float boostT, boostCD;
        public bool alive = true;
        public bool ghost;           // Zen: no self collision, walls deflect

        // multiplayer
        public string id = "me", displayName = "";
        public int skinIndex, score;
        public bool isBot, remote;
        public List<Snake> rivals;     // other snakes to crash into (online)
        public string killedBy;
        public float size = 1f;        // the boss is bigger
        float Sp => Spacing * size;
        public static bool NoFlash;    // trailer recording only: the autopilot is always protected, so don't flash
        public float protect;          // seconds of spawn protection (no snake-vs-snake crashes)
        // power-ups
        public float magnetT, doubleT, ghostT;
        public bool shield, shieldPopped;
        public int team = -1;          // online Teams: teammates pass through each other
        Transform shieldRing;
        static Mesh ringMesh;
        public int Fx => (shield ? 1 : 0) | (ghostT > 0 ? 2 : 0) | (doubleT > 0 ? 4 : 0) | (magnetT > 0 ? 8 : 0);
        Vector3 netPos;
        float netH, netSpeed = 5.5f, netT;

        public Vector2 HeadXZ => new Vector2(pos.x, pos.z);
        public int Length => segs.Count + 1;

        readonly List<Vector3> path = new List<Vector3>();
        readonly List<Transform> segs = new List<Transform>();
        readonly List<Renderer> segR = new List<Renderer>();
        readonly List<Vector3> segPos = new List<Vector3>();
        readonly List<float> bulges = new List<float>();
        Transform head, tongue, spinner;
        public int hat, glasses, trail;
        float trailT;
        Renderer headR;
        Mesh segMesh;
        static Mesh sharedSeg, sharedTongue;
        public static Mesh sharedHead, sharedEyes, sharedSnout, sharedJaw, sharedMouth, sharedFangs, sharedJawInner;
        Transform snoutT, jawT, mouthT;
        Renderer snoutR, jawR;
        public float mouth;            // 0 closed .. 1 wide open (opens when food is just ahead, snaps shut on a bite)
        float biteT;
        Skin skin;
        float tongueT, nextTongue = 1f, time;

        public void Build(World w, Skin s, Vector3 start, float startHeading, int length)
        {
            world = w; skin = s; pos = start; heading = startHeading;
            if (sharedSeg == null) sharedSeg = Kit.Sphere(1, 0.04f, 11, 0.12f);
            segMesh = sharedSeg;

            // Head: slightly flattened, elongated low-poly sphere with eyes and a tongue
            var hmb = new MB();
            Kit.Ico(hmb, Matrix4x4.TRS(new Vector3(0, 0.02f, 0.02f), Quaternion.identity, new Vector3(0.52f, 0.38f, 0.6f)), 1, Color.white, 0.03f, 0.1f, 4);
            if (sharedHead == null) sharedHead = hmb.Build("head");
            var hgo = world.MakeObj("Head", sharedHead, transform);
            head = hgo.transform;
            headR = hgo.GetComponent<Renderer>();

            // jaws: the snout (with fangs) tilts up and the lower jaw drops, both hinged at the back of the mouth
            if (sharedSnout == null)
            {
                var smb = new MB();
                Kit.Ico(smb, Matrix4x4.TRS(new Vector3(0, -0.08f, 0.21f), Quaternion.identity, new Vector3(0.37f, 0.2f, 0.37f)), 1, Color.white, 0.02f, 0.1f, 5);
                sharedSnout = smb.Build("snout");
                var fmb = new MB(); // upper fangs (not tinted)
                for (int sg = -1; sg <= 1; sg += 2)
                    Kit.Cone(fmb, Matrix4x4.TRS(new Vector3(0.13f * sg, -0.13f, 0.32f), Quaternion.Euler(180, 0, 0), Vector3.one), 5, 0.055f, 0f, 0.2f, Color.white, 0.02f, 7);
                sharedFangs = fmb.Build("fangs");
                var jmb = new MB();
                Kit.Ico(jmb, Matrix4x4.TRS(new Vector3(0, -0.02f, 0.3f), Quaternion.identity, new Vector3(0.33f, 0.12f, 0.38f)), 1, Color.white, 0.02f, 0.1f, 8);
                sharedJaw = jmb.Build("jaw");
                var imb = new MB(); // tongue bed + lower fangs (not tinted)
                Kit.Ico(imb, Matrix4x4.TRS(new Vector3(0, 0.05f, 0.28f), Quaternion.identity, new Vector3(0.26f, 0.04f, 0.3f)), 1, Skins.H("C2185B"), 0f, 0.05f, 9);
                for (int sg = -1; sg <= 1; sg += 2)
                    Kit.Cone(imb, Matrix4x4.TRS(new Vector3(0.1f * sg, 0.05f, 0.48f), Quaternion.identity, Vector3.one), 4, 0.035f, 0f, 0.11f, Color.white, 0.02f, 10);
                sharedJawInner = imb.Build("jawInner");
                var mmb = new MB();
                Kit.Ico(mmb, Matrix4x4.TRS(new Vector3(0, -0.1f, 0.28f), Quaternion.identity, new Vector3(0.28f, 0.15f, 0.32f)), 1, Skins.H("5A0F1C"), 0f, 0.05f, 11);
                sharedMouth = mmb.Build("mouth");
            }
            // pivots at the back of the mouth; meshes are in pivot space
            snoutT = new GameObject("SnoutPivot").transform; snoutT.SetParent(head, false); snoutT.localPosition = new Vector3(0, 0.04f, 0.1f);
            snoutR = world.MakeObj("Snout", sharedSnout, snoutT, false).GetComponent<Renderer>();
            world.MakeObj("Fangs", sharedFangs, snoutT, false);
            jawT = new GameObject("JawPivot").transform; jawT.SetParent(head, false); jawT.localPosition = new Vector3(0, -0.12f, 0.08f);
            jawR = world.MakeObj("Jaw", sharedJaw, jawT, false).GetComponent<Renderer>();
            world.MakeObj("JawInner", sharedJawInner, jawT, false);
            mouthT = world.MakeObj("Mouth", sharedMouth, head, false).transform;
            mouthT.gameObject.SetActive(false);

            var emb = new MB();
            for (int sgn = -1; sgn <= 1; sgn += 2)
            {
                Kit.Ico(emb, Matrix4x4.TRS(new Vector3(0.27f * sgn, 0.2f, 0.3f), Quaternion.identity, Vector3.one * 0.15f), 1, Color.white, 0f, 0.03f, 6);
                Kit.Ico(emb, Matrix4x4.TRS(new Vector3(0.32f * sgn, 0.24f, 0.39f), Quaternion.identity, Vector3.one * 0.085f), 1, Skins.H("151515"), 0f, 0f, 7);
                Kit.Ico(emb, Matrix4x4.TRS(new Vector3(0.33f * sgn, 0.29f, 0.45f), Quaternion.identity, Vector3.one * 0.03f), 0, Color.white, 0f, 0f, 8);
                Kit.Ico(emb, Matrix4x4.TRS(new Vector3(0.08f * sgn, 0.0f, 0.77f), Quaternion.identity, Vector3.one * 0.025f), 0, Skins.H("202020"), 0f, 0f, 9);
            }
            if (sharedEyes == null) sharedEyes = emb.Build("eyes");
            world.MakeObj("Eyes", sharedEyes, head, false);

            var tmb = new MB();
            Kit.Box(tmb, Matrix4x4.TRS(new Vector3(0, 0, 0.2f), Quaternion.identity, Vector3.one), new Vector3(0.05f, 0.015f, 0.4f), Skins.H("E53950"));
            Kit.Box(tmb, Matrix4x4.TRS(new Vector3(0.04f, 0, 0.44f), Quaternion.Euler(0, 30, 0), Vector3.one), new Vector3(0.03f, 0.015f, 0.12f), Skins.H("E53950"));
            Kit.Box(tmb, Matrix4x4.TRS(new Vector3(-0.04f, 0, 0.44f), Quaternion.Euler(0, -30, 0), Vector3.one), new Vector3(0.03f, 0.015f, 0.12f), Skins.H("E53950"));
            if (sharedTongue == null) sharedTongue = tmb.Build("tongue");
            tongue = world.MakeObj("Tongue", sharedTongue, head, false).transform;
            tongue.localPosition = new Vector3(0, -0.08f, 0.5f);
            tongue.localScale = new Vector3(1, 1, 0.01f);

            // Lay a straight trail behind the start so the body appears stretched out
            Vector3 back = -MathX.Dir(heading);
            float trail = length * Sp + 2f;
            float pstep = Mathf.Max(0.1f, Sp * 0.2f); // giant Devour snakes: don't lay millions of points
            for (float d = trail; d > 0f; d -= pstep) path.Add(pos + back * d);
            path.Add(pos);

            for (int i = 0; i < length - 1; i++) AddSeg();
            Layout(0f);
        }

        /// <summary>Puts on a hat, glasses and a trail (0 = none).</summary>
        // ---------------- pet: a little friend that trots (or flies) beside the snake ----------------
        public int pet;
        Transform petT, petWing;
        Vector3 petP;
        float petYaw;

        public void SetPet(int p)
        {
            pet = p;
            if (petT != null) Destroy(petT.gameObject);
            petT = null; petWing = null;
            if (p <= 0 || world == null) return;
            var go = world.MakeObj("Pet", CosMeshes.Pet(p), transform, true);
            petT = go.transform;
            var wm = CosMeshes.PetWings(p);
            if (wm != null) petWing = world.MakeObj("Wings", wm, petT, false).transform;
            petP = pos - new Vector3(Mathf.Sin(heading), 0, Mathf.Cos(heading)) * Mathf.Max(0.5f, size);
            petYaw = heading * Mathf.Rad2Deg;
            PlacePet(0f);
        }

        void LateUpdate()
        {
            if (petT != null) PlacePet(Time.deltaTime);
        }

        void PlacePet(float dt)
        {
            float sz = Mathf.Max(0.5f, size);
            Vector3 fwd = new Vector3(Mathf.Sin(heading), 0, Mathf.Cos(heading)), right = new Vector3(fwd.z, 0, -fwd.x);
            // walk beside the head, clear of the body (the body is 0.8 x size wide), so it stays in view of the camera behind
            Vector3 want = pos + fwd * 0.15f * sz + right * 1.2f * sz;
            Vector3 prev = petP;
            if (dt > 0f) petP = Vector3.Lerp(petP, want, 1f - Mathf.Exp(-dt * 5f));
            float sp = dt > 0f ? (petP - prev).magnitude / dt : 0f;
            Vector3 v = petP - prev;
            float aim = sp > 0.3f ? Mathf.Atan2(v.x, v.z) * Mathf.Rad2Deg : heading * Mathf.Rad2Deg;
            petYaw = Mathf.LerpAngle(petYaw, aim, dt > 0f ? 1f - Mathf.Exp(-dt * 8f) : 1f);
            float t = Time.time;
            bool fly = CosMeshes.PetFlies(pet);
            float y = fly ? (0.95f + 0.1f * Mathf.Sin(t * 3f + 1f)) * sz
                          : Mathf.Abs(Mathf.Sin(t * 11f)) * 0.07f * sz * Mathf.Clamp01(sp / 2f); // little hops while running
            petT.position = new Vector3(petP.x, pos.y + y, petP.z);
            petT.rotation = Quaternion.Euler(fly ? Mathf.Sin(t * 2f) * 6f : 0f, petYaw, 0f);
            petT.localScale = Vector3.one * sz * 1.3f;
            if (petWing != null) petWing.localScale = new Vector3(0.25f + 0.75f * Mathf.Abs(Mathf.Cos(t * 24f)), 1f, 1f); // flapping
        }

        public void Dress(int hatIndex, int glassesIndex, int trailIndex, int petIndex = -1)
        {
            if (petIndex >= 0) SetPet(petIndex);
            hat = hatIndex; glasses = glassesIndex; trail = trailIndex;
            foreach (Transform c in head) if (c.name == "Hat" || c.name == "Glasses") Destroy(c.gameObject);
            spinner = null;
            if (hat > 0)
            {
                var h = world.MakeObj("Hat", CosMeshes.Hat(hat), head, false);
                var sm = CosMeshes.HatSpinner(hat);
                if (sm != null)
                {
                    spinner = world.MakeObj("Spinner", sm, h.transform, false).transform;
                    spinner.localPosition = new Vector3(0, 0.62f, 0f);
                }
            }
            if (glasses > 0) world.MakeObj("Glasses", CosMeshes.Glasses(glasses), head, false);
        }

        void AddSeg()
        {
            var go = world.MakeObj("Seg", segMesh, transform);
            if (segs.Count > 0) go.transform.position = segs[segs.Count - 1].position;
            else go.transform.position = pos;
            segs.Add(go.transform);
            segR.Add(go.GetComponent<Renderer>());
            segPos.Add(go.transform.position);
        }

        public void Grow(int n, bool bulge = true)
        {
            for (int i = 0; i < n; i++) AddSeg();
            if (bulge) bulges.Add(0f);
        }

        /// <summary>Drops the last n body segments (keeps at least 6). Returns where the cut-off part was, for effects.</summary>
        public Vector3 Shrink(int n)
        {
            Vector3 at = pos;
            n = Mathf.Min(n, segs.Count - 6);
            for (int i = 0; i < n; i++)
            {
                int last = segs.Count - 1;
                at = segs[last].position;
                Destroy(segs[last].gameObject);
                segs.RemoveAt(last); segR.RemoveAt(last); segPos.RemoveAt(last);
            }
            return at;
        }

        public void Boost()
        {
            if (boostCD > 0f || !alive) return;
            boostT = 1.3f;
            boostCD = 3.5f;
        }

        public float CurrentSpeed => speed * (boostT > 0f ? 1.75f : 1f);

        /// <summary>Moves the snake one step. Returns false when it crashed this frame.</summary>
        public bool Step(float dt)
        {
            time += dt;
            if (!alive) return false;
            boostT -= dt; boostCD -= dt; protect -= dt; selfSafeT -= dt; magnetT -= dt; doubleT -= dt; ghostT -= dt;

            if (Mathf.Abs(flick) > 0.0001f)
            {
                float s = Mathf.Sign(flick), d = Mathf.Min(Mathf.Abs(flick), TurnRate * 1.35f * turnMul * dt);
                heading += s * d; flick -= s * d;
            }
            heading += Mathf.Clamp(steer, -1f, 1f) * TurnRate * turnMul * dt;

            Vector3 dir = MathX.Dir(heading);
            Vector3 next = pos + dir * CurrentSpeed * dt;
            Vector2 n2 = new Vector2(next.x, next.z);

            // collisions
            bool crashed = false;
            bool soft = protect > 0f; // just respawned or the shield just saved you: walls and rocks only push you aside
            if (n2.magnitude > World.R - 0.6f * size)
            {
                if (ghost) { Deflect(-n2.normalized); next = pos; }
                else if (soft) { Slide(-n2.normalized); next = pos; }
                else crashed = true;
            }
            int hit = world.HitObstacle(n2, 0.38f * size);
            if (hit >= 0)
            {
                if (ghost) { Deflect((n2 - world.obstacles[hit].p).normalized); next = pos; }
                else if (soft) { Slide((n2 - world.obstacles[hit].p).normalized); next = pos; }
                else crashed = true;
            }
            if (!ghost && ghostT <= 0f && protect <= 0f && selfSafeT <= 0f && BitesSelf(n2)) crashed = true;
            if (!crashed && rivals != null && protect <= 0f && ghostT <= 0f)
            {
                foreach (var r in rivals)
                {
                    if (r == null || r == this || !r.alive || r.protect > 0f || (team >= 0 && r.team == team)) continue;
                    float hh = 0.37f * (size + r.size);
                    if ((r.HeadXZ - n2).sqrMagnitude < hh * hh || r.NearBody(n2, 0.24f * size + 0.38f * r.size, 0)) { crashed = true; killedBy = r.id; break; }
                }
            }

            if (crashed && shield)
            {
                // the shield takes the hit: bounce away and blink for a moment
                shield = false; shieldPopped = true; protect = 1.5f; selfSafeT = 2f; killedBy = null;
                // turn toward the most open direction, never back into your own body
                var avoid = new List<Snake> { this };
                if (rivals != null) avoid.AddRange(rivals);
                heading = world.BestHeading(HeadXZ, avoid, out _);
                flick = 0f;
                Layout(dt);
                return true;
            }
            if (crashed) { alive = false; return false; }

            pos = next;
            AddPathPoint();
            Layout(dt);
            return true;
        }

        /// <summary>
        /// The last path point always follows the head; once the head is 0.1 past the point before it,
        /// that position is kept for good. (Comparing with the moving last point never committed a new
        /// point at normal speed, so the body cut straight across corners and the tail glided.)
        /// </summary>
        void AddPathPoint()
        {
            int n = path.Count;
            if (n < 2 || (path[n - 2] - pos).sqrMagnitude > 0.01f * Mathf.Max(1f, size * size)) path.Add(pos);
            else path[n - 1] = pos;
        }

        // ---------------- network-driven snakes ----------------
        public void NetState(Vector3 p, float h, float spd, int len, bool boost, int fx = 0, float sz = 0f)
        {
            if (sz > 0.1f) size = Mathf.Lerp(size, sz, 0.5f);
            shield = (fx & 1) != 0; ghostT = (fx & 2) != 0 ? 0.3f : 0f; doubleT = (fx & 4) != 0 ? 0.3f : 0f; magnetT = (fx & 8) != 0 ? 0.3f : 0f;
            netPos = p; netH = h; netSpeed = spd; netT = 0f;
            boostT = boost ? 0.2f : 0f;
            int want = len - Length;
            if (want > 0) Grow(want, false);
            else if (want < 0) Shrink(-want);
        }

        public void InitNet(Vector3 p, float h)
        {
            netPos = p; netH = h; netT = 0f;
        }

        /// <summary>Dead reckoning toward the last received head state; the body follows the head's path.</summary>
        public void StepRemote(float dt)
        {
            time += dt;
            if (!alive) return;
            netT += dt; protect -= dt;
            heading = Mathf.LerpAngle(heading * Mathf.Rad2Deg, netH * Mathf.Rad2Deg, MathX.Damp(12f, dt)) * Mathf.Deg2Rad;
            Vector3 predicted = netPos + MathX.Dir(netH) * netSpeed * Mathf.Min(netT, 0.4f);
            Vector3 moved = pos + MathX.Dir(heading) * netSpeed * Mathf.Min(1f, netT < 0.6f ? 1f : 0f) * dt;
            pos = Vector3.Lerp(moved, predicted, MathX.Damp(7f, dt));
            if ((pos - predicted).sqrMagnitude > 16f) pos = predicted;
            pos.y = 0f;
            AddPathPoint();
            Layout(dt);
        }

        public float Speed => CurrentSpeed;

        public void SetVisible(bool v)
        {
            foreach (var r in GetComponentsInChildren<Renderer>(true)) r.enabled = v;
        }

        public void DeflectFrom(Vector2 normal) => Deflect(normal);

        void Deflect(Vector2 normal)
        {
            Vector2 d = new Vector2(Mathf.Sin(heading), Mathf.Cos(heading));
            if (Vector2.Dot(d, normal) >= 0f) return;
            selfSafeT = 1.5f;
            Vector2 r = Vector2.Reflect(d, normal);
            heading = Mathf.Atan2(r.x, r.y);
            flick = 0f;
        }

        /// <summary>Turns to run along the surface it touched instead of bouncing straight back.</summary>
        void Slide(Vector2 normal)
        {
            Vector2 d = new Vector2(Mathf.Sin(heading), Mathf.Cos(heading));
            float dot = Vector2.Dot(d, normal);
            if (dot >= 0f) return;
            Vector2 t = d - normal * dot;
            if (t.sqrMagnitude < 0.05f) t = new Vector2(-normal.y, normal.x); // head-on: pick a side
            heading = Mathf.Atan2(t.x, t.y);
            selfSafeT = Mathf.Max(selfSafeT, 1f);
            flick = 0f;
        }

        public bool BitesSelf(Vector2 p)
        {
            for (int i = 6; i < segPos.Count; i++)
            {
                Vector2 s = new Vector2(segPos[i].x, segPos[i].z);
                if ((s - p).sqrMagnitude < 0.36f * size * size) return true;
            }
            return false;
        }

        /// <summary>True when point p is on the body (used to keep food off the snake).</summary>
        public bool Touches(Vector2 p, float r)
        {
            for (int i = 0; i < segPos.Count; i++)
                if ((new Vector2(segPos[i].x, segPos[i].z) - p).sqrMagnitude < r * r) return true;
            return false;
        }

        /// <summary>True when point p is near the body or head (AI look-ahead).</summary>
        public bool NearBody(Vector2 p, float r, int fromSeg)
        {
            for (int i = fromSeg; i < segPos.Count; i++)
                if ((new Vector2(segPos[i].x, segPos[i].z) - p).sqrMagnitude < r * r) return true;
            return false;
        }

        void Layout(float dt)
        {
            int N = segs.Count;
            float want = Sp, acc = 0f;
            Vector3 prev = pos;
            int k = 0, j = path.Count - 1;
            for (; j >= 0 && k < N; j--)
            {
                Vector3 p = path[j];
                float d = Vector3.Distance(prev, p);
                if (d < 1e-5f) continue;
                while (k < N && acc + d >= want)
                {
                    segPos[k] = Vector3.Lerp(prev, p, (want - acc) / d);
                    k++; want += Sp;
                }
                acc += d; prev = p;
            }
            for (; k < N; k++) segPos[k] = prev;
            if (j > 2) path.RemoveRange(0, j - 1);

            // bulges travel down the body after a meal
            for (int b = bulges.Count - 1; b >= 0; b--)
            {
                bulges[b] += dt * 22f;
                if (bulges[b] > N + 3) bulges.RemoveAt(b);
            }

            float tail = Mathf.Min(8, N);
            for (int i = 0; i < N; i++)
            {
                Vector3 p = segPos[i];
                Vector3 ahead = i == 0 ? pos : segPos[i - 1];
                Vector3 fwd = ahead - p; fwd.y = 0;
                if (fwd.sqrMagnitude < 1e-6f) fwd = MathX.Dir(heading);
                fwd.Normalize();
                Vector3 side = new Vector3(fwd.z, 0, -fwd.x);

                float r = SegR * size;
                float fromEnd = N - 1 - i;
                if (fromEnd < tail) r *= Mathf.Lerp(0.38f, 1f, fromEnd / tail);
                if (i < 3) r *= Mathf.Lerp(0.88f, 1f, i / 3f); // neck
                float bulge = 0f;
                foreach (var bb in bulges) bulge = Mathf.Max(bulge, 1f - Mathf.Abs(i - bb) / 2.2f);
                r *= 1f + Mathf.Max(0, bulge) * 0.35f;

                float wig = Mathf.Sin(i * 0.55f - time * 9f) * 0.08f * Mathf.Clamp01(i / 4f);
                Vector3 wp = p + side * wig;
                wp.y = r * 0.92f;
                var t = segs[i];
                t.position = wp;
                t.rotation = Quaternion.LookRotation(fwd);
                t.localScale = new Vector3(r, r * 0.9f, r * 1.2f) * 2f;
            }

            UpdateMouth(dt);
            head.position = new Vector3(pos.x, (0.42f + 0.2f * mouth) * size, pos.z);
            head.localScale = Vector3.one * size;
            Vector3 hf = MathX.Dir(heading);
            head.rotation = Quaternion.LookRotation(hf) * Quaternion.Euler(-mouth * 22f, 0, -Mathf.Clamp(steer + flick, -1, 1) * 8f);
            snoutT.localRotation = Quaternion.Euler(-mouth * 30f, 0, 0);
            jawT.localRotation = Quaternion.Euler(mouth * 70f, 0, 0);
            mouthT.gameObject.SetActive(mouth > 0.05f);

            if (shield && shieldRing == null)
            {
                if (ringMesh == null)
                {
                    var rm = new MB();
                    for (int i = 0; i < 18; i++)
                    {
                        float a = i * Mathf.PI * 2 / 18;
                        Kit.Box(rm, Matrix4x4.TRS(new Vector3(Mathf.Cos(a) * 0.85f, 0, Mathf.Sin(a) * 0.85f), Quaternion.Euler(0, -a * Mathf.Rad2Deg, 0), Vector3.one), new Vector3(0.07f, 0.07f, 0.32f), Skins.H("4FC3F7"));
                    }
                    ringMesh = rm.Build("shield");
                }
                var go = world.MakeObj("Shield", ringMesh, head, false);
                world.Tint(go.GetComponent<Renderer>(), Color.white, 0.7f);
                shieldRing = go.transform;
            }
            if (shieldRing != null)
            {
                shieldRing.gameObject.SetActive(shield);
                shieldRing.localRotation = Quaternion.Euler(Mathf.Sin(time * 2f) * 15f, time * 120f, 0);
            }
            if (spinner != null) spinner.Rotate(0, 900f * dt * (boostT > 0 ? 2f : 1f), 0, Space.Self);
            if (trail > 0 && alive && dt > 0f && N > 2)
            {
                trailT -= dt;
                if (trailT <= 0f)
                {
                    trailT = boostT > 0 ? 0.03f : 0.06f;
                    CosMeshes.TrailPuff(world, segPos[2] + Vector3.up * 0.35f * size, trail, time, size);
                }
            }

            // tongue flick
            tongueT -= dt;
            nextTongue -= dt;
            if (nextTongue <= 0f) { tongueT = 0.35f; nextTongue = 1.2f + Random.value * 2f; }
            float tz = tongueT > 0 ? Mathf.Sin((0.35f - tongueT) / 0.35f * Mathf.PI) : 0f;
            tongue.localScale = new Vector3(1, 1, Mathf.Max(0.01f, tz));
        }

        /// <summary>Snaps the jaws shut (call when this snake eats something).</summary>
        public void Bite() { biteT = 0.18f; }

        void UpdateMouth(float dt)
        {
            if (dt <= 0f) return;
            biteT -= dt;
            float target = 0f;
            if (alive && biteT <= 0f)
            {
                Vector3 f = MathX.Dir(heading);
                float reach = 2.6f * size, best = 0f;
                foreach (var fo in world.foods)
                {
                    Vector3 d = fo.pos - pos; d.y = 0f;
                    float dist = d.magnitude;
                    if (dist > reach || dist < 0.01f || Vector3.Dot(d / dist, f) < 0.55f) continue;
                    best = Mathf.Max(best, 1f - Mathf.Clamp01((dist - 0.9f * size) / (reach - 0.9f * size)) * 0.6f);
                }
                foreach (var b in world.butterflies)
                {
                    Vector3 d = b.pos - pos; d.y = 0f;
                    float dist = d.magnitude;
                    if (dist < reach && dist > 0.01f && Vector3.Dot(d / dist, f) > 0.55f) best = Mathf.Max(best, 0.8f);
                }
                target = best;
            }
            // opens quickly, snaps shut even faster
            mouth = Mathf.MoveTowards(mouth, target, dt * (target > mouth ? 4.5f : biteT > 0f ? 16f : 6f));
        }

        public void SetSkin(Skin s) { skin = s; }
        public Skin SkinRef => skin;

        /// <summary>The body as points from tail to head (for replays).</summary>
        public Vector3[] Shape()
        {
            var a = new Vector3[segPos.Count + 1];
            for (int i = 0; i < segPos.Count; i++) a[segPos.Count - 1 - i] = segPos[i];
            a[segPos.Count] = pos;
            return a;
        }

        /// <summary>Adds or removes body pieces until the snake has n of them (replays).</summary>
        public void SetSegCount(int n)
        {
            n = Mathf.Max(2, n);
            if (segs.Count < n) Grow(n - segs.Count, false);
            else if (segs.Count > n) { int keep = Mathf.Max(0, segs.Count - n); for (int i = 0; i < keep; i++) { int last = segs.Count - 1; Destroy(segs[last].gameObject); segs.RemoveAt(last); segR.RemoveAt(last); segPos.RemoveAt(last); } }
        }

        /// <summary>Lays the body along the given points (tail first, head last) without moving it: used for the wardrobe pose.</summary>
        public void PoseAlong(List<Vector3> pts)
        {
            if (pts.Count < 2) return;
            path.Clear(); path.AddRange(pts);
            pos = pts[pts.Count - 1];
            Vector3 d = pos - pts[pts.Count - 2];
            heading = Mathf.Atan2(d.x, d.z);
            steer = 0f;
            Layout(0f);
        }

        /// <summary>Point on the body (0 = head, 1 = tail), for wardrobe trail puffs.</summary>
        public Vector3 BodyPoint(float t)
        {
            if (segPos.Count == 0) return pos;
            float f = Mathf.Clamp01(t) * (segPos.Count - 1);
            int i = Mathf.FloorToInt(f);
            return Vector3.Lerp(segPos[i], segPos[Mathf.Min(i + 1, segPos.Count - 1)], f - i);
        }

        public void Recolor(float t)
        {
            float em = !NoFlash && (protect > 0f || ghostT > 0f) && Mathf.Repeat(t * 6f, 1f) > 0.5f ? 0.6f : doubleT > 0f ? 0.25f : 0f;
            world.Tint(headR, skin.Seg(0, t) * 1.05f, em);
            world.Tint(snoutR, skin.Seg(0, t) * 1.05f, em);
            world.Tint(jawR, skin.Seg(0, t) * 0.95f, em);
            for (int i = 0; i < segR.Count; i++) world.Tint(segR[i], skin.Seg(i + 1, t), em);
        }

        // ---------------- death ----------------
        int popped;
        float popTimer;

        public void ResetPop() { popped = 0; popTimer = 0.45f; }

        /// <summary>After death, pops the body segments one by one into bits. Returns true while popping.</summary>
        public bool PopStep(float dt, float t, out Vector3 poppedAt)
        {
            poppedAt = Vector3.zero;
            popTimer -= dt;
            if (popped >= segs.Count) return false;
            if (popTimer > 0f) return true;
            popTimer = Mathf.Lerp(0.07f, 0.02f, segs.Count / 120f);
            var s = segs[popped];
            poppedAt = s.position;
            world.Burst(s.position, skin.Seg(popped + 1, t), 3, 2.4f, 0.14f);
            s.gameObject.SetActive(false);
            popped++;
            return true;
        }

        public Vector3 SegPos(int i) => segPos[i];
        public int SegCount => segPos.Count;
    }
}
