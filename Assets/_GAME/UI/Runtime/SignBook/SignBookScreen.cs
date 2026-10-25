using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace SignQuest.UI
{
    /// <summary>
    /// "Sổ Ký Hiệu" full-screen popup (UI_LAYOUT_SPEC §3.5, Dictionary.dc.html): sidebar with the three tabs and the
    /// mastery counts, search box, sort and close buttons, and the scrolling 6-column grid of
    /// <see cref="SignBookCard"/>s (pooled: switching tabs reuses them). Clicking a card raises
    /// <see cref="SignPicked"/>; the presenter opens practice for it.
    /// Render can run before Awake (inactive until shown), so it only uses serialized references.
    /// </summary>
    public sealed class SignBookScreen : UIScreen<SignBookModel>
    {
        [Serializable]
        private sealed class TabRefs
        {
            public Button button;
            public GameObject selected;
            public TMP_Text label;
            public TMP_Text count;
        }

        [Header("Sidebar")]
        [Tooltip("Chữ cái, Từ, Cần ôn (SignBookTab order).")]
        [SerializeField] private List<TabRefs> tabs = new List<TabRefs>();
        [SerializeField] private TMP_Text bronzeCount;
        [SerializeField] private TMP_Text silverCount;
        [SerializeField] private TMP_Text goldCount;
        [SerializeField] private TMP_Text diamondCount;

        [Header("Top bar")]
        [SerializeField] private TMP_InputField search;
        [SerializeField] private Button sortButton;
        [SerializeField] private TMP_Text sortLabel;
        [SerializeField] private Button closeButton;

        [Header("Grid")]
        [SerializeField] private TMP_Text title;
        [SerializeField] private TMP_Text caption;
        [SerializeField] private ScrollRect scroll;
        [SerializeField] private List<SignBookCard> cards = new List<SignBookCard>();
        [SerializeField] private GameObject empty;

        private ViewPool<SignBookCard> _pool;
        private List<SignBookEntry> _visible = new List<SignBookEntry>();

        /// <summary>A learned sign's card was clicked (open practice for it).</summary>
        public event Action<SignBookEntry> SignPicked;
        /// <summary>The card of a sign not learned yet was clicked.</summary>
        public event Action<SignBookEntry> LockedPicked;

        /// <summary>Signs on the grid right now, in order.</summary>
        public IReadOnlyList<SignBookEntry> Visible => _visible;

        private void Awake()
        {
            for (int i = 0; i < tabs.Count; i++)
            {
                var tab = (SignBookTab)i;
                tabs[i].button.onClick.AddListener(() => SelectTab(tab));
            }
            sortButton.onClick.AddListener(CycleSort);
            closeButton.onClick.AddListener(Hide);
            search.onValueChanged.AddListener(SetQuery);
        }

        public void SelectTab(SignBookTab tab)
        {
            if (Model == null) return;
            Model.SelectTab(tab);
            Model.Query = "";
            Refresh();
            ScrollToTop();
        }

        public void SetQuery(string query)
        {
            if (Model == null || Model.Query == query) return;
            Model.Query = query ?? "";
            Refresh();
            ScrollToTop();
        }

        private void CycleSort()
        {
            if (Model == null) return;
            Model.Sort = SignBookModel.NextSort(Model.Sort);
            Refresh();
        }

        /// <summary>Esc clears the search first, then closes.</summary>
        public override void OnEscape()
        {
            if (Model != null && Model.Searching) SetQuery("");
            else Hide();
        }

        protected override void Render(SignBookModel m)
        {
            for (int i = 0; i < tabs.Count; i++)
            {
                var tab = (SignBookTab)i;
                bool selected = tab == m.Tab && !m.Searching;
                tabs[i].selected.SetActive(selected);
                tabs[i].label.text = SignBookModel.TabLabel(tab);
                tabs[i].count.text = m.TabCount(tab);
                SetTabText(tabs[i].label, selected);
                SetTabText(tabs[i].count, selected);
            }
            bronzeCount.text = m.MedalCount(SignMedal.Bronze).ToString();
            silverCount.text = m.MedalCount(SignMedal.Silver).ToString();
            goldCount.text = m.MedalCount(SignMedal.Gold).ToString();
            diamondCount.text = m.MedalCount(SignMedal.Diamond).ToString();

            if (search.text != m.Query) search.SetTextWithoutNotify(m.Query);
            sortLabel.text = $"Sắp xếp: {SignBookModel.SortLabel(m.Sort)} ▼";
            title.text = m.Title;
            caption.text = m.Caption;

            _visible = m.Visible();
            if (_pool == null) _pool = new ViewPool<SignBookCard>(cards, card => card.Clicked += OnCardClicked);
            _pool.Show(_visible.Count, (card, i) => card.Render(_visible[i]));
            empty.SetActive(_visible.Count == 0);
        }

        // Selected tab: dark ink on paper; the others: light outlined text on the wood.
        private static void SetTabText(TMP_Text text, bool selected)
        {
            text.GetComponent<ThemeColor>().Token = selected ? ThemeToken.Ink : ThemeToken.Parchment;
            text.GetComponent<ThemeText>().Outline = !selected;
        }

        private void OnCardClicked(SignBookEntry entry)
        {
            if (entry.Learned) SignPicked?.Invoke(entry);
            else LockedPicked?.Invoke(entry);
        }

        private void ScrollToTop()
        {
            if (scroll != null) scroll.verticalNormalizedPosition = 1f;
        }
    }
}
