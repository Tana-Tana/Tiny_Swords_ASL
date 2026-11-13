using System;
using System.IO;
using Newtonsoft.Json;

namespace SignQuest.Game
{
    /// <summary>
    /// Reads and writes the one save file. A missing, empty, broken or other-version file means "no save" (the game
    /// starts new), never an exception. Writes go to a temp file first, so quitting mid-write keeps the old save.
    /// </summary>
    public sealed class SaveService
    {
        private readonly string _path;
        private readonly Action<string> _warn;

        public SaveService(string path, Action<string> warn = null)
        {
            _path = path;
            _warn = warn ?? (m => UnityEngine.Debug.LogWarning(m));
        }

        public string Path => _path;

        public bool TryLoad(SignCatalog catalog, out PlayerProgress progress)
        {
            progress = null;
            if (!File.Exists(_path)) return false;
            try
            {
                var data = JsonConvert.DeserializeObject<SaveData>(File.ReadAllText(_path));
                if (data == null) throw new InvalidDataException("empty file");
                if (data.Version != SaveData.CurrentVersion) throw new InvalidDataException("version " + data.Version);
                progress = PlayerProgress.FromSave(data, catalog);
                return true;
            }
            catch (Exception e)
            {
                _warn($"[Save] Could not read {_path} ({e.Message}); starting a new game");
                return false;
            }
        }

        public void Save(PlayerProgress progress)
        {
            Directory.CreateDirectory(System.IO.Path.GetDirectoryName(_path));
            string temp = _path + ".tmp";
            File.WriteAllText(temp, JsonConvert.SerializeObject(progress.ToSave(), Formatting.Indented));
            if (File.Exists(_path)) File.Replace(temp, _path, null);
            else File.Move(temp, _path);
        }

        public void Delete()
        {
            if (File.Exists(_path)) File.Delete(_path);
        }
    }
}
