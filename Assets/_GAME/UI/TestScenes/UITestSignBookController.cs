using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

namespace SignQuest.UI.TestScenes
{
    /// <summary>
    /// UITest_SignBook: B (or the HUD's Sổ button) opens the Sign Book filled with the Dictionary.dc.html values.
    /// Tabs, sort, search and the card pool work for real; a card click only shows a toast until Popup_Practice
    /// exists. No webcam or model server needed.
    /// </summary>
    public sealed class UITestSignBookController : MonoBehaviour
    {
        [SerializeField] private HudExploreScreen hud;
        [SerializeField] private SignBookScreen book;
        [SerializeField] private GameObject help;

        private SignBookModel _model;

        /// <summary>The book of Dictionary.dc.html: 13 / 100 words, 12 / 26 letters, 6 to review, 3 not learned.</summary>
        public static SignBookModel SampleModel()
        {
            var entries = new List<SignBookEntry>();
            int order = 100;
            void Add(SignKind kind, string glyph, string meaning, SignMedal medal, int accuracy, string why = null) =>
                entries.Add(new SignBookEntry
                {
                    Kind = kind, Glyph = glyph, Meaning = meaning, Medal = medal, Accuracy = accuracy, ReviewTag = why,
                    LearnedOrder = order--,
                });
            void Word(string glyph, string meaning, SignMedal medal, int accuracy, string why = null) =>
                Add(SignKind.Word, glyph, meaning, medal, accuracy, why);
            void Letter(string glyph, SignMedal medal, int accuracy, string why = null) =>
                Add(SignKind.Letter, glyph, "chữ cái", medal, accuracy, why);
            void Locked(SignKind kind, string glyph, string where) =>
                entries.Add(new SignBookEntry
                {
                    Kind = kind, Glyph = glyph, Meaning = "", Learned = false, Medal = SignMedal.None, SeenAt = where,
                });

            // Words in the mockup's "Mới học gần nhất" order (HELLO learned last).
            Word("HELLO", "xin chào", SignMedal.Gold, 92);
            Word("THANK-YOU", "cảm ơn", SignMedal.Silver, 80);
            Word("OPEN", "mở", SignMedal.Gold, 95);
            Word("YES", "có, đồng ý", SignMedal.Silver, 88);
            Word("NO", "không", SignMedal.Bronze, 74);
            Word("STUCK", "bị kẹt, bí rồi", SignMedal.New, -1);
            Word("HUNGRY", "đói", SignMedal.Bronze, 60, "HAY SAI");
            Word("HOT", "nóng", SignMedal.Silver, 71);
            Word("SHHH", "suỵt", SignMedal.Bronze, 66, "HAY SAI");
            Word("MOTHER", "mẹ", SignMedal.New, -1);
            Word("APPLE", "quả táo", SignMedal.Bronze, 80, "8 NGÀY");
            Word("MILK", "sữa", SignMedal.New, -1);
            Word("BED", "cái giường", SignMedal.New, -1);
            Locked(SignKind.Word, "GOBLIN", "trại quái Tây");
            Letter("A", SignMedal.Silver, 90);
            Letter("B", SignMedal.Bronze, 78);
            Letter("C", SignMedal.Silver, 93);
            Letter("E", SignMedal.Bronze, 62, "HAY SAI");
            Letter("F", SignMedal.Bronze, 75);
            Letter("H", SignMedal.New, -1);
            Letter("I", SignMedal.Silver, 89);
            Letter("L", SignMedal.Gold, 96);
            Letter("N", SignMedal.Bronze, 64, "NHẦM M");
            Letter("O", SignMedal.Silver, 84);
            Letter("P", SignMedal.New, -1);
            Letter("T", SignMedal.Bronze, 58, "NHẦM S");
            Locked(SignKind.Letter, "D", "D1");
            Locked(SignKind.Letter, "R", "rương Tây");

            var model = new SignBookModel { Entries = entries };
            model.SelectTab(SignBookTab.Words);
            return model;
        }

        private void Start()
        {
            hud.Show(UITestHudExploreController.SampleModel());
            hud.MenuRequested += OnMenu;
            book.SignPicked += entry => Toast.Show($"Luyện {entry.Glyph}: xem ở UITest_Practice");
            book.LockedPicked += entry => Toast.Show(SignBookModel.LockedMeaning(entry));
            _model = SampleModel();
            help.SetActive(false);
        }

        private void OnMenu(HudMenu menu)
        {
            if (menu == HudMenu.SignBook) OpenBook();
            else Toast.Show(menu == HudMenu.Map ? "Bản đồ: chưa làm" : "Nhật ký quest: chưa làm");
        }

        private void OpenBook()
        {
            if (!book.IsOpen) book.Show(_model);
        }

        /// <summary>Screenshots: the book on tab 0 = letters, 1 = words, 2 = review (call with SendMessage).</summary>
        public void ShowTab(int tab)
        {
            _model.SelectTab((SignBookTab)tab);
            _model.Query = "";
            if (book.IsOpen) book.Refresh();
            else book.Show(_model);
        }

        /// <summary>Screenshots: a search across the book (call with SendMessage).</summary>
        public void ShowSearch(string query)
        {
            OpenBook();
            book.SetQuery(query);
        }

        private void Update()
        {
            var keyboard = Keyboard.current;
            if (keyboard != null && keyboard.f1Key.wasPressedThisFrame) help.SetActive(!help.activeSelf);
        }
    }
}
