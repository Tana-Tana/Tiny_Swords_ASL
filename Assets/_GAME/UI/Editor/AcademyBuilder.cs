using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;
using static SignQuest.UI.Editor.UIBuilder;

namespace SignQuest.UI.Editor
{
    /// <summary>
    /// Popup_Academy (Học Viện lesson board): two columns of <see cref="SignBookCard"/>s, MỚI and ÔN LẠI, on a paper
    /// panel, in the Popup_Shrine / Popup_SignBook style. Rebuilding overwrites the prefab: change the layout here.
    /// </summary>
    public static class AcademyBuilder
    {
        public const string PopupPath = UIAssetSetup.Root + "/Prefabs/Popup_Academy.prefab";

        private const float PanelScale = 0.375f;
        /// <summary>Cards made by the builder per column (the lesson set has 4); the pool clones more when needed.</summary>
        private const int PrebuiltCards = 4;
        /// <summary>Card cell, mockup px (the Sign Book's cards are 143 × 118).</summary>
        private static readonly Vector2 CardSize = new Vector2(230f, 200f);
        /// <summary>Glyph sizes, canvas units, by SignBookModel.GlyphSizeIndex (letter / short word / long word): 2× the book's.</summary>
        private static readonly float[] CardGlyphSizes = { 120f, 72f, 50f };

        // This board's card instances: big glyph, readable meaning (prefab overrides; the shared card stays as it is).
        private static void EnlargeCard(GameObject card)
        {
            var view = card.GetComponent<SignBookCard>();
            var so = new SerializedObject(view);
            var sizes = so.FindProperty("glyphSizes");
            sizes.arraySize = CardGlyphSizes.Length;
            for (int i = 0; i < CardGlyphSizes.Length; i++) sizes.GetArrayElementAtIndex(i).floatValue = CardGlyphSizes[i];
            so.ApplyModifiedPropertiesWithoutUndo();
            var glyph = card.transform.Find("Glyph")?.GetComponent<TMP_Text>();
            if (glyph != null)
            {
                glyph.fontSize = CardGlyphSizes[0];
                glyph.alignment = TextAlignmentOptions.Center;
            }
            var meaning = card.transform.Find("Meaning")?.GetComponent<TMP_Text>();
            if (meaning != null)
            {
                meaning.fontSize = Px(15f);
                meaning.alignment = TextAlignmentOptions.Center;
            }
        }

        [MenuItem("Tools/SignQuest/UI/Build Popup_Academy")]
        public static void Build()
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            UIAssetSetup.EnsureAll();
            var card = AssetDatabase.LoadAssetAtPath<GameObject>(SignBookBuilder.CardPath) ?? SignBookBuilder.BuildCard();
            BuildPopup(card);
            Debug.Log("[UI] Popup_Academy written to " + PopupPath);
        }

        public static GameObject BuildPopup(GameObject cardPrefab)
        {
            var root = New("Popup_Academy", null);
            Stretch(Rect(root));
            var screen = root.AddComponent<AcademyScreen>();
            SetBool(screen, "hidesHud", true);

            var dim = New("Dim", root.transform, typeof(Image));
            Stretch(Rect(dim));
            Themed(dim.GetComponent<Image>(), ThemeToken.Overlay); // raycast target: blocks clicks to the game

            // top 40, centered, width 1080; height follows the content.
            var panel = New("Panel", root.transform);
            TopCenter(Rect(panel), 40f, 1080f, 600f);
            ArtFrame(panel, TinyArt.Paper, PanelScale);
            Box<VerticalLayoutGroup>(panel, ArtPadding(TinyArt.Paper, PanelScale, 30f, 24f), 12f, TextAnchor.UpperLeft, true);
            Fit(panel, false, true);

            BuildHeader(panel.transform, screen);
            var columns = New("Columns", panel.transform);
            Box<HorizontalLayoutGroup>(columns, 0f, 0f, 4f, 0f, 28f, TextAnchor.UpperLeft, true);
            BuildColumn(columns.transform, screen, "New", "MỚI", "newCaption", "newCards", "newEmpty", cardPrefab);
            BuildColumn(columns.transform, screen, "Review", "ÔN LẠI", "reviewCaption", "reviewCards", "reviewEmpty", cardPrefab);

            Text(panel.transform, "Footer", "Enter · học chữ tiếp theo     Bấm thẻ ÔN LẠI để luyện lại     Esc · rời Học Viện",
                15f, ThemeFont.Body, 400, ThemeToken.InkMuted);
            root.SetActive(false);
            return SavePrefab(root, PopupPath);
        }

        // "HỌC VIỆN · LÂU ĐÀI BÌNH MINH" + close, then "Pháp sư Lam".
        private static void BuildHeader(Transform parent, AcademyScreen screen)
        {
            var row = New("HeaderRow", parent);
            Box<HorizontalLayoutGroup>(row, 0f, 0f, 0f, 0f, 10f, TextAnchor.MiddleLeft);
            var title = NoWrap(Text(row.transform, "Title", "HỌC VIỆN · LÂU ĐÀI BÌNH MINH", 30f, ThemeFont.Body, 800, ThemeToken.Ink));
            Size(title.gameObject, 0f, -1f, 1f);
            var close = New("Close", row.transform);
            Size(close, 40f, 40f);
            var closeImage = close.AddComponent<Image>();
            SetArt(closeImage, TinyArt.CloseIcon, 1f);
            closeImage.preserveAspect = true;
            closeImage.raycastTarget = true;
            var closeButton = close.AddComponent<Button>();
            closeButton.targetGraphic = closeImage;

            var teacher = NoWrap(Text(parent, "Teacher", "Pháp sư Lam", 17f, ThemeFont.Body, 400, ThemeToken.InkMuted));
            Assign(screen, "title", title);
            Assign(screen, "teacher", teacher);
            Assign(screen, "closeButton", closeButton);
        }

        // Section label, caption, a 2-column grid of cards, and the line shown when the column is empty.
        private static void BuildColumn(Transform parent, AcademyScreen screen, string name, string label, string captionField,
            string cardsField, string emptyField, GameObject cardPrefab)
        {
            var column = New(name, parent);
            Size(column, 0f, -1f, 1f);
            Box<VerticalLayoutGroup>(column, 0f, 0f, 0f, 0f, 8f, TextAnchor.UpperLeft, true);
            NoWrap(Text(column.transform, "Label", label, 22f, ThemeFont.Body, 800, ThemeToken.Ink));
            var caption = Text(column.transform, "Caption", "Học lần đầu · +15 EXP · +5 coin", 15f, ThemeFont.Body, 400,
                ThemeToken.InkMuted);

            // Big cards, the letter large as in the Sign Book's detail: they are what the player learns here.
            var grid = New("Cards", column.transform);
            var layout = grid.AddComponent<GridLayoutGroup>();
            layout.spacing = Px(14f, 14f);
            layout.cellSize = Px(CardSize);
            layout.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
            layout.constraintCount = 2;
            Fit(grid, false, true);

            var serialized = new SerializedObject(screen);
            var list = serialized.FindProperty(cardsField);
            list.arraySize = PrebuiltCards;
            for (int i = 0; i < PrebuiltCards; i++)
            {
                var card = UIBuilder.Instantiate(cardPrefab, grid.transform);
                card.name = i == 0 ? "Card" : $"Card ({i})";
                EnlargeCard(card);
                list.GetArrayElementAtIndex(i).objectReferenceValue = card.GetComponent<SignBookCard>();
            }
            serialized.ApplyModifiedPropertiesWithoutUndo();

            var empty = Text(column.transform, "Empty", "Chưa có chữ nào", 16f, ThemeFont.Body, 400, ThemeToken.InkMutedAlt);
            empty.gameObject.SetActive(false);
            Assign(screen, captionField, caption);
            Assign(screen, emptyField, empty);
        }
    }
}
