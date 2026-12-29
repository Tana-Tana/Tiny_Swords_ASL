using System.Linq;
using SignQuest.UI;

namespace SignQuest.Game
{
    /// <summary>The Sign Book: every usable sign of the catalog, learned ones with medal, accuracy and review tag.</summary>
    public sealed class BookFlow
    {
        private readonly GameContext _ctx;
        private readonly SignBookScreen _screen;

        public BookFlow(GameContext ctx, SignBookScreen screen, PracticeFlow practice)
        {
            _ctx = ctx;
            _screen = screen;
            screen.SignPicked += entry =>
            {
                // Practice opened from the book: log lines say so.
                _ctx.Source = "book";
                _ctx.Progress.Place = "Sổ Ký Hiệu";
                practice.OpenSingle(entry.Glyph);
            };
            screen.LockedPicked += entry => Toast.Show(SignBookModel.LockedMeaning(entry));
            practice.Closed += () =>
            {
                if (_screen.IsOpen) _screen.Show(BuildModel());
            };
        }

        public void Open()
        {
            _screen.Show(BuildModel());
            _ctx.Events.Raise("book:open");
        }

        public SignBookModel BuildModel()
        {
            var usable = _ctx.Catalog.Usable().ToList();
            var model = new SignBookModel
            {
                Tab = SignBookTab.Words,
                LetterTotal = usable.Count(s => s.Kind == SignKind.Letter),
                WordTotal = usable.Count(s => s.Kind == SignKind.Word),
            };
            foreach (var info in usable)
            {
                var s = _ctx.Progress.Get(info.Glyph);
                bool learned = s != null && s.Learned;
                model.Entries.Add(new SignBookEntry
                {
                    Kind = info.Kind,
                    Glyph = info.Glyph,
                    Meaning = (info.Meaning ?? info.Glyph).Trim('“', '”'),
                    Learned = learned,
                    Medal = Mastery.Medal(s),
                    Accuracy = learned && s.Attempts > 0 ? s.Accuracy : -1,
                    ReviewTag = Mastery.ReviewTag(s),
                    SeenAt = string.IsNullOrEmpty(info.SeenAt) ? "nơi chưa khám phá" : info.SeenAt,
                    LearnedOrder = s?.LearnedOrder ?? 0,
                });
            }
            return model;
        }
    }
}
