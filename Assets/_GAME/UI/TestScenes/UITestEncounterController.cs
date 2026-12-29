using UnityEngine;
using UnityEngine.InputSystem;

namespace SignQuest.UI.TestScenes
{
    /// <summary>
    /// UITest_Encounter: idle state (HUD + "F · Đánh goblin" prompt), then the engaged popup with the sample data of
    /// Combat.dc.html for the monster and the chest. Sets Time.timeScale 0.25 during Sign Stance like the game,
    /// so unscaled UI timing can be checked. No webcam or model server needed.
    /// </summary>
    public sealed class UITestEncounterController : MonoBehaviour
    {
        [SerializeField] private HudExploreScreen hud;
        [SerializeField] private KeyPrompt keyPrompt;
        [SerializeField] private Transform target;
        [SerializeField] private EncounterScreen popup;
        [SerializeField] private Sprite apple;
        [SerializeField] private GameObject help;
        [SerializeField] private float attackSeconds = 5f;

        private static readonly int?[] SampleScores = { null, 45, 68, 84, 95 };

        private EncounterKind _kind = EncounterKind.Monster;
        private EncounterModel _model;
        private float _attackStart;
        private int _scoreIndex = 3;

        /// <summary>Goblin values of renderVals() (target: quai).</summary>
        public static EncounterModel MonsterSample() => new EncounterModel
        {
            Kind = EncounterKind.Monster,
            TargetName = "Goblin Torch",
            TargetSub = "Lv 3",
            TargetHp = 11,
            TargetHpMax = 20,
            Reward = "5 coin · 20 EXP",
            PlayerHp = 62,
            PlayerHpMax = 100,
            AttackProgress = 0.64f,
            AttackSecondsLeft = 3.2f,
            Sign = new SignCardInfo
            {
                Kind = SignKind.Letter, Glyph = "T", Meaning = "Chữ T", Reason = "ÔN ĐIỂM YẾU",
            },
            Hint = new HintInfo { Level = 1, Text = "Nắm tay, ngón cái kẹp giữa ngón trỏ và ngón giữa." },
            Confusion = "S (2 lần). Với S, ngón cái vắt ngang trước các ngón.",
            Recognizing = true,
            Recognized = "T",
            Score = Score(84),
            CameraFps = 30,
        };

        /// <summary>Chest values of renderVals() (target: ruong).</summary>
        public static EncounterModel ChestSample(Sprite picture) => new EncounterModel
        {
            Kind = EncounterKind.Chest,
            TargetName = "Rương Từ",
            TargetSub = "cạnh hồ (28, 36)",
            Reward = "25 coin · 50 EXP",
            PlayerHp = 62,
            PlayerHpMax = 100,
            Sign = new SignCardInfo
            {
                Kind = SignKind.Word, Glyph = "APPLE", Meaning = "“quả táo”", Reason = "ÔN ĐẾN HẠN · 8 ngày chưa dùng",
                Picture = picture,
            },
            Hint = new HintInfo { Level = 1, Text = "Ngón trỏ cong, khớp ngón xoay trên má." },
            Confusion = "Chưa ghi nhận cặp nhầm nào với từ này.",
            Recognizing = true,
            Recognized = "APPLE",
            Score = Score(84),
            CameraFps = 30,
        };

        private static SignScoreResult Score(int score) => new SignScoreResult
        {
            Score = score,
            Confidence = Mathf.Clamp01(score / 100f + 0.04f),
            Stability = Mathf.Clamp01(score / 100f + 0.02f),
            Speed = Mathf.Clamp01(score / 100f - 0.14f),
        };

        private void Start()
        {
            hud.Show(UITestHudExploreController.SampleModel());
            popup.Closed += _ => OnLeft();
            popup.VideoRequested += () => Toast.Show("Mở video mẫu (bước 4)");
            popup.ReportRequested += () => Toast.Show("Đã ghi nhận: model nhận sai");
            help.SetActive(false);
            ShowPrompt();
        }

        /// <summary>Screenshots: open the monster popup with the mockup values (call with SendMessage).</summary>
        public void ShowMonsterSample()
        {
            _kind = EncounterKind.Monster;
            Engage();
        }

        /// <summary>Screenshots: open the chest popup with the mockup values.</summary>
        public void ShowChestSample()
        {
            _kind = EncounterKind.Chest;
            Engage();
        }

        private void ShowPrompt()
        {
            string name = _kind == EncounterKind.Monster ? "goblin" : "rương";
            keyPrompt.Show(target, "F", EncounterFormat.PromptAction(_kind, name));
        }

        private void Engage()
        {
            _model = _kind == EncounterKind.Monster ? MonsterSample() : ChestSample(apple);
            _scoreIndex = 3;
            _attackStart = Time.unscaledTime - attackSeconds * _model.AttackProgress;
            if (_kind == EncounterKind.Monster) Time.timeScale = _model.TimeScale;
            popup.Show(_model);
        }

        private void OnLeft()
        {
            Time.timeScale = 1f;
            _model = null;
        }

        private void OnDestroy() => Time.timeScale = 1f;

        private void Update()
        {
            var keyboard = Keyboard.current;
            if (keyboard == null) return;
            if (keyboard.f1Key.wasPressedThisFrame) help.SetActive(!help.activeSelf);

            if (!popup.IsOpen)
            {
                if (GameplayInput.Blocked) return;
                if (keyboard.fKey.wasPressedThisFrame) Engage();
                if (keyboard.vKey.wasPressedThisFrame)
                {
                    _kind = _kind == EncounterKind.Monster ? EncounterKind.Chest : EncounterKind.Monster;
                    ShowPrompt();
                }
                return;
            }

            if (_model.Kind == EncounterKind.Monster)
            {
                float elapsed = (Time.unscaledTime - _attackStart) % attackSeconds;
                popup.SetAttackTimer(elapsed / attackSeconds, attackSeconds - elapsed);
            }

            bool changed = true;
            if (keyboard.digit1Key.wasPressedThisFrame)
            {
                _scoreIndex = (_scoreIndex + 1) % SampleScores.Length;
                var score = SampleScores[_scoreIndex];
                _model.Score = score.HasValue ? Score(score.Value) : null;
            }
            else if (keyboard.digit2Key.wasPressedThisFrame) _model.Hint.Level = (_model.Hint.Level + 1) % 4;
            else if (keyboard.digit3Key.wasPressedThisFrame)
            {
                _model.Recognizing = !_model.Recognizing;
                _model.Recognized = _model.Recognizing ? _model.Sign.Glyph : null;
            }
            else changed = false;
            if (changed) popup.Refresh();
        }
    }
}
