using System.Collections.Generic;
using UnityEngine;

namespace Snake3D
{
    public enum Wx { None, Rain, Snow, Leaves, Petals, Dust, Embers, Fireflies }

    /// <summary>Weather particles around the camera and the day → sunset → night light during a game.</summary>
    public partial class GameManager
    {
        Wx weather;
        readonly List<Transform> wx = new List<Transform>();
        readonly List<Vector3> wxVel = new List<Vector3>();
        readonly Dictionary<Wx, Mesh> wxMesh = new Dictionary<Wx, Mesh>();
        Transform wxRoot;
        const float WxBox = 20f;

        // light of the current map + weather (day/night blends from this)
        Color baseSky, baseSun, baseAmbSky, baseAmbEq, baseAmbGround;
        float baseSunI, dayPhase;
        bool nightMap;

        Wx PickWeather(Biome b)
        {
            float r = Random.value;
            switch (b.name)
            {
                case "Snow": return Wx.Snow;
                case "Autumn": return r < 0.7f ? Wx.Leaves : r < 0.85f ? Wx.Rain : Wx.None;
                case "Blossom": return r < 0.7f ? Wx.Petals : Wx.None;
                case "Desert": return r < 0.5f ? Wx.Dust : Wx.None;
                case "Volcano": return Wx.Embers;
                case "Night": return Wx.Fireflies;
                case "Swamp": return r < 0.45f ? Wx.Rain : Wx.Fireflies;
                case "Candy": return r < 0.3f ? Wx.Petals : Wx.None;
                default: return r < 0.25f ? Wx.Rain : Wx.None;
            }
        }

        Mesh WxMesh(Wx w)
        {
            if (wxMesh.TryGetValue(w, out var m)) return m;
            var mb = new MB();
            switch (w)
            {
                case Wx.Rain: Kit.Box(mb, Matrix4x4.identity, new Vector3(0.03f, 0.6f, 0.03f), Skins.H("CFE3F2")); break;
                case Wx.Snow: Kit.Ico(mb, Matrix4x4.Scale(Vector3.one * 0.08f), 0, Color.white, 0f, 0f, 1); break;
                case Wx.Leaves:
                case Wx.Petals:
                    mb.Tri(Matrix4x4.identity, new Vector3(-0.1f, 0, 0), new Vector3(0.1f, 0, 0), new Vector3(0, 0, 0.18f), Color.white, Vector3.up);
                    mb.Tri(Matrix4x4.identity, new Vector3(-0.1f, 0, 0), new Vector3(0.1f, 0, 0), new Vector3(0, 0, -0.08f), Color.white * 0.9f, Vector3.up);
                    break;
                case Wx.Dust: Kit.Ico(mb, Matrix4x4.Scale(Vector3.one * 0.05f), 0, Skins.H("E8CFA0"), 0f, 0f, 2); break;
                case Wx.Embers: Kit.Ico(mb, Matrix4x4.Scale(Vector3.one * 0.07f), 0, Skins.H("FF8A2A"), 0f, 0f, 3); break;
                case Wx.Fireflies: Kit.Ico(mb, Matrix4x4.Scale(Vector3.one * 0.06f), 0, Skins.H("E6FF6A"), 0f, 0f, 4); break;
            }
            m = mb.Build("wx" + w);
            wxMesh[w] = m;
            return m;
        }

        void SetWeather(Wx w)
        {
            weather = w;
            if (wxRoot != null) Destroy(wxRoot.gameObject);
            wx.Clear(); wxVel.Clear();
            Sfx.I.SetRain(w == Wx.Rain);
            if (w == Wx.None) return;
            wxRoot = new GameObject("Weather").transform;
            wxRoot.SetParent(transform, false);
            int n = w == Wx.Rain ? 220 : w == Wx.Snow ? 180 : w == Wx.Fireflies ? 50 : w == Wx.Leaves ? 70 : 90;
            Vector3 c = cam.transform.position;
            for (int i = 0; i < n; i++)
            {
                var go = world.MakeObj("wx", WxMesh(w), wxRoot, false);
                Color col = Color.white; float glow = 0f;
                if (w == Wx.Leaves) col = new[] { Skins.H("E0662A"), Skins.H("F2A33A"), Skins.H("C2402E"), Skins.H("D9B44A") }[i % 4];
                if (w == Wx.Petals) col = i % 2 == 0 ? Skins.H("F8BBD0") : Skins.H("FFFFFF");
                if (w == Wx.Embers) glow = 0.9f;
                if (w == Wx.Fireflies) glow = 1f;
                if (w == Wx.Rain) glow = 0.2f;
                world.Tint(go.GetComponent<Renderer>(), col, glow);
                go.transform.position = c + new Vector3(Random.Range(-WxBox, WxBox), Random.Range(0f, 18f), Random.Range(-WxBox, WxBox));
                if (w == Wx.Fireflies || w == Wx.Dust) go.transform.position = new Vector3(go.transform.position.x, Random.Range(0.4f, 3f), go.transform.position.z);
                go.transform.rotation = Random.rotation;
                wx.Add(go.transform);
                wxVel.Add(WxVelocity(w));
            }
        }

        Vector3 WxVelocity(Wx w)
        {
            switch (w)
            {
                case Wx.Rain: return new Vector3(1.5f, -17f, 0.6f);
                case Wx.Snow: return new Vector3(Random.Range(-0.4f, 0.4f), Random.Range(-1.8f, -1f), Random.Range(-0.4f, 0.4f));
                case Wx.Leaves: return new Vector3(Random.Range(0.4f, 1.2f), Random.Range(-1.6f, -0.9f), Random.Range(-0.3f, 0.5f));
                case Wx.Petals: return new Vector3(Random.Range(0.6f, 1.4f), Random.Range(-1.1f, -0.6f), Random.Range(-0.3f, 0.5f));
                case Wx.Dust: return new Vector3(Random.Range(3f, 5f), 0f, Random.Range(0.5f, 1.5f));
                case Wx.Embers: return new Vector3(Random.Range(-0.3f, 0.3f), Random.Range(1f, 2.2f), Random.Range(-0.3f, 0.3f));
                default: return Random.insideUnitSphere * 0.6f;
            }
        }

        void TickWeather(float dt)
        {
            if (weather == Wx.None || wx.Count == 0) return;
            Vector3 c = cam.transform.position;
            float t = Time.time;
            for (int i = 0; i < wx.Count; i++)
            {
                var tr = wx[i];
                Vector3 v = wxVel[i];
                if (weather == Wx.Snow || weather == Wx.Leaves || weather == Wx.Petals) v.x += Mathf.Sin(t * 1.3f + i) * 0.6f;
                if (weather == Wx.Fireflies) v += new Vector3(Mathf.Sin(t * 0.7f + i * 1.3f), Mathf.Sin(t * 1.1f + i) * 0.5f, Mathf.Cos(t * 0.9f + i * 0.7f)) * 0.5f;
                Vector3 p = tr.position + v * dt;
                if (weather == Wx.Leaves || weather == Wx.Petals) tr.Rotate(90f * dt, 140f * dt, 40f * dt);
                if (weather == Wx.Fireflies)
                {
                    float glow = 0.5f + 0.5f * Mathf.Sin(t * 3f + i);
                    tr.localScale = Vector3.one * (0.6f + glow * 0.6f);
                }
                // wrap inside a box that follows the camera
                if (p.y < 0f) p.y += 18f;
                if (p.y > 18f) p.y -= 18f;
                if (weather == Wx.Embers && p.y > 12f) p.y = 0.1f;
                if (weather == Wx.Fireflies || weather == Wx.Dust) p.y = Mathf.Clamp(p.y, 0.3f, 3.5f);
                if (p.x < c.x - WxBox) p.x += 2 * WxBox; else if (p.x > c.x + WxBox) p.x -= 2 * WxBox;
                if (p.z < c.z - WxBox) p.z += 2 * WxBox; else if (p.z > c.z + WxBox) p.z -= 2 * WxBox;
                tr.position = p;
            }
        }

        /// <summary>Remembers the map's light (after weather) as the "day" look.</summary>
        void StoreBaseLight(Biome b)
        {
            // Light adds up to about 1 on flat ground, so pale maps (sand, snow) keep their colours instead of turning white.
            float amb = b.name == "Night" ? 0.9f : 0.45f;
            baseSky = b.sky; baseSun = b.sun; baseSunI = b.sunI * (b.name == "Night" ? 1f : 0.7f);
            baseAmbSky = b.ambSky * amb; baseAmbEq = b.ambEq * amb; baseAmbGround = b.ambGround * amb;
            baseAmbSky.a = baseAmbEq.a = baseAmbGround.a = 1f;
            if (weather == Wx.Rain)
            {
                Color grey = Skins.H("8C98A4");
                baseSky = Color.Lerp(baseSky, grey, 0.55f);
                baseSunI *= 0.65f;
                baseAmbSky = Color.Lerp(baseAmbSky, grey, 0.4f);
            }
            nightMap = b.name == "Night";
            ApplyDayNight(0.1f);
        }

        static float Smooth(float a, float b, float t) => Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(a, b, t));
        static float Bump(float t, float c, float w) => Mathf.Clamp01(1f - Mathf.Abs(t - c) / w);

        /// <summary>t: 0..1 through a day. ~0.5 sunset, 0.6–0.88 night, ~0.95 sunrise.</summary>
        void ApplyDayNight(float t)
        {
            dayPhase = t;
            float night = nightMap || !Save.DayNight ? 0f : Smooth(0.45f, 0.62f, t) * (1f - Smooth(0.88f, 1f, t));
            float dusk = nightMap || !Save.DayNight ? 0f : Mathf.Max(Bump(t, 0.5f, 0.09f), Bump(t, 0.95f, 0.06f));
            Color sky = Color.Lerp(Color.Lerp(baseSky, Skins.H("FFA36E"), dusk * 0.8f), Skins.H("16203F"), night * 0.9f);
            cam.backgroundColor = sky;
            daySky = sky;
            RenderSettings.fogColor = sky;
            sun.color = Color.Lerp(Color.Lerp(baseSun, Skins.H("FFB070"), dusk), Skins.H("A9BCFF"), night);
            sun.intensity = baseSunI * (1f - 0.62f * night) * (1f - 0.15f * dusk);
            sun.transform.rotation = Quaternion.Euler(Mathf.Lerp(48f, 18f, Mathf.Max(dusk, night * 0.6f)), -35f, 0f);
            float amb = night * 0.75f;
            RenderSettings.ambientSkyColor = Color.Lerp(Color.Lerp(baseAmbSky, Skins.H("E8A080"), dusk * 0.4f), Skins.H("2A3A6A"), amb);
            RenderSettings.ambientEquatorColor = Color.Lerp(baseAmbEq, Skins.H("2A3E4A"), amb);
            RenderSettings.ambientGroundColor = Color.Lerp(baseAmbGround, Skins.H("1A2420"), amb);
            world.foodGlow = night * 0.45f;
        }

        /// <summary>Called every frame: where in the day are we?</summary>
        Color daySky = new Color(0.6f, 0.8f, 1f); // last sky colour from the day/night cycle (Devour fades it to space)

        void TickDayNight()
        {
            float t = 0.1f;
            if (state == State.Playing || state == State.Ready || state == State.Paused || state == State.Dying)
            {
                if (mode == Mode.Online) t = 0.1f + (matchTotal - Mathf.Max(0f, matchLeft)) / matchTotal * 0.72f;
                else if (mode == Mode.Devour && !devRelax) t = 0.1f + (DevTime - Mathf.Max(0f, devLeft)) / DevTime * 0.72f; // day → sunset → night by the end
                else t = Mathf.Repeat(0.1f + playTime / 240f, 1f);                                             // a full day every 4 minutes
            }
            else if (state == State.Over) t = dayPhase;
            if (Mathf.Abs(t - dayPhase) > 0.0005f || t == 0.1f) ApplyDayNight(t);
        }
    }
}
