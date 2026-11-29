using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;
using UnityEngine;

namespace Snake3D
{
    [Serializable] public class NetMember { public string p, n; public int sk, s, ht, gl, tr; public bool b; public float x, z, h; }
    [Serializable] public class NetFood { public int i, t; public float x, z; public string c; }
    [Serializable] public class NetMsg { public string k, f, p, by, n; public int i, sk, seed, v, ht, gl, tr, map; public float d; public NetMember[] m; public NetFood[] fa; public int[] fd; }
    [Serializable] public class LobbyInfo { public string room, name, host, st; public int n, max, v; }

    /// <summary>
    /// Online PvP on the Games Hub board games server (MQTT, topics bg/meadowsnake/...).
    /// The room's host owns the food, the bots and the clock; every phone moves its own snake and
    /// reports its own crashes. Up to 4 snakes; crashed snakes respawn after 3 seconds.
    /// </summary>
    public partial class GameManager
    {
        const string NetHost = "boardgamesagk.duckdns.org";
        const int NetPort = 1884, Proto = 1, MaxPlayers = 4;
        const string Base = "bg/meadowsnake/";
        const float MatchTime = 180f, RespawnDelay = 3f, SendRate = 1f / 12f;

        class Member
        {
            public string p, n;
            public int sk, score, ht, gl, tr;
            public bool bot;
            public float seen, respawnAt = -1f;
            public Snake snake;
            public bool Local(GameManager g) => p == g.myPid || (bot && g.isHost);
        }

        class Room { public LobbyInfo info; public float seen; }

        Mqtt mq;
        string myPid, roomId, roomName, hostPid, pendingJoin;
        bool isHost, inRoom, matchOn, onlineMenuOpen;
        readonly Dictionary<string, Member> members = new Dictionary<string, Member>();
        readonly List<string> order = new List<string>();
        readonly Dictionary<string, Room> rooms = new Dictionary<string, Room>();
        readonly List<Snake> allSnakes = new List<Snake>();
        readonly List<Snake> popping = new List<Snake>();
        float sendT, matchLeft, lastHostMsg, joinAt, beatT;
        int seq, botCount;
        string netNote; float netNoteUntil;
        List<Member> ranking;

        static readonly string[] BotNames = { "Slinky", "Noodle", "Viper", "Mamba", "Hissy", "Ziggy", "Kaa", "Sid", "Fang", "Pip", "Monty", "Lulu", "Sly", "Nagini", "Jade", "Basil", "Ivy", "Rex" };
        static readonly CultureInfo IC = CultureInfo.InvariantCulture;

        string RoomTopic(string r) => Base + "r/" + r + "/";
        void Note(string s, float secs = 3.5f) { netNote = s; netNoteUntil = Time.unscaledTime + secs; }

        // ---------------- connection / menu ----------------
        void EnterOnline()
        {
            state = State.OnlineMenu;
            if (string.IsNullOrEmpty(myPid))
            {
                const string a = "abcdefghjkmnpqrstuvwxyz23456789";
                var sb = new StringBuilder();
                for (int i = 0; i < 7; i++) sb.Append(a[UnityEngine.Random.Range(0, a.Length)]);
                myPid = sb.ToString();
            }
            if (mq == null || mq.state == Mqtt.St.Failed || mq.state == Mqtt.St.Idle) Connect();
        }

        void Connect()
        {
            mq?.Close();
            mq = new Mqtt();
            rooms.Clear();
            subscribed = false;
            mq.Connect(NetHost, NetPort, "msnake-" + myPid, Base + "lobbies/" + myPid);
        }

        bool subscribed;

        void NetPump()
        {
            if (mq == null) return;
            if (mq.Connected && !subscribed)
            {
                subscribed = true;
                mq.Subscribe(Base + "lobbies/+");
                if (inRoom) mq.Subscribe(RoomTopic(roomId) + "#");
                if (!string.IsNullOrEmpty(pendingJoin)) { string r = pendingJoin; pendingJoin = null; JoinRoom(r); }
            }
            if (mq.state == Mqtt.St.Failed && inRoom)
            {
                LeaveRoom(false);
                Note("Connection lost");
                StartAttractKeepNet(State.OnlineMenu);
            }
            mq.Tick();
            int guard = 0;
            while (guard++ < 400 && mq.TryGet(out string topic, out string text))
            {
                try { Route(topic, text); } catch (Exception e) { Debug.LogWarning("[MeadowSnake] net: " + e.Message); }
            }
        }

        void Route(string topic, string text)
        {
            if (topic.StartsWith(Base + "lobbies/"))
            {
                string id = topic.Substring((Base + "lobbies/").Length);
                if (string.IsNullOrEmpty(text)) { rooms.Remove(id); return; }
                var info = JsonUtility.FromJson<LobbyInfo>(text);
                if (info == null || info.v != Proto || id == myPid) return;
                rooms[id] = new Room { info = info, seen = Time.unscaledTime };
                return;
            }
            if (!inRoom || !topic.StartsWith(RoomTopic(roomId))) return;
            string rest = topic.Substring(RoomTopic(roomId).Length);
            if (rest == "s") OnState(text);
            else if (rest == "e") OnEvent(JsonUtility.FromJson<NetMsg>(text));
        }

        void Send(NetMsg m)
        {
            m.f = myPid;
            mq?.Publish(RoomTopic(roomId) + "e", JsonUtility.ToJson(m));
        }

        void Announce()
        {
            if (!isHost || mq == null) return;
            string st = matchOn ? "playing" : "open";
            string json = "{\"room\":\"" + roomId + "\",\"name\":\"" + Esc(roomName) + "\",\"host\":\"" + Esc(Save.PlayerName) + "\",\"n\":" + members.Count + ",\"max\":" + MaxPlayers + ",\"st\":\"" + st + "\",\"v\":" + Proto + "}";
            mq.Publish(Base + "lobbies/" + roomId, json, true);
        }

        static string Esc(string s) => (s ?? "").Replace("\\", "").Replace("\"", "'");

        // ---------------- rooms ----------------
        void CreateRoom()
        {
            if (mq == null || !mq.Connected) return;
            isHost = true; inRoom = true; matchOn = false;
            roomId = myPid; hostPid = myPid;
            roomName = Save.PlayerName + "'s meadow";
            members.Clear(); order.Clear();
            var me = AddMember(myPid, Save.PlayerName, Mathf.Clamp(Save.Skin, 0, Skins.All.Length - 1), false);
            me.ht = Cosmetic.Equipped(CosKind.Hat); me.gl = Cosmetic.Equipped(CosKind.Glasses); me.tr = Cosmetic.Equipped(CosKind.Trail);
            mq.Subscribe(RoomTopic(roomId) + "#");
            Announce();
            state = State.Lobby;
        }

        void JoinRoom(string id)
        {
            if (mq == null || !mq.Connected) { pendingJoin = id; EnterOnline(); return; }
            if (id == myPid) return;
            isHost = false; inRoom = true; matchOn = false;
            roomId = id; hostPid = id;
            roomName = rooms.TryGetValue(id, out var r) ? r.info.name : "Meadow";
            members.Clear(); order.Clear();
            mq.Subscribe(RoomTopic(roomId) + "#");
            joinAt = Time.unscaledTime; lastHostMsg = Time.unscaledTime;
            SendJoin();
            state = State.Lobby;
        }

        void SendJoin() => Send(new NetMsg { k = "join", p = myPid, n = Save.PlayerName, sk = Skins.Current.Unlocked ? Mathf.Clamp(Save.Skin, 0, Skins.All.Length - 1) : 0,
            ht = Cosmetic.Equipped(CosKind.Hat), gl = Cosmetic.Equipped(CosKind.Glasses), tr = Cosmetic.Equipped(CosKind.Trail) });

        void QuickPlay()
        {
            foreach (var kv in rooms)
                if (kv.Value.info.st == "open" && kv.Value.info.n < kv.Value.info.max) { JoinRoom(kv.Key); return; }
            CreateRoom();
        }

        void LeaveRoom(bool tell = true)
        {
            if (!inRoom) return;
            if (tell && mq != null && mq.Connected)
            {
                if (isHost) { Send(new NetMsg { k = "close" }); mq.Publish(Base + "lobbies/" + roomId, "", true); }
                else Send(new NetMsg { k = "leave", p = myPid });
                mq.Unsubscribe(RoomTopic(roomId) + "#");
            }
            ClearMatchObjects();
            inRoom = false; isHost = false; matchOn = false; onlineMenuOpen = false;
            members.Clear(); order.Clear();
        }

        Member AddMember(string p, string n, int sk, bool bot)
        {
            if (!members.TryGetValue(p, out var m))
            {
                m = new Member { p = p };
                members[p] = m; order.Add(p);
            }
            m.n = string.IsNullOrEmpty(n) ? "Player" : n.Length > 16 ? n.Substring(0, 16) : n;
            m.sk = Mathf.Clamp(sk, 0, Skins.All.Length - 1);
            m.bot = bot;
            m.seen = Time.unscaledTime;
            return m;
        }

        void RemoveMember(string p)
        {
            if (!members.TryGetValue(p, out var m)) return;
            if (m.snake != null) { allSnakes.Remove(m.snake); popping.Remove(m.snake); Destroy(m.snake.gameObject); }
            members.Remove(p); order.Remove(p);
        }

        void AddBot()
        {
            if (!isHost || members.Count >= MaxPlayers) return;
            botCount++;
            string name = BotNames[UnityEngine.Random.Range(0, BotNames.Length)];
            foreach (var m in members.Values) if (m.n == name) name += " " + botCount;
            var b = AddMember("bot" + botCount + myPid.Substring(0, 3), name, UnityEngine.Random.Range(0, Skins.All.Length), true);
            if (UnityEngine.Random.value < 0.6f) b.ht = UnityEngine.Random.Range(1, Cosmetic.Of(CosKind.Hat).Count + 1);
            if (UnityEngine.Random.value < 0.4f) b.gl = UnityEngine.Random.Range(1, Cosmetic.Of(CosKind.Glasses).Count + 1);
            if (UnityEngine.Random.value < 0.3f) b.tr = UnityEngine.Random.Range(1, Cosmetic.Of(CosKind.Trail).Count + 1);
            SendRoster(); Announce();
        }

        NetMember[] RosterArray()
        {
            var arr = new NetMember[order.Count];
            for (int i = 0; i < order.Count; i++)
            {
                var m = members[order[i]];
                arr[i] = new NetMember { p = m.p, n = m.n, sk = m.sk, b = m.bot, s = m.score, ht = m.ht, gl = m.gl, tr = m.tr };
            }
            return arr;
        }

        void SendRoster() => Send(new NetMsg { k = "roster", n = roomName, m = RosterArray(), v = matchOn ? 1 : 0 });

        // ---------------- events ----------------
        void OnEvent(NetMsg m)
        {
            if (m == null || m.f == myPid) return;
            if (m.f == hostPid) lastHostMsg = Time.unscaledTime;

            if (isHost)
            {
                switch (m.k)
                {
                    case "join":
                        if (members.ContainsKey(m.p)) { members[m.p].seen = Time.unscaledTime; return; }
                        if (matchOn || members.Count >= MaxPlayers) { Send(new NetMsg { k = "deny", p = m.p, n = matchOn ? "That game already started" : "That room is full" }); return; }
                        var nm0 = AddMember(m.p, m.n, m.sk, false);
                        nm0.ht = m.ht; nm0.gl = m.gl; nm0.tr = m.tr;
                        SendRoster(); Announce();
                        Sfx.I.Play("ui", 0.5f);
                        return;
                    case "leave":
                        if (members.ContainsKey(m.p)) { Note(members[m.p].n + " left"); RemoveMember(m.p); SendRoster(); Announce(); }
                        return;
                    case "eat":
                        HostTakeFood(m.i);
                        return;
                }
            }

            switch (m.k)
            {
                case "roster":
                    if (m.f != hostPid) return;
                    roomName = m.n;
                    var keep = new HashSet<string>();
                    foreach (var nm in m.m) { keep.Add(nm.p); var mm = AddMember(nm.p, nm.n, nm.sk, nm.b); mm.ht = nm.ht; mm.gl = nm.gl; mm.tr = nm.tr; }
                    foreach (var p in new List<string>(order)) if (!keep.Contains(p)) RemoveMember(p);
                    order.Clear();
                    foreach (var nm in m.m) order.Add(nm.p);
                    if (!keep.Contains(myPid) && !matchOn) SendJoin();
                    return;
                case "deny":
                    if (m.p != myPid) return;
                    LeaveRoom(false);
                    Note(m.n);
                    state = State.OnlineMenu;
                    return;
                case "close":
                    if (m.f != hostPid) return;
                    LeaveRoom(false);
                    Note("The host closed the room");
                    StartAttractKeepNet(State.OnlineMenu);
                    return;
                case "start":
                    if (m.f != hostPid) return;
                    BeginMatch(m);
                    return;
                case "f":
                    ApplyFood(m);
                    return;
                case "die":
                    OnDeath(m.p, m.by);
                    return;
                case "end":
                    if (m.f != hostPid) return;
                    EndMatch(m.m);
                    return;
            }
        }

        // state line: pid|seq|x|z|h|speed|len|alive|score|skin|boost
        void OnState(string line)
        {
            var a = line.Split('|');
            if (a.Length < 11) return;
            string pid = a[0];
            if (!members.TryGetValue(pid, out var m) || m.Local(this)) return;
            if (pid == hostPid || (m.bot && !isHost)) lastHostMsg = Time.unscaledTime;
            m.seen = Time.unscaledTime;
            if (!matchOn) return;
            float x = F(a[2]), z = F(a[3]), h = F(a[4]), sp = F(a[5]);
            int len = I(a[6]); bool alive = a[7] == "1";
            m.score = I(a[8]);
            var pos = new Vector3(x, 0, z);
            if (alive)
            {
                if (m.snake == null || (!m.snake.alive && !popping.Contains(m.snake)))
                {
                    if (m.snake != null) { allSnakes.Remove(m.snake); Destroy(m.snake.gameObject); }
                    m.snake = MakeSnake(m, pos, h, Mathf.Max(4, len), remote: true);
                }
                if (m.snake.alive) m.snake.NetState(pos, h, sp, len, a[10] == "1");
            }
            else if (m.snake != null && m.snake.alive) KillSnake(m.snake);
        }

        static float F(string s) => float.Parse(s, IC);
        static int I(string s) => int.Parse(s, IC);

        // ---------------- match ----------------
        void HostStart()
        {
            if (!isHost || members.Count < 2) { Note("Add a bot or wait for a player"); return; }
            int seed = UnityEngine.Random.Range(1, 1 << 20);
            int mapIdx = Maps.Random();
            LoadMap(seed, mapIdx);
            var arr = RosterArray();
            for (int i = 0; i < arr.Length; i++)
            {
                float ang = i * Mathf.PI * 2f / arr.Length + 0.4f;
                Vector2 sp = SafeSpawn(ang, out float hd);
                arr[i].x = sp.x; arr[i].z = sp.y; arr[i].h = hd;
                arr[i].s = 0;
            }
            var foods = new List<NetFood>();
            for (int i = 0; i < 3 + arr.Length; i++)
            {
                Vector2 p = world.FreeSpot(null);
                var f = world.SpawnFoodAt(FoodKind.Apple, world.NewFoodId(), p, clock, Color.white);
                foods.Add(new NetFood { i = f.id, t = 0, x = p.x, z = p.y });
            }
            var msg = new NetMsg { k = "start", seed = seed, map = mapIdx, d = MatchTime, m = arr, fa = foods.ToArray() };
            Send(msg);
            BeginMatch(msg, true);
        }

        /// <summary>A start point near the given angle with a clear run ahead (drives around the centre).</summary>
        Vector2 SafeSpawn(float ang, out float heading)
        {
            for (int t = 0; t < 40; t++)
            {
                float a = ang + (t / 2) * 0.16f * (t % 2 == 0 ? 1 : -1);
                float rr = t < 20 ? 12f : 9.5f;
                Vector2 p = new Vector2(Mathf.Sin(a), Mathf.Cos(a)) * rr;
                float h = a + Mathf.PI * 0.5f;
                bool ok = world.HitObstacle(p, 2f) < 0;
                for (float d = 1f; ok && d <= 6f; d += 1f)
                {
                    Vector2 q = p + new Vector2(Mathf.Sin(h), Mathf.Cos(h)) * d;
                    if (world.HitObstacle(q, 1.2f) >= 0 || q.magnitude > World.R - 3f) ok = false;
                }
                if (ok) { heading = h; return p; }
            }
            heading = ang + Mathf.PI * 0.5f;
            return new Vector2(Mathf.Sin(ang), Mathf.Cos(ang)) * 5f;
        }

        void BeginMatch(NetMsg m, bool hostSide = false)
        {
            ClearMatchObjects();
            // the title-screen snake is not part of the match: remove it (it showed up as a frozen green "ghost")
            if (snake != null) { Destroy(snake.gameObject); snake = null; }
            Run.Reset(true);
            if (!hostSide)
            {
                LoadMap(m.seed, m.map);
                ApplyFood(m);
            }
            mode = Mode.Online;
            matchOn = true; onlineMenuOpen = false; ranking = null;
            score = 0; apples = 0; combo = 1; lastEat = -99f; playTime = 0f; newBest = false; unlockMsg = null;
            matchLeft = m.d;
            lastHostMsg = Time.unscaledTime;
            foreach (var nm in m.m)
            {
                var mem = AddMember(nm.p, nm.n, nm.sk, nm.b);
                mem.ht = nm.ht; mem.gl = nm.gl; mem.tr = nm.tr;
                mem.score = 0; mem.respawnAt = -1f;
                bool local = mem.Local(this);
                mem.snake = MakeSnake(mem, new Vector3(nm.x, 0, nm.z), nm.h, 8, remote: !local);
                if (nm.p == myPid) snake = mem.snake;
            }
            if (snake == null || !members.ContainsKey(myPid)) { LeaveRoom(false); Note("Could not join that game"); StartAttractKeepNet(State.OnlineMenu); return; }
            camYaw = snake.heading * Mathf.Rad2Deg;
            camLook = snake.pos;
            popups.Clear();
            readyT = 1.8f; lastCount = 4;
            touching = false; touchSteer = 0f;
            state = State.Ready;
            Announce();
        }

        Snake MakeSnake(Member m, Vector3 pos, float heading, int length, bool remote)
        {
            var s = new GameObject("Snake " + m.n).AddComponent<Snake>();
            s.transform.SetParent(transform, false);
            s.Build(world, Skins.All[m.sk], pos, heading, length);
            s.id = m.p; s.displayName = m.n; s.skinIndex = m.sk; s.isBot = m.bot; s.remote = remote;
            s.speed = 5.2f;
            s.rivals = allSnakes;
            s.protect = 2f;
            s.Dress(m.ht, m.gl, m.tr);
            if (remote) s.InitNet(pos, heading);
            allSnakes.Add(s);
            return s;
        }

        void ClearMatchObjects()
        {
            foreach (var s in allSnakes) if (s != null && s != snake) Destroy(s.gameObject);
            allSnakes.Clear(); popping.Clear();
            foreach (var m in members.Values) m.snake = null;
            matchOn = false;
        }

        void KillSnake(Snake s)
        {
            if (!s.alive && popping.Contains(s)) return;
            s.alive = false;
            s.ResetPop();
            if (!popping.Contains(s)) popping.Add(s);
            world.Burst(s.pos + Vector3.up * 0.4f, Color.white, 10, 3.5f, 0.12f);
        }

        /// <summary>Everyone runs this when a snake crashes; the host also scatters food where the body was.</summary>
        void OnDeath(string victim, string by)
        {
            if (!members.TryGetValue(victim, out var v)) return;
            if (v.snake != null && v.snake.alive && !v.Local(this)) KillSnake(v.snake);
            if (!string.IsNullOrEmpty(by) && members.TryGetValue(by, out var k))
            {
                if (by == myPid) { score += 50; Stats.Add(Stats.Kills); AddPopup(snake.pos, "+50  " + v.n + " crashed into you!", Skins.H("FFAB40"), 1.1f); Sfx.I.Play("gold", 0.5f, 1.2f); }
                else if (isHost && k.bot) k.score += 50;
            }
            if (by == null || by == "") { if (victim != myPid) Note(v.n + " crashed", 2f); }
            else if (by != myPid && victim != myPid && members.ContainsKey(by)) Note(v.n + " crashed into " + members[by].n, 2.5f);
            if (isHost && v.snake != null) HostDropOrbs(v.snake);
        }

        void HostDropOrbs(Snake s)
        {
            var add = new List<NetFood>();
            Color c = Skins.All[s.skinIndex].Seg(3, 0f);
            string hex = ColorUtility.ToHtmlStringRGB(c);
            for (int i = 1; i < s.SegCount && add.Count < 30; i += 2)
            {
                Vector3 sp = s.SegPos(i);
                Vector2 p = new Vector2(sp.x, sp.z) + UnityEngine.Random.insideUnitCircle * 0.4f;
                if (p.magnitude > World.R - 1.2f || world.HitObstacle(p, 0.3f) >= 0) continue;
                var f = world.SpawnFoodAt(FoodKind.Orb, world.NewFoodId(), p, clock, c);
                add.Add(new NetFood { i = f.id, t = 2, x = p.x, z = p.y, c = hex });
            }
            if (add.Count > 0) Send(new NetMsg { k = "f", fa = add.ToArray() });
        }

        void ApplyFood(NetMsg m)
        {
            if (m.fd != null) foreach (int id in m.fd) { var f = world.FoodById(id); if (f != null) world.RemoveFood(f); }
            if (m.fa != null)
                foreach (var nf in m.fa)
                {
                    if (world.FoodById(nf.i) != null) continue;
                    Color c = Color.white;
                    if (!string.IsNullOrEmpty(nf.c)) ColorUtility.TryParseHtmlString("#" + nf.c, out c);
                    world.SpawnFoodAt((FoodKind)nf.t, nf.i, new Vector2(nf.x, nf.z), clock, c);
                }
        }

        /// <summary>Host: a food item was eaten (by anyone). Removes it everywhere and refills apples.</summary>
        void HostTakeFood(int id)
        {
            var f = world.FoodById(id);
            var del = new[] { id };
            var add = new List<NetFood>();
            if (f != null)
            {
                FoodKind kind = f.kind;
                world.RemoveFood(f);
                if (kind == FoodKind.Apple)
                {
                    applesSinceGold++;
                    if (applesSinceGold >= 6 && UnityEngine.Random.value < 0.45f)
                    {
                        applesSinceGold = 0;
                        add.Add(HostNewFood(FoodKind.Golden));
                    }
                }
            }
            int apples0 = 0;
            foreach (var x in world.foods) if (x.kind == FoodKind.Apple) apples0++;
            while (apples0 < 3 + members.Count) { add.Add(HostNewFood(FoodKind.Apple)); apples0++; }
            Send(new NetMsg { k = "f", fd = del, fa = add.ToArray() });
        }

        NetFood HostNewFood(FoodKind kind)
        {
            Vector2 p = world.FreeSpot(allSnakes);
            var f = world.SpawnFoodAt(kind, world.NewFoodId(), p, clock, Color.white);
            return new NetFood { i = f.id, t = (int)kind, x = p.x, z = p.y };
        }

        // ---------------- per frame ----------------
        void OnlineTick(float dt)
        {
            if (!matchOn) return;
            bool playing = state == State.Playing;
            if (playing) { matchLeft -= dt; RunProgress(); }

            // my snake
            if (playing && snake != null)
            {
                if (snake.alive)
                {
                    if (!onlineMenuOpen) ReadControls(dt); else snake.steer = 0f;
                    if (!snake.Step(dt)) LocalCrash();
                    else CheckEatingOnline(snake, null);
                }
                else if (members.TryGetValue(myPid, out var me) && me.respawnAt > 0 && clock >= me.respawnAt) Respawn(me);
            }

            // bots (host) and remote snakes
            foreach (var pid in new List<string>(order))
            {
                if (!members.TryGetValue(pid, out var m) || m.p == myPid) continue;
                var s = m.snake;
                if (m.bot && isHost)
                {
                    if (s == null) continue;
                    if (s.alive)
                    {
                        if (!playing) continue;
                        BotSteer(s);
                        if (!s.Step(dt))
                        {
                            KillSnake(s);
                            m.respawnAt = clock + RespawnDelay;
                            Send(new NetMsg { k = "die", p = m.p, by = s.killedBy });
                            OnDeath(m.p, s.killedBy);
                        }
                        else CheckEatingOnline(s, m);
                    }
                    else if (m.respawnAt > 0 && clock >= m.respawnAt) Respawn(m);
                }
                else if (s != null && s.alive && playing) s.StepRemote(dt);
            }

            // crash animations
            for (int i = popping.Count - 1; i >= 0; i--)
            {
                var s = popping[i];
                if (s == null) { popping.RemoveAt(i); continue; }
                if (!s.PopStep(dt, clock, out Vector3 at)) { s.SetVisible(false); popping.RemoveAt(i); }
            }

            // send my snake + my bots
            sendT -= dt;
            if (playing && sendT <= 0f)
            {
                sendT = SendRate;
                seq++;
                foreach (var m in members.Values)
                    if (m.Local(this) && m.snake != null) SendState(m);
            }

            // host: clock, timeouts, lobby refresh
            if (isHost)
            {
                if (playing && matchLeft <= 0f)
                {
                    var arr = RosterArray();
                    for (int i = 0; i < arr.Length; i++) arr[i].s = arr[i].p == myPid ? score : members[arr[i].p].score;
                    Send(new NetMsg { k = "end", m = arr });
                    EndMatch(arr);
                    return;
                }
                foreach (var pid in new List<string>(order))
                {
                    var m = members[pid];
                    if (!m.Local(this) && Time.unscaledTime - m.seen > 10f) { Note(m.n + " lost connection"); RemoveMember(pid); SendRoster(); Announce(); }
                }
            }
            else if (Time.unscaledTime - lastHostMsg > 10f || matchLeft < -8f)
            {
                LeaveRoom(false);
                Note("Lost the host's game");
                StartAttractKeepNet(State.OnlineMenu);
            }
        }

        void SendState(Member m)
        {
            var s = m.snake;
            int sc = m.p == myPid ? score : m.score;
            string line = m.p + "|" + seq + "|" + s.pos.x.ToString("0.00", IC) + "|" + s.pos.z.ToString("0.00", IC) + "|" + s.heading.ToString("0.000", IC) + "|" +
                          s.CurrentSpeed.ToString("0.00", IC) + "|" + s.Length + "|" + (s.alive ? "1" : "0") + "|" + sc + "|" + m.sk + "|" + (s.boostT > 0 ? "1" : "0");
            mq?.Publish(RoomTopic(roomId) + "s", line);
        }

        void LocalCrash()
        {
            KillSnake(snake);
            shakeT = 0.4f;
            Sfx.I.Play("die", 0.7f);
            Haptics.Buzz();
            if (members.TryGetValue(myPid, out var me)) me.respawnAt = clock + RespawnDelay;
            Run.crashedOnline = true;
            string by = snake.killedBy;
            Send(new NetMsg { k = "die", p = myPid, by = by });
            if (isHost) OnDeath(myPid, by);
            if (!string.IsNullOrEmpty(by) && members.TryGetValue(by, out var k)) Note("You crashed into " + k.n, 2.5f);
            combo = 1;
        }

        void Respawn(Member m)
        {
            m.respawnAt = -1f;
            Vector2 p = world.FreeSpot(allSnakes, 7f);
            float h = UnityEngine.Random.Range(0f, Mathf.PI * 2f);
            // face away from the hedge
            if (p.magnitude > World.R * 0.5f) h = Mathf.Atan2(-p.x, -p.y) + UnityEngine.Random.Range(-0.6f, 0.6f);
            var old = m.snake;
            if (old != null) { allSnakes.Remove(old); popping.Remove(old); Destroy(old.gameObject); }
            m.snake = MakeSnake(m, new Vector3(p.x, 0, p.y), h, 8, remote: false);
            if (m.p == myPid)
            {
                snake = m.snake;
                camYaw = h * Mathf.Rad2Deg;
                Sfx.I.Play("go", 0.5f);
            }
        }

        void CheckEatingOnline(Snake s, Member bot)
        {
            Vector2 hp = s.HeadXZ;
            for (int i = world.foods.Count - 1; i >= 0; i--)
            {
                var f = world.foods[i];
                float reach = f.kind == FoodKind.Golden ? 1.05f : f.kind == FoodKind.Orb ? 0.75f : 0.9f;
                if ((MathX.XZ(f.pos) - hp).magnitude > reach) continue;
                FoodKind kind = f.kind;
                int id = f.id;
                Vector3 at = f.pos;
                if (isHost) HostTakeFood(id);
                else { world.RemoveFood(f); Send(new NetMsg { k = "eat", i = id, p = myPid }); }

                int grow = kind == FoodKind.Golden ? 4 : kind == FoodKind.Orb ? 1 : 2;
                if (bot != null)
                {
                    bot.score += kind == FoodKind.Golden ? 50 : kind == FoodKind.Orb ? 3 : 10;
                    s.Grow(grow);
                    continue;
                }
                if (kind != FoodKind.Orb) BumpCombo();
                int pts = kind == FoodKind.Golden ? 50 * combo : kind == FoodKind.Orb ? 3 : 10 * combo;
                score += pts;
                if (kind == FoodKind.Apple) { apples++; Save.TotalApples = Save.TotalApples + 1; }
                if (kind == FoodKind.Golden) Stats.Add(Stats.Golden);
                s.Grow(grow);
                RunProgress(true);
                if (kind == FoodKind.Orb) { Sfx.I.Play("pop", 0.35f, 1.6f); }
                else
                {
                    AddPopup(at, "+" + pts + (kind == FoodKind.Golden ? "  GOLDEN!" : ""), kind == FoodKind.Golden ? Skins.H("FFD54F") : Color.white, kind == FoodKind.Golden ? 1.2f : 1f);
                    world.Burst(at, kind == FoodKind.Golden ? Skins.H("FFD54F") : Skins.H("E53935"), 10, 3f);
                    Sfx.I.Play(kind == FoodKind.Golden ? "gold" : "eat", 0.7f, 1f + (combo - 1) * 0.09f);
                }
            }
            if (!isHost) return;
        }

        /// <summary>Computer snakes: go for the nearest food, look ahead, avoid walls, obstacles and every body.</summary>
        void BotSteer(Snake s)
        {
            Vector2 h = s.HeadXZ;
            Food best = null; float bd = 1e9f;
            foreach (var f in world.foods)
            {
                float d = (MathX.XZ(f.pos) - h).sqrMagnitude * (f.kind == FoodKind.Orb ? 0.7f : 1f);
                if (d < bd) { bd = d; best = f; }
            }
            float desired = s.heading;
            if (best != null) { Vector2 to = MathX.XZ(best.pos) - h; desired = Mathf.Atan2(to.x, to.y); }
            float diff = Mathf.DeltaAngle(s.heading * Mathf.Rad2Deg, desired * Mathf.Rad2Deg) * Mathf.Deg2Rad;
            float steer = Mathf.Clamp(diff * 2f, -1f, 1f);
            if (ClearFor(s, s.heading) < 99f || ClearFor(s, s.heading + steer * 0.5f) < 99f)
            {
                float l = ClearFor(s, s.heading - 0.7f), r = ClearFor(s, s.heading + 0.7f);
                steer = r >= l ? 1f : -1f;
            }
            s.steer = Mathf.Lerp(s.steer, steer, 0.25f);
        }

        float ClearFor(Snake s, float ang)
        {
            Vector2 h = s.HeadXZ;
            for (float d = 0.8f; d <= 4.5f; d += 0.6f)
            {
                Vector2 p = h + new Vector2(Mathf.Sin(ang), Mathf.Cos(ang)) * d;
                if (world.Blocked(p, 0.6f) || s.NearBody(p, 0.8f, 6)) return d;
                foreach (var o in allSnakes)
                    if (o != s && o.alive && (o.NearBody(p, 0.9f, 0) || (o.HeadXZ - p).sqrMagnitude < 1.2f)) return d;
            }
            return 99f;
        }

        void EndMatch(NetMember[] arr)
        {
            ranking = new List<Member>();
            foreach (var nm in arr)
            {
                if (!members.TryGetValue(nm.p, out var m)) m = new Member { p = nm.p, n = nm.n, sk = nm.sk, bot = nm.b };
                m.score = nm.p == myPid ? score : nm.s;
                ranking.Add(m);
            }
            ranking.Sort((a, b) => b.score.CompareTo(a.score));
            matchOn = false;
            newBest = Save.SubmitScore(Mode.Online, score);
            Save.Games = Save.Games + 1;
            bool won = ranking.Count > 0 && ranking[0].p == myPid;
            Stats.Add(Stats.OnlineGames);
            if (won) Stats.Add(Stats.OnlineWins);
            AddPoints(score);
            Run.score = score; Run.onlineFinished = true; Run.onlineWon = won;
            Ach.Evaluate();
            Sfx.I.Play(won ? "best" : "tick", 0.7f);
            foreach (var s in allSnakes) if (s != null) s.alive = false;
            deathPoint = snake != null ? snake.pos : Vector3.zero;
            state = State.Over;
            Announce();
        }

        /// <summary>Between matches: the host refreshes the room every 4 s, players say they're still there.</summary>
        void LobbyTick()
        {
            if (!inRoom || matchOn || mq == null || !mq.Connected) return;
            beatT -= Time.unscaledDeltaTime;
            if (beatT > 0f) return;
            beatT = 4f;
            if (isHost)
            {
                bool changed = false;
                foreach (var pid in new List<string>(order))
                {
                    var m = members[pid];
                    if (!m.Local(this) && Time.unscaledTime - m.seen > 14f) { Note(m.n + " left"); RemoveMember(pid); changed = true; }
                }
                SendRoster();
                Announce();
                _ = changed;
            }
            else
            {
                SendJoin();
                if (Time.unscaledTime - lastHostMsg > (order.Count == 0 ? 7f : 14f))
                {
                    LeaveRoom(false);
                    Note(order.Count == 0 ? "That room is not available" : "The room closed");
                    StartAttractKeepNet(State.OnlineMenu);
                }
            }
        }

        void BackToRoom()
        {
            ClearMatchObjects();
            StartAttractKeepNet(State.Lobby);
            if (!isHost) SendJoin();
            Announce();
        }

        /// <summary>Title-screen scenery behind the online menus, without dropping the connection.</summary>
        void StartAttractKeepNet(State next)
        {
            StartAttract();
            state = next;
        }

        // ---------------- Hub link ----------------
        /// <summary>The Games Hub opens the game with "hub_join_room" when the player taps Join on an open room.</summary>
        void CheckHubJoin()
        {
#if UNITY_ANDROID && !UNITY_EDITOR
            try
            {
                using (var up = new AndroidJavaClass("com.unity3d.player.UnityPlayer"))
                using (var act = up.GetStatic<AndroidJavaObject>("currentActivity"))
                using (var it = act.Call<AndroidJavaObject>("getIntent"))
                {
                    if (it == null) return;
                    string r = it.Call<string>("getStringExtra", "hub_join_room");
                    if (string.IsNullOrEmpty(r)) return;
                    it.Call("removeExtra", "hub_join_room");
                    if (inRoom && roomId == r) return;
                    if (inRoom) LeaveRoom();
                    pendingJoin = r;
                    StartAttractKeepNet(State.OnlineMenu);
                    EnterOnline();
                    if (mq != null && mq.Connected && subscribed) { pendingJoin = null; JoinRoom(r); }
                }
            }
            catch (Exception e) { Debug.LogWarning("[MeadowSnake] hub link: " + e.Message); }
#endif
        }

        void OnApplicationFocus(bool focus)
        {
            if (focus && Instance == this && world != null) CheckHubJoin();
        }

        void OnApplicationQuit()
        {
            LeaveRoom();
            mq?.Close();
        }

        // ---------------- screens ----------------
        string nameEdit;

        void DrawOnlineMenu()
        {
            float cx = VW / 2, pw = Mathf.Min(660, VW - 40), px = (VW - pw) / 2;
            Label(R(0, 50, VW, 90), "ONLINE", sBig);
            Label(R(0, 140, VW, 40), "Up to 4 snakes · add bots · 3-minute matches", sSmall);

            if (nameEdit == null) nameEdit = Save.PlayerName;
            Label(R(px, 200, 200, 70), "Name", new GUIStyle(sText) { alignment = TextAnchor.MiddleLeft });
            var tf = new GUIStyle(GUI.skin.textField) { fontSize = F(32), alignment = TextAnchor.MiddleLeft, padding = new RectOffset(F(14), F(14), 0, 0) };
            string ne = GUI.TextField(R(px + 130, 204, pw - 130, 66), nameEdit, 16, tf);
            if (ne != nameEdit) { nameEdit = ne; if (ne.Trim().Length > 0) Save.PlayerName = ne.Trim(); }

            string status = mq == null ? "" : mq.state == Mqtt.St.Connecting ? "Connecting…" : mq.state == Mqtt.St.Connected ? "Online" : mq.state == Mqtt.St.Failed ? "Can't reach the server" : "";
            Label(R(0, 285, VW, 40), status, sSmall, mq != null && mq.Connected ? Skins.H("C5E1A5") : Skins.H("FFCC80"));

            float top = 340, rowH = 92;
            Panel(R(px, top, pw, rowH * 5 + 24));
            var dark = new GUIStyle(sText) { alignment = TextAnchor.MiddleLeft, fontSize = F(28), fontStyle = FontStyle.Bold, wordWrap = false, clipping = TextClipping.Clip };
            var darkSmall = new GUIStyle(sSmall) { alignment = TextAnchor.MiddleLeft, fontSize = F(22), wordWrap = false };
            dark.normal.textColor = Skins.H("33432E"); darkSmall.normal.textColor = Skins.H("6A7A63");
            int shown = 0;
            foreach (var kv in rooms)
            {
                if (shown >= 5) break;
                var info = kv.Value.info;
                float y = top + 12 + shown * rowH;
                GUI.Label(R(px + 24, y + 4, pw - 220, 44), info.name, dark);
                GUI.Label(R(px + 24, y + 46, pw - 220, 36), info.n + "/" + info.max + " snakes" + (info.st == "playing" ? " · playing" : ""), darkSmall);
                bool open = info.st == "open" && info.n < info.max;
                Rect br = R(px + pw - 180, y + 12, 156, 68);
                if (open) { if (Btn(br, "JOIN", sBtnSmall)) JoinRoom(kv.Key); }
                else GUI.Box(br, info.st == "playing" ? "PLAYING" : "FULL", sBtnSmallOff);
                shown++;
            }
            if (shown == 0)
            {
                var em = new GUIStyle(darkSmall) { alignment = TextAnchor.MiddleCenter, wordWrap = true, fontSize = F(26) };
                GUI.Label(R(px + 20, top + 20, pw - 40, rowH * 5 - 20), mq != null && mq.Connected ? "No open rooms right now.\nCreate one and add bots,\nor wait for friends to join." : "", em);
            }

            float by = top + rowH * 5 + 60, bw = 440;
            bool on = mq != null && mq.Connected;
            if (on)
            {
                if (Btn(R(cx - bw / 2, by, bw, 100), "QUICK PLAY")) QuickPlay();
                if (Btn(R(cx - bw / 2, by + 124, bw, 96), "CREATE ROOM")) CreateRoom();
            }
            else if (mq != null && mq.state == Mqtt.St.Failed)
            {
                if (Btn(R(cx - bw / 2, by, bw, 100), "TRY AGAIN")) Connect();
            }
            if (Btn(R(cx - 160, VH - 150, 320, 96), "BACK")) { mq?.Close(); mq = null; state = State.Title; }
        }

        void DrawLobby()
        {
            float cx = VW / 2, pw = Mathf.Min(660, VW - 40), px = (VW - pw) / 2;
            var title = new GUIStyle(sMid) { wordWrap = true };
            Label(R(20, 60, VW - 40, 120), roomName ?? "Room", title);
            Label(R(0, 180, VW, 40), isHost ? "You are the host" : "Waiting for the host to start…", sSmall);

            float top = 250, rowH = 104;
            Panel(R(px, top, pw, rowH * MaxPlayers + 24));
            var dark = new GUIStyle(sText) { alignment = TextAnchor.MiddleLeft, fontSize = F(30), fontStyle = FontStyle.Bold, wordWrap = false, clipping = TextClipping.Clip };
            var darkSmall = new GUIStyle(sSmall) { alignment = TextAnchor.MiddleLeft, fontSize = F(22), wordWrap = false };
            dark.normal.textColor = Skins.H("33432E"); darkSmall.normal.textColor = Skins.H("6A7A63");
            for (int i = 0; i < MaxPlayers; i++)
            {
                float y = top + 12 + i * rowH;
                if (i >= order.Count)
                {
                    GUI.Label(R(px + 110, y + 20, pw - 140, 60), "Free spot", darkSmall);
                    continue;
                }
                var m = members[order[i]];
                GUI.color = Skins.All[m.sk].Seg(0, clock);
                GUI.DrawTexture(R(px + 28, y + 22, 60, 60), tWhite);
                GUI.color = Color.white;
                GUI.Label(R(px + 110, y + 8, pw - 300, 50), m.n + (m.p == myPid ? " (you)" : ""), dark);
                GUI.Label(R(px + 110, y + 54, pw - 300, 36), m.bot ? "Computer · " + Skins.All[m.sk].name : (m.p == hostPid ? "Host · " : "") + Skins.All[m.sk].name, darkSmall);
                if (isHost && m.bot && Btn(R(px + pw - 150, y + 20, 126, 64), "REMOVE", sBtnSmallOff)) { RemoveMember(m.p); SendRoster(); Announce(); }
            }

            float by = top + rowH * MaxPlayers + 60, bw = 440;
            if (isHost)
            {
                if (members.Count < MaxPlayers && Btn(R(cx - bw / 2, by, bw, 96), "ADD BOT")) AddBot();
                if (Btn(R(cx - bw / 2, by + 120, bw, 104), "START", members.Count >= 2 ? sBtnSel : sBtnOff)) HostStart();
                if (members.Count < 2) Label(R(0, by + 230, VW, 40), "Add a bot or wait for a player", sSmall);
            }
            if (Btn(R(cx - 160, VH - 150, 320, 96), "LEAVE")) { LeaveRoom(); StartAttractKeepNet(State.OnlineMenu); }
        }

        void DrawOnlineHud()
        {
            Label(R(0, 30, VW, 90), score.ToString(), sBig);
            int secs = Mathf.Max(0, Mathf.CeilToInt(matchLeft));
            Label(R(0, 112, VW, 44), secs / 60 + ":" + (secs % 60).ToString("00"), sMid, secs <= 15 ? Skins.H("FF8A65") : Color.white);

            // scoreboard
            var list = new List<Member>(members.Values);
            foreach (var m in list) if (m.p == myPid) m.score = score;
            list.Sort((a, b) => b.score.CompareTo(a.score));
            var row = new GUIStyle(sSmall) { alignment = TextAnchor.MiddleLeft, fontSize = F(24), fontStyle = FontStyle.Bold, wordWrap = false, clipping = TextClipping.Clip };
            for (int i = 0; i < list.Count; i++)
            {
                var m = list[i];
                float y = 34 + i * 38;
                GUI.color = Skins.All[m.sk].Seg(0, clock);
                GUI.DrawTexture(R(24, y + 8, 22, 22), tWhite);
                GUI.color = Color.white;
                Label(R(54, y, 200, 38), (i + 1) + ". " + m.n, row, m.p == myPid ? Skins.H("FFF59D") : Color.white);
                Label(R(54, y, 220, 38), m.score.ToString(), new GUIStyle(row) { alignment = TextAnchor.MiddleRight }, m.p == myPid ? Skins.H("FFF59D") : Color.white);
            }

            if (combo > 1 && snake.alive)
            {
                float s = 1f + comboPulse * 0.35f;
                Label(R(0, 160, VW, 64), "COMBO x" + combo, new GUIStyle(sMid) { fontSize = F(40 * s) }, Color.Lerp(Color.white, Skins.H("FFB74D"), combo / 5f));
            }

            if (GUI.Button(PauseRect(), "II", sBtn)) { Sfx.I.Play("ui", 0.5f); onlineMenuOpen = !onlineMenuOpen; }

            if (!snake.alive && members.TryGetValue(myPid, out var me) && me.respawnAt > 0)
            {
                int n = Mathf.Max(1, Mathf.CeilToInt(me.respawnAt - clock));
                Label(R(0, VH * 0.36f, VW, 80), "Back in " + n, sBig);
            }
            else if (state == State.Playing)
            {
                float cd = Mathf.Clamp01(1f - snake.boostCD / 3.5f);
                Rect bar = R(VW / 2 - 120, VH - 90, 240, 22);
                GUI.color = new Color(0, 0, 0, 0.35f); GUI.DrawTexture(bar, tWhite);
                GUI.color = cd >= 1f ? Skins.H("FFEE58") : new Color(1, 1, 1, 0.7f);
                GUI.DrawTexture(new Rect(bar.x, bar.y, bar.width * cd, bar.height), tWhite);
                GUI.color = Color.white;
            }

            // names over the other snakes
            var tag = new GUIStyle(sSmall) { fontSize = F(22), fontStyle = FontStyle.Bold, wordWrap = false };
            foreach (var s in allSnakes)
            {
                if (s == null || s == snake || !s.alive) continue;
                Vector3 sp = cam.WorldToScreenPoint(s.pos + Vector3.up * 1.4f);
                if (sp.z <= 0) continue;
                Label(new Rect(sp.x - 150 * ui, Screen.height - sp.y - 20 * ui, 300 * ui, 40 * ui), s.displayName, tag);
            }

            if (onlineMenuOpen)
            {
                GUI.DrawTexture(new Rect(0, 0, Screen.width, Screen.height), tDim);
                Label(R(0, VH * 0.3f, VW, 90), "MENU", sBig);
                Label(R(0, VH * 0.3f + 90, VW, 40), "The match keeps going", sSmall);
                float bw = 440, cx = VW / 2, y = VH * 0.3f + 170;
                if (Btn(R(cx - bw / 2, y, bw, 104), "CONTINUE")) onlineMenuOpen = false;
                if (Btn(R(cx - bw / 2, y + 130, bw, 104), "LEAVE MATCH")) { LeaveRoom(); StartAttractKeepNet(State.OnlineMenu); }
            }
        }

        void DrawOnlineOver()
        {
            float pw = Mathf.Min(620, VW - 60), px = (VW - pw) / 2, top = VH * 0.14f;
            int place = 1;
            if (ranking != null) for (int i = 0; i < ranking.Count; i++) if (ranking[i].p == myPid) place = i + 1;
            string head = place == 1 ? "YOU WIN!" : place == 2 ? "2ND PLACE" : place == 3 ? "3RD PLACE" : place + "TH PLACE";
            Label(R(0, top - 110, VW, 100), head, sBig, place == 1 ? Skins.H("FFE082") : Color.white);
            int n = ranking == null ? 0 : ranking.Count;
            Panel(R(px, top, pw, 60 + n * 96));
            var dark = new GUIStyle(sText) { alignment = TextAnchor.MiddleLeft, fontSize = F(32), fontStyle = FontStyle.Bold, wordWrap = false, clipping = TextClipping.Clip };
            var right = new GUIStyle(dark) { alignment = TextAnchor.MiddleRight };
            for (int i = 0; i < n; i++)
            {
                var m = ranking[i];
                float y = top + 30 + i * 96;
                Color c = m.p == myPid ? Skins.H("2E7D32") : Skins.H("33432E");
                dark.normal.textColor = right.normal.textColor = c;
                GUI.color = Skins.All[m.sk].Seg(0, clock);
                GUI.DrawTexture(R(px + 26, y + 18, 48, 48), tWhite);
                GUI.color = Color.white;
                GUI.Label(R(px + 92, y, pw - 260, 84), (i + 1) + ". " + m.n, dark);
                GUI.Label(R(px + pw - 180, y, 156, 84), m.score.ToString(), right);
            }
            float bw = 440, cx = VW / 2, by = top + 100 + n * 96;
            if (newBest) Label(R(0, by - 30, VW, 40), "New online best!", sSmall, Skins.H("FFE082"));
            if (inRoom && Btn(R(cx - bw / 2, by + 30, bw, 104), isHost ? "BACK TO ROOM" : "PLAY AGAIN")) BackToRoom();
            if (Btn(R(cx - bw / 2, by + 160, bw, 96), "LEAVE")) { LeaveRoom(); StartAttractKeepNet(State.OnlineMenu); }
        }
    }
}
