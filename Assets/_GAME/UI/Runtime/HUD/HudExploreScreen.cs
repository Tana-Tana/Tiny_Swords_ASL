using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace SignQuest.UI
{
    public enum HudMenu
    {
        SignBook,
        Map,
        Quest,
    }

    /// <summary>
    /// Exploration HUD (UI_LAYOUT_SPEC §3.1, Main.dc.html): player card, quest tracker, minimap frame, menu
    /// buttons and the small camera. Not a popup: shown and hidden without the stack. Renders an
    /// <see cref="ExploreHudModel"/>; after changing the model call <see cref="UIScreen{TModel}.Refresh"/>.
    /// Keys B / M / J raise <see cref="MenuRequested"/>, C hides or shows the camera and N the minimap, only while
    /// world input is not blocked. Hidden while a popup with <see cref="UIScreen.HidesHud"/> is open; the corner
    /// blocks also fade out while an overlay asks through <see cref="HudCorners"/>.
    /// </summary>
    [RequireComponent(typeof(CanvasGroup))]
    public sealed class HudExploreScreen : UIScreen<ExploreHudModel>, IRewardHud
    {
        protected override bool PlaysOpenSound => false;

        [Header("Player")]
        [SerializeField] private Image portrait;
        [SerializeField] private TMP_Text level;
        [SerializeField] private RectTransform hpFill;
        [SerializeField] private TMP_Text hpText;
        [SerializeField] private RectTransform expFill;
        [SerializeField] private TMP_Text expText;
        [SerializeField] private TMP_Text coinText;

        [Header("Quest")]
        [SerializeField] private GameObject questPanel;
        [SerializeField] private TMP_Text questCategory;
        [SerializeField] private TMP_Text questId;
        [SerializeField] private TMP_Text questTitle;
        [Tooltip("Rows already in the prefab; more are cloned from the first one.")]
        [SerializeField] private List<QuestStepView> questSteps = new List<QuestStepView>();

        [Header("Minimap")]
        [Tooltip("Frame and picture; the area-name ribbon stays when it is hidden.")]
        [SerializeField] private GameObject minimapFrame;
        [SerializeField] private RawImage minimapImage;
        [SerializeField] private TMP_Text areaName;

        [Header("Menu")]
        [SerializeField] private Button signBookButton;
        [SerializeField] private Button mapButton;
        [SerializeField] private Button questButton;

        [Header("Camera")]
        [SerializeField] private GameObject cameraFeedArea;
        [SerializeField] private TMP_Text cameraLabel;
        [SerializeField] private Graphic cameraDot;
        [SerializeField] private Color dotLive = new Color32(0x5B, 0xD1, 0x6A, 0xFF);
        [SerializeField] private Color dotStarting = new Color32(0xF2, 0xC2, 0x5B, 0xFF);
        [SerializeField] private Color dotOff = new Color32(0xB3, 0x26, 0x1E, 0xFF);
        [SerializeField] private TMP_Text lastSignLabel;
        [SerializeField] private TMP_Text lastSignGlyph;
        [SerializeField] private Image scoreBadge;
        [SerializeField] private Sprite scorePassSprite;
        [SerializeField] private Sprite scoreFailSprite;
        [SerializeField] private TMP_Text scoreText;

        [Header("Corners")]
        [Tooltip("Quest + minimap column, menu, camera: faded out while an overlay asks (HudCorners).")]
        [SerializeField] private List<CanvasGroup> corners = new List<CanvasGroup>();

        /// <summary>A menu button was clicked or its key pressed.</summary>
        public event Action<HudMenu> MenuRequested;
        /// <summary>The camera was hidden (false) or shown (true) with C.</summary>
        public event Action<bool> CameraVisibilityChanged;
        /// <summary>The minimap was hidden (false) or shown (true) with N.</summary>
        public event Action<bool> MinimapVisibilityChanged;

        public bool CameraVisible
        {
            get => cameraFeedArea.activeSelf;
            set
            {
                if (cameraFeedArea.activeSelf == value) return;
                cameraFeedArea.SetActive(value);
                CameraVisibilityChanged?.Invoke(value);
            }
        }

        public bool MinimapVisible
        {
            get => minimapFrame.activeSelf;
            set
            {
                if (minimapFrame.activeSelf == value) return;
                minimapFrame.SetActive(value);
                MinimapVisibilityChanged?.Invoke(value);
            }
        }

        /// <summary>Picture of the real minimap (a RenderTexture from the game); null shows the empty frame.</summary>
        public void SetMinimap(Texture texture)
        {
            minimapImage.texture = texture;
            minimapImage.enabled = texture != null;
        }

        private CanvasGroup _group;

        private void Awake()
        {
            _group = GetComponent<CanvasGroup>();
            signBookButton.onClick.AddListener(() => RequestMenu(HudMenu.SignBook));
            mapButton.onClick.AddListener(() => RequestMenu(HudMenu.Map));
            questButton.onClick.AddListener(() => RequestMenu(HudMenu.Quest));
            SetMinimap(minimapImage.texture);
        }

        private void RequestMenu(HudMenu menu) => MenuRequested?.Invoke(menu);

        protected override void Render(ExploreHudModel model)
        {
            RenderPlayer(model.Player);
            RenderQuest(model.Quest);
            areaName.text = model.AreaName ?? "";
            cameraLabel.text = HudFormat.Camera(model.CameraFps);
            RenderLastSign(model.LastSign);
        }

        private void RenderPlayer(PlayerStatus player)
        {
            if (player.Portrait != null) portrait.sprite = player.Portrait;
            SetFill(hpFill, HudFormat.Ratio(player.Hp, player.HpMax));
            hpText.text = HudFormat.Hp(player);
            // While rewards wait or fly, the numbers count up with the pieces instead of jumping ahead.
            ShowStats(RewardFx.Shown ?? new RewardStats(player.Level, player.Exp, player.ExpMax, player.Coins));
        }

        // ---- reward target (spec 2026-12-18 reward FX) ----

        public bool Visible
        {
            get
            {
                if (!isActiveAndEnabled || !IsOpen) return false;
                var stack = UIScreenStack.Instance;
                return stack == null || !stack.HidesHud;
            }
        }

        public RectTransform CoinAnchor => coinText.rectTransform;
        public RectTransform ExpAnchor => expFill;
        public RectTransform LevelAnchor => level.rectTransform;
        public RectTransform QuestAnchor => questTitle.rectTransform;

        public void ShowStats(RewardStats s)
        {
            var p = new PlayerStatus { Level = s.Level, Exp = s.Exp, ExpMax = s.ExpMax, Coins = s.Coins };
            level.text = HudFormat.Level(p);
            SetFill(expFill, HudFormat.Ratio(p.Exp, p.ExpMax));
            expText.text = HudFormat.Exp(p);
            coinText.text = p.Coins.ToString();
        }

        private void OnEnable() => RewardFx.Hud = this;

        private void OnDisable()
        {
            if (ReferenceEquals(RewardFx.Hud, this)) RewardFx.Hud = null;
        }

        // Only the right anchor moves: the prefab's offsets (e.g. the fill art reaching over the frame) stay.
        private static void SetFill(RectTransform fill, float ratio) =>
            fill.anchorMax = new Vector2(ratio, fill.anchorMax.y);

        private void RenderQuest(QuestTrackerInfo quest)
        {
            questPanel.SetActive(quest != null);
            if (quest == null) return;
            questCategory.text = quest.Category;
            questId.text = quest.Id;
            questTitle.text = quest.Title;

            while (questSteps.Count < quest.Steps.Count)
            {
                var template = questSteps[0];
                questSteps.Add(Instantiate(template, template.transform.parent));
            }
            for (int i = 0; i < questSteps.Count; i++)
            {
                bool used = i < quest.Steps.Count;
                questSteps[i].gameObject.SetActive(used);
                if (used) questSteps[i].Render(quest.Steps[i]);
            }
        }

        private void RenderLastSign(LastSignInfo sign)
        {
            bool has = sign != null && !string.IsNullOrEmpty(sign.Glyph);
            lastSignLabel.text = has ? "Vừa ký" : "Chưa ký ký hiệu nào";
            lastSignGlyph.gameObject.SetActive(has);
            scoreBadge.gameObject.SetActive(has);
            if (!has) return;
            lastSignGlyph.text = sign.Glyph;
            scoreText.text = sign.Score.ToString();
            scoreBadge.sprite = HudFormat.Passed(sign.Score) ? scorePassSprite : scoreFailSprite;
        }

        private void Update()
        {
            // Popups like the encounter bring their own HP and camera: the HUD steps aside while they are open.
            var stack = UIScreenStack.Instance;
            bool hidden = stack != null && stack.HidesHud;
            _group.alpha = hidden ? 0f : 1f;
            _group.blocksRaycasts = !hidden;
            UpdateCorners();
            UpdateCameraDot();
            var keyboard = Keyboard.current;
            if (keyboard == null || GameplayInput.Blocked) return;
            if (keyboard.bKey.wasPressedThisFrame) RequestMenu(HudMenu.SignBook);
            if (keyboard.mKey.wasPressedThisFrame) RequestMenu(HudMenu.Map);
            if (keyboard.jKey.wasPressedThisFrame) RequestMenu(HudMenu.Quest);
            if (keyboard.cKey.wasPressedThisFrame) CameraVisible = !CameraVisible;
            if (keyboard.nKey.wasPressedThisFrame) MinimapVisible = !MinimapVisible;
        }

        // Keys keep working while faded (the banner does not block input); clicks only once they are back.
        private void UpdateCorners()
        {
            float alpha = 1f - HudCorners.Amount;
            foreach (var corner in corners)
            {
                if (corner.alpha != alpha) corner.alpha = alpha;
                corner.blocksRaycasts = alpha >= 1f;
            }
        }

        private void UpdateCameraDot()
        {
            var source = CameraFeedService.Instance != null ? CameraFeedService.Instance.Source : null;
            var state = source != null ? source.State : CameraFeedState.Off;
            var color = state == CameraFeedState.Live && source.HasFrame ? dotLive
                : state == CameraFeedState.Starting || state == CameraFeedState.Live ? dotStarting
                : dotOff;
            if (cameraDot.color != color) cameraDot.color = color;
        }
    }
}
