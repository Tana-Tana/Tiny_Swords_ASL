using System.Runtime.CompilerServices;
using UnityEngine;

namespace SignQuest.Audio
{
    /// <summary>
    /// Plays the game's sounds by key (<see cref="SoundKeys"/>). Safe to call from anywhere at any time: a key with no
    /// clip, no <see cref="SoundLibrary"/>, edit mode or a quitting game all just stay silent, without logging.
    /// Background music is a stack of contexts (<see cref="Music"/> sets the base, Push/Pop add and remove layers).
    /// </summary>
    public static class Sound
    {
        // Own "playing" flag: native APIs (Application.isPlaying, Time, AudioListener) are only touched once it is set,
        // so the tests can run outside Unity.
        private static bool _live;
        private static bool _muted;
        private static SoundPlayer _player;
        private static readonly SfxGate Gate = new SfxGate();

        internal static MusicStack Stack { get; } = new MusicStack();
        internal static bool HasPlayer => !ReferenceEquals(_player, null);

        /// <summary>All sound off (F9). Music keeps its place and comes back when unmuted.</summary>
        public static bool Muted
        {
            get => _muted;
            set
            {
                _muted = value;
                if (_live && _player != null) _player.ApplyMute();
            }
        }

        /// <summary>Play mode starts without a domain reload here: statics must be cleared by hand.</summary>
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        internal static void ResetStatics()
        {
            _live = false;
            _muted = false;
            _player = null;
            Stack.Reset(null);
            Gate.Clear();
            SoundLibrary.ClearCache();
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void Begin()
        {
            _live = true;
            Application.quitting -= Stop;
            Application.quitting += Stop;
        }

        private static void Stop() => _live = false;

        public static void Play(string key)
        {
            if (string.IsNullOrEmpty(key) || _muted || !_live) return;
            PlayLive(key);
        }

        // Kept out of Play: a method that calls a native API cannot even be compiled outside Unity.
        [MethodImpl(MethodImplOptions.NoInlining)]
        private static void PlayLive(string key)
        {
            var lib = SoundLibrary.Load();
            var entry = lib != null ? lib.Find(key) : null;
            if (entry == null || !entry.HasClip) return;
            var player = Player(lib);
            if (Gate.Submit(key, Time.unscaledTime, player.ActiveOf(key))) player.PlayOneShot(entry);
        }

        /// <summary>End of frame (from the player's LateUpdate): plays the soft sounds nothing else drowned out.</summary>
        internal static void FlushSoft(SoundPlayer player)
        {
            if (!_live || !Gate.HasPending) return;
            var ready = Gate.Flush(Time.unscaledTime, player.ActiveOf);
            if (_muted || ready.Count == 0) return;
            var lib = SoundLibrary.Load();
            if (lib == null) return;
            foreach (var key in ready)
            {
                var entry = lib.Find(key);
                if (entry != null && entry.HasClip) player.PlayOneShot(entry);
            }
        }

        /// <summary>Starts over from this base music (drops every pushed context).</summary>
        public static void Music(string key)
        {
            if (Stack.Reset(key)) ApplyMusic();
        }

        public static void PushMusic(string key)
        {
            if (Stack.Push(key)) ApplyMusic();
        }

        public static void PopMusic(string key)
        {
            if (Stack.Pop(key)) ApplyMusic();
        }

        private static void ApplyMusic()
        {
            if (!_live) return;
            var lib = SoundLibrary.Load();
            if (lib == null) return;
            Player(lib).SetMusic(lib.Find(Stack.Top));
        }

        private static SoundPlayer Player(SoundLibrary lib)
        {
            if (_player != null) return _player;
            _player = SoundPlayer.Create(lib);
            _player.SetMusic(lib.Find(Stack.Top));
            return _player;
        }
    }
}
