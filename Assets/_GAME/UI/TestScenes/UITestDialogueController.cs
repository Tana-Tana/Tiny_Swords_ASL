using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

namespace SignQuest.UI.TestScenes
{
    /// <summary>
    /// UITest_Dialogue: E talks to Pháp sư Lam (Dialogue.dc.html values). The first meeting shows the
    /// "NHÂN VẬT MỚI" card. NO is not in the book, so picking it opens the lesson first (<see cref="LearnSignGate"/>)
    /// and the answer goes through once it is learned. No webcam or model server needed.
    /// </summary>
    public sealed class UITestDialogueController : MonoBehaviour
    {
        private const string Npc = "Pháp sư Lam";

        [SerializeField] private HudExploreScreen hud;
        [SerializeField] private KeyPrompt keyPrompt;
        [SerializeField] private Transform target;
        [SerializeField] private DialogueScreen dialogue;
        [SerializeField] private LearnSignScreen learn;
        [SerializeField] private SignVideoLibrary library;
        [SerializeField] private GameObject help;

        private InMemorySignBook _book;
        private LearnSignGate _gate;
        private DialogueModel _model;
        private int _node;
        private bool _met;

        private void Start()
        {
            _book = new InMemorySignBook("YES", "GOODBYE", "THANK-YOU");
            _gate = new LearnSignGate(_book, learn);
            hud.Show(UITestHudExploreController.SampleModel());
            dialogue.ChoicePicked += OnPicked;
            keyPrompt.Show(target, "E", "Nói chuyện với " + Npc);
            help.SetActive(false);
        }

        /// <summary>Screenshots: the first meeting as in the mockup (call with SendMessage).</summary>
        public void ShowDialogueSample()
        {
            _met = false;
            Talk();
        }

        private void Talk()
        {
            _node = 0;
            _model = Node(0, firstMeet: !_met);
            _met = true;
            dialogue.Show(_model);
        }

        private DialogueModel Node(int node, bool firstMeet)
        {
            var model = new DialogueModel
            {
                NpcName = Npc,
                Quest = "M05 · Phép đầu tiên",
                FirstMeet = firstMeet
                    ? new NpcIntroInfo
                    {
                        Chapter = "Chương 1 · Lễ Chọn Kế Vị",
                        Name = Npc,
                        Description = "Pháp sư già của lâu đài, người cuối cùng còn nhớ vài ký hiệu cổ.",
                        Location = "Lâu đài Bình Minh (32, 23)",
                        Teaches = "Dạy chữ A–I",
                    }
                    : null,
            };
            if (node == 0)
            {
                model.Step = "2 / 4";
                model.Line = "“Cái cách con nói chuyện bằng tay… Con có muốn nghe ta kể về nó không?”";
                model.Choices = Choices(("YES", "“Con muốn nghe”"), ("NO", "“Để sau ạ”"), ("GOODBYE", "Rời cuộc trò chuyện"));
                model.Highlighted = firstMeet ? 0 : -1;
            }
            else
            {
                model.Step = "3 / 4";
                model.Line = "“Tốt lắm. Ký hiệu đầu tiên ta dạy con là chữ A. Hãy nắm tay lại, ngón cái áp bên cạnh.”";
                model.Choices = Choices(("THANK-YOU", "“Con cảm ơn thầy”"), ("GOODBYE", "Rời cuộc trò chuyện"));
            }
            return model;
        }

        private List<SignChoiceInfo> Choices(params (string glyph, string meaning)[] items)
        {
            var list = new List<SignChoiceInfo>();
            foreach (var (glyph, meaning) in items)
                list.Add(new SignChoiceInfo { Glyph = glyph, Meaning = meaning, Learned = _book.Contains(glyph) });
            return list;
        }

        private void OnPicked(int index)
        {
            var choice = _model.Choices[index];
            _gate.Require(Lesson(choice.Glyph),
                Npc + " chờ con trả lời bằng một ký hiệu con chưa học. Học xong sẽ quay lại cuộc trò chuyện.",
                () => Answer(choice.Glyph), null, 30);
        }

        private void Answer(string glyph)
        {
            switch (glyph)
            {
                case "YES":
                    _node = 1;
                    _model = Node(1, false);
                    dialogue.Show(_model);
                    break;
                case "NO":
                    Toast.Show(Npc + ": “Ừ, khi nào con sẵn sàng thì quay lại.”");
                    dialogue.Hide();
                    break;
                case "THANK-YOU":
                    Toast.Show("Quest M05 · Phép đầu tiên", null, "bước 3 / 4 xong");
                    dialogue.Hide();
                    break;
                default:
                    dialogue.Hide();
                    break;
            }
        }

        private SignLessonInfo Lesson(string glyph)
        {
            var lesson = LessonText(glyph);
            library.Fill(lesson);
            return lesson;
        }

        private static SignLessonInfo LessonText(string glyph) => glyph == "NO"
            ? new SignLessonInfo
            {
                Kind = SignKind.Word,
                Glyph = "NO",
                Meaning = "“không”",
                Handshape = "Ngón trỏ, ngón giữa và ngón cái",
                Location = "Trước ngực",
                Movement = "Chụm hai ngón vào ngón cái hai lần",
                ConfusableGlyph = "N",
                ConfusableNote = "chữ N đứng yên, không chụm.",
                FirstReward = "+5 coin · +15 EXP",
            }
            : new SignLessonInfo { Kind = SignKind.Word, Glyph = glyph, Meaning = glyph };

        private void Update()
        {
            var keyboard = Keyboard.current;
            if (keyboard == null) return;
            if (keyboard.f1Key.wasPressedThisFrame) help.SetActive(!help.activeSelf);

            if (_gate.Current != null)
            {
                if (keyboard.digit1Key.wasPressedThisFrame) _gate.RecordAttempt(true, 86, "<b>Đúng rồi!</b>");
                else if (keyboard.digit2Key.wasPressedThisFrame) _gate.RecordAttempt(false, 52, "<b>Chưa đúng.</b> Chụm nhanh hơn.");
                return;
            }

            if (dialogue.IsOpen)
            {
                if (keyboard.hKey.wasPressedThisFrame)
                {
                    _model.Recognizing = true;
                    _model.Highlighted = (_model.Highlighted + 1) % _model.Choices.Count;
                    dialogue.Refresh();
                }
                return;
            }

            if (GameplayInput.Blocked) return;
            if (keyboard.eKey.wasPressedThisFrame) Talk();
            if (keyboard.rKey.wasPressedThisFrame)
            {
                _book.Remove("NO");
                _met = false;
                Toast.Show("Đã quên NO và reset lần gặp đầu");
            }
        }
    }
}
