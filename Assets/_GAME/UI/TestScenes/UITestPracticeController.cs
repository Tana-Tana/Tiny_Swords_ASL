using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

namespace SignQuest.UI.TestScenes
{
    /// <summary>
    /// UITest_Practice: P starts a station round on T as drawn in Station.dc.html (turn 5 of 10); B opens the Sign
    /// Book and a card click practices that one sign. Keys stand in for the recognizer. No webcam or model server
    /// needed; sample videos come from the <see cref="SignVideoLibrary"/>.
    /// </summary>
    public sealed class UITestPracticeController : MonoBehaviour
    {
        private const string StationSubtitle = "Làng (33, 37) · lượt luyện hôm nay, chỉ lấy từ Sổ";
        private const string BookSubtitle = "Mở từ Sổ · luyện tự do, không giới hạn lượt";

        [SerializeField] private HudExploreScreen hud;
        [SerializeField] private SignBookScreen book;
        [SerializeField] private PracticeScreen practice;
        [SerializeField] private SignVideoLibrary library;
        [SerializeField] private GameObject help;

        private SignBookModel _book;
        private PracticeModel _model;

        /// <summary>T at turn 5 of today's round, as in Station.dc.html.</summary>
        public PracticeModel StationSample()
        {
            var model = SignT(PracticeSource.Station, StationSubtitle);
            model.Phases = new List<PracticePhase>
            {
                Phase("Khởi động", AttemptResult.Ok, AttemptResult.Ok),
                Phase("Ôn điểm yếu", AttemptResult.Ok, AttemptResult.Wrong, AttemptResult.Next, AttemptResult.Empty),
                Phase("Ôn đến hạn", AttemptResult.Empty, AttemptResult.Empty),
                Phase("Kiểm tra nhanh", AttemptResult.Empty, AttemptResult.Empty),
            };
            model.Phases[3].HidesVideo = true;
            return model;
        }

        private PracticeModel SignT(PracticeSource source, string subtitle)
        {
            var model = new PracticeModel
            {
                Source = source,
                Subtitle = subtitle,
                ExpToday = 90, ExpCap = 150, CoinToday = 24, CoinCap = 40,
                Sign = new SignLessonInfo
                {
                    Kind = SignKind.Letter,
                    Glyph = "T",
                    Meaning = "chữ cái",
                    Handshape = "nắm tay, ngón cái kẹp giữa trỏ và giữa",
                    Movement = "không, giữ yên",
                },
                Medal = SignMedal.Bronze,
                LearnedAt = "Học Viện Lâu đài",
                OftenConfusedAs = "S",
                ConfusedCount = 2,
                Confusables = new List<string> { "S", "A", "M", "N" },
                Hint = new HintInfo
                {
                    Level = 3,
                    Text = "Ngón cái nhô lên <b>giữa</b> ngón trỏ và ngón giữa. Với S, ngón cái vắt ngang <b>trước</b> các ngón.",
                },
                CameraFps = 30,
                HoldSeconds = 0.28f,
                TopGlyph = "T",
                SecondGlyph = "S",
                SecondProbability = 0.08f,
                LastGlyph = "S",
                LastCorrect = false,
                Feedback = "Model thấy <b>S</b>: ngón cái đang vắt ngang. Đẩy ngón cái lên giữa hai ngón đầu.",
                Mastery = 61,
                CorrectCount = 7, CorrectNeeded = 15,
                Accuracy = 58, AccuracyNeeded = 70,
                Recent = new List<AttemptResult>
                {
                    AttemptResult.Ok, AttemptResult.Wrong, AttemptResult.Ok, AttemptResult.Uncertain, AttemptResult.Wrong,
                    AttemptResult.Ok, AttemptResult.Ok, AttemptResult.Wrong, AttemptResult.Ok, AttemptResult.Wrong,
                },
                SeenIn = new List<string> { "Quái: goblin trại (35, 27)", "Rương Chữ sau nhà (31, 39)", "Cửa rune D1" },
            };
            library.Fill(model.Sign);
            return model;
        }

        private static PracticePhase Phase(string name, params AttemptResult[] turns) =>
            new PracticePhase { Name = name, Turns = new List<AttemptResult>(turns) };

        /// <summary>One sign from the book. T has the full sample; the others only what the book knows.</summary>
        private PracticeModel FromBook(SignBookEntry entry)
        {
            if (entry.Glyph == "T") return SignT(PracticeSource.SignBook, BookSubtitle);
            bool hungry = entry.Glyph == "HUNGRY";
            var model = new PracticeModel
            {
                Source = PracticeSource.SignBook,
                Subtitle = BookSubtitle,
                ExpToday = 90, ExpCap = 150, CoinToday = 24, CoinCap = 40,
                Sign = new SignLessonInfo
                {
                    Kind = entry.Kind,
                    Glyph = entry.Glyph,
                    Meaning = entry.Meaning,
                    Handshape = hungry ? "chữ C, lòng tay hướng vào người" : "",
                    Location = hungry ? "ngực trên" : "",
                    Movement = hungry ? "vuốt thẳng xuống một lần" : "",
                },
                Medal = entry.Medal,
                CameraFps = 30,
                Mastery = entry.Accuracy > 0 ? entry.Accuracy * 3 / 4 : 0,
                CorrectNeeded = 15,
                Accuracy = entry.Accuracy > 0 ? entry.Accuracy : 0,
                AccuracyNeeded = 70,
                SeenIn = new List<string> { "Sổ Ký Hiệu" },
            };
            library.Fill(model.Sign);
            return model;
        }

        private void Start()
        {
            _book = UITestSignBookController.SampleModel();
            hud.Show(UITestHudExploreController.SampleModel());
            hud.MenuRequested += menu =>
            {
                if (menu == HudMenu.SignBook) OpenBook();
                else Toast.Show("Chưa làm");
            };
            book.SignPicked += entry => Open(FromBook(entry));
            book.LockedPicked += entry => Toast.Show(SignBookModel.LockedMeaning(entry));
            practice.BackRequested += OnBack;
            practice.SkipRequested += () =>
            {
                _model.Skip();
                practice.Refresh();
            };
            practice.ReportRequested += () => Toast.Show("Đã ghi lại: model có thể nhận sai");
            help.SetActive(false);
        }

        private void OpenBook()
        {
            if (!book.IsOpen) book.Show(_book);
        }

        private void Open(PracticeModel model)
        {
            _model = model;
            practice.Show(model); // already open: re-renders and moves to the top
        }

        // From the book: back to it (it is under this popup). From a station: the book opens on top.
        private void OnBack()
        {
            if (_model.Source == PracticeSource.SignBook) practice.Hide();
            else OpenBook();
        }

        /// <summary>Screenshots: the station round of the mockup (call with SendMessage).</summary>
        public void ShowStationSample() => Open(StationSample());

        /// <summary>Screenshots: T opened from the Sign Book (call with SendMessage).</summary>
        public void ShowBookSample()
        {
            OpenBook();
            Open(SignT(PracticeSource.SignBook, BookSubtitle));
        }

        /// <summary>Screenshots: the round at "Kiểm tra nhanh", video hidden (call with SendMessage).</summary>
        public void ShowQuickCheckSample()
        {
            var model = StationSample();
            for (int i = 0; i < 4; i++) model.Record(AttemptResult.Ok, "T", "<b>Đúng rồi!</b>");
            Open(model);
        }

        private void Update()
        {
            var keyboard = Keyboard.current;
            if (keyboard == null) return;
            if (keyboard.f1Key.wasPressedThisFrame) help.SetActive(!help.activeSelf);

            var top = UIScreenStack.Instance != null ? UIScreenStack.Instance.Top : null;
            if (top == practice)
            {
                string glyph = _model.Sign.Glyph;
                if (keyboard.digit1Key.wasPressedThisFrame)
                    Record(AttemptResult.Ok, glyph, "<b>Đúng rồi!</b> Giữ nguyên hình tay này.");
                else if (keyboard.digit2Key.wasPressedThisFrame)
                    Record(AttemptResult.Wrong, "S",
                        "Model thấy <b>S</b>: ngón cái đang vắt ngang. Đẩy ngón cái lên giữa hai ngón đầu.");
                else if (keyboard.digit3Key.wasPressedThisFrame)
                    Record(AttemptResult.Uncertain, "?", "Model <b>không chắc</b>. Đưa tay vào giữa khung và giữ yên.");
                return;
            }

            if (top == null && keyboard.pKey.wasPressedThisFrame) ShowStationSample();
        }

        private void Record(AttemptResult result, string seen, string feedback)
        {
            _model.Record(result, seen, feedback);
            _model.TopGlyph = seen == "?" ? "" : seen;
            practice.Refresh();
            if (_model.IsSession && _model.CurrentPhase < 0) Toast.Show("Xong lượt luyện hôm nay!");
        }
    }
}
