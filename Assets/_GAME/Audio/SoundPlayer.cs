using UnityEngine;
using UnityEngine.InputSystem;

namespace SignQuest.Audio
{
    /// <summary>
    /// The hidden object that owns the AudioSources: a pool for one-shots and two music sources that crossfade. Made by
    /// <see cref="Sound"/> the first time something plays; lives across scene loads.
    /// </summary>
    internal sealed class SoundPlayer : MonoBehaviour
    {
        private const int PoolSize = 12;
        private const float FadeSeconds = 0.6f;

        private SoundLibrary _lib;
        private AudioSource[] _sfx;
        private string[] _sfxKey;
        private readonly AudioSource[] _music = new AudioSource[2];
        private int _front;
        private SoundEntry _musicEntry;
        private float _fade = 1f;
        private float _backFrom;

        internal static SoundPlayer Create(SoundLibrary lib)
        {
            var go = new GameObject("[Sound]") { hideFlags = HideFlags.HideInHierarchy };
            DontDestroyOnLoad(go);
            var player = go.AddComponent<SoundPlayer>();
            player._lib = lib;
            return player;
        }

        private void Awake()
        {
            _sfx = new AudioSource[PoolSize];
            _sfxKey = new string[PoolSize];
            for (int i = 0; i < PoolSize; i++) _sfx[i] = NewSource(false);
            for (int i = 0; i < 2; i++) _music[i] = NewSource(true);
            ApplyMute();
        }

        private AudioSource NewSource(bool loop)
        {
            var s = gameObject.AddComponent<AudioSource>();
            s.playOnAwake = false;
            s.loop = loop;
            s.spatialBlend = 0f;
            s.volume = 0f;
            return s;
        }

        internal int ActiveOf(string key)
        {
            int n = 0;
            for (int i = 0; i < PoolSize; i++)
                if (_sfxKey[i] == key && _sfx[i].isPlaying) n++;
            return n;
        }

        internal void PlayOneShot(SoundEntry entry)
        {
            for (int i = 0; i < PoolSize; i++)
            {
                var s = _sfx[i];
                if (s.isPlaying) continue;
                s.clip = Pick(entry);
                s.volume = entry.Volume * _lib.SfxVolume;
                s.pitch = 1f + Random.Range(-entry.PitchJitter, entry.PitchJitter);
                s.Play();
                _sfxKey[i] = entry.Key;
                return;
            }
            // Pool full: the new sound is dropped, the ones already playing go on.
        }

        /// <summary>Crossfades to this entry's music; null or no clip fades to silence.</summary>
        internal void SetMusic(SoundEntry entry)
        {
            var clip = entry != null && entry.HasClip ? Pick(entry) : null;
            var front = _music[_front];
            _musicEntry = entry;
            if (clip != null && front.clip == clip && front.isPlaying) return;
            _backFrom = front.volume;
            _front = 1 - _front;
            var next = _music[_front];
            next.Stop();
            next.clip = clip;
            next.volume = 0f;
            if (clip != null) next.Play();
            _fade = 0f;
        }

        private float MusicTarget => (_musicEntry != null ? _musicEntry.Volume : 1f) * _lib.MusicVolume;

        private void Update()
        {
            var keyboard = Keyboard.current;
            if (keyboard != null && keyboard.f9Key.wasPressedThisFrame) Sound.Muted = !Sound.Muted;

            var front = _music[_front];
            var back = _music[1 - _front];
            if (_fade < 1f)
            {
                // Real time: the Sign Stance slow-motion must not stretch the fade.
                _fade = Mathf.Min(1f, _fade + Time.unscaledDeltaTime / FadeSeconds);
                back.volume = _backFrom * (1f - _fade);
                if (_fade >= 1f) back.Stop();
            }
            if (front.clip != null) front.volume = MusicTarget * _fade;
        }

        private void LateUpdate() => Sound.FlushSoft(this);

        internal void ApplyMute() => AudioListener.volume = Sound.Muted ? 0f : 1f;

        private void OnDestroy() => AudioListener.volume = 1f;

        private static AudioClip Pick(SoundEntry entry)
        {
            int count = 0;
            foreach (var c in entry.Clips)
                if (c != null) count++;
            int pick = Random.Range(0, count);
            foreach (var c in entry.Clips)
            {
                if (c == null) continue;
                if (pick-- == 0) return c;
            }
            return null;
        }
    }
}
