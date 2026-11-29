using System;
using System.Collections.Generic;
using UnityEngine;

namespace Snake3D
{
    /// <summary>All sound is synthesised at startup: no audio assets. Includes ambient birds/wind and a soft generative marimba tune.</summary>
    public class Sfx : MonoBehaviour
    {
        public static Sfx I;
        const int SR = 44100;
        const float TAU = 6.2831853f;

        readonly Dictionary<string, AudioClip> clips = new Dictionary<string, AudioClip>();
        AudioSource[] pool;
        int next;
        AudioSource wind;
        readonly System.Random rng = new System.Random(99);

        // music
        float beatT, birdT = 3f;
        int beat, noteIdx = 4;
        static readonly int[] Scale = { -5, -3, 0, 2, 4, 7, 9, 12, 14, 16, 19 }; // major pentatonic (AudioSource pitch caps at 3x)
        static readonly int[] Bass = { 0, -5, -3, -8 }; // I V vi IV-ish roots
        public bool musicOn = true, intense;

        void Awake()
        {
            I = this;
            pool = new AudioSource[16];
            for (int i = 0; i < pool.Length; i++)
            {
                var s = gameObject.AddComponent<AudioSource>();
                s.playOnAwake = false;
                pool[i] = s;
            }
            BuildAll();
            wind = gameObject.AddComponent<AudioSource>();
            wind.clip = clips["wind"];
            wind.loop = true;
            wind.volume = 0.35f;
            wind.Play();
            ApplySettings();
        }

        public void ApplySettings()
        {
            AudioListener.volume = Save.Sound ? 1f : 0f;
            musicOn = Save.Music;
        }

        public void Play(string name, float vol = 1f, float pitch = 1f, float pan = 0f)
        {
            if (!clips.TryGetValue(name, out var c)) return;
            var s = pool[next];
            next = (next + 1) % pool.Length;
            s.Stop();
            s.clip = c;
            s.volume = Mathf.Clamp01(vol);
            s.pitch = pitch;
            s.panStereo = pan;
            s.Play();
        }

        AudioSource rainSrc;
        public void SetRain(bool on)
        {
            if (rainSrc == null)
            {
                rainSrc = gameObject.AddComponent<AudioSource>();
                rainSrc.clip = clips["rain"];
                rainSrc.loop = true;
                rainSrc.volume = 0.32f;
            }
            if (on && !rainSrc.isPlaying) rainSrc.Play();
            if (!on && rainSrc.isPlaying) rainSrc.Stop();
            wind.volume = on ? 0.15f : 0.35f;
        }

        void Update()
        {
            float dt = Time.unscaledDeltaTime;

            birdT -= dt;
            if (birdT <= 0f)
            {
                birdT = 2.5f + (float)rng.NextDouble() * 6f;
                Play("chirp" + rng.Next(3), 0.18f + (float)rng.NextDouble() * 0.12f, 0.9f + (float)rng.NextDouble() * 0.25f, (float)rng.NextDouble() * 1.6f - 0.8f);
            }

            if (!musicOn) return;
            float bpmBeat = intense ? 0.24f : 0.3f;
            beatT -= dt;
            if (beatT > 0f) return;
            beatT += bpmBeat;
            if (beatT < -1f) beatT = bpmBeat;
            int bar = (beat / 8) % 4;
            if (beat % 8 == 0) Play("bass", 0.32f, Semi(Bass[bar]));
            if (beat % 2 == 0 || rng.NextDouble() < 0.3)
            {
                if (rng.NextDouble() < 0.78)
                {
                    noteIdx = Mathf.Clamp(noteIdx + rng.Next(-2, 3), 0, Scale.Length - 1);
                    Play("mar", 0.2f, Semi(Scale[noteIdx]), (float)rng.NextDouble() * 0.6f - 0.3f);
                }
            }
            if (intense && beat % 4 == 2) Play("hat", 0.08f);
            beat++;
        }

        static float Semi(int s) => Mathf.Pow(2f, s / 12f);

        float N() => (float)(rng.NextDouble() * 2.0 - 1.0);

        void Synth(string name, float seconds, Func<float, float> f, bool loop = false)
        {
            int n = Mathf.Max(1, (int)(seconds * SR));
            int extra = loop ? SR / 2 : 0;
            var raw = new float[n + extra];
            for (int i = 0; i < raw.Length; i++) raw[i] = f(i / (float)SR);
            var d = new float[n];
            Array.Copy(raw, d, n);
            if (loop)
            {
                for (int i = 0; i < extra; i++) { float k = i / (float)extra; d[i] = d[i] * k + raw[n + i] * (1f - k); }
            }
            else
            {
                int fo = Mathf.Min(n, 300);
                for (int i = 0; i < fo; i++) d[n - 1 - i] *= i / (float)fo;
            }
            for (int i = 0; i < n; i++) d[i] = Mathf.Clamp(d[i], -1f, 1f);
            var clip = AudioClip.Create(name, n, 1, SR, false);
            clip.SetData(d, 0);
            clips[name] = clip;
        }

        static float Env(float t, float a, float decay) => (t < a ? t / a : 1f) * Mathf.Exp(-Mathf.Max(0f, t - a) * decay);

        void BuildAll()
        {
            // Crunchy apple bite: pitch-dropping pluck + noise crunch
            Synth("eat", 0.22f, t => Mathf.Sin(TAU * (620f * t - 900f * t * t)) * Env(t, 0.003f, 22f) * 0.55f + N() * Env(t, 0.001f, 45f) * 0.35f);

            // Golden apple: bright bell arpeggio
            Synth("gold", 0.9f, t =>
            {
                float s = 0f;
                float[] f = { 1046.5f, 1318.5f, 1568f, 2093f };
                for (int i = 0; i < 4; i++)
                {
                    float tt = t - i * 0.07f;
                    if (tt < 0) continue;
                    s += (Mathf.Sin(TAU * f[i] * tt) + 0.3f * Mathf.Sin(TAU * f[i] * 2.01f * tt)) * Env(tt, 0.002f, 5f) * 0.22f;
                }
                return s;
            });

            // Butterfly: sparkly upward glissando
            Synth("fly", 0.5f, t => Mathf.Sin(TAU * (1400f * t + 2600f * t * t)) * Env(t, 0.01f, 7f) * 0.3f * (0.6f + 0.4f * Mathf.Sin(TAU * 30f * t)));

            // Dash whoosh: filtered noise swell
            float lp = 0f;
            Synth("dash", 0.6f, t =>
            {
                float cut = 0.05f + 0.25f * Mathf.Sin(Mathf.PI * Mathf.Clamp01(t / 0.6f));
                lp += (N() - lp) * cut;
                return lp * Mathf.Sin(Mathf.PI * Mathf.Clamp01(t / 0.6f)) * 1.4f;
            });

            // Crash: low thud + descending buzz
            Synth("die", 0.9f, t =>
            {
                float f = Mathf.Lerp(320f, 55f, Mathf.Clamp01(t / 0.7f));
                float sq = Mathf.Sign(Mathf.Sin(TAU * f * t)) * 0.18f;
                return (Mathf.Sin(TAU * 70f * t) * Env(t, 0.002f, 9f) * 0.7f + sq * Env(t, 0.01f, 3f) + N() * Env(t, 0.001f, 18f) * 0.4f);
            });

            Synth("pop", 0.08f, t => Mathf.Sin(TAU * (900f - 4000f * t) * t) * Env(t, 0.001f, 50f) * 0.45f);
            Synth("ui", 0.07f, t => Mathf.Sin(TAU * 1200f * t) * Env(t, 0.001f, 60f) * 0.4f);
            Synth("tick", 0.12f, t => Mathf.Sin(TAU * 880f * t) * Env(t, 0.002f, 30f) * 0.45f);
            Synth("go", 0.35f, t => (Mathf.Sin(TAU * 1320f * t) + 0.5f * Mathf.Sin(TAU * 1980f * t)) * Env(t, 0.002f, 9f) * 0.35f);
            Synth("hat", 0.05f, t => N() * Env(t, 0.0005f, 90f) * 0.5f);
            Synth("best", 1.2f, t =>
            {
                float s = 0f;
                float[] f = { 784f, 988f, 1175f, 1568f };
                for (int i = 0; i < 4; i++)
                {
                    float tt = t - i * 0.12f;
                    if (tt < 0) continue;
                    s += Mathf.Sin(TAU * f[i] * tt) * Env(tt, 0.003f, 3.5f) * 0.22f;
                }
                return s;
            });

            // Marimba-ish note (C5) and soft bass (C3): pitched by AudioSource.pitch
            Synth("mar", 0.7f, t => (Mathf.Sin(TAU * 523.25f * t) + 0.25f * Mathf.Sin(TAU * 523.25f * 4f * t) * Mathf.Exp(-t * 40f)) * Env(t, 0.002f, 6f) * 0.6f);
            Synth("bass", 1.6f, t => (Mathf.Sin(TAU * 130.8f * t) + 0.3f * Mathf.Sin(TAU * 261.6f * t)) * Env(t, 0.01f, 1.8f) * 0.55f);

            // Bird chirps
            for (int b = 0; b < 3; b++)
            {
                int bb = b;
                Synth("chirp" + b, 0.5f, t =>
                {
                    float s = 0f;
                    int notes = 2 + bb;
                    for (int i = 0; i < notes; i++)
                    {
                        float tt = t - i * 0.11f;
                        if (tt < 0 || tt > 0.09f) continue;
                        float f = 2600f + 1500f * Mathf.Sin(tt / 0.09f * Mathf.PI) + bb * 300f;
                        s += Mathf.Sin(TAU * f * tt) * Mathf.Sin(tt / 0.09f * Mathf.PI) * 0.35f;
                    }
                    return s;
                });
            }

            // Rain: bright filtered noise with random drop ticks, seamless loop
            float rl = 0f;
            Synth("rain", 5f, t =>
            {
                rl += (N() - rl) * 0.35f;
                float drop = rng.NextDouble() < 0.0006 ? N() * 0.8f : 0f;
                return rl * 0.55f + drop;
            }, true);

            // Wind: slow-moving filtered noise, seamless loop
            float w = 0f, w2 = 0f;
            Synth("wind", 6f, t =>
            {
                float g = 0.012f + 0.01f * Mathf.Sin(TAU * t / 6f);
                w += (N() - w) * g;
                w2 += (w - w2) * 0.05f;
                return w2 * 2.2f * (0.6f + 0.4f * Mathf.Sin(TAU * t / 3f + 1f));
            }, true);
        }
    }
}
