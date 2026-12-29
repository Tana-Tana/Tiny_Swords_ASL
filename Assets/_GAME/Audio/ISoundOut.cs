namespace SignQuest.Audio
{
    /// <summary>Where game code sends its sounds; tests swap in a recorder.</summary>
    public interface ISoundOut
    {
        void Play(string key);
        void Music(string key);
        void PushMusic(string key);
        void PopMusic(string key);
    }

    /// <summary>The real output: forwards to <see cref="Sound"/>.</summary>
    public sealed class SoundOut : ISoundOut
    {
        public static readonly SoundOut Instance = new SoundOut();

        private SoundOut() { }

        public void Play(string key) => Sound.Play(key);
        public void Music(string key) => Sound.Music(key);
        public void PushMusic(string key) => Sound.PushMusic(key);
        public void PopMusic(string key) => Sound.PopMusic(key);
    }
}
