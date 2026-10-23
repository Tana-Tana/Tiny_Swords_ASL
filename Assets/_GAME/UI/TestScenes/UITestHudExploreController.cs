using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;

namespace SignQuest.UI.TestScenes
{
    /// <summary>
    /// UITest_HUD_Explore: the HUD with the sample data of Main.dc.html, a KeyPrompt on invisible world targets
    /// and the Toast queue. Digit keys change the data (F1 lists them); the HUD's own keys (B/M/J/C/N) work too.
    /// No webcam or model server needed.
    /// </summary>
    public sealed class UITestHudExploreController : MonoBehaviour
    {
        [SerializeField] private HudExploreScreen hud;
        [SerializeField] private KeyPrompt keyPrompt;
        [Tooltip("Invisible world points the prompt follows: Bà Vú, goblin, chest.")]
        [SerializeField] private Transform[] promptTargets;
        [SerializeField] private DemoPopupScreen popup;
        [SerializeField] private GameObject help;

        private static readonly string[] PromptKeys = { "E", "F", "F" };
        private static readonly string[] PromptActions = { "Nói chuyện với Bà Vú", "Đánh goblin", "Mở rương" };
        private static readonly string[] SampleSigns = { "HELLO", "T", "APPLE", "HUNGRY", "MOTHER", "A" };

        private ExploreHudModel _model;
        private int _promptIndex;
        private int _signIndex;

        /// <summary>The values drawn in Main.dc.html.</summary>
        public static ExploreHudModel SampleModel() => new ExploreHudModel
        {
            Player = new PlayerStatus
            {
                Level = 3,
                Hp = 78,
                HpMax = 100,
                Exp = 120,
                ExpMax = 200,
                Coins = 145,
            },
            Quest = new QuestTrackerInfo
            {
                Category = "QUEST CHÍNH · CHƯƠNG 1",
                Id = "M07",
                Title = "Goblin ở bìa làng",
                Steps = new List<QuestStep>
                {
                    new QuestStep("Tìm Bà Vú ở trại (35, 27)", QuestStepState.Done),
                    new QuestStep("Hạ goblin  0 / 2", QuestStepState.Current),
                    new QuestStep("Gọi Bà Vú là “mẹ”", QuestStepState.Upcoming),
                },
            },
            AreaName = "Làng Khởi Đầu",
            LastSign = new LastSignInfo { Glyph = "HELLO", Score = 92 },
            CameraFps = 30,
        };

        public static ToastMessage SampleToast(float seconds = ToastMessage.DefaultSeconds) => new ToastMessage
        {
            Text = "Đã thêm vào Sổ",
            Glyph = "HUNGRY",
            Meaning = "đói",
            Seconds = seconds,
        };

        private void Start()
        {
            _model = SampleModel();
            hud.Show(_model);
            hud.MenuRequested += menu => Toast.Show($"Mở {MenuName(menu)} (chưa làm)");
            hud.CameraVisibilityChanged += visible => Toast.Show(visible ? "Hiện camera" : "Ẩn camera");
            hud.MinimapVisibilityChanged += visible => Toast.Show(visible ? "Hiện minimap" : "Ẩn minimap");
            ShowPrompt(0);
            Toast.Show(SampleToast());
            help.SetActive(false);
        }

        /// <summary>Screenshots: the sample toast stays up for a minute (call with SendMessage).</summary>
        public void PinSampleToast()
        {
            Toast.Instance.ClearAll();
            Toast.Show(SampleToast(60f));
        }

        private static string MenuName(HudMenu menu)
        {
            switch (menu)
            {
                case HudMenu.SignBook: return "Sổ Ký Hiệu";
                case HudMenu.Map: return "Bản đồ";
                default: return "Nhật ký quest";
            }
        }

        private void ShowPrompt(int index)
        {
            _promptIndex = index % (promptTargets.Length + 1);
            if (_promptIndex == promptTargets.Length) keyPrompt.Hide();
            else keyPrompt.Show(promptTargets[_promptIndex], PromptKeys[_promptIndex], PromptActions[_promptIndex]);
        }

        private void Update()
        {
            var keyboard = Keyboard.current;
            if (keyboard == null) return;
            if (keyboard.f1Key.wasPressedThisFrame) help.SetActive(!help.activeSelf);
            if (keyboard.digit8Key.wasPressedThisFrame) OpenPopup();
            if (GameplayInput.Blocked) return;

            var player = _model.Player;
            bool changed = true;
            if (keyboard.digit1Key.wasPressedThisFrame) player.Hp = player.Hp <= 10 ? player.HpMax : player.Hp - 10;
            else if (keyboard.digit2Key.wasPressedThisFrame) AddExp(player, 30);
            else if (keyboard.digit3Key.wasPressedThisFrame) player.Coins += 5;
            else if (keyboard.digit4Key.wasPressedThisFrame) AdvanceQuest();
            else if (keyboard.digit5Key.wasPressedThisFrame) NextSign();
            else changed = false;
            if (changed) hud.Refresh();

            if (keyboard.digit6Key.wasPressedThisFrame) ShowPrompt(_promptIndex + 1);
            if (keyboard.digit7Key.wasPressedThisFrame)
            {
                Toast.Show(SampleToast());
                Toast.Show("Đã lưu tiến trình");
            }
        }

        private static void AddExp(PlayerStatus player, int amount)
        {
            player.Exp += amount;
            if (player.Exp < player.ExpMax) return;
            player.Exp -= player.ExpMax;
            player.Level++;
            Toast.Show($"Lên cấp {player.Level}!");
        }

        // Done → next step current; after the last one the quest restarts so the key keeps working.
        private void AdvanceQuest()
        {
            var steps = _model.Quest.Steps;
            int current = steps.FindIndex(s => s.State != QuestStepState.Done);
            if (current < 0)
            {
                foreach (var step in steps) step.State = QuestStepState.Upcoming;
                steps[0].State = QuestStepState.Current;
                return;
            }
            steps[current].State = QuestStepState.Done;
            if (current + 1 < steps.Count) steps[current + 1].State = QuestStepState.Current;
            else Toast.Show("Hoàn thành quest", null, _model.Quest.Title);
        }

        private void NextSign()
        {
            _signIndex = (_signIndex + 1) % SampleSigns.Length;
            // Alternates passing and failing scores to show both badge colors.
            _model.LastSign = new LastSignInfo
            {
                Glyph = SampleSigns[_signIndex],
                Score = _signIndex % 2 == 0 ? 92 - _signIndex : 41 + _signIndex,
            };
        }

        private void OpenPopup() => popup.Show(new DemoPopupModel
        {
            Title = "POPUP",
            Body = "Popup đang mở: KeyPrompt ẩn, phím HUD (B/M/J/C/N) và phím số bị khoá. Esc để đóng.",
        });
    }
}
