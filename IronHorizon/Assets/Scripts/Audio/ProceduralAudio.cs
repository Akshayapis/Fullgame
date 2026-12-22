using System;
using System.Collections.Generic;
using UnityEngine;
using IronHorizon.Core;

namespace IronHorizon.Audio
{
    /// <summary>Synthesizes original gunshots, explosions, footsteps, engines and music as AudioClips at runtime.</summary>
    public static class ProceduralAudio
    {
        private static readonly Dictionary<SoundId, AudioClip> Cache = new Dictionary<SoundId, AudioClip>();
        private const int Rate = 22050;

        public static AudioClip Get(SoundId id)
        {
            AudioClip clip;
            if (Cache.TryGetValue(id, out clip) && clip != null) return clip;
            clip = Generate(id);
            Cache[id] = clip;
            return clip;
        }

        public static void Clear()
        {
            Cache.Clear();
        }

        private static AudioClip Make(string name, float[] data)
        {
            AudioClip clip = AudioClip.Create(name, data.Length, 1, Rate, false);
            clip.SetData(data, 0);
            return clip;
        }

        private static float[] Generate(SoundId id)
        {
            switch (id)
            {
                case SoundId.GunAR: return Gunshot(0.28f, 140f, 0.9f, 0.82f);
                case SoundId.GunSMG: return Gunshot(0.16f, 230f, 0.65f, 0.85f);
                case SoundId.GunSniper: return Gunshot(0.65f, 95f, 1.0f, 0.95f);
                case SoundId.GunShotgun: return Gunshot(0.45f, 110f, 1.0f, 1.1f);
                case SoundId.GunPistol: return Gunshot(0.19f, 280f, 0.55f, 0.7f);
                case SoundId.GunSuppressed: return Gunshot(0.11f, 420f, 0.22f, 0.30f);
                case SoundId.Reload: return Mechanical(0.35f, 3);
                case SoundId.Footstep: return Footstep();
                case SoundId.Explosion: return Explosion();
                case SoundId.HitMarker: return Tone(0.09f, 1320f, 880f, 0.45f);
                case SoundId.Pickup: return Tone(0.14f, 660f, 990f, 0.35f);
                case SoundId.UIClick: return Tone(0.06f, 900f, 1200f, 0.25f);
                case SoundId.VehicleEngine: return EngineLoop();
                case SoundId.Parachute: return WindLoop(0.35f, 0.6f);
                case SoundId.Wind: return WindLoop(0.22f, 0.25f);
                case SoundId.ZoneWarning: return Tone(0.8f, 440f, 330f, 0.45f);
                case SoundId.Booyah: return Fanfare();
                case SoundId.Music: return Music();
                default: return Tone(0.1f, 440f, 440f, 0.2f);
            }
        }

        private static float[] Gunshot(float duration, float lowFreq, float punch, float tail)
        {
            int n = Mathf.RoundToInt(duration * Rate);
            float[] data = new float[n];
            System.Random rng = new System.Random(1117);
            float lp = 0f, sub = 0f;
            for (int i = 0; i < n; i++)
            {
                float t = (float)i / n;
                float env = Mathf.Exp(-t * (5.5f + punch * 3f));
                float crack = ((float)rng.NextDouble() * 2f - 1f) * Mathf.Exp(-t * 26f);
                float body = Mathf.Sin(2f * Mathf.PI * lowFreq * (1f - t * 0.55f) * (float)i / Rate);
                lp += (((float)rng.NextDouble() * 2f - 1f) - lp) * 0.16f;
                sub += (body - sub) * 0.25f;
                data[i] = Mathf.Clamp((crack * 0.75f + sub * punch * 0.6f + lp * tail * 0.55f) * env, -1f, 1f);
            }
            return data;
        }

        private static float[] Mechanical(float duration, int clicks)
        {
            int n = Mathf.RoundToInt(duration * Rate);
            float[] data = new float[n];
            System.Random rng = new System.Random(441);
            for (int c = 0; c < clicks; c++)
            {
                int start = (int)((c + 0.2f) / (clicks + 0.4f) * n);
                int len = Mathf.Min(900, n - start);
                for (int i = 0; i < len; i++)
                {
                    float env = Mathf.Exp(-i / 160f);
                    data[start + i] += (((float)rng.NextDouble() * 2f - 1f) * 0.5f +
                                        Mathf.Sin(2f * Mathf.PI * (1600f - i * 0.5f) * i / Rate) * 0.35f) * env * 0.5f;
                }
            }
            return data;
        }

        private static float[] Footstep()
        {
            int n = Mathf.RoundToInt(0.11f * Rate);
            float[] data = new float[n];
            System.Random rng = new System.Random(77);
            float lp = 0f;
            for (int i = 0; i < n; i++)
            {
                lp += (((float)rng.NextDouble() * 2f - 1f) - lp) * 0.09f;
                data[i] = lp * Mathf.Exp(-i / (n * 0.28f)) * 0.9f;
            }
            return data;
        }

        private static float[] Explosion()
        {
            int n = Mathf.RoundToInt(1.25f * Rate);
            float[] data = new float[n];
            System.Random rng = new System.Random(999);
            float lp = 0f, sub = 0f;
            for (int i = 0; i < n; i++)
            {
                float t = i / (float)Rate;
                float env = Mathf.Exp(-t * 3.1f);
                float noise = (float)rng.NextDouble() * 2f - 1f;
                lp += (noise - lp) * 0.045f;
                sub += (Mathf.Sin(2f * Mathf.PI * (68f - t * 30f) * t) - sub) * 0.12f;
                data[i] = Mathf.Clamp((lp * 1.6f + sub * 0.8f) * env, -1f, 1f);
            }
            return data;
        }

        private static float[] Tone(float duration, float startFreq, float endFreq, float gain)
        {
            int n = Mathf.RoundToInt(duration * Rate);
            float[] data = new float[n];
            float phase = 0f;
            for (int i = 0; i < n; i++)
            {
                float t = i / (float)n;
                float f = Mathf.Lerp(startFreq, endFreq, t);
                phase += 2f * Mathf.PI * f / Rate;
                data[i] = (Mathf.Sin(phase) * 0.75f + Mathf.Sin(phase * 2f) * 0.2f) * Mathf.Exp(-t * 4f) * gain;
            }
            return data;
        }

        private static float[] EngineLoop()
        {
            int n = Rate; // 1 second seamless harmonic loop
            float[] data = new float[n];
            for (int i = 0; i < n; i++)
            {
                float t = i / (float)n;
                float v = 0f;
                for (int h = 1; h <= 7; h++)
                    v += Mathf.Sin(2f * Mathf.PI * (42f * h) * t) / h;
                v += Mathf.Sin(2f * Mathf.PI * 84f * t) * 0.12f * Mathf.Sin(2f * Mathf.PI * 3f * t);
                data[i] = Mathf.Clamp(v * 0.16f, -1f, 1f);
            }
            return data;
        }

        private static float[] WindLoop(float lowpass, float gain)
        {
            int n = Rate;
            float[] data = new float[n];
            System.Random rng = new System.Random(313);
            float lp = 0f;
            for (int i = 0; i < n; i++)
            {
                lp += (((float)rng.NextDouble() * 2f - 1f) - lp) * lowpass;
                float swell = 0.75f + 0.25f * Mathf.Sin(2f * Mathf.PI * i / n);
                data[i] = lp * gain * swell;
            }
            return data;
        }

        private static float[] Fanfare()
        {
            int n = Mathf.RoundToInt(1.9f * Rate);
            float[] data = new float[n];
            float[] notes = { 392f, 523.25f, 659.25f, 784f };
            for (int k = 0; k < notes.Length; k++)
            {
                int start = Mathf.RoundToInt(k * 0.28f * Rate);
                int len = n - start;
                for (int i = 0; i < len; i++)
                {
                    float t = i / (float)Rate;
                    float env = Mathf.Exp(-t * 2.6f);
                    data[start + i] += (Mathf.Sin(2f * Mathf.PI * notes[k] * t) * 0.45f +
                                        Mathf.Sin(2f * Mathf.PI * notes[k] * 2f * t) * 0.15f) * env * 0.42f;
                }
            }
            return data;
        }

        private static float[] Music()
        {
            int n = Mathf.RoundToInt(12f * Rate);
            float[] data = new float[n];
            float[] chordRoot = { 110f, 98f, 130.81f, 87.31f };
            for (int bar = 0; bar < 4; bar++)
            {
                float root = chordRoot[bar];
                int start = Mathf.RoundToInt(bar * 3f * Rate);
                int len = Mathf.RoundToInt(3f * Rate);
                for (int i = 0; i < len; i++)
                {
                    float t = i / (float)Rate;
                    float env = Mathf.Sin(Mathf.PI * Mathf.Clamp01(i / (float)len)) * 0.55f + 0.15f;
                    float pad = Mathf.Sin(2f * Mathf.PI * root * t) * 0.3f +
                                Mathf.Sin(2f * Mathf.PI * root * 1.5f * t) * 0.2f +
                                Mathf.Sin(2f * Mathf.PI * root * 2f * t) * 0.12f;
                    float pulsePhase = (t * 2f) % 1f;
                    float pulse = Mathf.Sin(2f * Mathf.PI * root * 0.5f * t) * Mathf.Exp(-pulsePhase * 9f) * 0.28f;
                    data[start + i] += (pad + pulse) * env * 0.35f;
                }
            }
            return data;
        }
    }
}
