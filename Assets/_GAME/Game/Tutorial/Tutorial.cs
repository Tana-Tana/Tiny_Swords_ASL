using System;
using System.Collections.Generic;
using System.Linq;
using SignQuest.UI;
using UnityEngine;

namespace SignQuest.Game
{
    /// <summary>The screens the tutorial frames.</summary>
    public sealed class TutorialScreens
    {
        public HudExploreScreen Hud;
        public LearnSignScreen Learn;
        public DialogueScreen Dialogue;
        public EncounterScreen Encounter;
        public PracticeScreen Practice;
        public AcademyScreen Academy;
        public ShrineScreen Shrine;
        public SignBookScreen Book;
        public DungeonWarningScreen Dungeon;
        public QuestGuide Guide;
    }

    /// <summary>
    /// The village tutorial T0–T11 ("Kịch bản game chi tiết", tab 3), shown with <see cref="CoachMarks"/>. Each part is
    /// shown once ever (ids kept in <see cref="PlayerProgress.CoachSeen"/>) and fires either when a quest step starts
    /// (<see cref="TutorialScript.StepParts"/>) or the first time a popup is on top (<see cref="TutorialScript.ScreenParts"/>).
    /// Quest-step parts wait until no popup is open. During Chapter 0 (before M06) the coach marks cannot be skipped;
    /// afterwards they are first-time hints that Esc skips.
    /// </summary>
    public sealed class Tutorial : IDisposable
    {
        private const float ShowDelay = 0.05f;

        private readonly GameContext _ctx;
        private readonly CoachMarks _coach;
        private readonly TutorialScreens _s;
        private readonly CameraCheckFlow _camera;
        private readonly DialogueFlow _dialogue;
        private readonly List<string> _waiting = new List<string>();
        private UIScreenStack _stack;
        private bool _showing;
        private bool _begun;

        public Tutorial(GameContext ctx, GameFlows flows, CoachMarks coach, TutorialScreens screens, CameraCheckFlow camera)
        {
            _ctx = ctx;
            _coach = coach;
            _s = screens;
            _camera = camera;
            _dialogue = flows.Dialogue;
            ctx.Quests.StepStarted += OnStepStarted;
            if (_dialogue != null) _dialogue.HintShown += OnHintShown;
            if (_coach != null) _coach.Finished += OnCoachFinished;
        }

        /// <summary>Every tutorial id, in story order (a preset that skips tutorials marks them all seen).</summary>
        public static IReadOnlyList<string> AllIds => TutorialScript.AllIds;

        /// <summary>Chapter 0: the village tutorial, which cannot be skipped.</summary>
        public bool InChapter0 => !_ctx.Quests.HasReached(TutorialScript.FirstFreeQuest, 0);

        /// <summary>
        /// The world is ready (map loaded, Pim placed): the camera check if M01 is waiting for it, else whatever part of
        /// the current step was not shown yet.
        /// </summary>
        public void Begin()
        {
            if (_begun) return;
            _begun = true;
            _stack = UIScreenStack.Instance;
            if (_stack != null) _stack.Changed += OnStackChanged;
            if (_ctx.Quests.CurrentTarget == CameraCheckFlow.EventId && !_camera.IsRunning) _camera.Run(null);
            else Queue(TutorialScript.ForStep(_ctx.Quests.Current?.Id, _ctx.Quests.StepIndex) ?? TutorialScript.Intro);
            OnStackChanged();
        }

        public void Dispose()
        {
            _ctx.Quests.StepStarted -= OnStepStarted;
            if (_dialogue != null) _dialogue.HintShown -= OnHintShown;
            if (_coach != null) _coach.Finished -= OnCoachFinished;
            if (_stack != null) _stack.Changed -= OnStackChanged;
        }

        private bool Seen(string id) => _ctx.Progress.CoachSeen.Contains(id);

        private void OnStepStarted(QuestStepDef _)
        {
            if (!_begun) return;
            Queue(TutorialScript.ForStep(_ctx.Quests.Current?.Id, _ctx.Quests.StepIndex));
            // The camera check is M01's first step: a new game started from the menu lands here.
            if (_ctx.Quests.CurrentTarget == CameraCheckFlow.EventId && !_camera.IsRunning) _camera.Run(null);
        }

        // A wrong sign (or Tab) in a conversation: hints are explained right there, over the dialogue.
        private void OnHintShown(int level)
        {
            if (Seen(TutorialScript.Hint) || _showing || _coach == null || _coach.IsOpen) return;
            var screen = _stack != null ? _stack.Top : null;
            Show(TutorialScript.Hint, () => _stack == null || _stack.Top == screen);
        }

        private void Queue(string id)
        {
            if (string.IsNullOrEmpty(id) || Seen(id) || _waiting.Contains(id)) return;
            _waiting.Add(id);
            Flush();
        }

        private void OnCoachFinished() => _ctx.After(ShowDelay, OnStackChanged);

        private void OnStackChanged()
        {
            if (!_begun || _showing || _coach == null || _coach.IsOpen) return;
            var top = _stack != null ? _stack.Top : null;
            if (top != null)
            {
                string id = TutorialScript.ForScreen(top, _s);
                // Still on top when the coach comes up (a lesson may open over the dialogue in the same frame).
                if (id != null && !Seen(id)) Show(id, () => _stack.Top == top && TutorialScript.ForScreen(top, _s) == id);
                return;
            }
            Flush();
        }

        /// <summary>Shows the first waiting quest-step part once no popup is open.</summary>
        private void Flush()
        {
            if (_showing || _coach == null || _coach.IsOpen || _camera.IsRunning) return;
            if (_stack != null && _stack.Count > 0) return;
            _waiting.RemoveAll(Seen);
            if (_waiting.Count == 0) return;
            string id = _waiting[0];
            Show(id, () => _stack == null || _stack.Count == 0);
        }

        /// <summary>
        /// Shows part <paramref name="id"/> a moment later, if <paramref name="stillValid"/> then (else it waits for the
        /// next chance: a quest-step part stays queued, a popup part fires the next time its popup is on top).
        /// </summary>
        private void Show(string id, Func<bool> stillValid)
        {
            var steps = TutorialScript.Steps(id, _s);
            if (steps == null || steps.Length == 0) return;
            _showing = true;
            // A frame or two later, so the popup under it has laid out what the frames point at.
            _ctx.After(ShowDelay, () =>
            {
                _showing = false;
                if (Seen(id) || _coach.IsOpen) return;
                if (!stillValid())
                {
                    OnStackChanged();
                    return;
                }
                _waiting.Remove(id);
                _ctx.Progress.CoachSeen.Add(id);
                _coach.Skippable = !InChapter0;
                _coach.Show(steps);
            });
        }
    }

    /// <summary>What each tutorial part says and where it points (texts from tab 3 of the game script).</summary>
    public static class TutorialScript
    {
        /// <summary>From this quest on the tutorial is over: coach marks become skippable first-time hints.</summary>
        public const string FirstFreeQuest = "M06";

        public const string Intro = "t1-intro";
        public const string Lesson = "t2-lesson";
        public const string Dialogue = "t3-dialogue";
        public const string Menus = "t3-menus";
        public const string Hint = "t4-hint";
        public const string Board = "t5-board";
        public const string Chest = "t6-chest";
        public const string LetterChest = "t7-letter-chest";
        public const string Station = "t8-station";
        public const string Fight = "t9-fight";
        public const string Rune = "t10-rune";
        public const string Shrine = "t11-shrine";
        public const string Book = "book";
        public const string Dungeon = "dungeon";

        public static readonly string[] AllIds =
            { Intro, Lesson, Dialogue, Menus, Hint, Board, Chest, LetterChest, Station, Fight, Rune, Shrine, Book, Dungeon };

        /// <summary>Parts that start with a quest step: (quest, step index) → part.</summary>
        public static readonly IReadOnlyDictionary<(string quest, int step), string> StepParts =
            new Dictionary<(string, int), string>
            {
                [("M01", 1)] = Intro,
                [("M02", 0)] = Menus,
                [("M02", 3)] = Hint,
                [("M03", 2)] = LetterChest,
                [("M05", 2)] = Rune,
            };

        public static string ForStep(string quest, int step) =>
            quest != null && StepParts.TryGetValue((quest, step), out var id) ? id : null;

        /// <summary>The part for the popup on top, or null.</summary>
        public static string ForScreen(UIScreen top, TutorialScreens s)
        {
            if (top == null) return null;
            if (top == s.Learn) return Lesson;
            if (top == s.Dialogue) return s.Dialogue.Model != null && s.Dialogue.Model.Choices.Count > 0 ? Dialogue : null;
            if (top == s.Academy) return Board;
            if (top == s.Encounter && s.Encounter.Model != null)
                return s.Encounter.Model.Kind == EncounterKind.Monster ? Fight : Chest;
            if (top == s.Practice) return s.Practice.Model != null && s.Practice.Model.Source == PracticeSource.Station ? Station : null;
            if (top == s.Shrine) return Shrine;
            if (top == s.Book) return Book;
            if (top == s.Dungeon) return Dungeon;
            return null;
        }

        private static CoachStep Note(string title, string text) => new CoachStep(null, title, text);

        private static CoachStep At(Component root, string node, string title, string text) =>
            new CoachStep(() => Find(root, node), title, text);

        public static CoachStep[] Steps(string id, TutorialScreens s)
        {
            int pass = SignScoreTiers.Pass;
            switch (id)
            {
                case Intro: // T1
                    return new[]
                    {
                        Note("Chào mừng đến SignQuest!",
                            "Ở Vương quốc Thanh Âm, phép thuật sinh ra từ ký hiệu tay. Pim không nghe, không nói: mọi điều Pim muốn nói là một ký hiệu bạn ký trước webcam."),
                        At(s.Hud, "QuestTracker", "Nhiệm vụ",
                            "Việc cần làm ở đây. Dòng đang sáng là việc tiếp theo, làm xong sẽ được gạch đi."),
                        new CoachStep(() => s.Guide != null ? s.Guide.Arrow : null, "Đi theo mũi tên vàng",
                            "Mũi tên cạnh Pim chỉ tới việc tiếp theo, kèm tên và khoảng cách. Đi bằng WASD hoặc phím mũi tên."),
                        At(s.Hud, "CameraPanel", "Camera của bạn",
                            "Ô này cho thấy game đang nhìn tay bạn. Phím C ẩn/hiện. Nhận diện trục trặc thì bấm R để thử lại."),
                        Note("Bà Vú đang gọi",
                            "Tới gần Bà Vú, khi hiện nút E thì bấm E để nói chuyện. F1 xem lại các phím."),
                    };
                case Lesson: // T2
                    return new[]
                    {
                        At(s.Learn, "VideoBox", "Video mẫu", "Xem người mẫu ký trước. Video lặp lại liên tục, phím F phóng to."),
                        At(s.Learn, "Camera", "Đến lượt bạn",
                            "Đưa tay vào khung camera và ký theo mẫu. Mỗi lần ký, AI chấm điểm và nói bạn ký thành gì."),
                        At(s.Learn, "Score", "Sign Score",
                            $"Điểm 0–100 cho mỗi lần ký: AI tự tin tới đâu, tay có ổn định không, ký nhanh hay chậm. Từ {pass} điểm là đạt."),
                        new CoachStep(() => s.Learn.GetComponentInChildren<AttemptDots>()?.transform as RectTransform, "Ký đúng 3 lần",
                            "Mỗi lần đạt sáng một chấm. Đủ 3 chấm là ký hiệu vào Sổ, kèm thưởng lần đầu."),
                        At(s.Learn, "Details", "Cách ký", "Hình bàn tay, vị trí và chuyển động. Ký mãi chưa đạt thì đọc lại phần này."),
                    };
                case Dialogue: // T3
                    return new[]
                    {
                        At(s.Dialogue, "Choices", "Thẻ trả lời",
                            "Pim không nói bằng lời: mỗi câu trả lời là một thẻ ký hiệu. Ký đúng ký hiệu trên thẻ để chọn câu đó."),
                        At(s.Dialogue, "Camera", "Ký trước camera",
                            "Tay vào khung thì thẻ AI đang nghiêng về sẽ sáng lên. Ký xong hạ tay xuống để AI chốt."),
                        Note("Chưa học thì học ngay",
                            "Thẻ có ký hiệu chưa nằm trong Sổ sẽ mở bài học trước. Học xong quay lại đúng câu đang nói."),
                    };
                case Menus: // T3, after M01
                    return new[]
                    {
                        At(s.Hud, "SignBookButton", "Sổ Ký Hiệu · B",
                            "Ký hiệu đã học nằm trong Sổ, kèm độ chính xác và những ký hiệu cần ôn."),
                        At(s.Hud, "QuestButton", "Nhiệm vụ · J", "Xem lại nhiệm vụ đang làm."),
                        At(s.Hud, "MapButton", "Bản đồ · M", "Bản đồ các vùng đã tới."),
                        Note("Ra làng thôi", "Bà Vú bảo ra chào mọi người. Đi theo mũi tên vàng tới dân làng đầu tiên."),
                    };
                case Hint: // T4
                    return new[]
                    {
                        Note("Gợi ý theo mức",
                            "Ký sai thì gợi ý tự hiện, mỗi lần sai rõ hơn một mức: 1 · hình bàn tay; 2 · vị trí và chuyển động, phím V xem video chậm 0,5x; 3 · mẹo phân biệt với ký hiệu hay nhầm."),
                        Note("Bí thì bấm Tab",
                            "Tab mở gợi ý mức tiếp theo mà không tính là sai. Sau này học ký hiệu xin giúp, ký nó cũng mở gợi ý."),
                    };
                case Board: // T5
                    return new[]
                    {
                        At(s.Academy, "New", "Chữ mới",
                            "Bảng dạy theo thứ tự. Chọn chữ được đánh dấu để học: ký đúng 3 lần, nhận thưởng lần đầu."),
                        At(s.Academy, "Review", "Ôn lại",
                            "Chữ đã học nằm ở đây. Mở lại để luyện thêm, nhưng học lại không có thưởng: ôn là để nhớ lâu."),
                    };
                case Chest: // T6
                    return new[]
                    {
                        At(s.Encounter, "TargetCard", "Ổ khoá", "Rương khoá bằng ký hiệu. Mỗi ổ khoá cần một lần ký đạt."),
                        At(s.Encounter, "SignCard", "Ký hiệu mở khoá", "Ký đúng ký hiệu này trước camera để mở."),
                        At(s.Encounter, "SignScoreMeter", "Sign Score", $"Điểm của lần ký vừa rồi. Từ {pass} điểm trở lên là mở được."),
                        At(s.Encounter, "ReportButton", "Model nhận sai?",
                            "Bạn ký đúng mà AI nhận sai thì bấm đây (hoặc phím R ở ô camera để thử lại máy). Không trừ lượt, mẫu được lưu để train lại."),
                        Note("Nhận quà rồi thì cảm ơn", "Mở rương xong, ký THANK-YOU để cảm ơn và được thêm 5 coin."),
                    };
                case LetterChest: // T7
                    return new[]
                    {
                        Note("Rương dạy chữ mới",
                            "Rương Chữ khắc một chữ Pim chưa biết. Game dạy chữ đó ngay tại rương, học xong ký để mở. Rương nào cũng là một bài học."),
                    };
                case Station: // T8
                    return new[]
                    {
                        At(s.Practice, "PhaseBar", "Ba phần của một lượt",
                            "Khởi động với ký hiệu chắc tay nhất, ôn điểm yếu AI chọn từ log học, rồi kiểm tra nhanh: ẩn video, không gợi ý."),
                        At(s.Practice, "Subtitle", "Vì sao ký hiệu này?",
                            "Dòng này nói lý do AI chọn: vừa ký sai, độ chính xác thấp, hay lâu chưa ôn."),
                        At(s.Practice, "Daily", "Trần thưởng mỗi ngày",
                            "Luyện có EXP và coin, nhưng có trần mỗi ngày: ngày nào cũng luyện một chút là tốt nhất."),
                        At(s.Practice, "Skip", "Bỏ qua", "Chưa ký được thì bỏ qua sang ký hiệu sau."),
                    };
                case Fight: // T9
                    return new[]
                    {
                        Note("Sign Stance", "Vào trận, thời gian chậm lại. Mỗi đòn của Pim là một lần ký."),
                        At(s.Encounter, "SignCard", "Đòn ký",
                            "Ký hiệu của đòn này do AI chọn từ log học; nhãn trên thẻ nói lý do: chữ mới, đến hạn ôn, hay hay sai."),
                        At(s.Encounter, "Tiers", "Điểm càng cao, đòn càng mạnh",
                            $"Perfect từ {SignScoreTiers.Perfect} điểm gây nhiều sát thương nhất. Dưới {pass} điểm là tịt đòn."),
                        At(s.Encounter, "AttackTimer", "Đòn của quái", "Hết thanh này quái đánh trả Pim. (Goblin lạc thì hiền, không đánh lại.)"),
                        At(s.Encounter, "HintPanel", "Gợi ý", "Ký sai thì gợi ý rõ dần. Bí thì bấm Tab, hoặc ký xin giúp."),
                    };
                case Rune: // T10
                    return new[]
                    {
                        Note("Cửa rune",
                            "Cửa khắc nhiều ổ khoá: ký lần lượt từng khoá theo thứ tự trên thẻ, ở đây là chữ I rồi OPEN. Chữ chưa học sẽ được dạy trước."),
                    };
                case Shrine: // T11
                    return new[]
                    {
                        At(s.Shrine, "Activation", "Đánh thức Đền", "Ký chữ khắc trên Đền để kích hoạt."),
                        At(s.Shrine, "Summary", "Tóm tắt tiến trình", "Nhiệm vụ, số ký hiệu trong Sổ, cấp, coin và rương đã mở."),
                        At(s.Shrine, "Answers", "Lưu game",
                            "Ký YES để lưu. Đền là nơi duy nhất lưu game; lần sau Pim thức dậy ở đây. Log học vẫn được ghi liên tục."),
                    };
                case Book:
                    return new[]
                    {
                        At(s.Book, "TabWords", "Chữ cái và Từ", "Ký hiệu chia hai tab. Thẻ mờ là ký hiệu chưa học, kèm nơi sẽ gặp nó."),
                        At(s.Book, "TabReview", "Cần ôn", "Ký hiệu bạn hay sai hoặc lâu chưa ôn. Đây là chỗ quay lại mỗi ngày."),
                        At(s.Book, "Cards", "Luyện riêng", "Mở một thẻ để luyện riêng ký hiệu đó, xem mốc thông thạo và cặp hay nhầm."),
                    };
                case Dungeon:
                    return new[]
                    {
                        At(s.Dungeon, "Levels", "Cấp khuyến nghị", "So cấp của Pim với cấp hầm đề nghị. Yếu hơn thì hầm khó hơn, nhưng không bị chặn."),
                        At(s.Dungeon, "Answers", "Vào hay không", "Ký YES để vào, NO để quay lại. Yếu hơn nhiều thì phải ký YES hai lần."),
                    };
                default:
                    return null;
            }
        }

        /// <summary>First active descendant named <paramref name="name"/>.</summary>
        public static RectTransform Find(Component root, string name)
        {
            if (root == null) return null;
            foreach (var t in root.GetComponentsInChildren<RectTransform>())
                if (t.name == name) return t;
            return null;
        }
    }
}
