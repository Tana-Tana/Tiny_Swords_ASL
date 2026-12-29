using SignQuest.UI.TestScenes;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;
using static SignQuest.UI.Editor.UIBuilder;

namespace SignQuest.UI.Editor
{
    /// <summary>
    /// Step 6a of UI_LAYOUT_SPEC §5: Popup_SignBook (Dictionary.dc.html) with the shared SignBookCard prefab, and the
    /// UITest_SignBook scene (B opens the book). Rebuilding overwrites the files: change the layout here.
    /// </summary>
    public static class SignBookBuilder
    {
        public const string PopupPath = UIAssetSetup.Root + "/Prefabs/Popup_SignBook.prefab";
        public const string CardPath = UIAssetSetup.Root + "/Prefabs/Shared/SignBookCard.prefab";
        private const string ScenePath = UIAssetSetup.Root + "/Scenes/UITest_SignBook.unity";

        // Mockup px per source px.
        private const float BookScale = 0.375f;
        private const float PaperScale = 0.375f;
        private const float CardScale = 0.25f;
        private const float TabScale = 0.25f;
        private const float TagScale = 0.3f;
        private const float ButtonScale = 0.25f;

        /// <summary>Cards made by the builder: three rows, as in the mockup. The pool clones more when needed.</summary>
        private const int PrebuiltCards = 18;

        private static readonly Color GroundStandIn = UITheme.Hex("#5E8A50");

        [MenuItem("Tools/SignQuest/UI/Build Popup_SignBook + UITest_SignBook")]
        public static void BuildAll()
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            UIAssetSetup.EnsureAll();
            var uiRoot = AssetDatabase.LoadAssetAtPath<GameObject>(FoundationBuilder.UIRootPath);
            var hud = AssetDatabase.LoadAssetAtPath<GameObject>(HudExploreBuilder.HudPath);
            var toast = AssetDatabase.LoadAssetAtPath<GameObject>(HudExploreBuilder.ToastPath);
            if (uiRoot == null || hud == null || toast == null)
            {
                Debug.LogError("[UI] Build Foundation and HUD_Explore first");
                return;
            }

            var card = BuildCard();
            var popup = BuildPopup(card);
            BuildTestScene(uiRoot, hud, toast, popup);
        }

        // ---- SignBookCard: glyph, meaning, medal + accuracy; red rim and tag when it needs review ----

        public static GameObject BuildCard()
        {
            var root = New("SignBookCard", null);
            Rect(root).sizeDelta = Px(143f, 118f);
            var paper = ArtFrame(root, TinyArt.Paper, CardScale);
            paper.raycastTarget = true;
            var rim = New("ReviewRim", root.transform);
            Rounded(rim, ThemeToken.HpRed, 10f).raycastTarget = false;
            Stretch(Rect(rim), -3f, -3f, -3f, -3f);
            Ignore(rim);
            rim.transform.SetAsFirstSibling();
            Box<VerticalLayoutGroup>(root, ArtPadding(TinyArt.Paper, CardScale, 10f, 9f), 3f, TextAnchor.UpperLeft, true);

            var glyph = NoWrap(Text(root.transform, "Glyph", "HELLO", 24f, ThemeFont.Pixel, 700, ThemeToken.Ink));
            // Overflow, not Ellipsis: a tall pixel glyph that does not quite fit the card's height must still show (with
            // Ellipsis TMP hides the whole line). Long words get a smaller size from SignBookModel.GlyphSizeIndex.
            glyph.overflowMode = TextOverflowModes.Overflow;
            var meaning = Text(root.transform, "Meaning", "xin chào", 11f, ThemeFont.Body, 400, ThemeToken.InkMuted);
            Size(New("Spacer", root.transform), -1f, 0f, -1f, 1f);

            var footer = New("Footer", root.transform);
            Box<HorizontalLayoutGroup>(footer, 0f, 0f, 0f, 0f, 4f, TextAnchor.MiddleLeft);
            var badge = New("Medal", footer.transform);
            var badgeImage = Rounded(badge, ThemeToken.MedalGold, 4f);
            badgeImage.raycastTarget = false;
            Box<HorizontalLayoutGroup>(badge, 6f, 6f, 2f, 2f, 0f, TextAnchor.MiddleCenter);
            var medal = NoWrap(Text(badge.transform, "Text", "VÀNG", 10f, ThemeFont.Body, 800, ThemeToken.Ink));
            Size(New("Gap", footer.transform), 0f, -1f, 1f);
            var accuracy = NoWrap(Text(footer.transform, "Accuracy", "92%", 10f, ThemeFont.Body, 400, ThemeToken.InkMuted,
                TextAlignmentOptions.Right));

            // top: -7px; right: -7px over the corner.
            var tag = SmallRibbon(root.transform, "ReviewTag", TagScale, 0f, TinyArt.SmallRibbonRed);
            Ignore(tag);
            TopRight(Rect(tag), -7f, -7f, 60f, ArtSize(TinyArt.SmallRibbonRed, TagScale).y);
            var tagText = Outlined(NoWrap(Text(tag.transform, "Text", "HAY SAI", 9f, ThemeFont.Body, 800, ThemeToken.White)));

            var button = root.AddComponent<Button>();
            button.targetGraphic = paper;
            var colors = button.colors;
            colors.highlightedColor = new Color(0.92f, 0.92f, 0.92f, 1f);
            colors.pressedColor = new Color(0.8f, 0.8f, 0.8f, 1f);
            colors.selectedColor = Color.white;
            colors.fadeDuration = 0.05f;
            button.colors = colors;

            var view = root.AddComponent<SignBookCard>();
            Assign(view, "button", button);
            Assign(view, "paper", paper);
            Assign(view, "glyph", glyph);
            Assign(view, "glyphColor", glyph.GetComponent<ThemeColor>());
            Assign(view, "meaning", meaning);
            Assign(view, "medalBadge", badgeImage);
            Assign(view, "medalBadgeColor", badge.GetComponent<ThemeColor>());
            Assign(view, "medalText", medal);
            Assign(view, "medalTextColor", medal.GetComponent<ThemeColor>());
            Assign(view, "accuracy", accuracy);
            Assign(view, "reviewRim", rim);
            Assign(view, "reviewTag", tag);
            Assign(view, "reviewTagText", tagText);
            var serialized = new SerializedObject(view);
            var sizes = serialized.FindProperty("glyphSizes");
            sizes.arraySize = 3;
            sizes.GetArrayElementAtIndex(0).floatValue = Px(40f);
            sizes.GetArrayElementAtIndex(1).floatValue = Px(24f);
            sizes.GetArrayElementAtIndex(2).floatValue = Px(17f);
            serialized.ApplyModifiedPropertiesWithoutUndo();
            return SavePrefab(root, CardPath);
        }

        // ---- Popup_SignBook ----

        public static GameObject BuildPopup(GameObject cardPrefab)
        {
            var root = New("Popup_SignBook", null);
            Stretch(Rect(root));
            var screen = root.AddComponent<SignBookScreen>();
            SetBool(screen, "hidesHud", true);

            var background = New("Background", root.transform);
            Stretch(Rect(background));
            Rounded(background, ThemeToken.Night, 0f); // raycast target: blocks clicks to the game

            // left/right 32, top/bottom 24: the book is a wood table; the sidebar sits on the wood, the cards on paper.
            var book = New("Book", root.transform);
            Stretch(Rect(book), 32f, 24f, 32f, 24f);
            // Tiled: stretching the small plank center over the whole book blows the wood grain up.
            ArtFrame(book, TinyArt.WoodTable, BookScale).type = Image.Type.Tiled;
            Box<HorizontalLayoutGroup>(book, ArtPadding(TinyArt.WoodTable, BookScale), 0f, TextAnchor.UpperLeft, true);

            BuildSidebar(book.transform, screen);
            BuildContent(book.transform, screen, cardPrefab);
            root.SetActive(false);
            return SavePrefab(root, PopupPath);
        }

        // width 250, padding 22 16: title, description, 3 tabs, "Mốc thông thạo" at the bottom.
        private static void BuildSidebar(Transform parent, SignBookScreen screen)
        {
            var side = New("Sidebar", parent);
            // flexible 0: the tabs' flexible labels would otherwise give the sidebar a share of the free width.
            Size(side, 246f, -1f, 0f);
            Box<VerticalLayoutGroup>(side, 12f, 12f, 16f, 10f, 6f, TextAnchor.UpperLeft, true);

            // Body font: the pixel font has no Vietnamese accents.
            Outlined(NoWrap(Text(side.transform, "Title", "SỔ KÝ HIỆU", 24f, ThemeFont.Body, 800, ThemeToken.Gold)));
            Outlined(Text(side.transform, "Description", "Những gì Pim đã học. Bấm một thẻ để mở trang luyện.", 12f,
                ThemeFont.Body, 400, ThemeToken.Parchment));
            Size(New("Gap", side.transform), -1f, 4f);

            var serialized = new SerializedObject(screen);
            var tabs = serialized.FindProperty("tabs");
            tabs.arraySize = 3;
            Tab(side.transform, "TabLetters", "Chữ cái", "12 / 26", false, tabs.GetArrayElementAtIndex(0));
            Tab(side.transform, "TabWords", "Từ", "13 / 100", true, tabs.GetArrayElementAtIndex(1));
            Tab(side.transform, "TabReview", "Cần ôn", "6", false, tabs.GetArrayElementAtIndex(2));
            serialized.ApplyModifiedPropertiesWithoutUndo();

            Size(New("Spacer", side.transform), -1f, 0f, -1f, 1f);

            var mastery = New("Mastery", side.transform);
            ArtFrame(mastery, TinyArt.WoodSlots, PaperScale);
            Box<VerticalLayoutGroup>(mastery, ArtPadding(TinyArt.WoodSlots, PaperScale, 8f, 6f), 6f, TextAnchor.UpperLeft,
                true);
            Outlined(NoWrap(Text(mastery.transform, "Title", "Mốc thông thạo", 12f, ThemeFont.Body, 800,
                ThemeToken.Parchment)));
            Assign(screen, "bronzeCount", MedalRow(mastery.transform, SignMedal.Bronze, "11"));
            Assign(screen, "silverCount", MedalRow(mastery.transform, SignMedal.Silver, "6"));
            Assign(screen, "goldCount", MedalRow(mastery.transform, SignMedal.Gold, "3"));
            Assign(screen, "diamondCount", MedalRow(mastery.transform, SignMedal.Diamond, "0"));
        }

        /// <summary>
        /// min-height 48, label left and count right. Selected: paper with a gold rim and dark text; otherwise light
        /// outlined text straight on the wood.
        /// </summary>
        private static void Tab(Transform parent, string name, string label, string count, bool selected,
            SerializedProperty refs)
        {
            var tab = New(name, parent);
            Size(tab, -1f, 48f);
            // Click area as a child: an Image on the tab itself would size it by the group (LayoutGroupSize), not 48.
            var hit = New("Hit", tab.transform, typeof(Image)).GetComponent<Image>();
            hit.color = Color.clear;
            Stretch(hit.rectTransform);
            Ignore(hit.gameObject);

            var on = New("Selected", tab.transform);
            Rounded(on, ThemeToken.Gold, 8f).raycastTarget = false;
            Stretch(Rect(on));
            Ignore(on);
            var paper = New("Paper", on.transform);
            Stretch(Rect(paper), 2.5f, 2.5f, 2.5f, 2.5f);
            ArtFrame(paper, TinyArt.Paper, TabScale);
            on.SetActive(selected);

            Box<HorizontalLayoutGroup>(tab, 12f, 12f, 0f, 0f, 8f, TextAnchor.MiddleLeft);
            var labelText = NoWrap(Text(tab.transform, "Label", label, 14f, ThemeFont.Body, 600,
                selected ? ThemeToken.Ink : ThemeToken.Parchment));
            Size(labelText.gameObject, 0f, -1f, 1f);
            var countText = NoWrap(Text(tab.transform, "Count", count, 12f, ThemeFont.Body, 400,
                selected ? ThemeToken.Ink : ThemeToken.Parchment, TextAlignmentOptions.Right));
            if (!selected)
            {
                Outlined(labelText);
                Outlined(countText);
            }

            var button = tab.AddComponent<Button>();
            button.targetGraphic = hit;
            button.transition = Selectable.Transition.None;

            refs.FindPropertyRelative("button").objectReferenceValue = button;
            refs.FindPropertyRelative("selected").objectReferenceValue = on;
            refs.FindPropertyRelative("label").objectReferenceValue = labelText;
            refs.FindPropertyRelative("count").objectReferenceValue = countText;
        }

        /// <summary>Medal color chip, name, count.</summary>
        private static TextMeshProUGUI MedalRow(Transform parent, SignMedal medal, string count)
        {
            var row = New(medal.ToString(), parent);
            Box<HorizontalLayoutGroup>(row, 0f, 0f, 0f, 0f, 6f, TextAnchor.MiddleLeft);
            var chip = New("Chip", row.transform);
            Rounded(chip, SignMedals.Background(medal), 2f).raycastTarget = false;
            Size(chip, 10f, 10f);
            var label = Outlined(NoWrap(Text(row.transform, "Label", SignMedals.Name(medal), 12f, ThemeFont.Body, 400,
                ThemeToken.Parchment)));
            Size(label.gameObject, 0f, -1f, 1f);
            return Outlined(NoWrap(Text(row.transform, "Count", count, 12f, ThemeFont.Body, 800, ThemeToken.Parchment,
                TextAlignmentOptions.Right)));
        }

        // flex 1, padding 22 24, gap 14: search · sort · close, title + caption, the card grid.
        private static void BuildContent(Transform parent, SignBookScreen screen, GameObject cardPrefab)
        {
            var content = New("Content", parent);
            Size(content, 0f, -1f, 1f);
            ArtFrame(content, TinyArt.Paper, PaperScale);
            Box<VerticalLayoutGroup>(content, ArtPadding(TinyArt.Paper, PaperScale, 21f, 20f), 14f, TextAnchor.UpperLeft,
                true);

            var bar = New("TopBar", content.transform);
            Box<HorizontalLayoutGroup>(bar, 0f, 0f, 0f, 0f, 10f, TextAnchor.MiddleLeft);
            Assign(screen, "search", SearchField(bar.transform));
            var sort = ArtButton(bar.transform, "Sort", "Sắp xếp: Mới học gần nhất ▼", TinyArt.BigButtonBlue, ButtonScale,
                44f, 13f);
            var close = New("Close", bar.transform);
            Size(close, 44f, 44f);
            var closeImage = close.AddComponent<Image>();
            SetArt(closeImage, TinyArt.CloseIcon, 1f);
            closeImage.preserveAspect = true;
            closeImage.raycastTarget = true;
            var closeButton = close.AddComponent<Button>();
            closeButton.targetGraphic = closeImage;
            Assign(screen, "sortButton", sort);
            Assign(screen, "sortLabel", sort.GetComponentInChildren<TMP_Text>());
            Assign(screen, "closeButton", closeButton);

            var titleRow = New("TitleRow", content.transform);
            Box<HorizontalLayoutGroup>(titleRow, 0f, 0f, 0f, 0f, 16f, TextAnchor.LowerLeft);
            var title = NoWrap(Text(titleRow.transform, "Title", "Từ", 20f, ThemeFont.Body, 800, ThemeToken.Ink));
            var caption = Text(titleRow.transform, "Caption", "Ô “?”: từ chưa học, dạy khi gặp lần đầu", 12f,
                ThemeFont.Body, 400, ThemeToken.InkMuted, TextAlignmentOptions.BottomRight);
            Size(caption.gameObject, 0f, -1f, 1f);
            Assign(screen, "title", title);
            Assign(screen, "caption", caption);

            BuildGrid(content.transform, screen, cardPrefab);
        }

        /// <summary>White input box with a magnifier and the placeholder (flat stand-in, no Tiny Swords input art).</summary>
        private static TMP_InputField SearchField(Transform parent)
        {
            var field = New("Search", parent);
            Size(field, 0f, 44f, 1f);
            // The box is a child so the field keeps its 44px (see LayoutGroupSize); clicks on it reach the field.
            var box = New("PH_SearchBox", field.transform);
            Stretch(Rect(box));
            Ignore(box);
            var fill = Panel(box, ThemeToken.White, 10f, 2f, ThemeToken.InkBorder);
            Box<HorizontalLayoutGroup>(field, 2f + 12f, 2f + 12f, 0f, 0f, 8f, TextAnchor.MiddleLeft);

            // Magnifier from the ring sprite and a short bar (no search icon in the packs).
            var icon = New("PH_IconSearch", field.transform);
            Size(icon, 18f, 18f);
            var ring = New("Ring", icon.transform, typeof(Image)).GetComponent<Image>();
            ring.sprite = UIAssetSetup.RingSprite;
            ring.raycastTarget = false;
            Themed(ring, ThemeToken.InkMutedAlt);
            Stretch(ring.rectTransform, 1f, 1f, 4f, 4f);
            var handle = New("Handle", icon.transform);
            Rounded(handle, ThemeToken.InkMutedAlt, 1f).raycastTarget = false;
            var handleRect = BottomRight(Rect(handle), 0f, 1.5f, 2.5f, 7f);
            handleRect.pivot = new Vector2(0.5f, 0f);
            handleRect.localEulerAngles = new Vector3(0f, 0f, 45f);

            var area = New("TextArea", field.transform);
            Size(area, 0f, 30f, 1f);
            area.AddComponent<RectMask2D>();
            var placeholder = NoWrap(Text(area.transform, "Placeholder", "Tìm theo ký hiệu hoặc nghĩa tiếng Việt…", 14f,
                ThemeFont.Body, 400, ThemeToken.InkMuted, TextAlignmentOptions.MidlineLeft));
            Stretch(placeholder.rectTransform);
            var text = NoWrap(Text(area.transform, "Text", "", 14f, ThemeFont.Body, 400, ThemeToken.Ink,
                TextAlignmentOptions.MidlineLeft));
            Stretch(text.rectTransform);

            var input = field.AddComponent<TMP_InputField>();
            input.textViewport = Rect(area);
            input.textComponent = text;
            input.placeholder = placeholder;
            input.targetGraphic = fill.GetComponent<Image>();
            input.lineType = TMP_InputField.LineType.SingleLine;
            input.characterLimit = 40;
            input.richText = false;
            input.customCaretColor = true;
            input.caretColor = UITheme.Hex("#2B1D12");
            input.caretWidth = 2;
            input.selectionColor = new Color(0.56f, 0.83f, 0.86f, 0.75f);
            return input;
        }

        // flex: ScrollRect over a 6-column grid, gap 10, cards 118 high.
        private static void BuildGrid(Transform parent, SignBookScreen screen, GameObject cardPrefab)
        {
            var grid = New("Grid", parent);
            Size(grid, -1f, 0f, -1f, 1f);

            // The viewport reaches 8px over the top and right so the review tags (-7px) are not clipped.
            var scrollGo = New("Scroll", grid.transform);
            Stretch(Rect(scrollGo), 0f, -8f, -8f, 0f);
            var scroll = scrollGo.AddComponent<ScrollRect>();
            var viewport = New("Viewport", scrollGo.transform);
            Stretch(Rect(viewport));
            viewport.AddComponent<RectMask2D>();
            viewport.AddComponent<Image>().color = Color.clear; // catches the scroll wheel between cards

            var cards = New("Cards", viewport.transform);
            var cardsRect = Rect(cards);
            cardsRect.anchorMin = new Vector2(0f, 1f);
            cardsRect.anchorMax = new Vector2(1f, 1f);
            cardsRect.pivot = new Vector2(0.5f, 1f);
            cardsRect.offsetMin = cardsRect.offsetMax = Vector2.zero;
            var layout = cards.AddComponent<GridLayoutGroup>();
            int pad = Mathf.RoundToInt(Px(8f));
            layout.padding = new RectOffset(0, pad, pad, pad);
            layout.spacing = Px(10f, 10f);
            layout.cellSize = Px(143f, 118f);
            layout.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
            layout.constraintCount = SignBookModel.Columns;
            Fit(cards, false, true);
            cards.AddComponent<FlexibleGridColumns>();

            scroll.content = cardsRect;
            scroll.viewport = Rect(viewport);
            scroll.horizontal = false;
            scroll.movementType = ScrollRect.MovementType.Clamped;
            scroll.scrollSensitivity = Px(24f);

            var list = new SerializedObject(screen);
            var refs = list.FindProperty("cards");
            refs.arraySize = PrebuiltCards;
            for (int i = 0; i < PrebuiltCards; i++)
            {
                var card = UIBuilder.Instantiate(cardPrefab, cards.transform);
                card.name = i == 0 ? "Card" : $"Card ({i})";
                refs.GetArrayElementAtIndex(i).objectReferenceValue = card.GetComponent<SignBookCard>();
            }
            list.ApplyModifiedPropertiesWithoutUndo();

            var empty = Text(grid.transform, "Empty", "Không có ký hiệu nào khớp. Thử gõ không dấu, vd “doi”.", 13f,
                ThemeFont.Body, 400, ThemeToken.InkMuted, TextAlignmentOptions.Top);
            TopStretch(empty.rectTransform, 0f, 24f, 0f, 40f);
            empty.gameObject.SetActive(false);

            Assign(screen, "scroll", scroll);
            Assign(screen, "empty", empty.gameObject);
        }

        // ---- UITest_SignBook ----

        private static void BuildTestScene(GameObject uiRootPrefab, GameObject hudPrefab, GameObject toastPrefab,
            GameObject bookPrefab)
        {
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            var cameraGo = new GameObject("Main Camera", typeof(Camera));
            cameraGo.tag = "MainCamera";
            var camera = cameraGo.GetComponent<Camera>();
            camera.orthographic = true;
            camera.orthographicSize = 5f;
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = GroundStandIn; // flat stand-in for the game behind the UI
            cameraGo.transform.position = new Vector3(0f, 0f, -10f);

            new GameObject("EventSystem", typeof(EventSystem), typeof(InputSystemUIInputModule));
            var service = new GameObject("CameraFeedService").AddComponent<CameraFeedService>();
            SetEnum(service, "mode", (int)CameraFeedMode.Fake);

            var uiRoot = UIBuilder.Instantiate(uiRootPrefab, null);
            var hudCanvas = uiRoot.transform.Find("HUDCanvas");
            var hud = UIBuilder.Instantiate(hudPrefab, hudCanvas);
            UIBuilder.Instantiate(toastPrefab, uiRoot.transform.Find("ToastCanvas"));
            var book = UIBuilder.Instantiate(bookPrefab, uiRoot.transform.Find("PopupCanvas"));

            var controller = new GameObject("UITestSignBook").AddComponent<UITestSignBookController>();
            Assign(controller, "hud", hud.GetComponent<HudExploreScreen>());
            Assign(controller, "book", book.GetComponent<SignBookScreen>());
            // Over the popup layer: the book covers the whole screen.
            Assign(controller, "help", BuildHelp(uiRoot.transform.Find("ToastCanvas")));

            EditorSceneManager.SaveScene(scene, ScenePath);
            Debug.Log("[UI] Scene written to " + ScenePath);
        }

        private static GameObject BuildHelp(Transform canvas)
        {
            var panel = New("TestHelp", canvas);
            Center(Rect(panel), 560f, 180f);
            ArtFrame(panel, TinyArt.SpecialPaper, PaperScale);
            var pad = ArtPadding(TinyArt.SpecialPaper, PaperScale, 14f, 8f);
            var text = Text(panel.transform, "Text",
                "<b>UITEST SIGNBOOK</b>  (F1 ẩn/hiện)\n" +
                "B hoặc nút Sổ · mở Sổ Ký Hiệu     Esc · xoá tìm kiếm / đóng\n" +
                "Bấm tab · đổi Chữ cái / Từ / Cần ôn     Sắp xếp · đổi thứ tự\n" +
                "Gõ vào ô tìm (không dấu cũng được: “doi” → HUNGRY)\n" +
                "Bấm thẻ · mở luyện (Popup_Practice ở bước sau)",
                13f, ThemeFont.Body, 400, ThemeToken.Parchment);
            text.lineSpacing = 12f;
            Stretch(text.rectTransform, pad.x, pad.y, pad.z, pad.w);
            panel.SetActive(false);
            return panel;
        }
    }
}
