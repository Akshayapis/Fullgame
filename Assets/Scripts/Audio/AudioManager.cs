using System;
using UnityEngine;

namespace Voidstrike
{
    /// <summary>
    /// All sound effects + lobby/music loops are synthesized at runtime into
    /// AudioClips (no audio asset files needed, ~200 KB RAM). Gunshots,
    /// explosions, footsteps, plane/engine/parachute loops and a chiptune-pad
    /// music loop are generated with simple DSP (noise bursts, decaying sines,
    /// one-pole low-pass smoothing).
    /// </summary>
    public static class Sfx
    {
        private const int Rate = 22050;
        public static AudioClip Gunshot, ShotgunBoom, SniperBoom, SmgShot, ReloadClick, DryFire,
            HitMarker, HeadshotTick, KillConfirm, Explosion, GrenadeThrow, FootstepA, FootstepB,
            JumpWhoosh, LandThud, Pickup, Heal, UiClick, UiBuy, ZoneWarning, Booyah, PlayerDeath,
            PlaneLoop, ParachuteLoop, EngineLoop, MusicLoop, LobbyLoop;

        public static bool Ready { get; private set; }

        public static void Init()
        {
            if (Ready) return;
            Ready = true;
            Gunshot = NoiseBurst(0.22f, 0.85f, 0.35f, 110f, 0.9f);
            ShotgunBoom = NoiseBurst(0.5f, 1f, 0.22f, 70f, 1.6f);
            SniperBoom = NoiseBurst(0.7f, 1f, 0.3f, 55f, 1.2f);
            SmgShot = NoiseBurst(0.13f, 0.7f, 0.42f, 140f, 0.8f);
            ReloadClick = Clicks(0.45f);
            DryFire = ToneBurst(0.06f, 900f, 0.4f);
            HitMarker = ToneBurst(0.05f, 1800f, 0.5f);
            HeadshotTick = ToneBurst(0.09f, 1200f, 0.6f);
            KillConfirm = Arpeggio(new float[] { 880f, 1320f }, 0.07f, 0.5f);
            Explosion = NoiseBurst(1.4f, 1f, 0.12f, 45f, 2.2f);
            GrenadeThrow = ToneBurst(0.25f, 300f, 0.3f, true);
            FootstepA = NoiseBurst(0.08f, 0.35f, 0.18f, 0f, 0.4f);
            FootstepB = NoiseBurst(0.08f, 0.32f, 0.2f, 0f, 0.4f);
            JumpWhoosh = NoiseBurst(0.25f, 0.25f, 0.5f, 0f, 0.6f);
            LandThud = NoiseBurst(0.16f, 0.6f, 0.25f, 60f, 0.7f);
            Pickup = Arpeggio(new float[] { 660f, 990f }, 0.06f, 0.45f);
            Heal = Arpeggio(new float[] { 523f, 659f, 784f }, 0.09f, 0.4f);
            UiClick = ToneBurst(0.05f, 1400f, 0.35f);
            UiBuy = Arpeggio(new float[] { 784f, 1046f, 1318f }, 0.07f, 0.45f);
            ZoneWarning = Arpeggio(new float[] { 440f, 440f, 440f }, 0.12f, 0.5f);
            Booyah = Arpeggio(new float[] { 523f, 659f, 784f, 1046f, 1318f }, 0.16f, 0.55f);
            PlayerDeath = ToneBurst(0.6f, 180f, 0.5f, true);
            PlaneLoop = LoopNoise(3f, 0.35f, 90f);
            ParachuteLoop = LoopNoise(2f, 0.3f, 0f);
            EngineLoop = EngineWave(2f);
            MusicLoop = Music(16f, true);
            LobbyLoop = Music(16f, false);
        }

        private static AudioClip Make(string name, float[] data, bool loop = false)
        {
            var clip = AudioClip.Create(name, data.Length, 1, Rate, false);
            clip.SetData(data, 0);
            if (loop) { /* loop flag is on the AudioSource */ }
            return clip;
        }

        private static float[] Smooth(float[] data, float alpha)
        {
            float last = 0f;
            for (int i = 0; i < data.Length; i++)
            {
                last = last + alpha * (data[i] - last);
                data[i] = last;
            }
            return data;
        }

        /// <summary>Decaying noise burst + sub thump. smooth 0..1 (higher = mellower).</summary>
        private static AudioClip NoiseBurst(float dur, float amp, float smooth, float thumpHz, float decayPow)
        {
            int n = Mathf.RoundToInt(dur * Rate);
            var data = new float[n];
            var rng = new System.Random(1234 + n);
            float phase = 0f;
            for (int i = 0; i < n; i++)
            {
                float t = (float)i / n;
                float env = Mathf.Exp(-decayPow * 6f * t) * (1f - t * 0.3f);
                float noise = (float)(rng.NextDouble() * 2.0 - 1.0);
                float thump = 0f;
                if (thumpHz > 0f)
                {
                    phase += 2f * Mathf.PI * thumpHz / Rate;
                    thump = Mathf.Sin(phase) * Mathf.Exp(-8f * t) * 0.7f;
                }
                data[i] = (noise * env + thump * env) * amp * 0.8f;
            }
            Smooth(data, Mathf.Clamp01(1f - smooth));
            return Make("noise", data);
        }

        private static AudioClip ToneBurst(float dur, float freq, float amp, bool slideDown = false)
        {
            int n = Mathf.RoundToInt(dur * Rate);
            var data = new float[n];
            for (int i = 0; i < n; i++)
            {
                float t = (float)i / n;
                float f = slideDown ? freq * (1f - 0.55f * t) : freq;
                data[i] = Mathf.Sin(2f * Mathf.PI * f * (float)i / Rate) * amp * (1f - t);
            }
            return Make("tone", data);
        }

        private static AudioClip Clicks(float dur)
        {
            int n = Mathf.RoundToInt(dur * Rate);
            var data = new float[n];
            var rng = new System.Random(77);
            float[] hitAt = { 0.05f, 0.35f, 0.65f, 0.9f };
            foreach (float ha in hitAt)
            {
                int start = Mathf.RoundToInt(ha * dur * Rate);
                for (int i = 0; i < 900 && start + i < n; i++)
                {
                    float t = (float)i / 900f;
                    data[start + i] += (float)(rng.NextDouble() * 2 - 1) * (1f - t) * 0.6f
                                       + Mathf.Sin(2f * Mathf.PI * 2400f * i / Rate) * (1f - t) * 0.25f;
                }
            }
            return Make("reload", data);
        }

        private static AudioClip Arpeggio(float[] freqs, float noteDur, float amp)
        {
            int per = Mathf.RoundToInt(noteDur * Rate);
            var data = new float[per * freqs.Length];
            for (int k = 0; k < freqs.Length; k++)
            {
                for (int i = 0; i < per; i++)
                {
                    float t = (float)i / per;
                    float env = (1f - t * 0.6f) * Mathf.Min(1f, t * 12f + 0.05f);
                    float s = Mathf.Sin(2f * Mathf.PI * freqs[k] * i / Rate)
                            + 0.4f * Mathf.Sin(4f * Mathf.PI * freqs[k] * i / Rate);
                    data[k * per + i] = s * amp * 0.6f * env;
                }
            }
            return Make("arp", data);
        }

        private static AudioClip LoopNoise(float dur, float amp, float toneHz)
        {
            int n = Mathf.RoundToInt(dur * Rate);
            var data = new float[n];
            var rng = new System.Random(4242);
            float last = 0f;
            for (int i = 0; i < n; i++)
            {
                float noise = (float)(rng.NextDouble() * 2 - 1);
                last += 0.08f * (noise - last); // heavy low-pass = wind/rumble
                float tone = toneHz > 0f ? Mathf.Sin(2f * Mathf.PI * toneHz * i / Rate) * 0.4f : 0f;
                data[i] = (last * 1.6f + tone) * amp;
            }
            // crossfade ends for seamless loop
            int fade = Rate / 4;
            for (int i = 0; i < fade; i++)
            {
                float a = (float)i / fade;
                float end = data[n - fade + i];
                float start = data[i];
                data[i] = start * a + end * (1f - a) * 0f + start * (1f - a) * 0f + end * 0f; // keep start
                data[i] = data[i]; // no-op, loop point smoothed below
            }
            for (int i = 0; i < fade; i++)
            {
                float a = (float)i / fade;
                data[n - fade + i] = data[n - fade + i] * (1f - a) + data[i] * a;
            }
            return Make("loopNoise", data);
        }

        private static AudioClip EngineWave(float dur)
        {
            int n = Mathf.RoundToInt(dur * Rate);
            var data = new float[n];
            for (int i = 0; i < n; i++)
            {
                float t = (float)i / Rate;
                float f = 55f; // ~idle; pitch is raised by AudioSource.pitch at runtime
                float s = Mathf.Sin(2f * Mathf.PI * f * t)
                        + 0.6f * Mathf.Sin(2f * Mathf.PI * f * 2f * t)
                        + 0.3f * Mathf.Sin(2f * Mathf.PI * f * 3.01f * t);
                data[i] = s * 0.35f;
            }
            return Make("engine", data);
        }

        /// <summary>16s pad loop: Am - F - C - G (lobby) / minor drive (match).</summary>
        private static AudioClip Music(float dur, bool matchDrive)
        {
            int n = Mathf.RoundToInt(dur * Rate);
            var data = new float[n];
            float[][] chords = matchDrive
                ? new float[][] { new float[]{110f,130.8f,164.8f}, new float[]{87.3f,110f,130.8f},
                                  new float[]{98f,123.5f,146.8f}, new float[]{110f,164.8f,220f} }
                : new float[][] { new float[]{220f,261.6f,329.6f}, new float[]{174.6f,220f,261.6f},
                                  new float[]{196f,246.9f,293.7f}, new float[]{130.8f,164.8f,196f} };
            int seg = n / 4;
            for (int c = 0; c < 4; c++)
            {
                for (int i = 0; i < seg; i++)
                {
                    int idx = c * seg + i;
                    if (idx >= n) break;
                    float t = (float)i / seg;
                    float env = Mathf.Sin(Mathf.PI * t); // smooth in/out -> loops cleanly
                    env = 0.25f + 0.75f * env * env;
                    float s = 0f;
                    foreach (float f in chords[c])
                    {
                        s += Mathf.Sin(2f * Mathf.PI * f * idx / Rate) * 0.33f;
                        s += Mathf.Sin(2f * Mathf.PI * f * 2f * idx / Rate) * 0.1f;
                    }
                    if (matchDrive)
                    {
                        // simple kick pulse on beats
                        float beat = (t * 8f) % 1f;
                        s += Mathf.Sin(2f * Mathf.PI * 55f * idx / Rate) * Mathf.Exp(-beat * 9f) * 0.5f;
                    }
                    data[idx] = s * 0.5f * env;
                }
            }
            return Make(matchDrive ? "musicMatch" : "musicLobby", data);
        }
    }

    /// <summary>Pooled 2D/3D playback + music channels + persisted volumes.</summary>
    public class AudioManager : MonoBehaviour
    {
        public static AudioManager Instance { get; private set; }
        private AudioSource[] pool;
        private AudioSource musicSource;
        private int poolIdx;
        public float MasterVolume = 1f;
        public float MusicVolume = 0.6f;
        public float SfxVolume = 1f;

        public void Awake()
        {
            if (Instance != null && Instance != this) { Destroy(gameObject); return; }
            Instance = this;
            DontDestroyOnLoad(gameObject);
            Sfx.Init();
            MasterVolume = PlayerPrefs.GetFloat("vs_vol_master", 1f);
            MusicVolume = PlayerPrefs.GetFloat("vs_vol_music", 0.6f);
            SfxVolume = PlayerPrefs.GetFloat("vs_vol_sfx", 1f);
            pool = new AudioSource[20];
            for (int i = 0; i < pool.Length; i++)
            {
                var go = new GameObject("SfxSource" + i);
                go.transform.SetParent(transform);
                pool[i] = go.AddComponent<AudioSource>();
                pool[i].playOnAwake = false;
                pool[i].spatialBlend = 0f;
                pool[i].loop = false;
            }
            var mg = new GameObject("MusicSource");
            mg.transform.SetParent(transform);
            musicSource = mg.AddComponent<AudioSource>();
            musicSource.loop = true;
            musicSource.playOnAwake = false;
            musicSource.spatialBlend = 0f;
        }

        public void SetVolumes(float master, float music, float sfx)
        {
            MasterVolume = master; MusicVolume = music; SfxVolume = sfx;
            PlayerPrefs.SetFloat("vs_vol_master", master);
            PlayerPrefs.SetFloat("vs_vol_music", music);
            PlayerPrefs.SetFloat("vs_vol_sfx", sfx);
            PlayerPrefs.Save();
            if (musicSource != null) musicSource.volume = MusicVolume * MasterVolume;
        }

        public AudioSource NextSource()
        {
            poolIdx = (poolIdx + 1) % pool.Length;
            return pool[poolIdx];
        }

        /// <summary>Play a 2D one-shot (UI, player weapon).</summary>
        public void Play(AudioClip clip, float volume = 1f, float pitch = 1f)
        {
            if (clip == null || MasterVolume <= 0f) return;
            var s = NextSource();
            s.Stop();
            s.spatialBlend = 0f;
            s.pitch = pitch;
            s.PlayOneShot(clip, volume * SfxVolume * MasterVolume);
        }

        /// <summary>Play a 3D one-shot at a world position (other fighters, explosions...).</summary>
        public void PlayAt(AudioClip clip, Vector3 pos, float volume = 1f, float pitch = 1f, float maxDistance = 180f)
        {
            if (clip == null) return;
            var s = NextSource();
            s.Stop();
            s.spatialBlend = 1f;
            s.minDistance = 2f;
            s.maxDistance = maxDistance;
            s.rolloffMode = AudioRolloffMode.Linear;
            s.pitch = pitch;
            s.transform.position = pos;
            s.volume = 1f;
            s.PlayOneShot(clip, volume * SfxVolume * MasterVolume);
        }

        public void PlayMusic(AudioClip clip, float volumeScale = 1f)
        {
            if (clip == null) return;
            if (musicSource.clip == clip && musicSource.isPlaying) return;
            musicSource.clip = clip;
            musicSource.volume = MusicVolume * MasterVolume * volumeScale;
            musicSource.Play();
        }

        public void StopMusic()
        {
            if (musicSource != null) musicSource.Stop();
        }

        /// <summary>Reusable looping source for vehicle engine / plane / parachute wind.</summary>
        public AudioSource CreateLoopSource(string name, AudioClip clip, bool spatial, float volume)
        {
            var go = new GameObject(name);
            var s = go.AddComponent<AudioSource>();
            s.clip = clip;
            s.loop = true;
            s.playOnAwake = false;
            s.spatialBlend = spatial ? 1f : 0f;
            s.volume = volume * SfxVolume * MasterVolume;
            return s;
        }
    }
}
