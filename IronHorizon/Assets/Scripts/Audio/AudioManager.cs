using System.Collections.Generic;
using UnityEngine;
using IronHorizon.Core;
using IronHorizon.Progression;

namespace IronHorizon.Audio
{
    /// <summary>Pooled 3D sound playback, engine/ambience loops and background music.</summary>
    public class AudioManager : MonoSingleton<AudioManager>
    {
        private const int PoolSize = 24;
        private readonly List<AudioSource> _pool = new List<AudioSource>();
        private readonly Dictionary<SoundId, float> _lastPlayed = new Dictionary<SoundId, float>();
        private AudioSource _musicSource;
        private AudioSource _ambientSource;
        private AudioSource _engineSource;
        private float _masterVolume = 1f;
        private float _musicVolume = 0.6f;

        protected override bool PersistAcrossScenes { get { return true; } }

        protected override void Awake()
        {
            base.Awake();
            GameObject holder = new GameObject("AudioPool");
            holder.transform.SetParent(transform, false);
            for (int i = 0; i < PoolSize; i++)
            {
                AudioSource src = holder.AddComponent<AudioSource>();
                src.playOnAwake = false;
                src.spatialBlend = 1f;
                src.maxDistance = 120f;
                src.rolloffMode = AudioRolloffMode.Linear;
                src.priority = 128;
                _pool.Add(src);
            }
            _musicSource = holder.AddComponent<AudioSource>();
            _musicSource.playOnAwake = false;
            _musicSource.loop = true;
            _musicSource.spatialBlend = 0f;
            _musicSource.priority = 256;

            _ambientSource = holder.AddComponent<AudioSource>();
            _ambientSource.playOnAwake = false;
            _ambientSource.loop = true;
            _ambientSource.spatialBlend = 0f;
            _ambientSource.volume = 0.18f;

            _engineSource = holder.AddComponent<AudioSource>();
            _engineSource.playOnAwake = false;
            _engineSource.loop = true;
            _engineSource.spatialBlend = 0.35f;
            _engineSource.pitch = 0.8f;

            ProfileManager profile = ServiceLocator.Get<ProfileManager>();
            if (profile != null) ApplyProfileVolumes(profile.Data.masterVolume, profile.Data.musicVolume);
        }

        public void ApplyProfileVolumes(float master, float music)
        {
            _masterVolume = Mathf.Clamp01(master);
            _musicVolume = Mathf.Clamp01(music);
            if (_musicSource != null) _musicSource.volume = _masterVolume * _musicVolume * 0.45f;
            if (_ambientSource != null) _ambientSource.volume = _masterVolume * 0.15f;
        }

        public void PlayMusic()
        {
            if (_musicSource.clip == null) _musicSource.clip = ProceduralAudio.Get(SoundId.Music);
            _musicSource.volume = _masterVolume * _musicVolume * 0.45f;
            if (!_musicSource.isPlaying) _musicSource.Play();
        }

        public void StopMusic()
        {
            if (_musicSource.isPlaying) _musicSource.Stop();
        }

        public void SetAmbience(SoundId id)
        {
            _ambientSource.clip = ProceduralAudio.Get(id);
            _ambientSource.volume = _masterVolume * 0.15f;
            _ambientSource.Play();
        }

        public void StopAmbience() { _ambientSource.Stop(); }

        public void SetEngine(float speedNormalized, bool active)
        {
            if (!active)
            {
                if (_engineSource.isPlaying) _engineSource.Stop();
                return;
            }
            if (_engineSource.clip == null) _engineSource.clip = ProceduralAudio.Get(SoundId.VehicleEngine);
            _engineSource.pitch = 0.75f + Mathf.Clamp01(speedNormalized) * 1.15f;
            _engineSource.volume = _masterVolume * (0.16f + Mathf.Clamp01(speedNormalized) * 0.18f);
            if (!_engineSource.isPlaying) _engineSource.Play();
        }

        public void Play(SoundId id, Vector3 worldPosition, float volume = 1f, float minGap = 0f)
        {
            if (minGap > 0f)
            {
                float last;
                if (_lastPlayed.TryGetValue(id, out last) && Time.time - last < minGap) return;
                _lastPlayed[id] = Time.time;
            }
            AudioSource src = FindFreeSource(worldPosition);
            if (src == null) return;
            src.clip = ProceduralAudio.Get(id);
            src.volume = Mathf.Clamp01(volume * _masterVolume);
            src.Play();
        }

        public void Play2D(SoundId id, float volume = 1f)
        {
            AudioSource src = FindFreeSource(Vector3.zero);
            if (src == null) return;
            src.spatialBlend = 0f;
            src.clip = ProceduralAudio.Get(id);
            src.volume = Mathf.Clamp01(volume * _masterVolume);
            src.Play();
        }

        private AudioSource FindFreeSource(Vector3 position)
        {
            AudioSource best = null;
            for (int i = 0; i < _pool.Count; i++)
            {
                AudioSource s = _pool[i];
                s.spatialBlend = 1f;
                if (!s.isPlaying) { best = s; break; }
                if (best == null || (s.transform.position - position).sqrMagnitude > (best.transform.position - position).sqrMagnitude)
                    best = s;
            }
            if (best != null) best.transform.position = position;
            return best;
        }
    }
}
