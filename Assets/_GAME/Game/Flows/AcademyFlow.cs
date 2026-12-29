using System;
using System.Collections.Generic;
using System.Linq;
using SignQuest.UI;

namespace SignQuest.Game
{
    public sealed class AcademyRequest
    {
        public string[] LessonSet = Array.Empty<string>();
        public string Title = "HỌC VIỆN";
        public string Teacher;
        /// <summary>Raised whenever the board opens with every sign of the set learned.</summary>
        public string EventId;
    }

    /// <summary>
    /// Học Viện: the lesson board. New signs are taught in order through <see cref="LessonFlow"/> (first-time reward);
    /// review opens free practice, which pays nothing.
    /// </summary>
    public sealed class AcademyFlow
    {
        private readonly GameContext _ctx;
        private readonly AcademyScreen _screen;
        private readonly LessonFlow _lessons;
        private readonly PracticeFlow _practice;
        private AcademyRequest _request;
        private bool _practising;

        public AcademyFlow(GameContext ctx, AcademyScreen screen, LessonFlow lessons, PracticeFlow practice)
        {
            _ctx = ctx;
            _screen = screen;
            _lessons = lessons;
            _practice = practice;
            screen.NewPicked += OnNewPicked;
            screen.ReviewPicked += OnReviewPicked;
            screen.Closed += _ =>
            {
                if (!_practising) _request = null;
            };
            practice.Closed += () =>
            {
                if (!_practising) return;
                _practising = false;
                Refresh();
            };
        }

        public static AcademyModel BuildModel(IReadOnlyList<string> lessonSet, SignCatalog catalog, PlayerProgress progress,
            SignQueue queue, string title, string teacher)
        {
            var set = (lessonSet ?? Array.Empty<string>()).Where(catalog.IsUsable).Select(g => catalog.Find(g)).ToList();
            var model = new AcademyModel { Title = title, Teacher = teacher, NextGlyph = queue.NextNewSign(set.Select(s => s.Glyph)) };
            foreach (var sign in set)
            {
                var stats = progress.Get(sign.Glyph);
                bool learned = stats != null && stats.Learned;
                var entry = new SignBookEntry
                {
                    Kind = sign.Kind,
                    Glyph = sign.Glyph,
                    Meaning = (sign.Meaning ?? sign.Glyph).Trim('“', '”'),
                    // New cards show their letter too (the board says what will be taught).
                    Learned = true,
                    Medal = learned ? Mastery.Medal(stats) : SignMedal.None,
                    Accuracy = learned && stats.Attempts > 0 ? stats.Accuracy : -1,
                    ReviewTag = learned ? Mastery.ReviewTag(stats) : sign.Glyph == model.NextGlyph ? AcademyModel.NextTag : "",
                    LearnedOrder = stats?.LearnedOrder ?? 0,
                };
                (learned ? model.Review : model.New).Add(entry);
            }
            return model;
        }

        /// <summary>Every usable sign of the set is in the book.</summary>
        public static bool IsComplete(IReadOnlyList<string> lessonSet, SignCatalog catalog, PlayerProgress progress) =>
            (lessonSet ?? Array.Empty<string>()).Where(catalog.IsUsable).All(progress.Contains);

        public void Open(AcademyRequest request)
        {
            _request = request;
            _practising = false;
            Refresh();
        }

        private void Refresh()
        {
            if (_request == null) return;
            _screen.Show(BuildModel(_request.LessonSet, _ctx.Catalog, _ctx.Progress, _ctx.Queue, _request.Title, _request.Teacher));
            if (IsComplete(_request.LessonSet, _ctx.Catalog, _ctx.Progress)) _ctx.Events.Raise(_request.EventId);
        }

        private void OnNewPicked(SignBookEntry entry)
        {
            var model = _screen.Model;
            if (_request == null || model == null) return;
            if (entry.Glyph != model.NextGlyph)
            {
                Toast.Show(string.IsNullOrEmpty(model.NextGlyph) ? "Đã học hết bộ chữ này" : $"Học {model.NextGlyph} trước đã");
                return;
            }
            string who = string.IsNullOrEmpty(_request.Teacher) ? "Học Viện" : _request.Teacher;
            _lessons.Require(entry.Glyph, $"{who} dạy chữ {entry.Glyph}. Ký đúng 3 lần để thêm vào Sổ.", Refresh, Refresh);
        }

        private void OnReviewPicked(SignBookEntry entry)
        {
            if (_request == null) return;
            _practising = true;
            _ctx.Source = "academy";
            _practice.OpenSingle(entry.Glyph);
        }
    }
}
