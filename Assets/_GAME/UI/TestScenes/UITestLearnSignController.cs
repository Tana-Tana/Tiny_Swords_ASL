using UnityEngine;
using UnityEngine.InputSystem;

namespace SignQuest.UI.TestScenes
{
    /// <summary>
    /// UITest_LearnSign: the goblin's sign HUNGRY is not in the book, so F opens the lesson first
    /// (<see cref="LearnSignGate"/>); 3 right attempts add it to the book and the fight starts with HUNGRY.
    /// Keys stand in for the recognizer. No webcam or model server needed; the sample video comes from the <see cref="SignVideoLibrary"/>.
    /// </summary>
    public sealed class UITestLearnSignController : MonoBehaviour
    {
        private const string Context = "Goblin mang một ký hiệu bạn chưa học. Học xong sẽ quay lại trận.";

        [SerializeField] private HudExploreScreen hud;
        [SerializeField] private KeyPrompt keyPrompt;
        [SerializeField] private Transform target;
        [SerializeField] private EncounterScreen encounter;
        [SerializeField] private LearnSignScreen learn;
        [SerializeField] private SignVideoLibrary library;
        [SerializeField] private GameObject help;

        private InMemorySignBook _book;
        private LearnSignGate _gate;

        /// <summary>HUNGRY as drawn in NewSign.dc.html.</summary>
        public SignLessonInfo HungryLesson()
        {
            var lesson = new SignLessonInfo
            {
                Kind = SignKind.Word,
                Glyph = "HUNGRY",
                Meaning = "“đói”",
                Handshape = "Chữ C, lòng tay hướng vào người",
                Location = "Ngực trên",
                Movement = "Vuốt thẳng xuống một lần",
                ConfusableGlyph = "STUCK",
                ConfusableNote = "chữ V chạm cổ, không vuốt xuống ngực.",
                FirstReward = "+5 coin · +15 EXP",
            };
            library.Fill(lesson);
            return lesson;
        }

        private void Start()
        {
            _book = new InMemorySignBook("T", "APPLE");
            _gate = new LearnSignGate(_book, learn);
            hud.Show(UITestHudExploreController.SampleModel());
            encounter.Closed += _ => Time.timeScale = 1f;
            keyPrompt.Show(target, "F", "Đánh goblin");
            help.SetActive(false);
        }

        private void OnDestroy() => Time.timeScale = 1f;

        /// <summary>Screenshots: the lesson as in the mockup (2 of 3 right, last score 72).</summary>
        public void ShowLearnSample()
        {
            _book.Remove("HUNGRY");
            StartFight();
            var model = _gate.Current;
            if (model == null) return;
            model.CorrectCount = 2;
            model.LastScore = 72;
            model.Feedback = NearFeedback(1);
            learn.Refresh();
        }

        private void StartFight() =>
            _gate.Require(HungryLesson(), Context, Engage, () => Toast.Show("Đã rời bài học"), 30);

        private void Engage()
        {
            var model = UITestEncounterController.MonsterSample();
            model.Sign = new SignCardInfo
            {
                Kind = SignKind.Word, Glyph = "HUNGRY", Meaning = "“đói”", Reason = "VỪA HỌC",
            };
            model.Hint = new HintInfo { Level = 1, Text = "Chữ C, vuốt từ ngực trên xuống bụng." };
            model.Confusion = "STUCK: chữ V chạm cổ, không vuốt xuống ngực.";
            model.Recognized = "HUNGRY";
            Time.timeScale = model.TimeScale;
            encounter.Show(model);
        }

        private static string NearFeedback(int remaining) =>
            "<b>Gần đúng.</b> Tay đúng hình chữ C nhưng vuốt chưa đủ dài. Kéo từ ngực trên xuống bụng. " +
            $"Ký đúng thêm <b>{remaining} lần</b>.";

        private void Update()
        {
            var keyboard = Keyboard.current;
            if (keyboard == null) return;
            if (keyboard.f1Key.wasPressedThisFrame) help.SetActive(!help.activeSelf);

            var lesson = _gate.Current;
            if (lesson != null)
            {
                int remaining = lesson.Remaining;
                if (keyboard.digit1Key.wasPressedThisFrame)
                    _gate.RecordAttempt(true, 86, $"<b>Đúng rồi!</b> Hình tay và hướng vuốt đều chuẩn. " +
                        (remaining > 1 ? $"Ký đúng thêm <b>{remaining - 1} lần</b>." : ""));
                else if (keyboard.digit2Key.wasPressedThisFrame)
                    _gate.RecordAttempt(false, 72, NearFeedback(remaining));
                else if (keyboard.digit3Key.wasPressedThisFrame)
                    _gate.RecordAttempt(false, 41,
                        "<b>Chưa đúng.</b> Model thấy giống STUCK: tay đang ở cổ. Đặt tay chữ C lên ngực rồi vuốt xuống.");
                return;
            }

            if (GameplayInput.Blocked) return;
            if (keyboard.fKey.wasPressedThisFrame) StartFight();
            if (keyboard.rKey.wasPressedThisFrame)
            {
                _book.Remove("HUNGRY");
                Toast.Show("Đã quên HUNGRY (để học lại)");
            }
        }
    }
}
