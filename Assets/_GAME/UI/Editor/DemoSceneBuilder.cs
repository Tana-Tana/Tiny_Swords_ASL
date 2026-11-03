using SignQuest.Demo;
using SignQuest.UI.TestScenes;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;
using static SignQuest.UI.Editor.UIBuilder;

namespace SignQuest.UI.Editor
{
    /// <summary>
    /// Demo.unity: the playable demo round. Holds only the UI, the SignInput prefab, the demo controller and the
    /// demo spots (Bà Vú, chest, goblin, practice station); the map, player and cameras come from Map.unity, which
    /// <see cref="DemoGameController"/> loads additively on Play, so Map.unity stays untouched.
    /// Rebuilding overwrites the scene.
    /// </summary>
    public static class DemoSceneBuilder
    {
        private const string ScenePath = "Assets/_GAME/Scenes/Demo.unity";
        private const string NannyPrefab = "Assets/_GAME/Prefabs/NPC/Gwen.prefab";
        private const string GoblinPrefab = "Assets/HeroEditor4D/FantasyHeroes/Prefabs/Goblin.prefab";

        // World positions on Map.unity, picked around the player's start (20, -8) on the same ground level.
        private static readonly Vector3 NannyAt = new Vector3(22.8f, -7.4f, 0f);
        private static readonly Vector3 ChestAt = new Vector3(17.6f, -9.9f, 0f);
        private static readonly Vector3 GoblinAt = new Vector3(13.0f, -3.8f, 0f);
        // The station is the map's red barracks north of Bà Vú (Props_L1/Barracks_Red, bottom at (23.5, 3.15)):
        // the spot is at its door, the sign on the front of its roof, above the hand that points at the door.
        private static readonly Vector3 StationAt = new Vector3(23.5f, 2.6f, 0f);
        private static readonly Vector3 StationSignAt = new Vector3(23.5f, 4.95f, 0f);

        private const string Cursors = "Assets/Tiny Swords/UI Elements/Cursors/";
        private static readonly TinyArt Hand = new TinyArt(Cursors + "Cursor_02.png");
        private static readonly TinyArt Arrow = new TinyArt("Assets/HeroEditor4D/Common/Images/Icons/Arrow.png");
        /// <summary>Corner brackets, sheet order: top-left, top-right, bottom-left, bottom-right.</summary>
        private static readonly TinyArt[] Corners =
        {
            new TinyArt(Cursors + "Cursor_04.png", subSprite: "Cursor_04_0"),
            new TinyArt(Cursors + "Cursor_04.png", subSprite: "Cursor_04_1"),
            new TinyArt(Cursors + "Cursor_04.png", subSprite: "Cursor_04_2"),
            new TinyArt(Cursors + "Cursor_04.png", subSprite: "Cursor_04_3"),
        };

        [MenuItem("Tools/SignQuest/Build Demo Scene")]
        public static void Build()
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            UIAssetSetup.EnsureAll();
            var paths = new[]
            {
                FoundationBuilder.UIRootPath, HudExploreBuilder.HudPath, HudExploreBuilder.ToastPath,
                HudExploreBuilder.KeyPromptPath, LearnSignBuilder.PopupPath, PracticeBuilder.PopupPath,
                EncounterBuilder.PopupPath, DialogueBuilder.PopupPath, SignBookBuilder.PopupPath,
                SignInputBuilder.PrefabPath, NannyPrefab, GoblinPrefab,
            };
            var p = new GameObject[paths.Length];
            for (int i = 0; i < paths.Length; i++)
            {
                p[i] = AssetDatabase.LoadAssetAtPath<GameObject>(paths[i]);
                if (p[i] != null) continue;
                Debug.LogError($"[Demo] {paths[i]} missing (UI prefabs: run their Tools/SignQuest/UI builders first)");
                return;
            }

            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            // After NewScene: it unloads unused assets, which would invalidate assets loaded before.
            var library = SignVideoLibraryBuilder.Build();
            var chest = TinyArt.ChestClosed.Sprite;

            UIBuilder.Instantiate(p[9], null); // SignInput: recognizer + CameraFeedService + SignInputService
            var uiRoot = UIBuilder.Instantiate(p[0], null);
            var hudCanvas = uiRoot.transform.Find("HUDCanvas");
            var popups = uiRoot.transform.Find("PopupCanvas");
            var toastCanvas = uiRoot.transform.Find("ToastCanvas");
            var hud = UIBuilder.Instantiate(p[1], hudCanvas);
            BuildStationSign(hudCanvas);
            var guide = BuildGuide(hudCanvas);
            var keyPrompt = UIBuilder.Instantiate(p[3], hudCanvas);
            keyPrompt.SetActive(false);
            UIBuilder.Instantiate(p[2], toastCanvas);
            var book = UIBuilder.Instantiate(p[8], popups);
            var practice = UIBuilder.Instantiate(p[5], popups);
            var encounter = UIBuilder.Instantiate(p[6], popups);
            var dialogue = UIBuilder.Instantiate(p[7], popups);
            // The lesson opens over the dialogue and the fight, so it must draw on top.
            var learn = UIBuilder.Instantiate(p[4], popups);
            var coach = BuildCoach(popups);

            var controller = new GameObject("DemoGame").AddComponent<DemoGameController>();
            Assign(controller, "hud", hud.GetComponent<HudExploreScreen>());
            Assign(controller, "keyPrompt", keyPrompt.GetComponent<KeyPrompt>());
            Assign(controller, "learn", learn.GetComponent<LearnSignScreen>());
            Assign(controller, "practice", practice.GetComponent<PracticeScreen>());
            Assign(controller, "encounter", encounter.GetComponent<EncounterScreen>());
            Assign(controller, "dialogue", dialogue.GetComponent<DialogueScreen>());
            Assign(controller, "book", book.GetComponent<SignBookScreen>());
            Assign(controller, "library", library);
            Assign(controller, "chestPicture", chest);
            Assign(controller, "help", BuildHelp(hudCanvas));
            Assign(controller, "debugPanel", BuildDebugPanel(toastCanvas));
            Assign(controller, "guide", guide);
            Assign(controller, "coach", coach);

            var world = new GameObject("DemoWorld").transform;
            Spot(UIBuilder.Instantiate(p[10], world), NannyAt, DemoSpotKind.Npc, "Bà Vú", "Nói chuyện với Bà Vú", 1.6f);
            var station = new GameObject("TramLuyenTap");
            station.transform.SetParent(world, false);
            Spot(station, StationAt, DemoSpotKind.Station, "Trạm Luyện Tập", "Vào Trạm Luyện Tập", 1.8f);
            var goblin = UIBuilder.Instantiate(p[11], world);
            goblin.transform.localScale = Vector3.one * 0.75f; // as the NPC prefabs
            FaceDown(goblin);
            Spot(goblin, GoblinAt, DemoSpotKind.Monster, "Goblin", "Đánh Goblin", 2f);
            var chestGo = new GameObject("RuongTapSu", typeof(SpriteRenderer));
            chestGo.transform.SetParent(world, false);
            chestGo.GetComponent<SpriteRenderer>().sprite = chest;
            chestGo.transform.localScale = Vector3.one * 0.6f;
            Spot(chestGo, ChestAt, DemoSpotKind.Chest, "Rương Tập Sự", "Mở Rương Tập Sự", 1.5f);

            EditorSceneManager.SaveScene(scene, ScenePath);
            Debug.Log("[Demo] Scene written to " + ScenePath + ". Play it: Map.unity is loaded on top.");
        }

        private static void Spot(GameObject go, Vector3 at, DemoSpotKind kind, string displayName, string action, float radius)
        {
            go.transform.position = at;
            var spot = go.AddComponent<DemoSpot>();
            spot.kind = kind;
            spot.displayName = displayName;
            spot.promptAction = action;
            spot.radius = radius;
        }

        /// <summary>
        /// HeroEditor's sample prefabs show all four directions side by side until a direction is set.
        /// Character4D lives in Assembly-CSharp, out of reach of this assembly, hence the reflection.
        /// </summary>
        private static void FaceDown(GameObject character)
        {
            foreach (var c in character.GetComponents<Component>())
            {
                var method = c != null && c.GetType().Name == "Character4D" ? c.GetType().GetMethod("SetDirection") : null;
                if (method == null) continue;
                method.Invoke(c, new object[] { Vector2.down });
                EditorUtility.SetDirty(c);
                return;
            }
            Debug.LogWarning("[Demo] No Character4D on " + character.name);
        }

        private static GameObject BuildHelp(Transform hudCanvas)
        {
            var panel = New("DemoHelp", hudCanvas);
            Center(Rect(panel), 600f, 250f);
            Rounded(panel, ThemeToken.NightPanel, 10f).raycastTarget = false;
            var text = Text(panel.transform, "Text",
                "<b>SIGNQUEST · DEMO</b>  (F1 ẩn/hiện)\n" +
                "WASD / mũi tên · đi     E · nói chuyện, mở rương, đánh quái, vào trạm\n" +
                "B · Sổ Ký Hiệu     C · camera HUD (nhận diện tự do)     R · thử lại máy nhận diện\n" +
                "Đi theo mũi tên vàng: Bà Vú → Rương bên hồ → Goblin phía tây → Trạm Luyện Tập (nhà lính) → Sổ\n" +
                "<b>Dự phòng:</b> F5 · ép ký ĐÚNG     F6 · ép ký SAI     F2 · bảng debug\n" +
                "Esc · đóng popup     1 / 2 / 3 · chọn câu trả lời bằng phím",
                13f, ThemeFont.Body, 400, ThemeToken.Parchment);
            text.lineSpacing = 12f;
            Stretch(text.rectTransform, 16f, 12f, 16f, 12f);
            panel.SetActive(false);
            return panel;
        }

        /// <summary>"TRẠM LUYỆN TẬP" ribbon over the barracks; behind the HUD panels.</summary>
        private static void BuildStationSign(Transform hudCanvas)
        {
            var ribbon = SmallRibbon(hudCanvas, "StationSign", 0.45f, 6f, TinyArt.SmallRibbonYellow);
            ribbon.transform.SetAsFirstSibling();
            var rt = Rect(ribbon);
            rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.pivot = new Vector2(0.5f, 0f);
            Outlined(NoWrap(Text(ribbon.transform, "Text", "TRẠM LUYỆN TẬP", 12f, ThemeFont.Body, 800, ThemeToken.White,
                TextAlignmentOptions.Center)));
            var label = ribbon.AddComponent<DemoWorldLabel>();
            var so = new SerializedObject(label);
            so.FindProperty("worldPosition").vector3Value = StationSignAt;
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        /// <summary>Arrow around Pim + its label, and the hand over the objective; behind the HUD panels.</summary>
        private static DemoGuide BuildGuide(Transform hudCanvas)
        {
            var root = New("QuestGuide", hudCanvas);
            root.transform.SetSiblingIndex(1);
            Stretch(Rect(root));

            var arrow = Picture(root.transform, "Arrow", Arrow, Px(44f, 44f), new Vector2(0.5f, 0.5f));
            Themed(arrow, ThemeToken.Gold);
            var outline = arrow.gameObject.AddComponent<Outline>();
            outline.effectColor = new Color(0.12f, 0.09f, 0.06f, 1f);
            outline.effectDistance = new Vector2(3f, -3f);

            var label = Outlined(NoWrap(Text(root.transform, "Label", "Bà Vú · 6 m", 11f, ThemeFont.Body, 700,
                ThemeToken.White, TextAlignmentOptions.Center)));
            Point(label.rectTransform, Px(200f, 20f), new Vector2(0.5f, 0.5f));
            var hand = Picture(root.transform, "Hand", Hand, Px(70f, 70f), HandTip);

            var guide = root.AddComponent<DemoGuide>();
            Assign(guide, "arrow", arrow.rectTransform);
            Assign(guide, "label", label);
            Assign(guide, "hand", hand.rectTransform);
            return guide;
        }

        // The tip of the index finger in Cursor_02 (64 px, the hand is drawn in the middle).
        private static readonly Vector2 HandTip = new Vector2(0.38f, 0.73f);

        /// <summary>Coach marks: 4 dim pieces around the hole, corner brackets, the tapping hand, the paper note.</summary>
        private static DemoCoach BuildCoach(Transform popups)
        {
            var root = New("Coach", popups);
            Stretch(Rect(root));
            var dims = new RectTransform[4];
            string[] dimNames = { "DimTop", "DimBottom", "DimLeft", "DimRight" };
            for (int i = 0; i < dims.Length; i++)
            {
                var dim = New(dimNames[i], root.transform, typeof(Image));
                dim.GetComponent<Image>().color = new Color(0.03f, 0.04f, 0.07f, 0.86f);
                dims[i] = Point(Rect(dim), Vector2.zero, Vector2.zero);
            }
            var corners = new RectTransform[4];
            var cornerPivots = new[] { new Vector2(0f, 1f), new Vector2(1f, 1f), Vector2.zero, new Vector2(1f, 0f) };
            for (int i = 0; i < corners.Length; i++)
                corners[i] = Picture(root.transform, "Corner" + i, Corners[i], Px(30f, 30f), cornerPivots[i]).rectTransform;
            var hand = Picture(root.transform, "Hand", Hand, Px(80f, 80f), HandTip);

            var panel = New("Panel", root.transform);
            Point(Rect(panel), Px(300f, 110f), new Vector2(0.5f, 0.5f));
            ArtFrame(panel, TinyArt.Paper, 0.375f).raycastTarget = true;
            Box<VerticalLayoutGroup>(panel, ArtPadding(TinyArt.Paper, 0.375f, 8f, 2f), 5f, TextAnchor.UpperLeft, true);
            Fit(panel, false, true);
            var title = Text(panel.transform, "Title", "Video mẫu", 14f, ThemeFont.Body, 800, ThemeToken.Ink);
            var text = Text(panel.transform, "Text", "Xem người mẫu ký trước.", 12f, ThemeFont.Body, 400, ThemeToken.Ink);
            var footer = New("Footer", panel.transform);
            Box<HorizontalLayoutGroup>(footer, 0f, 0f, 4f, 0f, 10f, TextAnchor.MiddleLeft);
            var step = NoWrap(Text(footer.transform, "Step", "1 / 4", 11f, ThemeFont.Body, 700, ThemeToken.InkMuted));
            var skip = NoWrap(Text(footer.transform, "Skip", "Esc · bỏ qua", 10f, ThemeFont.Body, 400, ThemeToken.InkMuted,
                TextAlignmentOptions.Right));
            Size(skip.gameObject, -1f, -1f, 1f);
            var next = ArtButton(footer.transform, "Next", "Tiếp", TinyArt.BigButtonBlue, 0.25f, 34f, 12f, 700);
            Size(next.gameObject, 90f, 34f);

            var coach = root.AddComponent<DemoCoach>();
            Assign(coach, "dimTop", dims[0]);
            Assign(coach, "dimBottom", dims[1]);
            Assign(coach, "dimLeft", dims[2]);
            Assign(coach, "dimRight", dims[3]);
            var so = new SerializedObject(coach);
            var list = so.FindProperty("corners");
            list.arraySize = corners.Length;
            for (int i = 0; i < corners.Length; i++) list.GetArrayElementAtIndex(i).objectReferenceValue = corners[i];
            so.ApplyModifiedPropertiesWithoutUndo();
            Assign(coach, "hand", hand.rectTransform);
            Assign(coach, "panel", Rect(panel));
            Assign(coach, "title", title);
            Assign(coach, "text", text);
            Assign(coach, "step", step);
            Assign(coach, "next", next);
            Assign(coach, "nextLabel", next.GetComponentInChildren<TextMeshProUGUI>());
            root.SetActive(false);
            return coach;
        }

        private static Image Picture(Transform parent, string name, TinyArt art, Vector2 size, Vector2 pivot)
        {
            var image = New(name, parent, typeof(Image)).GetComponent<Image>();
            image.sprite = art.Sprite;
            if (image.sprite == null) Debug.LogWarning("[Demo] Sprite missing: " + art.Path + " " + art.SubSprite);
            image.raycastTarget = false;
            Point(image.rectTransform, size, pivot);
            return image;
        }

        /// <summary>Anchored at the parent's center, so runtime code positions it in the parent's local space.</summary>
        private static RectTransform Point(RectTransform rt, Vector2 size, Vector2 pivot)
        {
            rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.pivot = pivot;
            rt.sizeDelta = size;
            rt.anchoredPosition = Vector2.zero;
            return rt;
        }

        // On the toast canvas so it stays above full-screen popups.
        private static GameObject BuildDebugPanel(Transform canvas)
        {
            var panel = New("DebugPanel", canvas);
            var rt = Rect(panel);
            rt.anchorMin = rt.anchorMax = rt.pivot = Vector2.zero;
            rt.anchoredPosition = Px(12f, 100f);
            rt.sizeDelta = Px(270f, 190f);
            Rounded(panel, ThemeToken.NightPanel, 8f, 0.85f).raycastTarget = false;
            var text = Text(panel.transform, "Text", "SIGN INPUT", 10f, ThemeFont.Body, 400, ThemeToken.Parchment);
            text.richText = true;
            Stretch(text.rectTransform, 8f, 6f, 8f, 6f);
            var debug = panel.AddComponent<SignInputDebugPanel>();
            Assign(debug, "text", text);
            return panel;
        }
    }
}
