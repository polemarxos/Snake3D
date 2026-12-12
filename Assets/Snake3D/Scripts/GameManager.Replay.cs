using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace Snake3D
{
    /// <summary>
    /// Best-moment replay: the last few seconds of play are recorded (snake shapes and food), the best moment of a game
    /// (big combo, a snake crashing into you, a giant defeated) is kept, and after the game it can be watched in slow
    /// motion and saved/shared as a GIF.
    /// </summary>
    public partial class GameManager
    {
        /// <summary>One snake in one recorded frame. Snakes are remembered by name and look (not by object), because a
        /// snake that crashes is rebuilt when it comes back.</summary>
        class ShotSnake { public string key; public Skin skin; public int hat, glasses, trail, pet; public float size; public Vector3[] pts; public bool vis; }
        class ShotFood { public FoodKind k; public Vector3 p; }
        class Shot { public float t, heading; public List<ShotSnake> snakes = new List<ShotSnake>(); public List<ShotFood> foods = new List<ShotFood>(); public Vector3 focus; }

        const float RecEvery = 1f / 15f, RecKeep = 6.5f, ClipBefore = 4f, ClipAfter = 1.5f, ReplaySpeed = 0.55f;
        readonly List<Shot> rec = new List<Shot>();
        List<Shot> bestClip;
        string bestTitle, pendTitle;
        float bestValue, pendValue, pendAt = -1f, recT;

        void ReplayReset()
        {
            rec.Clear(); bestClip = null; bestValue = 0f; pendAt = -1f; recT = 0f; bestTitle = null;
        }

        /// <summary>Something worth replaying just happened (bigger value = better moment).</summary>
        void Moment(float value, string title)
        {
            if (value <= bestValue || (pendAt >= 0f && value <= pendValue)) return;
            pendValue = value; pendTitle = title; pendAt = clock;
        }

        void RecordTick(float dt)
        {
            recT -= dt;
            if (recT <= 0f)
            {
                recT = RecEvery;
                var s = new Shot { t = clock, focus = snake != null ? snake.pos : Vector3.zero, heading = snake != null ? snake.heading : 0f };
                IEnumerable<Snake> list = mode == Mode.Online ? (IEnumerable<Snake>)allSnakes : new[] { snake, boss };
                foreach (var sn in list)
                {
                    if (sn == null) continue;
                    string key = sn == boss ? "boss" : !string.IsNullOrEmpty(sn.id) ? sn.id : sn == snake ? "me" : sn.GetInstanceID().ToString();
                    s.snakes.Add(new ShotSnake { key = key, skin = sn.SkinRef, hat = sn.hat, glasses = sn.glasses, trail = sn.trail, pet = sn.pet, size = sn.size, pts = sn.Shape(), vis = sn.alive });
                }
                foreach (var f in world.foods) s.foods.Add(new ShotFood { k = f.kind, p = f.t != null ? f.t.position : f.pos });
                rec.Add(s);
                while (rec.Count > 0 && rec[0].t < clock - RecKeep) rec.RemoveAt(0);
            }
            if (pendAt >= 0f && clock >= pendAt + ClipAfter) ReplayFinalize();
        }

        /// <summary>Keeps the pending moment as the game's best clip.</summary>
        void ReplayFinalize()
        {
            if (pendAt < 0f) return;
            var clip = new List<Shot>();
            foreach (var s in rec) if (s.t >= pendAt - ClipBefore) clip.Add(s);
            if (clip.Count > 8) { bestClip = clip; bestValue = pendValue; bestTitle = pendTitle; }
            pendAt = -1f;
        }

        bool HasReplay => bestClip != null && bestClip.Count > 8;

        // ---------------- playback ----------------
        State replayBack;
        float replayT, gifProgress = -1f;
        readonly Dictionary<string, Snake> actors = new Dictionary<string, Snake>();
        float replayYaw;
        readonly Dictionary<FoodKind, List<GameObject>> foodPool = new Dictionary<FoodKind, List<GameObject>>();
        readonly List<KeyValuePair<Renderer, bool>> hidden = new List<KeyValuePair<Renderer, bool>>();
        Vector3 replayFocus;

        void OpenReplay()
        {
            if (!HasReplay) return;
            replayBack = state;
            state = State.Replay;
            replayT = 0f;
            // hide the live scene's snakes and food while the replay plays
            hidden.Clear();
            var live = new List<Snake>(allSnakes);
            if (snake != null && !live.Contains(snake)) live.Add(snake);
            if (boss != null) live.Add(boss);
            foreach (var s in live) if (s != null) foreach (var r in s.GetComponentsInChildren<Renderer>(true)) { hidden.Add(new KeyValuePair<Renderer, bool>(r, r.enabled)); r.enabled = false; }
            foreach (var f in world.foods) if (f.t != null) foreach (var r in f.t.GetComponentsInChildren<Renderer>(true)) { hidden.Add(new KeyValuePair<Renderer, bool>(r, r.enabled)); r.enabled = false; }
            // actors: fresh snakes with the same look as the recorded ones
            actors.Clear();
            foreach (var shot in bestClip)
                foreach (var sh in shot.snakes)
                {
                    if (actors.ContainsKey(sh.key)) continue;
                    var a = new GameObject("ReplaySnake").AddComponent<Snake>();
                    a.transform.SetParent(transform, false);
                    a.size = sh.size;
                    a.Build(world, sh.skin ?? Skins.Current, sh.pts[sh.pts.Length - 1], 0f, Mathf.Max(3, sh.pts.Length));
                    a.ghost = true;
                    a.Dress(sh.hat, sh.glasses, sh.trail, sh.pet);
                    actors[sh.key] = a;
                }
            replayYaw = bestClip[0].heading * Mathf.Rad2Deg;
            ApplyReplay(0f);
        }

        void CloseReplay()
        {
            foreach (var a in actors.Values) if (a != null) Destroy(a.gameObject);
            actors.Clear();
            foreach (var l in foodPool.Values) foreach (var g in l) if (g != null) Destroy(g);
            foodPool.Clear();
            foreach (var kv in hidden) if (kv.Key != null) kv.Key.enabled = kv.Value;
            hidden.Clear();
            state = replayBack;
        }

        float ClipLength => bestClip[bestClip.Count - 1].t - bestClip[0].t;

        /// <summary>Poses everything as it was t seconds into the clip.</summary>
        void ApplyReplay(float t)
        {
            float at = bestClip[0].t + t;
            int i = 0;
            while (i < bestClip.Count - 2 && bestClip[i + 1].t <= at) i++;
            var s = bestClip[i];
            var nx = bestClip[Mathf.Min(i + 1, bestClip.Count - 1)];
            // blend between the two recorded frames so playback is smooth instead of stepping 15 times a second
            float u = nx.t > s.t ? Mathf.Clamp01((at - s.t) / (nx.t - s.t)) : 0f;
            replayFocus = Vector3.Lerp(s.focus, nx.focus, u);
            replayHeading = Mathf.LerpAngle(s.heading * Mathf.Rad2Deg, nx.heading * Mathf.Rad2Deg, u) * Mathf.Deg2Rad;
            foreach (var a in actors.Values) a.SetVisible(false);
            foreach (var sh in s.snakes)
            {
                if (!actors.TryGetValue(sh.key, out var a) || !sh.vis) continue;
                a.SetVisible(true);
                a.SetSegCount(sh.pts.Length - 1);
                a.PoseAlong(BlendPts(sh, nx, u));
                a.Recolor(clock);
            }
            var used = new Dictionary<FoodKind, int>();
            foreach (var f in s.foods)
            {
                used.TryGetValue(f.k, out int n);
                if (!foodPool.TryGetValue(f.k, out var pool)) foodPool[f.k] = pool = new List<GameObject>();
                if (pool.Count <= n)
                {
                    var g = world.MakeObj("ReplayFood", world.FoodMesh(f.k), transform, true);
                    if (f.k == FoodKind.Orb) g.transform.localScale = Vector3.one * 0.3f;
                    if (f.k == FoodKind.Golden || World.IsPower(f.k)) world.Tint(g.GetComponent<Renderer>(), Color.white, 0.3f);
                    pool.Add(g);
                }
                pool[n].SetActive(true);
                pool[n].transform.position = f.p;
                pool[n].transform.rotation = Quaternion.Euler(0, clock * 60f, 0);
                used[f.k] = n + 1;
            }
            foreach (var kv in foodPool)
            {
                used.TryGetValue(kv.Key, out int n);
                for (int k = n; k < kv.Value.Count; k++) kv.Value[k].SetActive(false);
            }
        }

        /// <summary>The snake's points part-way to the next frame, matched from the head back (lengths can differ as it grows).</summary>
        static List<Vector3> BlendPts(ShotSnake sh, Shot next, float u)
        {
            var list = new List<Vector3>(sh.pts);
            ShotSnake o = null;
            foreach (var n in next.snakes) if (n.key == sh.key) { o = n; break; }
            if (o == null || !o.vis || u <= 0f) return list;
            int la = sh.pts.Length, lb = o.pts.Length;
            for (int k = 0; k < la; k++)
            {
                int ib = lb - 1 - k;
                if (ib < 0) break;
                // a big jump means a respawn: don't smear across it
                if ((o.pts[ib] - sh.pts[la - 1 - k]).sqrMagnitude > 9f) return list;
                list[la - 1 - k] = Vector3.Lerp(sh.pts[la - 1 - k], o.pts[ib], u);
            }
            return list;
        }

        void TickReplay(float dt)
        {
            if (gifProgress >= 0f) return; // the GIF maker drives the clip itself
            replayT += dt * ReplaySpeed;
            if (replayT > ClipLength + 0.6f) replayT = 0f;
            ApplyReplay(Mathf.Min(replayT, ClipLength));
        }

        float replayHeading;

        /// <summary>Replay camera: chases your snake from behind and above, swinging gently from side to side.</summary>
        Vector3 ReplayCamPos(float t)
        {
            replayYaw = Mathf.LerpAngle(replayYaw, replayHeading * Mathf.Rad2Deg, 1f - Mathf.Exp(-3f * Mathf.Max(Time.unscaledDeltaTime, 0.016f)));
            return replayFocus + Quaternion.Euler(0, replayYaw + Mathf.Sin(t * 0.7f) * 30f, 0) * new Vector3(0, 5.2f, -7f);
        }

        Vector3 ReplayLook => replayFocus + Quaternion.Euler(0, replayYaw, 0) * Vector3.forward * 2.5f + Vector3.up * 0.4f;

        void DrawReplay()
        {
            Label(R(0, 40, VW, 60), "REPLAY", new GUIStyle(sBig) { fontSize = F(52) });
            Label(R(0, 100, VW, 44), bestTitle ?? "", sMid, Skins.H("FFE082"));
            float cx = VW / 2, bw = 460;
            if (gifProgress >= 0f)
            {
                Panel(R(cx - bw / 2, VH - 290, bw, 80));
                Label(R(cx - bw / 2, VH - 290, bw, 80), "Making GIF... " + Mathf.RoundToInt(gifProgress * 100f) + "%", sText);
                return;
            }
            Label(R(0, 150, VW, 36), "slow motion", sSmall);
            if (Btn(R(cx - bw / 2, VH - 290, bw, 100), "SAVE & SHARE GIF", sBtnSel)) StartCoroutine(MakeGif());
            if (Btn(R(cx - 160, VH - 160, 320, 96), "CLOSE")) CloseReplay();
        }

        IEnumerator MakeGif()
        {
            gifProgress = 0f;
            const int gw = 240, gh = 426, fps = 10;
            var rt = new RenderTexture(gw, gh, 16, RenderTextureFormat.ARGB32);
            var tex = new Texture2D(gw, gh, TextureFormat.RGB24, false);
            var gif = new GifWriter(gw, gh, 100 / fps);
            float len = ClipLength;
            int frames = Mathf.Max(1, Mathf.CeilToInt(len / ReplaySpeed * fps));
            Vector3 camP = cam.transform.position; Quaternion camR = cam.transform.rotation;
            for (int f = 0; f < frames; f++)
            {
                float t = Mathf.Min(len, f * ReplaySpeed / fps);
                ApplyReplay(t);
                cam.transform.position = ReplayCamPos(t);
                cam.transform.LookAt(ReplayLook);
                cam.targetTexture = rt;
                cam.Render();
                cam.targetTexture = null;
                var prev = RenderTexture.active;
                RenderTexture.active = rt;
                tex.ReadPixels(new Rect(0, 0, gw, gh), 0, 0);
                RenderTexture.active = prev;
                gif.AddFrame(tex.GetPixels32());
                gifProgress = (f + 1f) / frames;
                yield return null;
            }
            cam.transform.position = camP; cam.transform.rotation = camR;
            byte[] bytes = gif.Finish();
            Destroy(rt); Destroy(tex);
            gifProgress = -1f;
            ShareGif(bytes);
        }

        /// <summary>Saves the GIF to the phone's Pictures (MediaStore) and opens the share sheet; elsewhere just saves a file.</summary>
        void ShareGif(byte[] bytes)
        {
            string name = "MeadowSnake_" + System.DateTime.Now.ToString("yyyyMMdd_HHmmss") + ".gif";
#if UNITY_ANDROID && !UNITY_EDITOR
            try
            {
                using (var unity = new AndroidJavaClass("com.unity3d.player.UnityPlayer"))
                using (var act = unity.GetStatic<AndroidJavaObject>("currentActivity"))
                using (var resolver = act.Call<AndroidJavaObject>("getContentResolver"))
                using (var values = new AndroidJavaObject("android.content.ContentValues"))
                using (var media = new AndroidJavaClass("android.provider.MediaStore$Images$Media"))
                {
                    values.Call("put", "_display_name", name);
                    values.Call("put", "mime_type", "image/gif");
                    values.Call("put", "relative_path", "Pictures/Meadow Snake");
                    var baseUri = media.GetStatic<AndroidJavaObject>("EXTERNAL_CONTENT_URI");
                    var uri = resolver.Call<AndroidJavaObject>("insert", baseUri, values);
                    using (var os = resolver.Call<AndroidJavaObject>("openOutputStream", uri))
                    {
                        os.Call("write", (sbyte[])(System.Array)bytes);
                        os.Call("close");
                    }
                    var intent = new AndroidJavaObject("android.content.Intent", "android.intent.action.SEND");
                    intent.Call<AndroidJavaObject>("setType", "image/gif");
                    intent.Call<AndroidJavaObject>("putExtra", "android.intent.extra.STREAM", uri);
                    intent.Call<AndroidJavaObject>("addFlags", 1); // read permission for the receiving app
                    using (var ic = new AndroidJavaClass("android.content.Intent"))
                    {
                        var chooser = ic.CallStatic<AndroidJavaObject>("createChooser", intent, "Share your replay");
                        act.Call("startActivity", chooser);
                    }
                }
                Note("Saved to Pictures / Meadow Snake", 2.5f);
                return;
            }
            catch (System.Exception e) { Debug.LogWarning("[MeadowSnake] GIF share failed: " + e.Message); }
#endif
            try
            {
                string path = System.IO.Path.Combine(Application.persistentDataPath, name);
                System.IO.File.WriteAllBytes(path, bytes);
                Note("Saved " + name, 2.5f);
            }
            catch (System.Exception e) { Note("Could not save the GIF", 2f); Debug.LogWarning(e.Message); }
        }
    }
}
