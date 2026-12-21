using System.Collections.Generic;
using UnityEngine;

namespace Snake3D
{
    /// <summary>States, touch controls, camera, scoring and every screen (IMGUI, no assets).</summary>
    public partial class GameManager : MonoBehaviour
    {
        public static GameManager Instance;

        enum State { Title, Skins, Settings, Ready, Playing, Paused, Dying, Over, OnlineMenu, Lobby, Awards, Ranks, SoloSetup, Event, Shop, Replay, Tourney }
        State state;
        Mode mode;

        World world;
        Snake snake;
        Camera cam;
        Light sun;
        bool aiSnake;

        // game
        float clock, readyT, playTime, lastEat = -99f, comboPulse, nextButterfly, dieT, shakeT;
        int score, apples, combo = 1, applesSinceGold, lastCount;
        bool newBest;
        string unlockMsg;
        int bestBefore;

        // touch
        bool touching, ignoreTouch;
        Vector2 tStart, tLast;
        float tStartTime, anchorX, touchSteer, gestureTurn;

        // camera
        float camYaw, orbitA;
        Vector3 camVel, camLook, deathPoint;

        class Popup { public Vector3 p; public string s; public Color c; public float t; public float size; }
        readonly List<Popup> popups = new List<Popup>();

        // ---------------- lifecycle ----------------
        void Awake()
        {
            if (Instance != null && Instance != this) { Destroy(gameObject); return; }
            Instance = this;
            DontDestroyOnLoad(gameObject);

            Application.targetFrameRate = 60;
            Screen.sleepTimeout = SleepTimeout.NeverSleep;
            Screen.orientation = ScreenOrientation.Portrait;

            SetupCamera();
            SetupLighting();

            world = new GameObject("World").AddComponent<World>();
            world.transform.SetParent(transform, false);
            world.Init();

            new GameObject("Sfx").AddComponent<Sfx>().transform.SetParent(transform, false);

            StartAttract();
            CheckHubJoin();
            ShotsInit();
            StartCoroutine(CheckForUpdate());
        }

        void SetupCamera()
        {
            cam = Camera.main;
            if (cam == null)
            {
                var go = new GameObject("Main Camera") { tag = "MainCamera" };
                cam = go.AddComponent<Camera>();
                go.AddComponent<AudioListener>();
            }
            DontDestroyOnLoad(cam.gameObject);
            cam.orthographic = false;
            cam.fieldOfView = 60f;
            cam.nearClipPlane = 0.3f;
            cam.farClipPlane = 420f;
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = Skins.H("A8DCF5");
            cam.transform.position = new Vector3(0, 14, -20);
        }

        void SetupLighting()
        {
#if UNITY_2023_1_OR_NEWER
            var lights = FindObjectsByType<Light>(FindObjectsSortMode.None);
#else
            var lights = FindObjectsOfType<Light>();
#endif
            foreach (var l in lights) if (l.type == LightType.Directional) sun = l;
            if (sun == null) sun = new GameObject("Sun").AddComponent<Light>();
            DontDestroyOnLoad(sun.gameObject);
            sun.type = LightType.Directional;
            sun.color = Skins.H("FFF1D6");
            sun.intensity = 1.05f;
            sun.transform.rotation = Quaternion.Euler(48f, -35f, 0f);
            sun.shadowStrength = 0.55f;
            ApplyShadows();

            RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = Skins.H("9FC4E0");
            RenderSettings.ambientEquatorColor = Skins.H("8DB08A");
            RenderSettings.ambientGroundColor = Skins.H("5E7A4A");
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.Linear;
            RenderSettings.fogColor = Skins.H("A8DCF5");
            RenderSettings.fogStartDistance = 55f;
            RenderSettings.fogEndDistance = 240f;
        }

        void ApplyShadows()
        {
            bool on = Save.Shadows;
            sun.shadows = on ? LightShadows.Soft : LightShadows.None;
            QualitySettings.shadows = on ? ShadowQuality.All : ShadowQuality.Disable;
            QualitySettings.shadowDistance = 40f;
            QualitySettings.shadowCascades = 1;
            QualitySettings.shadowResolution = ShadowResolution.Medium;
        }

        void OnApplicationPause(bool paused)
        {
            if (paused && mode != Mode.Online && (state == State.Playing || state == State.Ready)) state = State.Paused;
            else if (paused && solo && mode == Mode.Online && (state == State.Playing || state == State.Ready)) onlineMenuOpen = true;
        }

        // ---------------- flow ----------------
        void SpawnSnake(int length, bool ai)
        {
            if (snake != null) Destroy(snake.gameObject);
            snake = new GameObject("Snake").AddComponent<Snake>();
            snake.transform.SetParent(transform, false);
            float h = Random.Range(0f, Mathf.PI * 2f);
            Vector2 sp = Vector2.zero;
            if (!ai) sp = world.SafeStart(null, true, out h); // start facing open ground
            snake.Build(world, Skins.Current, new Vector3(sp.x, 0, sp.y), h, length);
            snake.Dress(Cosmetic.Equipped(CosKind.Hat), Cosmetic.Equipped(CosKind.Glasses), Cosmetic.Equipped(CosKind.Trail), Cosmetic.Equipped(CosKind.Pet));
            snake.ghost = false;
            aiSnake = ai;
            camYaw = h * Mathf.Rad2Deg;
        }

        /// <summary>Builds a map and applies its sky, fog and light.</summary>
        void LoadMap(int seed, int index)
        {
            world.NewLayout(seed, index);
            var b = world.biome;
            SetWeather(EventWeather(PickWeather(b)));
            EventReset();
            StoreBaseLight(b);
        }

        void StartAttract()
        {
            state = State.Title;
            mode = Mode.Classic;
            dailyRun = false;
            ResetBoss(false);
            LoadMap(Random.Range(0, 1 << 20), Maps.Random());
            SpawnSnake(16, true);
            for (int i = 0; i < 4; i++) world.SpawnFood(FoodKind.Apple, snake, clock);
            world.SpawnButterfly(clock);
            popups.Clear();
            Sfx.I.intense = false;
        }

        bool dailyRun;
        bool ButterflyDay => dailyRun && Daily.Kind == Daily.Goal.Butterflies && !Daily.DoneToday;

        void StartGame(Mode m, bool daily = false, bool tourney = false)
        {
            ReplayReset();
            mode = m;
            dailyRun = daily;
            tourneyRun = tourney && !daily;
            if (daily) LoadMap(Daily.Seed, Daily.Map);
            else if (tourneyRun) { Random.InitState(TourneySeed); LoadMap(TourneySeed, TourneyMap); }
            else LoadMap(Random.Range(0, 1 << 20), Maps.Chosen());
            SpawnSnake(8, false);
            snake.speed = 5.2f;
            for (int i = 0; i < 3; i++) world.SpawnFood(FoodKind.Apple, snake, clock);
            score = 0; apples = 0; combo = 1; lastEat = -99f; applesSinceGold = 0; playTime = 0f;
            newBest = false; unlockMsg = null;
            bestBefore = Save.BestAny;
            Run.Reset(false);
            nextButterfly = clock + (ButterflyDay ? 3f : Random.Range(8f, 14f));
            powerT = Random.Range(8f, 14f);
            ResetBoss(m == Mode.Classic && !ButterflyDay);
            ApplyTourneyMod();
            popups.Clear();
            readyT = 1.8f; lastCount = 4;
            touching = false; touchSteer = 0f;
            camLook = snake.pos;
            state = State.Ready;
        }

        void Die()
        {
            ReplayFinalize();
            state = State.Dying;
            dieT = 0f;
            deathPoint = snake.pos;
            snake.ResetPop();
            shakeT = 0.45f;
            Sfx.I.Play("die", 0.8f);
            Sfx.I.intense = false;
            Haptics.Buzz();
            world.Burst(snake.pos + Vector3.up * 0.4f, Color.white, 14, 4f, 0.12f);

            newBest = Save.SubmitScore(mode, score);
            if (tourneyRun && SubmitTourney(score)) { lbDirty = true; EnsureNet(); }
            Save.Games = Save.Games + 1;
            AddPoints(score);
            if (mode == Mode.Classic) ScoreForRanks(score);
            Run.score = score;
            Ach.Evaluate();
            int bestAfter = Save.BestAny;
            foreach (var s in Skins.All)
                if (s.need > bestBefore && s.need <= bestAfter) unlockMsg = "New skin unlocked: " + s.name + "!";
        }

        // ---------------- update ----------------
        void Update()
        {
            float dt = Mathf.Min(Time.deltaTime, 0.05f);
            if (BackPressed()) OnBack();
            NetPump();
            LobbyTick();

            if (state != State.Paused) clock += dt;

            switch (state)
            {
                case State.Title:
                case State.Skins:
                case State.Settings:
                case State.OnlineMenu:
                case State.Lobby:
                case State.Awards:
                case State.Ranks:
                case State.SoloSetup:
                case State.Event:
                case State.Shop:
                case State.Tourney:
                    TickAttract(dt);
                    break;
                case State.Replay:
                    TickReplay(dt);
                    break;

                case State.Ready:
                    readyT -= dt;
                    int count = Mathf.CeilToInt(readyT / 0.6f);
                    if (count != lastCount && count > 0) { lastCount = count; Sfx.I.Play("tick", 0.6f); }
                    if (readyT <= 0f) { state = State.Playing; Sfx.I.Play("go", 0.7f); AddPopup(snake.pos + Vector3.up, "GO!", Skins.H("FFFFFF"), 1.4f); }
                    if (mode == Mode.Online) OnlineTick(dt);
                    break;

                case State.Playing:
                    playTime += dt;
                    if (mode == Mode.Online) { OnlineTick(dt); EventTick(dt, snake); RecordTick(dt); if (combo > 1 && clock - lastEat > 3f) combo = 1; break; }
                    ReadControls(dt);
                    if (!snake.Step(dt)) { Die(); break; }
                    ShieldFeedback(snake, true);
                    MagnetPull(snake, dt);
                    CheckEating();
                    PowerSpawnTick(dt);
                    EventTick(dt, snake);
                    RecordTick(dt);
                    TickBoss(dt);
                    if (world.butterflies.Count < (ButterflyDay ? 2 : 1) && clock > nextButterfly) { world.SpawnButterfly(clock); nextButterfly = clock + (ButterflyDay ? Random.Range(5f, 9f) : Random.Range(16f, 26f)); }
                    if (combo > 1 && clock - lastEat > 3f) combo = 1;
                    Sfx.I.intense = apples >= 20;
                    if (mode == Mode.Classic) Run.classicTime += dt;
                    RunProgress();
                    break;

                case State.Dying:
                    dieT += dt;
                    if (snake.PopStep(dt, clock, out Vector3 at)) { if (at != Vector3.zero) Sfx.I.Play("pop", 0.3f, Random.Range(0.9f, 1.4f)); }
                    else if (dieT > 1.2f)
                    {
                        state = State.Over;
                        if (newBest) Sfx.I.Play("best", 0.7f);
                    }
                    break;
            }

            if (state != State.Paused)
            {
                world.Tick(dt, clock, state == State.Playing);
                if (snake != null) snake.Recolor(clock);
                foreach (var s in allSnakes) if (s != null && s != snake) s.Recolor(clock);
                if (boss != null) boss.Recolor(clock);
                for (int i = popups.Count - 1; i >= 0; i--) { popups[i].t += dt; if (popups[i].t > 1.1f) popups.RemoveAt(i); }
                comboPulse = Mathf.Max(0, comboPulse - dt * 2.5f);
            }
            UpdateCamera(dt);
            if (state != State.Paused) TickWeather(dt);
            if (state == State.Skins && !iconsBuilt) BuildIcons();
            TickDayNight();
        }

        void TickAttract(float dt)
        {
            CheckTourneyPrize(dt);
            TickPreview(dt);
            if (state == State.Shop) TickSpin(dt);
            if (snake.alive)
            {
                AISteer();
                if (!snake.Step(dt)) { snake.ResetPop(); }
                else CheckEatingAI();
            }
            else if (!snake.PopStep(dt, clock, out _))
            {
                SpawnSnake(16, true);
            }
            while (world.foods.Count < 4) world.SpawnFood(FoodKind.Apple, snake, clock);
            if (world.butterflies.Count == 0 && Random.value < dt * 0.05f) world.SpawnButterfly(clock);
        }

        // Simple wandering AI for the title screen: chase the nearest apple, look ahead, avoid trouble.
        void AISteer()
        {
            Vector2 h = snake.HeadXZ;
            Food best = null; float bd = 1e9f;
            foreach (var f in world.foods) { float d = (MathX.XZ(f.pos) - h).sqrMagnitude; if (d < bd) { bd = d; best = f; } }
            float desired = snake.heading;
            if (best != null) { Vector2 to = MathX.XZ(best.pos) - h; desired = Mathf.Atan2(to.x, to.y); }

            float diff = Mathf.DeltaAngle(snake.heading * Mathf.Rad2Deg, desired * Mathf.Rad2Deg) * Mathf.Deg2Rad;
            float steer = Mathf.Clamp(diff * 2f, -1f, 1f);
            if (Clear(h, snake.heading) < 99f || Clear(h, snake.heading + steer * 0.5f) < 99f)
            {
                float l = Clear(h, snake.heading - 0.7f), r = Clear(h, snake.heading + 0.7f);
                steer = r >= l ? 1f : -1f;
            }
            snake.steer = Mathf.Lerp(snake.steer, steer, 0.25f);
        }

        float Clear(Vector2 h, float ang)
        {
            for (float d = 0.8f; d <= 4.5f; d += 0.6f)
            {
                Vector2 p = h + new Vector2(Mathf.Sin(ang), Mathf.Cos(ang)) * d;
                if (world.Blocked(p, 0.6f) || snake.NearBody(p, 0.8f, 6)) return d;
            }
            return 99f;
        }

        void CheckEatingAI()
        {
            for (int i = world.foods.Count - 1; i >= 0; i--)
            {
                var f = world.foods[i];
                if ((MathX.XZ(f.pos) - snake.HeadXZ).magnitude < 0.9f)
                {
                    snake.Bite();
                    world.Burst(f.pos, Skins.H("E53935"), 8, 2.5f);
                    world.RemoveFood(f);
                    if (snake.Length < 60) snake.Grow(2);
                }
            }
        }

        void CheckEating()
        {
            Vector2 h = snake.HeadXZ;
            for (int i = world.foods.Count - 1; i >= 0; i--)
            {
                var f = world.foods[i];
                bool power = World.IsPower(f.kind);
                float reach = (f.kind == FoodKind.Golden ? 1.05f : 0.9f) + (snake.magnetT > 0f && !power ? 2.2f : 0f);
                if ((MathX.XZ(f.pos) - h).magnitude > reach) continue;
                snake.Bite();
                if (power) { ApplyPower(snake, f.kind, f.pos, true); world.RemoveFood(f); continue; }
                if (f.kind == FoodKind.Orb)
                {
                    score += 3 * (snake.doubleT > 0f ? 2 : 1);
                    snake.Grow(1, false);
                    Sfx.I.Play("pop", 0.35f, 1.6f);
                    world.RemoveFood(f);
                    continue;
                }
                BumpCombo();
                int mult = snake.doubleT > 0f ? 2 : 1;
                if (f.kind == FoodKind.Golden)
                {
                    int pts = 50 * combo * mult;
                    score += pts;
                    snake.Grow(4);
                    AddPopup(f.pos, "+" + pts + "  GOLDEN!", Skins.H("FFD54F"), 1.25f);
                    world.Burst(f.pos, Skins.H("FFD54F"), 22, 4f, 0.14f);
                    Sfx.I.Play("gold", 0.75f);
                    Stats.Add(Stats.Golden);
                    shakeT = 0.15f;
                    world.RemoveFood(f);
                }
                else
                {
                    int pts = 10 * combo * mult;
                    score += pts;
                    apples++;
                    Save.TotalApples = Save.TotalApples + 1;
                    applesSinceGold++;
                    snake.Grow(2);
                    AddPopup(f.pos, "+" + pts, Color.white, 1f);
                    world.Burst(f.pos, Skins.H("E53935"), 10, 3f);
                    world.Burst(f.pos, Skins.H("FFF3E0"), 5, 2f, 0.1f);
                    Sfx.I.Play("eat", 0.75f, 1f + (combo - 1) * 0.09f);
                    world.RemoveFood(f);
                    world.SpawnFood(FoodKind.Apple, snake, clock);
                    if (TourneyGold ? applesSinceGold >= 2 : applesSinceGold >= 6 && Random.value < 0.45f)
                    {
                        applesSinceGold = 0;
                        world.SpawnFood(FoodKind.Golden, snake, clock);
                    }
                }
                float maxBoost = mode == Mode.Classic ? 3.8f : 1.5f;
                snake.speed = 5.2f + Mathf.Min(apples * (mode == Mode.Classic ? 0.06f : 0.025f), maxBoost);
            }
            while (world.foods.Count < 2) world.SpawnFood(FoodKind.Apple, snake, clock);
            RunProgress();

            for (int i = world.butterflies.Count - 1; i >= 0; i--)
            {
                var b = world.butterflies[i];
                if ((MathX.XZ(b.pos) - h).magnitude < 1.15f && b.pos.y < 2f)
                {
                    BumpCombo();
                    int pts = 25 * combo * (snake.doubleT > 0f ? 2 : 1);
                    score += pts;
                    snake.Grow(1);
                    AddPopup(b.pos, "+" + pts + "  CAUGHT!", Skins.H("80DEEA"), 1.15f);
                    world.Burst(b.pos, Skins.H("FFFFFF"), 14, 3f, 0.1f);
                    Sfx.I.Play("fly", 0.7f);
                    Stats.Add(Stats.Butterflies);
                    snake.Bite();
                    Run.butterflies++;
                    world.RemoveButterfly(b);
                }
            }
        }

        // ---------------- power-ups ----------------
        float powerT;
        static readonly FoodKind[] PowerKinds = { FoodKind.Magnet, FoodKind.Shield, FoodKind.Double, FoodKind.Ghost };

        void PowerSpawnTick(float dt)
        {
            if (TourneyNoPowers) return;
            powerT -= dt;
            if (powerT > 0f) return;
            powerT = Random.Range(15f, 24f);
            if (!world.HasPower()) world.SpawnFood(PowerKinds[Random.Range(0, PowerKinds.Length)], snake, clock);
        }

        void ApplyPower(Snake s, FoodKind k, Vector3 at, bool mine)
        {
            string txt = "";
            switch (k)
            {
                case FoodKind.Magnet: s.magnetT = 20f; txt = "MAGNET!"; break;
                case FoodKind.Shield: s.shield = true; txt = "SHIELD!"; break;
                case FoodKind.Double: s.doubleT = 20f; txt = "DOUBLE POINTS!"; break;
                case FoodKind.Ghost: s.ghostT = 20f; txt = "GHOST!"; break;
            }
            world.Burst(at, Skins.H("FFFFFF"), 12, 3f, 0.1f);
            if (!mine) return;
            AddPopup(at, txt, Skins.H("80D8FF"), 1.2f);
            Sfx.I.Play("fly", 0.7f, 0.8f);
            Stats.Add(Stats.Powers);
        }

        void ShieldFeedback(Snake s, bool mine)
        {
            if (!s.shieldPopped) return;
            s.shieldPopped = false;
            world.Burst(s.pos + Vector3.up * 0.4f, Skins.H("4FC3F7"), 16, 3.5f, 0.1f);
            if (!mine) return;
            shakeT = 0.25f;
            Sfx.I.Play("pop", 0.7f, 0.7f);
            AddPopup(s.pos, "SHIELD SAVED YOU!", Skins.H("4FC3F7"), 1.1f);
            Stats.Add(Stats.ShieldSaves);
        }

        /// <summary>Magnet: nearby food drifts toward the head.</summary>
        void MagnetPull(Snake s, float dt)
        {
            if (s.magnetT <= 0f) return;
            Vector3 head = new Vector3(s.pos.x, 0.45f, s.pos.z);
            foreach (var f in world.foods)
            {
                if (World.IsPower(f.kind)) continue;
                if ((f.pos - head).sqrMagnitude < 36f) f.pos = Vector3.MoveTowards(f.pos, new Vector3(head.x, f.pos.y, head.z), 7f * dt);
            }
        }

        void DrawPowers()
        {
            if (snake == null || !snake.alive) return;
            var st = new GUIStyle(sSmall) { fontSize = F(22), fontStyle = FontStyle.Bold, wordWrap = false };
            float y = VH - 200;
            if (snake.magnetT > 0f) PowerRow(ref y, "MAGNET " + Mathf.CeilToInt(snake.magnetT) + "s", Skins.H("E53935"), st);
            if (snake.doubleT > 0f) PowerRow(ref y, "x2 POINTS " + Mathf.CeilToInt(snake.doubleT) + "s", Skins.H("FFAB00"), st);
            if (snake.ghostT > 0f) PowerRow(ref y, "GHOST " + Mathf.CeilToInt(snake.ghostT) + "s", Skins.H("9E9E9E"), st);
            if (snake.shield) PowerRow(ref y, "SHIELD", Skins.H("039BE5"), st);
        }

        void PowerRow(ref float y, string t, Color c, GUIStyle st)
        {
            GUI.color = new Color(c.r, c.g, c.b, 0.85f);
            GUI.DrawTexture(R(24, y, 210, 40), tBtnSel);
            GUI.color = Color.white;
            Label(R(24, y, 210, 40), t, st);
            y -= 48;
        }

        void BumpCombo()
        {
            combo = clock - lastEat < 3f ? Mathf.Min(combo + 1, 5) : 1;
            if (combo >= 3) Moment(combo * 10f, "x" + combo + " COMBO!");
            lastEat = clock;
            if (combo > 1) comboPulse = 1f;
            Run.maxCombo = Mathf.Max(Run.maxCombo, combo);
        }

        /// <summary>Adds a game's score to lifetime points and announces cosmetics that the new total unlocks.</summary>
        void AddPoints(int pts)
        {
            if (pts > 0) Save.Coins = Save.Coins + Mathf.Max(1, pts / 10);
            int before = Stats.Get(Stats.Points);
            Stats.Add(Stats.Points, pts);
            Stats.Flush();
            int after = before + pts;
            foreach (var c in Cosmetic.All)
                if (c.ach == null && c.points > before && c.points <= after) Ach.Toasts.Enqueue("<b>" + after.ToString("N0") + " points</b>\nUnlocked: " + c.name);
        }

        float achT;
        /// <summary>Updates this game's records and checks achievements (about once a second, or right after eating).</summary>
        void RunProgress(bool now = false)
        {
            if (snake != null) Run.maxLen = Mathf.Max(Run.maxLen, snake.Length);
            if (mode == Mode.Classic) Run.apples = Mathf.Max(Run.apples, apples);
            Run.score = Mathf.Max(Run.score, score);
            if (dailyRun && mode == Mode.Classic && !Daily.DoneToday && snake != null && snake.alive &&
                Daily.Progress(score, apples, snake.Length, Run.butterflies, Run.classicTime) >= Daily.Target)
            {
                int streak = Daily.Complete();
                AddPoints(500);
                Save.Coins = Save.Coins + 50;
                Ach.Toasts.Enqueue("<b>Daily challenge done!</b>\n+500 points  ·  +50 coins  ·  streak " + streak + (streak == 1 ? " day" : " days"));
                AddPopup(snake.pos, "DAILY DONE!", Skins.H("FFD54F"), 1.4f);
                now = true;
            }
            achT -= Time.deltaTime;
            if (!now && achT > 0f) return;
            achT = 1f;
            Ach.Evaluate();
        }

        void AddPopup(Vector3 p, string s, Color c, float size) => popups.Add(new Popup { p = p, s = s, c = c, size = size });

        // ---------------- input ----------------
        bool BackPressed() => Input.GetKeyDown(KeyCode.Escape);

        void OnBack()
        {
            switch (state)
            {
                case State.Playing: case State.Ready:
                    if (mode == Mode.Online) onlineMenuOpen = !onlineMenuOpen; else state = State.Paused;
                    break;
                case State.Paused: state = State.Playing; break;
                case State.Skins: case State.Settings: case State.Awards: case State.Ranks: case State.Event: case State.Tourney: state = State.Title; break;
                case State.SoloSetup: if (mapPickOpen) mapPickOpen = false; else state = State.Title; break;
                case State.Shop: if (spinT < 0f) state = State.Title; break;
                case State.Replay: if (gifProgress < 0f) CloseReplay(); break;
                case State.OnlineMenu: state = State.Title; break;
                case State.Lobby: LeaveRoom(); StartAttractKeepNet(State.OnlineMenu); break;
                case State.Over:
                    if (mode == Mode.Online && solo) QuitSolo();
                    else if (mode == Mode.Online) { LeaveRoom(); StartAttractKeepNet(State.OnlineMenu); }
                    else StartAttract();
                    break;
                case State.Title: Application.Quit(); break;
            }
        }

        bool PointerDown(out Vector2 p)
        {
            if (Input.touchCount > 0) { p = Input.GetTouch(0).position; return true; }
            if (Input.GetMouseButton(0)) { p = Input.mousePosition; return true; }
            p = Vector2.zero;
            return false;
        }

        bool InPauseButton(Vector2 screenBottomLeft)
        {
            Vector2 gui = new Vector2(screenBottomLeft.x, Screen.height - screenBottomLeft.y);
            return PauseRect().Contains(gui) || ViewRect().Contains(gui);
        }

        /// <summary>
        /// Drag left/right = smooth steering (further = sharper).
        /// A quick swipe left/right = a crisp 90 degree turn. 
        /// </summary>
        void ReadControls(float dt)
        {
            if (ShotsSteer()) return;
            if (Save.Joystick) { ReadJoystick(dt); return; }
            bool down = PointerDown(out Vector2 p);
            float lim = Screen.width * 0.11f;
            if (down && !touching)
            {
                touching = true;
                ignoreTouch = OnUiButton(p);
                tStart = tLast = p;
                tStartTime = Time.unscaledTime;
                anchorX = p.x;
                gestureTurn = 0f;
            }
            if (down && touching && !ignoreTouch)
            {
                float dx = p.x - anchorX;
                if (dx > lim) anchorX = p.x - lim;
                if (dx < -lim) anchorX = p.x + lim;
                dx = p.x - anchorX;
                float s = dx / lim;
                touchSteer = Mathf.Abs(s) < 0.08f ? 0f : s;
                tLast = p;
            }
            if (!down && touching)
            {
                touching = false;
                float dur = Time.unscaledTime - tStartTime;
                Vector2 d = tLast - tStart;
                if (!ignoreTouch && dur < 0.3f)
                {
                    if (Mathf.Abs(d.x) > Screen.width * 0.07f)
                    {
                        float sign = Mathf.Sign(d.x);
                        float left = Mathf.PI * 0.5f - gestureTurn * sign;
                        if (left > 0f) snake.flick = sign * left;
                    }
                }
                touchSteer = 0f;
            }

            float kb = 0f;
            if (Input.GetKey(KeyCode.A) || Input.GetKey(KeyCode.LeftArrow)) kb -= 1f;
            if (Input.GetKey(KeyCode.D) || Input.GetKey(KeyCode.RightArrow)) kb += 1f;

            snake.steer = Mathf.Clamp(touchSteer + kb, -1f, 1f);
            if (touching) gestureTurn += snake.steer * Snake.TurnRate * snake.turnMul * dt;
        }


        // ---------------- camera ----------------
        void UpdateCamera(float dt)
        {
            if (snake == null) return;
            var cs = CamSnake();
            Vector3 head = cs.pos;
            // bigger snakes (the giant boss) see further: pull the camera back and push the fog out
            float zs = Mathf.Pow(Mathf.Max(1f, cs.size), 0.85f);
            RenderSettings.fogStartDistance = 55f * zs;
            RenderSettings.fogEndDistance = 240f * zs;
            cam.farClipPlane = 420f * zs;
            cam.nearClipPlane = 0.3f;
            Vector3 target, look;
            if (state != State.Skins && (cam.transform.position - StageC).sqrMagnitude < 10000f) { cam.transform.position = head + Vector3.up * 8f; camVel = Vector3.zero; camLook = head; }
            bool orbit = state == State.Title || state == State.Skins || state == State.Settings || state == State.Awards || state == State.Ranks || state == State.SoloSetup || state == State.Event || state == State.Shop || state == State.Replay || state == State.Tourney || state == State.OnlineMenu || state == State.Lobby || state == State.Dying || state == State.Over;

            if (orbit)
            {
                orbitA += dt * 0.12f;
                Vector3 center = (state == State.Dying || state == State.Over) ? deathPoint : head;
                float dist = state == State.Dying || state == State.Over ? 11f : 15f;
                target = center + new Vector3(Mathf.Sin(orbitA), 0, Mathf.Cos(orbitA)) * dist + Vector3.up * (dist * 0.65f);
                look = center + Vector3.up * 0.5f;
                if (state == State.Replay)
                {
                    target = ReplayCamPos(replayT);
                    look = ReplayLook;
                }
                if (state == State.Skins)
                {
                    // the wardrobe stage: circle the posed snake; aim low so it sits in the top part of the screen
                    float a = wardYaw;
                    target = StageC + new Vector3(Mathf.Sin(a) * 8.5f, wardPitch, -Mathf.Cos(a) * 8.5f);
                    look = StageC + Vector3.down * 3.1f;
                    if ((cam.transform.position - StageC).sqrMagnitude > 2500f) { cam.transform.position = target; camVel = Vector3.zero; camLook = look; }
                }
                cam.transform.position = Vector3.SmoothDamp(cam.transform.position, target, ref camVel, state == State.Skins ? 0.12f : 0.6f);
            }
            else if (Save.CamView == 2)
            {
                // high above, turning with the snake so its heading always points up the screen
                camYaw = Mathf.LerpAngle(camYaw, cs.heading * Mathf.Rad2Deg, MathX.Damp(3f, dt));
                Quaternion q = Quaternion.Euler(0, camYaw, 0);
                float hgt = (17f + Mathf.Min(cs.Length * 0.04f, 5f)) * zs;
                target = head + q * new Vector3(0, hgt, -4.5f * zs);
                look = head + q * Vector3.forward * 3f * zs;
                cam.transform.position = Vector3.SmoothDamp(cam.transform.position, target, ref camVel, 0.12f);
            }
            else
            {
                float grow = Mathf.Min(cs.Length * 0.035f, 3.5f);
                {
                    camYaw = Mathf.LerpAngle(camYaw, cs.heading * Mathf.Rad2Deg, MathX.Damp(3.5f, dt));
                    Quaternion q = Quaternion.Euler(0, camYaw, 0);
                    int view = state == State.Playing || state == State.Ready || state == State.Paused ? Save.CamView : 0;
                    if (view == 1) { target = head + q * new Vector3(0, 9.5f + grow * 1.4f, -10.5f - grow * 1.4f) * zs; look = head + q * Vector3.forward * 4f * zs; }
                    else if (view == 3) { target = head + q * new Vector3(0, 3f, -4.3f) * zs; look = head + q * Vector3.forward * 4.5f * zs + Vector3.up * 0.7f * zs; }
                    else { target = head + q * new Vector3(0, 5.8f + grow, -6.8f - grow) * zs; look = head + q * Vector3.forward * 3.2f * zs + Vector3.up * 0.3f * zs; }
                }
                cam.transform.position = Vector3.SmoothDamp(cam.transform.position, target, ref camVel, 0.1f);
            }

            camLook = Vector3.Lerp(camLook, look, MathX.Damp(orbit ? 3f : 12f, dt));
            cam.transform.LookAt(camLook);

            if (shakeT > 0f)
            {
                shakeT -= dt;
                cam.transform.position += Random.insideUnitSphere * shakeT * 0.6f;
            }

            float fov = cs.boostT > 0f && state == State.Playing ? 70f : 60f;
            cam.fieldOfView = Mathf.Lerp(cam.fieldOfView, fov, MathX.Damp(6f, dt));
        }

        // ---------------- UI ----------------
        float ui = 1f;
        float VW => Screen.width / ui;
        float VH => Screen.height / ui;
        GUIStyle sHuge, sBig, sMid, sText, sSmall, sBtn, sBtnSel, sBtnOff, sPanel, sBtnSmall, sBtnSmallOff;
        Texture2D tWhite, tPanel, tBtn, tBtnHover, tBtnSel, tBtnOff, tDim;
        float stylesFor = -1f;

        Rect R(float x, float y, float w, float h) => new Rect(x * ui, y * ui, w * ui, h * ui);
        int F(float px) => Mathf.Max(8, Mathf.RoundToInt(px * ui));

        static Texture2D Rounded(Color c, int size = 48, int rad = 18)
        {
            var t = new Texture2D(size, size, TextureFormat.RGBA32, false) { filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp };
            var px = new Color[size * size];
            for (int y = 0; y < size; y++)
                for (int x = 0; x < size; x++)
                {
                    float dx = Mathf.Max(0, Mathf.Max(rad - x - 0.5f, x + 0.5f - (size - rad)));
                    float dy = Mathf.Max(0, Mathf.Max(rad - y - 0.5f, y + 0.5f - (size - rad)));
                    float d = Mathf.Sqrt(dx * dx + dy * dy);
                    float a = Mathf.Clamp01(rad - d + 0.5f);
                    // subtle bottom shade for a raised look
                    float shade = y < 6 ? 0.82f : 1f;
                    px[y * size + x] = new Color(c.r * shade, c.g * shade, c.b * shade, c.a * a);
                }
            t.SetPixels(px);
            t.Apply();
            return t;
        }

        void BuildStyles()
        {
            ui = Mathf.Min(Screen.width / 720f, Screen.height / 1280f);
            if (Mathf.Approximately(stylesFor, ui) && sText != null) return;
            stylesFor = ui;
            if (tWhite == null)
            {
                tWhite = new Texture2D(1, 1); tWhite.SetPixel(0, 0, Color.white); tWhite.Apply();
                tDim = new Texture2D(1, 1); tDim.SetPixel(0, 0, new Color(0.05f, 0.1f, 0.05f, 0.55f)); tDim.Apply();
                tPanel = Rounded(new Color(1f, 0.98f, 0.92f, 0.94f));
                tBtn = Rounded(Skins.H("43A047"));
                tBtnHover = Rounded(Skins.H("4CAF50"));
                tBtnSel = Rounded(Skins.H("FB8C00"));
                tBtnOff = Rounded(new Color(0.55f, 0.58f, 0.55f, 1f));
            }
            var border = new RectOffset(18, 18, 18, 18);
            sText = new GUIStyle(GUI.skin.label) { fontSize = F(30), wordWrap = true, richText = true, alignment = TextAnchor.MiddleCenter };
            sText.normal.textColor = Color.white;
            sSmall = new GUIStyle(sText) { fontSize = F(24) };
            sMid = new GUIStyle(sText) { fontSize = F(44), fontStyle = FontStyle.Bold };
            sBig = new GUIStyle(sText) { fontSize = F(76), fontStyle = FontStyle.Bold };
            sHuge = new GUIStyle(sText) { fontSize = F(140), fontStyle = FontStyle.Bold };
            sPanel = new GUIStyle { border = border };
            sPanel.normal.background = tPanel;
            sBtn = new GUIStyle(GUI.skin.button) { fontSize = F(34), fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleCenter, border = border, wordWrap = true };
            sBtn.normal.background = tBtn; sBtn.hover.background = tBtnHover; sBtn.active.background = tBtnSel; sBtn.focused.background = tBtn;
            sBtn.normal.textColor = sBtn.hover.textColor = sBtn.active.textColor = sBtn.focused.textColor = Color.white;
            sBtnSel = new GUIStyle(sBtn);
            sBtnSel.normal.background = sBtnSel.hover.background = sBtnSel.focused.background = tBtnSel;
            sBtnOff = new GUIStyle(sBtn);
            sBtnOff.normal.background = sBtnOff.hover.background = sBtnOff.active.background = sBtnOff.focused.background = tBtnOff;
            sBtnSmall = new GUIStyle(sBtn) { fontSize = F(26), wordWrap = false };
            sBtnSmallOff = new GUIStyle(sBtnOff) { fontSize = F(24), wordWrap = false };
        }

        void Label(Rect r, string s, GUIStyle st, Color? col = null)
        {
            var c = st.normal.textColor;
            // dark outline + drop shadow so white text reads on bright maps too
            string plain = StripColor(s);
            st.normal.textColor = new Color(0, 0, 0, 0.55f);
            float o = Mathf.Max(1f, 1.6f * ui);
            GUI.Label(new Rect(r.x - o, r.y, r.width, r.height), plain, st);
            GUI.Label(new Rect(r.x + o, r.y, r.width, r.height), plain, st);
            GUI.Label(new Rect(r.x, r.y - o, r.width, r.height), plain, st);
            GUI.Label(new Rect(r.x, r.y + o, r.width, r.height), plain, st);
            st.normal.textColor = new Color(0, 0, 0, 0.4f);
            GUI.Label(new Rect(r.x + 3 * ui, r.y + 4 * ui, r.width, r.height), plain, st);
            st.normal.textColor = col ?? Color.white;
            GUI.Label(r, s, st);
            st.normal.textColor = c;
        }

        static string StripColor(string s)
        {
            // only drop colour tags: <b> must stay, or the outline is drawn in a thinner font than the text and looks doubled
            if (s.IndexOf("<color", System.StringComparison.Ordinal) < 0) return s;
            return System.Text.RegularExpressions.Regex.Replace(s, "</?color[^>]*>", "");
        }

        bool Btn(Rect r, string s, GUIStyle st = null)
        {
            if (GUI.Button(r, s, st ?? sBtn)) { Sfx.I.Play("ui", 0.5f); return true; }
            return false;
        }

        Rect PauseRect() => R(VW - 120, 30, 96, 96);
        Rect ViewRect() => R(VW - 120, 138, 96, 64);
        static readonly string[] ViewNames = { "CHASE", "FAR", "TOP", "CLOSE" };

        /// <summary>In-game button that cycles the camera view.</summary>
        void DrawViewButton()
        {
            if (GUI.Button(ViewRect(), ViewNames[Save.CamView], new GUIStyle(sBtnSmall) { fontSize = F(18) })) { Sfx.I.Play("ui", 0.4f); Save.CamView = (Save.CamView + 1) % ViewNames.Length; }
        }

        void OnGUI()
        {
            BuildStyles();
            switch (state)
            {
                case State.Title: DrawTitle(); break;
                case State.Skins: DrawWardrobe(); break;
                case State.Awards: DrawAwards(); break;
                case State.Ranks: DrawRanks(); break;
                case State.Settings: DrawSettings(); break;
                case State.Ready: DrawHud(); DrawReady(); break;
                case State.Playing: DrawHud(); break;
                case State.Paused: DrawHud(); DrawPaused(); break;
                case State.Dying: DrawHud(); break;
                case State.Over: if (mode == Mode.Online) DrawOnlineOver(); else DrawOver(); break;
                case State.OnlineMenu: DrawOnlineMenu(); break;
                case State.Lobby: DrawLobby(); break;
                case State.SoloSetup: DrawSoloSetup(); break;
                case State.Event: DrawEventScreen(); break;
                case State.Shop: DrawShop(); break;
                case State.Replay: DrawReplay(); break;
                case State.Tourney: DrawTourney(); break;
            }
            DrawJoystickHud();
            DrawPopups();
            DrawToast();
            if (!string.IsNullOrEmpty(netNote) && Time.unscaledTime < netNoteUntil)
            {
                var ns = new GUIStyle(sText) { fontSize = F(28), fontStyle = FontStyle.Bold };
                float nh = Mathf.Max(70f * ui, ns.CalcHeight(new GUIContent(netNote), (VW - 100) * ui) + 16f * ui); // long notes wrap: grow the box
                Rect nr = new Rect(40 * ui, (VH - 250) * ui - (nh - 70f * ui), (VW - 80) * ui, nh);
                GUI.color = new Color(0, 0, 0, 0.45f); GUI.DrawTexture(nr, tWhite); GUI.color = Color.white;
                Label(nr, netNote, ns);
            }
        }

        void DrawTitle()
        {
            float cx = VW * 0.5f;
            DrawUpdateBar(Mathf.Max(24, VH * 0.09f - 96));
            Label(R(0, VH * 0.09f, VW, 110), "MEADOW", sBig, Skins.H("FFF59D"));
            Label(R(0, VH * 0.09f + 95, VW, 150), "SNAKE", sHuge, Color.white);
            Label(R(40, VH * 0.09f + 240, VW - 80, 50), GameInfo.Tagline, sSmall);

            string best = "Best  Classic <b>" + Save.Best(Mode.Classic) + "</b>  ·  Online <b>" + Save.Best(Mode.Online) + "</b>\nPoints <b>" + Stats.Get(Stats.Points).ToString("N0") + "</b>   ·   Awards <b>" + Ach.Count + "/" + Ach.All.Length + "</b>";
            Label(R(0, VH * 0.09f + 296, VW, 80), best, sSmall, Skins.H("FFFFFF"));
            DrawEventBanner(Mathf.Min(VH * 0.09f + 384, VH - 830));

            float bw = 480, bh = 100, y = VH - 740;
            if (Btn(R(cx - bw / 2, y, bw, bh), "PLAY", sBtnSel)) OpenSoloSetup();
            y += bh + 26;
            bool dd = Daily.DoneToday;
            var half = new GUIStyle(sBtn) { fontSize = F(26) };
            if (Btn(R(cx - bw / 2, y, bw / 2 - 6, bh), dd ? "DAILY  DONE" : "DAILY", dd ? new GUIStyle(sBtnOff) { fontSize = F(26) } : half)) StartGame(Mode.Classic, true);
            if (Btn(R(cx + 6, y, bw / 2 - 6, bh), "TOURNAMENT", half)) { state = State.Tourney; EnsureNet(); }
            int stk = Daily.Streak;
            Label(R(cx - bw / 2 - 60, y + bh + 2, bw + 120, 36), "Today: " + Daily.Text + (stk > 0 ? "  ·  streak " + stk : ""), sSmall);
            y += bh + 56;
            if (Btn(R(cx - bw / 2, y, bw, bh), "PLAY ONLINE", sBtnSel)) EnterOnline();
            Label(R(cx - bw / 2, y + bh + 2, bw, 36), "Up to 4 snakes · add bots", sSmall);
            y += bh + 66;
            float w4 = (680 - 32) / 5f, x0 = cx - 340;
            var tiny = new GUIStyle(sBtnSmall) { fontSize = F(18) };
            if (Btn(R(x0, y, w4, 86), "WARDROBE", tiny)) { state = State.Skins; }
            if (Btn(R(x0 + (w4 + 8), y, w4, 86), FreeSpinReady ? "SHOP •" : "SHOP", FreeSpinReady ? new GUIStyle(sBtnSel) { fontSize = F(18) } : tiny)) state = State.Shop;
            if (Btn(R(x0 + 2 * (w4 + 8), y, w4, 86), "AWARDS", tiny)) { state = State.Awards; awardsPage = 0; }
            if (Btn(R(x0 + 3 * (w4 + 8), y, w4, 86), "RANKS", tiny)) { state = State.Ranks; EnsureNet(); }
            if (Btn(R(x0 + 4 * (w4 + 8), y, w4, 86), "SETTINGS", tiny)) state = State.Settings;
            Label(R(0, y + 92, VW, 34), "Coins " + Save.Coins.ToString("N0"), new GUIStyle(sSmall) { fontSize = F(22) }, Skins.H("FFE082"));
        }

        void Panel(Rect r) => GUI.Box(r, GUIContent.none, sPanel);

        int wardTab, awardsPage;
        static readonly string[] WardTabs = { "SKINS", "HATS", "GLASSES", "TRAILS", "PETS" };

        void DrawWardrobe()
        {
            EnsureDot();
            float pw = Mathf.Min(680, VW - 30), px = (VW - pw) / 2;
            Label(R(0, 20, VW, 60), "WARDROBE", new GUIStyle(sBig) { fontSize = F(46) });
            Label(R(0, 78, VW, 32), "Coins <b>" + Save.Coins.ToString("N0") + "</b>  ·  points " + Stats.Get(Stats.Points).ToString("N0") + "  ·  best " + Save.BestAny, new GUIStyle(sSmall) { fontSize = F(20) }, Skins.H("FFF59D"));
            // the top part of the screen shows the snake on its stage; the list starts below it
            float tabsY = Mathf.Max(380f, VH * 0.42f);
            string tryMsg = TryingText();
            if (tryMsg != null)
            {
                Panel(R(px, tabsY - 58, pw, 48));
                Label(R(px, tabsY - 58, pw, 48), tryMsg, new GUIStyle(sSmall) { fontSize = F(21), fontStyle = FontStyle.Bold, wordWrap = false }, Skins.H("FFE082"));
            }
            else Label(R(px, tabsY - 50, pw, 40), "Drag to turn your snake", new GUIStyle(sSmall) { fontSize = F(19) }, new Color(1f, 1f, 1f, 0.8f));
            float tw = (pw - 32) / 5f;
            var tabSt = new GUIStyle(sBtnSmall) { fontSize = F(20) };
            var tabSel = new GUIStyle(sBtnSel) { fontSize = F(20) };
            for (int t = 0; t < WardTabs.Length; t++)
                if (Btn(R(px + t * (tw + 8), tabsY, tw, 64), WardTabs[t], wardTab == t ? tabSel : tabSt)) wardTab = t;

            int count = wardTab == 0 ? Skins.All.Length : Cosmetic.Of((CosKind)(wardTab - 1)).Count;
            float rowS = 84f, tileW = (pw - 12) / 2f, tileH = 76;
            float gy = tabsY + 76;
            // pages: as many rows as fit between the tabs and the BACK button
            int rowsFit = Mathf.Max(2, Mathf.FloorToInt((VH - 170f - gy) / rowS)), perPage = rowsFit * 2;
            int pages = Mathf.Max(1, Mathf.CeilToInt(count / (float)perPage));
            if (wardTab != lastWardTab) { wardPage = 0; lastWardTab = wardTab; }
            wardPage = Mathf.Clamp(wardPage, 0, pages - 1);
            int first = wardPage * perPage, last = Mathf.Min(count, first + perPage);
            var name = new GUIStyle(sText) { alignment = TextAnchor.MiddleLeft, fontSize = F(24), fontStyle = FontStyle.Bold, wordWrap = false, clipping = TextClipping.Clip };
            var sub = new GUIStyle(sSmall) { alignment = TextAnchor.MiddleLeft, fontSize = F(18), wordWrap = false, clipping = TextClipping.Clip };
            var sub2 = new GUIStyle(sub) { fontSize = F(16) };

            if (wardTab == 0)
            {
                for (int i = first; i < last; i++)
                {
                    var sk = Skins.All[i];
                    Rect r = R(px + ((i - first) % 2) * (tileW + 12), gy + ((i - first) / 2) * rowS, tileW, tileH);
                    bool on = Save.Skin == i, trying = trySkin == i;
                    if (GUI.Button(r, GUIContent.none, on || trying ? sBtnSel : sk.Unlocked ? sBtn : sBtnOff))
                    {
                        if (sk.Unlocked) { Sfx.I.Play("ui", 0.5f); trySkin = -1; Save.Skin = i; SpawnSnake(16, true); DressPreview(); }
                        else
                        {
                            trySkin = i; DressPreview(); // try it on first; tap again to buy
                            if (TryBuy("skin" + i, sk.Price, sk.name)) { sk.Buy(); trySkin = -1; Save.Skin = i; SpawnSnake(16, true); DressPreview(); }
                        }
                    }
                    for (int k = 0; k < 5; k++)
                    {
                        GUI.color = sk.Seg(k + 1, clock);
                        GUI.DrawTexture(new Rect(r.x + (12 + k * 14) * ui, r.y + 22 * ui, 15 * ui, 32 * ui), tWhite);
                    }
                    GUI.color = Color.white;
                    Label(new Rect(r.x + 90 * ui, r.y + 2 * ui, r.width - 98 * ui, 38 * ui), sk.name, name);
                    if (sk.Unlocked) Label(new Rect(r.x + 90 * ui, r.y + 38 * ui, r.width - 98 * ui, 32 * ui), on ? "Wearing" : "Tap to wear", sub);
                    else Label(new Rect(r.x + 90 * ui, r.y + 38 * ui, r.width - 98 * ui, 32 * ui), trying ? BuyText("skin" + i, sk.Price) : "Best " + sk.need + " · tap to try", sub2, trying ? Skins.H("FFE082") : Color.white);
                }
            }
            else
            {
                var kind = (CosKind)(wardTab - 1);
                var list = Cosmetic.Of(kind);
                int eq = Cosmetic.Equipped(kind);
                for (int i = first; i < last; i++)
                {
                    var c = list[i];
                    Rect r = R(px + ((i - first) % 2) * (tileW + 12), gy + ((i - first) / 2) * rowS, tileW, tileH);
                    bool on = eq == c.index, trying = tryIndex == c.index && tryKind == kind;
                    if (GUI.Button(r, GUIContent.none, on || trying ? sBtnSel : c.Unlocked ? sBtn : sBtnOff))
                    {
                        bool equip = c.Unlocked;
                        if (!c.Unlocked)
                        {
                            tryKind = kind; tryIndex = c.index; DressPreview(); // try it on first; tap again to buy
                            if (c.evt == null && TryBuy(kind + "" + c.index, c.Price, c.name)) { c.Buy(); equip = true; on = false; }
                            else if (c.evt != null) Note(c.name + ": " + c.Need + " - only during the event", 2.2f);
                        }
                        if (equip)
                        {
                            Sfx.I.Play("ui", 0.5f);
                            tryIndex = 0;
                            Cosmetic.Equip(kind, on ? 0 : c.index);
                            snake.Dress(Cosmetic.Equipped(CosKind.Hat), Cosmetic.Equipped(CosKind.Glasses), Cosmetic.Equipped(CosKind.Trail), Cosmetic.Equipped(CosKind.Pet));
                            DressPreview();
                        }
                    }
                    // item picture on the left
                    Rect ir = new Rect(r.x + 6 * ui, r.y + 4 * ui, 68 * ui, 68 * ui);
                    GUI.color = new Color(0, 0, 0, 0.18f); GUI.DrawTexture(ir, tDot); GUI.color = Color.white;
                    GUI.color = c.Unlocked ? Color.white : new Color(0.55f, 0.55f, 0.55f, 0.8f);
                    if (kind == CosKind.Trail) DrawTrailIcon(ir, c.index);
                    else { var tex = Icon(c); if (tex != null) GUI.DrawTexture(ir, tex, ScaleMode.ScaleToFit, true); }
                    GUI.color = Color.white;
                    Label(new Rect(r.x + 82 * ui, r.y + 2 * ui, r.width - 90 * ui, 38 * ui), c.name, name);
                    if (c.Unlocked) Label(new Rect(r.x + 82 * ui, r.y + 38 * ui, r.width - 90 * ui, 32 * ui), on ? (kind == CosKind.Pet ? "With you · tap: off" : "Wearing · tap: off") : (kind == CosKind.Pet ? "Tap to bring along" : "Tap to wear"), sub);
                    else Label(new Rect(r.x + 82 * ui, r.y + 38 * ui, r.width - 90 * ui, 32 * ui), trying ? (c.evt != null ? "Event only" : BuyText(kind + "" + c.index, c.Price)) : c.Need + " · tap to try", sub2, trying ? Skins.H("FFE082") : Color.white);
                }
            }
            if (pages > 1)
            {
                if (wardPage > 0 && Btn(R(px, VH - 140, 130, 96), "<", sBtnSmall)) wardPage--;
                if (wardPage < pages - 1 && Btn(R(px + pw - 130, VH - 140, 130, 96), ">", sBtnSmall)) wardPage++;
                Label(R(0, VH - 175, VW, 32), (wardPage + 1) + " / " + pages, new GUIStyle(sSmall) { fontSize = F(20) });
            }
            if (Btn(R(VW / 2 - 160, VH - 140, 320, 96), "BACK")) state = State.Title;
        }

        int wardPage, lastWardTab = -1;
        string buyKey; float buyUntil;
        string BuyText(string key, int price) => buyKey == key && Time.unscaledTime < buyUntil ? "Tap again: buy " + price : "or buy: " + price + " coins";

        /// <summary>First tap asks, second tap (within 3 s) buys if there are enough coins.</summary>
        bool TryBuy(string key, int price, string name)
        {
            if (Save.Coins < price) { Note("Need " + (price - Save.Coins) + " more coins for " + name, 2.5f); Sfx.I.Play("tick", 0.4f, 0.7f); return false; }
            if (buyKey != key || Time.unscaledTime > buyUntil) { buyKey = key; buyUntil = Time.unscaledTime + 3f; Sfx.I.Play("ui", 0.5f); return false; }
            Save.Coins = Save.Coins - price;
            buyKey = null;
            Sfx.I.Play("best", 0.6f);
            Note("Bought " + name + "!", 2f);
            return true;
        }

        void DrawAwards()
        {
            const int per = 7;
            int pages = (Ach.All.Length + per - 1) / per;
            awardsPage = Mathf.Clamp(awardsPage, 0, pages - 1);
            float pw = Mathf.Min(680, VW - 30), px = (VW - pw) / 2, top = 150, rowH = 118;
            Label(R(0, 24, VW, 80), "AWARDS", sBig);
            Label(R(0, 104, VW, 36), Ach.Count + " of " + Ach.All.Length + " earned", sSmall, Skins.H("FFF59D"));
            Panel(R(px, top, pw, per * rowH + 20));
            var name = new GUIStyle(sText) { alignment = TextAnchor.MiddleLeft, fontSize = F(28), fontStyle = FontStyle.Bold, wordWrap = false, clipping = TextClipping.Clip };
            var sub = new GUIStyle(sSmall) { alignment = TextAnchor.MiddleLeft, fontSize = F(20), wordWrap = false, clipping = TextClipping.Clip };
            var right = new GUIStyle(sub) { alignment = TextAnchor.MiddleRight, fontStyle = FontStyle.Bold };
            for (int k = 0; k < per; k++)
            {
                int i = awardsPage * per + k;
                if (i >= Ach.All.Length) break;
                var a = Ach.All[i];
                bool has = Ach.Has(a.id);
                float y = top + 10 + k * rowH;
                GUI.color = has ? Skins.H("FFC107") : new Color(0.75f, 0.75f, 0.72f);
                GUI.DrawTexture(R(px + 22, y + 26, 54, 54), tBtnSel);
                GUI.color = Color.white;
                name.normal.textColor = has ? Skins.H("2E5D24") : Skins.H("7C8676");
                sub.normal.textColor = Skins.H("6A7A63");
                right.normal.textColor = has ? Skins.H("EF6C00") : Skins.H("8A9585");
                GUI.Label(R(px + 96, y + 6, pw - 260, 44), a.name, name);
                GUI.Label(R(px + 96, y + 46, pw - 120, 32), a.desc, sub);
                string reward = "";
                foreach (var c in Cosmetic.All) if (c.ach == a.id) reward = "Reward: " + c.name;
                if (reward != "") GUI.Label(R(px + 96, y + 78, pw - 120, 30), reward, sub);
                GUI.Label(R(px + pw - 200, y + 6, 180, 44), has ? "EARNED" : a.Progress, right);
                if (!has && a.Frac >= 0f)
                {
                    // progress bar under the counter
                    GUI.color = new Color(0, 0, 0, 0.15f); GUI.DrawTexture(R(px + pw - 200, y + 52, 180, 12), tWhite);
                    GUI.color = Skins.H("FFB300"); GUI.DrawTexture(R(px + pw - 200, y + 52, 180 * Mathf.Max(0.03f, a.Frac), 12), tWhite);
                    GUI.color = Color.white;
                }
            }
            float by = top + per * rowH + 40;
            if (awardsPage > 0 && Btn(R(px, by, 150, 84), "<", sBtnSmall)) awardsPage--;
            Label(R(0, by, VW, 84), (awardsPage + 1) + " / " + pages, sText);
            if (awardsPage < pages - 1 && Btn(R(px + pw - 150, by, 150, 84), ">", sBtnSmall)) awardsPage++;
            if (Btn(R(VW / 2 - 160, VH - 140, 320, 96), "BACK")) state = State.Title;
        }

        string toast; float toastT;
        void DrawToast()
        {
            if (toastT <= 0f && Ach.Toasts.Count > 0)
            {
                toast = Ach.Toasts.Dequeue();
                toastT = 3.4f;
                Sfx.I.Play("best", 0.6f);
            }
            if (toastT <= 0f) return;
            if (Event.current.type == EventType.Repaint) toastT -= Time.unscaledDeltaTime;
            float a = Mathf.Clamp01(toastT * 3f) * Mathf.Clamp01((3.4f - toastT) * 4f);
            float pw = Mathf.Min(620, VW - 40);
            Rect r = R((VW - pw) / 2, VH * 0.58f, pw, 130);
            GUI.color = new Color(1, 1, 1, a);
            GUI.Box(r, GUIContent.none, sBtnSel);
            var st = new GUIStyle(sText) { fontSize = F(27), richText = true };
            Label(new Rect(r.x, r.y + 6 * ui, r.width, 40 * ui), toast.Contains(" points</b>") ? "NEW ITEM" : toast.StartsWith("<b>Daily") ? "DAILY CHALLENGE" : toast.EndsWith("tournament reward") ? "TOURNAMENT" : toast.EndsWith(" reward") ? "EVENT REWARD" : toast.EndsWith("lucky wheel") ? "LUCKY WHEEL" : "AWARD EARNED", new GUIStyle(sSmall) { fontSize = F(20), fontStyle = FontStyle.Bold }, Skins.H("FFF3E0"));
            Label(new Rect(r.x + 10 * ui, r.y + 38 * ui, r.width - 20 * ui, 86 * ui), toast, st);
            GUI.color = Color.white;
        }

        void DrawSettings()
        {
            Label(R(0, 60, VW, 90), "SETTINGS", sBig);
            float bw = 520, cx = VW / 2, y = 180, bh = 86, gap = 100;
            if (Btn(R(cx - bw / 2, y, bw, bh), "Sound: " + (Save.Sound ? "ON" : "OFF"), Save.Sound ? sBtn : sBtnOff)) { Save.Sound = !Save.Sound; Sfx.I.ApplySettings(); }
            y += gap;
            if (Btn(R(cx - bw / 2, y, bw, bh), "Music: " + (Save.Music ? "ON" : "OFF"), Save.Music ? sBtn : sBtnOff)) { Save.Music = !Save.Music; Sfx.I.ApplySettings(); }
            y += gap;
            if (Btn(R(cx - bw / 2, y, bw, bh), "Vibration: " + (Save.Vibrate ? "ON" : "OFF"), Save.Vibrate ? sBtn : sBtnOff)) { Save.Vibrate = !Save.Vibrate; Haptics.Buzz(); }
            y += gap;
            if (Btn(R(cx - bw / 2, y, bw, bh), "Controls: " + (Save.Joystick ? "JOYSTICK" : "SWIPE"))) Save.Joystick = !Save.Joystick;
            y += gap;
            if (Btn(R(cx - bw / 2, y, bw, bh), "Camera: " + ViewNames[Save.CamView])) Save.CamView = (Save.CamView + 1) % ViewNames.Length;
            y += gap;
            if (Btn(R(cx - bw / 2, y, bw, bh), "Shadows: " + (Save.Shadows ? "ON" : "OFF"), Save.Shadows ? sBtn : sBtnOff)) { Save.Shadows = !Save.Shadows; ApplyShadows(); }
            y += gap;
            if (Btn(R(cx - bw / 2, y, bw, bh), "Day & night: " + (Save.DayNight ? "ON" : "OFF"), Save.DayNight ? sBtn : sBtnOff)) { Save.DayNight = !Save.DayNight; ApplyDayNight(dayPhase); }
            y += gap;
            Label(R(40, y, VW - 80, 110),
                (Save.Joystick ? "Joystick: drag anywhere, the snake goes that way" : "Swipe: drag left/right to steer · quick swipe = 90° turn") + "\nGames played " + Save.Games + "  ·  Apples eaten " + Save.TotalApples, sSmall);
            if (Btn(R(VW / 2 - 160, VH - 170, 320, 100), "BACK")) state = State.Title;
        }

        void DrawHud()
        {
            DrawPowers();
            DrawEventHud();
            DrawViewButton();
            if (mode == Mode.Online) { DrawOnlineHud(); return; }
            Label(R(0, 34, VW, 100), score.ToString(), sBig);
            Label(R(0, 122, VW, 40), "BEST " + Mathf.Max(Save.Best(mode), score), sSmall, Skins.H("FFF59D"));
            if (dailyRun && snake != null)
            {
                string dl = Daily.DoneToday ? "DAILY DONE!" : "DAILY  " + Daily.ProgressText(Daily.Progress(score, apples, snake.Length, Run.butterflies, Run.classicTime));
                Label(R(VW - 330, 140, 310, 40), dl, new GUIStyle(sSmall) { alignment = TextAnchor.MiddleRight, fontStyle = FontStyle.Bold }, Skins.H("FFD54F"));
            }

            var left = new GUIStyle(sSmall) { alignment = TextAnchor.MiddleLeft, fontSize = F(28), fontStyle = FontStyle.Bold };
            Label(R(28, 42, 260, 40), "Apples " + apples, left);
            Label(R(28, 82, 260, 40), "Length " + snake.Length, left);

            if (combo > 1 && state == State.Playing)
            {
                float s = 1f + comboPulse * 0.35f;
                var cs = new GUIStyle(sMid) { fontSize = F(44 * s) };
                float left3 = Mathf.Clamp01(1f - (clock - lastEat) / 3f);
                Label(R(0, 168, VW, 70), "COMBO x" + combo, cs, Color.Lerp(Skins.H("FFFFFF"), Skins.H("FFB74D"), combo / 5f));
                GUI.color = new Color(1, 1, 1, 0.7f);
                GUI.DrawTexture(R(VW / 2 - 110, 240, 220 * left3, 8), tWhite);
                GUI.color = Color.white;
            }

            if (state == State.Playing || state == State.Ready)
            {
                if (GUI.Button(PauseRect(), "II", sBtn)) { Sfx.I.Play("ui", 0.5f); state = State.Paused; }


                if (Save.Games < 3 && playTime < 7f && state == State.Playing && !shotsMode)
                {
                    float a = Mathf.Clamp01(7f - playTime);
                    GUI.color = new Color(1, 1, 1, a);
                    Label(R(30, VH - 420, VW - 60, 180), Save.Joystick ? "Drag anywhere: the snake goes that way\nEat apples, catch butterflies!" : "Drag left / right to steer\nQuick swipe = sharp turn\nEat apples, catch butterflies!", sText);
                    GUI.color = Color.white;
                }
            }
        }

        void DrawReady()
        {
            int n = Mathf.CeilToInt(readyT / 0.6f);
            if (world.map != null) Label(R(0, VH * 0.26f, VW, 60), world.map.name, new GUIStyle(sMid) { fontSize = F(46) }, Skins.H("FFF59D"));
            if (n <= 0) return;
            float frac = (readyT / 0.6f) - (n - 1);
            var st = new GUIStyle(sHuge) { fontSize = F(140 + 80 * frac) };
            Label(R(0, VH * 0.32f, VW, 220), n.ToString(), st);
        }

        void DrawPaused()
        {
            GUI.DrawTexture(new Rect(0, 0, Screen.width, Screen.height), tDim);
            Label(R(0, VH * 0.25f, VW, 110), "PAUSED", sBig);
            float bw = 440, cx = VW / 2, y = VH * 0.25f + 180;
            if (Btn(R(cx - bw / 2, y, bw, 104), "RESUME")) state = State.Playing;
            if (Btn(R(cx - bw / 2, y + 130, bw, 104), "RESTART")) StartGame(mode, dailyRun, tourneyRun);
            if (Btn(R(cx - bw / 2, y + 260, bw, 104), "MENU")) StartAttract();
        }

        void DrawOver()
        {
            float pw = Mathf.Min(600, VW - 60), px = (VW - pw) / 2, top = VH * 0.16f;
            Label(R(0, top - 110, VW, 100), newBest ? "NEW BEST!" : "OUCH!", sBig, newBest ? Skins.H("FFE082") : Color.white);
            Panel(R(px, top, pw, 470));
            var dark = new GUIStyle(sText) { fontSize = F(30) };
            var darkBig = new GUIStyle(sHuge) { fontSize = F(120) };
            dark.normal.textColor = Skins.H("5D6B57");
            darkBig.normal.textColor = Skins.H("2E7D32");
            GUI.Label(R(px, top + 26, pw, 40), mode == Mode.Classic ? "CLASSIC SCORE" : "ZEN SCORE", dark);
            GUI.Label(R(px, top + 60, pw, 150), score.ToString(), darkBig);
            GUI.Label(R(px, top + 220, pw, 40), "Best " + Save.Best(mode), dark);
            GUI.Label(R(px, top + 280, pw, 40), "Apples " + apples + "   ·   Length " + snake.Length, dark);
            if (unlockMsg != null)
            {
                var u = new GUIStyle(dark) { fontStyle = FontStyle.Bold };
                u.normal.textColor = Skins.H("EF6C00");
                GUI.Label(R(px + 20, top + 350, pw - 40, 90), unlockMsg, u);
            }
            else DrawNextAward(px, top + 345, pw);
            float bw = 440, cx = VW / 2, y = top + 520;
            if (Btn(R(cx - bw / 2, y, bw, 110), "PLAY AGAIN")) StartGame(mode, dailyRun, tourneyRun);
            if (Btn(R(cx - bw / 2, y + 136, bw, 100), "MENU")) StartAttract();
            if (HasReplay && Btn(R(cx - bw / 2, y + 256, bw, 100), "WATCH REPLAY", sBtnSel)) OpenReplay();
        }

        /// <summary>The award you're closest to: a line and a bar, shown after a game.</summary>
        void DrawNextAward(float px, float y, float pw, bool withPanel = false)
        {
            string best = null; float bestF = -1f; int cur = 0, goal = 0; bool thisGame = false;
            foreach (var a in Ach.All)
            {
                if (Ach.Has(a.id)) continue;
                float f; int c, g; bool run = false;
                switch (a.id)
                {
                    case "len50": c = Run.maxLen; g = 50; run = true; break;
                    case "len100": c = Run.maxLen; g = 100; run = true; break;
                    case "len200": c = Run.maxLen; g = 200; run = true; break;
                    case "s100": c = Run.score; g = 100; run = true; break;
                    case "s500": c = Run.score; g = 500; run = true; break;
                    case "s1000": c = Run.score; g = 1000; run = true; break;
                    case "dash50": c = Run.apples; g = 40; run = true; break;
                    case "combo5": c = Run.maxCombo; g = 5; run = true; break;
                    case "marathon": c = Mathf.FloorToInt(Run.classicTime); g = 180; run = true; break;
                    default:
                        if (a.Frac < 0f) continue;
                        g = a.goal; c = Mathf.RoundToInt(a.Frac * g); break;
                }
                f = Mathf.Clamp01(c / (float)g);
                if (f >= 1f || f <= bestF) continue;
                bestF = f; best = a.name + " · " + a.desc; cur = c; goal = g; thisGame = run;
            }
            if (best == null) return;
            if (withPanel) Panel(R(px, y - 6, pw, 104));
            var st = new GUIStyle(sText) { fontSize = F(22), fontStyle = FontStyle.Bold, wordWrap = false, clipping = TextClipping.Clip };
            st.normal.textColor = Skins.H("5D6B57");
            GUI.Label(R(px + 20, y, pw - 40, 34), "Next award: " + best, st);
            GUI.color = new Color(0, 0, 0, 0.12f); GUI.DrawTexture(R(px + 40, y + 42, pw - 80, 16), tWhite);
            GUI.color = Skins.H("FFB300"); GUI.DrawTexture(R(px + 40, y + 42, (pw - 80) * Mathf.Max(0.02f, bestF), 16), tWhite);
            GUI.color = Color.white;
            var small = new GUIStyle(st) { fontSize = F(19), fontStyle = FontStyle.Normal };
            GUI.Label(R(px + 20, y + 62, pw - 40, 30), cur + " / " + goal + (thisGame ? " in this game" : ""), small);
        }

        void DrawPopups()
        {
            foreach (var p in popups)
            {
                Vector3 sp = cam.WorldToScreenPoint(p.p + Vector3.up * (0.9f + p.t * 1.6f));
                if (sp.z <= 0) continue;
                float a = Mathf.Clamp01(1.6f - p.t * 1.5f);
                var st = new GUIStyle(sMid) { fontSize = F(40 * p.size * (1f + Mathf.Max(0, 0.25f - p.t) * 1.5f)) };
                var c = p.c; c.a = a;
                GUI.color = new Color(1, 1, 1, a);
                Label(new Rect(sp.x - 300 * ui, Screen.height - sp.y - 40 * ui, 600 * ui, 80 * ui), p.s, st, c);
                GUI.color = Color.white;
            }
        }
    }
}
