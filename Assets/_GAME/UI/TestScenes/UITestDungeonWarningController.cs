using UnityEngine;
using UnityEngine.InputSystem;

namespace SignQuest.UI.TestScenes
{
    /// <summary>
    /// UITest_DungeonWarning: E walks into D1 with Pim at Lv 1 (red warning), Y at Lv 3 (yellow), with the
    /// DungeonWarning.dc.html values. 1 signs YES (twice when red), 2 / Esc turn back. No webcam or model needed.
    /// </summary>
    public sealed class UITestDungeonWarningController : MonoBehaviour
    {
        [SerializeField] private HudExploreScreen hud;
        [SerializeField] private KeyPrompt keyPrompt;
        [SerializeField] private Transform target;
        [SerializeField] private DungeonWarningScreen warning;
        [SerializeField] private GameObject help;

        private DungeonWarningModel _model;

        /// <summary>D1 · Hầm Rễ Cây as in the mockup, for a player at <paramref name="level"/>.</summary>
        public static DungeonWarningModel Sample(int level) => new DungeonWarningModel
        {
            DungeonName = "D1 · Hầm Rễ Cây",
            Quest = "M08 · Thử thách thứ nhất",
            RecommendedLevel = 4,
            PlayerLevel = level,
            Reward = "100 coin · 300 EXP",
            RewardExtra = "Ấn Đất",
            SignsNeeded = "rune A–I, OPEN, HOT",
        };

        private void Start()
        {
            hud.Show(UITestHudExploreController.SampleModel());
            warning.ChoicePicked += OnPicked;
            keyPrompt.Show(target, "E", "Vào hầm D1");
            help.SetActive(false);
        }

        /// <summary>Screenshots: red warning (Pim Lv 1) — call with SendMessage.</summary>
        public void ShowRedSample() => Open(1);

        /// <summary>Screenshots: yellow warning (Pim Lv 3) — call with SendMessage.</summary>
        public void ShowYellowSample() => Open(3);

        private void Open(int level)
        {
            _model = Sample(level);
            if (_model.Risk == DungeonRisk.None)
            {
                Toast.Show("Đủ cấp: vào hầm luôn");
                return;
            }
            warning.Show(_model);
        }

        private void OnPicked(int index)
        {
            if (index == DungeonWarningModel.NoChoice)
            {
                warning.Hide();
                Toast.Show("Quay lại · dọn trại quái, mở rương để lên cấp");
                return;
            }
            if (_model.SignYes())
            {
                warning.Hide();
                Toast.Show("Vào D1 · Hầm Rễ Cây");
            }
            else
            {
                warning.Refresh();
                Toast.Show($"Ký YES thêm {_model.YesRequired - _model.YesSigned} lần nữa để vào");
            }
        }

        private void Update()
        {
            var keyboard = Keyboard.current;
            if (keyboard == null) return;
            if (keyboard.f1Key.wasPressedThisFrame) help.SetActive(!help.activeSelf);

            if (warning.IsOpen)
            {
                if (keyboard.hKey.wasPressedThisFrame)
                {
                    _model.Highlighted = (_model.Highlighted + 1) % 2; // none → YES → NO → YES…
                    warning.Refresh();
                }
                return;
            }

            if (GameplayInput.Blocked) return;
            if (keyboard.eKey.wasPressedThisFrame) ShowRedSample();
            if (keyboard.yKey.wasPressedThisFrame) ShowYellowSample();
        }
    }
}
