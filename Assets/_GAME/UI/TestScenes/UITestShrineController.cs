using UnityEngine;
using UnityEngine.InputSystem;

namespace SignQuest.UI.TestScenes
{
    /// <summary>
    /// UITest_Shrine: E signs the letter E at the shrine (score 91, stood in by the key), which saves the game and
    /// opens the popup with the Shrine.dc.html values. 1 / 2 answer THANK-YOU / GOODBYE. No webcam or model needed.
    /// </summary>
    public sealed class UITestShrineController : MonoBehaviour
    {
        [SerializeField] private HudExploreScreen hud;
        [SerializeField] private KeyPrompt keyPrompt;
        [SerializeField] private Transform target;
        [SerializeField] private ShrineScreen shrine;
        [SerializeField] private GameObject help;

        private ShrineModel _model;

        /// <summary>The save of Shrine.dc.html.</summary>
        public static ShrineModel Sample() => new ShrineModel
        {
            Location = "(27, 30)",
            ActivationGlyph = "E",
            ActivationScore = 91,
            Stats = ShrineModel.Summary(new SaveSummary
            {
                QuestId = "M07", QuestTitle = "Goblin ở bìa làng",
                Letters = 12, Words = 13,
                Seals = 0, SealsTotal = 5,
                Chests = 3, ChestsTotal = 19,
                Level = 3, Coins = 145,
                Review = 6,
            }),
            Highlighted = 0,
        };

        private void Start()
        {
            hud.Show(UITestHudExploreController.SampleModel());
            shrine.ChoicePicked += OnPicked;
            keyPrompt.Show(target, "E", "Ký chữ E để kích hoạt đền");
            help.SetActive(false);
        }

        /// <summary>Screenshots: the popup as in the mockup (call with SendMessage).</summary>
        public void ShowShrineSample()
        {
            _model = Sample();
            shrine.Show(_model);
        }

        private void OnPicked(int index)
        {
            shrine.Hide();
            Toast.Show(index == ShrineModel.QuitChoice
                ? "Đã lưu · thoát game (bản test không thoát)"
                : "Tiếp tục chơi");
        }

        private void Update()
        {
            var keyboard = Keyboard.current;
            if (keyboard == null) return;
            if (keyboard.f1Key.wasPressedThisFrame) help.SetActive(!help.activeSelf);

            if (shrine.IsOpen)
            {
                if (keyboard.hKey.wasPressedThisFrame)
                {
                    _model.Highlighted = (_model.Highlighted + 1) % _model.Choices.Count;
                    shrine.Refresh();
                }
                return;
            }

            if (GameplayInput.Blocked) return;
            if (keyboard.eKey.wasPressedThisFrame)
            {
                Toast.Show("Đền Ghi Nhớ: đã lưu tiến trình");
                ShowShrineSample();
            }
        }
    }
}
