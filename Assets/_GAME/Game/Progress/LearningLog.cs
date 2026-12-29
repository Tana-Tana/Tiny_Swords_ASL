using System;
using System.Globalization;
using System.IO;
using System.Text;
using SignQuest.UI;

namespace SignQuest.Game
{
    /// <summary>
    /// The learning log: one JSON line per learned sign, attempt or "model got it wrong" report, appended to one file
    /// per player across runs (separate from the save). It is both the player's learning data and a real-world
    /// confusion matrix for retraining.
    /// </summary>
    public sealed class LearningLog
    {
        private readonly string _path;
        private readonly Action<string> _warn;
        private PlayerProgress _progress;
        private Func<string> _quest = () => "";
        private Func<string> _source = () => "";

        public LearningLog(string path, Action<string> warn = null)
        {
            _path = path;
            _warn = warn ?? (m => UnityEngine.Debug.LogWarning(m));
        }

        public string Path => _path;

        /// <summary>Logs every sign <paramref name="progress"/> learns and every attempt it records.</summary>
        public void Attach(PlayerProgress progress, Func<string> quest, Func<string> source)
        {
            if (_progress != null)
            {
                _progress.Learned -= OnLearned;
                _progress.Recorded -= OnRecorded;
            }
            _progress = progress;
            _quest = quest ?? (() => "");
            _source = source ?? (() => "");
            progress.Learned += OnLearned;
            progress.Recorded += OnRecorded;
        }

        /// <summary>The player said the model got it wrong: kept for retraining.</summary>
        public void Report(string target, string seen)
        {
            var kind = _progress?.Get(target)?.Kind ?? (target != null && target.Length == 1 ? SignKind.Letter : SignKind.Word);
            Append(Line(DateTime.Now, "report", _progress?.Place, _quest(), _source(), target, kind,
                new SignAttempt { Result = AttemptResult.Uncertain, Seen = seen }));
        }

        private void OnLearned(string glyph, SignStats s) =>
            Append(Line(DateTime.Now, "learned", _progress.Place, _quest(), _source(), glyph, s.Kind, null));

        private void OnRecorded(string glyph, SignAttempt a) =>
            Append(Line(DateTime.Now, "attempt", _progress.Place, _quest(), _source(), glyph,
                _progress.Get(glyph)?.Kind ?? SignKind.Word, a));

        public static string Line(DateTime time, string type, string place, string quest, string source, string target,
            SignKind kind, SignAttempt a)
        {
            var sb = new StringBuilder("{");
            Field(sb, "time", time.ToString("yyyy-MM-ddTHH:mm:ss.fff", CultureInfo.InvariantCulture));
            Field(sb, "type", type);
            Field(sb, "place", place);
            Field(sb, "quest", quest);
            Field(sb, "source", source);
            Field(sb, "target", target);
            Field(sb, "kind", kind == SignKind.Letter ? "letter" : "word");
            if (a != null)
            {
                Field(sb, "result", a.Result.ToString().ToLowerInvariant());
                Field(sb, "seen", a.Seen ?? "");
                if (a.Score != null)
                {
                    Number(sb, "score", a.Score.Score);
                    Number(sb, "confidence", a.Score.Confidence);
                    Number(sb, "stability", a.Score.Stability);
                    Number(sb, "speed", a.Score.Speed);
                }
            }
            sb.Length--; // trailing comma
            sb.Append('}');
            return sb.ToString();
        }

        private void Append(string line)
        {
            if (string.IsNullOrEmpty(_path)) return;
            try
            {
                Directory.CreateDirectory(System.IO.Path.GetDirectoryName(_path));
                File.AppendAllText(_path, line + "\n");
            }
            catch (Exception e)
            {
                _warn("[Log] Could not write the learning log: " + e.Message);
            }
        }

        private static void Field(StringBuilder sb, string key, string value)
        {
            sb.Append('"').Append(key).Append("\":\"");
            foreach (char c in value ?? "")
            {
                if (c == '"' || c == '\\') sb.Append('\\');
                if (c < ' ') continue;
                sb.Append(c);
            }
            sb.Append("\",");
        }

        private static void Number(StringBuilder sb, string key, float value) =>
            sb.Append('"').Append(key).Append("\":").Append(value.ToString("0.###", CultureInfo.InvariantCulture)).Append(',');
    }
}
