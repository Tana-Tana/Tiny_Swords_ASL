using UnityEditor;
using UnityEngine;

namespace SignQuest.UI.Editor
{
    /// <summary>
    /// A Tiny Swords / HeroEditor sprite used by the builders, with what <see cref="UIBuilder.ArtFrame"/> needs to
    /// place it: the transparent <see cref="Margin"/> around the drawing and the <see cref="Content"/> inset where
    /// text and children go. Both in source pixels as (left, top, right, bottom), measured on the PNGs.
    /// </summary>
    public sealed class TinyArt
    {
        private const string UIElements = "Assets/Tiny Swords/UI Elements/";

        // Panels (UI_LAYOUT_SPEC §1.3: parchment panel → Tiny Swords paper / banner).
        public static readonly TinyArt Paper = new TinyArt(UIElements + "Papers/RegularPaper.png",
            new Vector4(12, 20, 12, 19), new Vector4(20, 26, 20, 24));
        /// <summary>Scroll with rolled ends at the bottom; the left flap and curls sit in the margins.</summary>
        public static readonly TinyArt Banner = new TinyArt(UIElements + "Banners/Banner.png",
            new Vector4(28, 60, 44, 17), new Vector4(64, 84, 60, 70));
        /// <summary>Wooden frame with metal corners and a dark base under the bottom edge.</summary>
        public static readonly TinyArt WoodTable = new TinyArt(UIElements + "Wood Table/WoodTable.png",
            new Vector4(44, 43, 44, 25), new Vector4(64, 64, 64, 78));

        /// <summary>Plain dark wood slab (a darker box on the wood table: the Sign Book's mastery counts).</summary>
        public static readonly TinyArt WoodSlots = new TinyArt(UIElements + "Wood Table/WoodTable_Slots.png",
            new Vector4(12, 11, 12, 11), new Vector4(24, 22, 24, 22));

        /// <summary>Dark slate paper with gold corner flourishes (the mockup's dark panels).</summary>
        public static readonly TinyArt SpecialPaper = new TinyArt(UIElements + "Papers/SpecialPaper.png",
            new Vector4(9, 20, 9, 21), new Vector4(22, 32, 22, 30));

        // Ribbons (mode titles, labels, toasts).
        public static readonly TinyArt RibbonBlue = new TinyArt(UIElements + "Ribbons/BigRibbons 1.png",
            new Vector4(30, 20, 31, 5), new Vector4(100, 28, 100, 30));
        public static readonly TinyArt RibbonRed = new TinyArt(UIElements + "Ribbons/BigRibbons 2.png",
            new Vector4(30, 20, 31, 5), new Vector4(100, 28, 100, 30));
        public static readonly TinyArt RibbonYellow = new TinyArt(UIElements + "Ribbons/BigRibbons 3.png",
            new Vector4(30, 20, 31, 5), new Vector4(100, 28, 100, 30));
        public static readonly TinyArt SmallRibbonBlue = new TinyArt(UIElements + "Ribbons/SmallRibbons 1.png",
            new Vector4(2, 4, 2, 0), new Vector4(36, 10, 36, 10));
        public static readonly TinyArt SmallRibbonYellow = new TinyArt(UIElements + "Ribbons/SmallRibbons 5.png",
            new Vector4(2, 4, 2, 0), new Vector4(36, 10, 36, 10));
        /// <summary>Red ribbon with pointed ends, no tails: small warning tags ("HAY SAI").</summary>
        public static readonly TinyArt SmallRibbonRed = new TinyArt(UIElements + "Ribbons/SmallRibbons 4.png",
            new Vector4(3, 4, 3, 6), new Vector4(30, 10, 30, 12));

        // Buttons and key caps.
        public static readonly TinyArt TinyButtonBlue = new TinyArt(UIElements + "Buttons/TinySquareBlueButton.png",
            new Vector4(2, 2, 2, 2), new Vector4(10, 10, 10, 10));
        public static readonly TinyArt TinyButtonRed = new TinyArt(UIElements + "Buttons/TinySquareRedButton.png",
            new Vector4(2, 2, 2, 2), new Vector4(10, 10, 10, 10));

        /// <summary>Big square buttons, 9-sliced: text buttons of any width, and the teal "Hay nhầm" box.</summary>
        public static readonly TinyArt BigButtonBlue = new TinyArt(UIElements + "Buttons/BigBlueButton_Regular.png",
            new Vector4(19, 17, 19, 17), new Vector4(28, 26, 28, 36));
        public static readonly TinyArt BigButtonRed = new TinyArt(UIElements + "Buttons/BigRedButton_Regular.png",
            new Vector4(19, 17, 19, 17), new Vector4(28, 26, 28, 36));

        /// <summary>Thin bar frame (score c / s / v); <see cref="Content"/> is the slot.</summary>
        public static readonly TinyArt SmallBarBase = new TinyArt(UIElements + "Bars/SmallBar_Base.png",
            new Vector4(49, 22, 49, 23), new Vector4(59, 30, 59, 28));

        /// <summary>Bar frame; <see cref="Content"/> is the inner slot the fill goes into.</summary>
        public static readonly TinyArt BarBase = new TinyArt(UIElements + "Bars/BigBar_Base.png",
            new Vector4(40, 9, 40, 4), new Vector4(51, 20, 51, 20));
        /// <summary>Red striped fill, drawn over the full height of the bar's slot.</summary>
        public static readonly TinyArt BarFillRed = new TinyArt(UIElements + "Bars/BigBar_Fill.png",
            new Vector4(0, 20, 0, 20), new Vector4(0, 20, 0, 20));

        // Pictures.
        public static readonly TinyArt Avatar = new TinyArt(UIElements + "Human Avatars/Avatars_01.png",
            new Vector4(22, 31, 37, 43), new Vector4(22, 31, 37, 43));
        public static readonly TinyArt CoinIcon = new TinyArt(UIElements + "Icons/Icon_03.png",
            new Vector4(4, 4, 5, 8), new Vector4(4, 4, 5, 8));
        /// <summary>Red cross: close buttons.</summary>
        public static readonly TinyArt CloseIcon = new TinyArt(UIElements + "Icons/Icon_09.png",
            new Vector4(6, 5, 7, 4), new Vector4(6, 5, 7, 4));
        public static readonly TinyArt BookIcon =
            new TinyArt("Assets/HeroEditor4D/FantasyHeroes/Icons/Equipment/Supplies/Basic/Book/BookA.png");
        public static readonly TinyArt ScrollIcon =
            new TinyArt("Assets/HeroEditor4D/FantasyHeroes/Icons/Equipment/Supplies/Basic/Scroll/ScrollA.png");
        public static readonly TinyArt ChestClosed =
            new TinyArt("Assets/HeroEditor4D/FantasyHeroes/Icons/Equipment/Supplies/Basic/Container/EquipmentLootboxB.png");
        /// <summary>Sample picture for the APPLE sign card (test data).</summary>
        public static readonly TinyArt Apple =
            new TinyArt("Assets/HeroEditor4D/Common/Icons/Equipment/Supplies/Common/Food/RedApple.png");

        /// <summary>Blue Monk, first idle frame (already cropped to the drawing): NPC portrait stand-in.</summary>
        public static readonly TinyArt MonkPortrait = new TinyArt(
            "Assets/Tiny Swords/Units/Blue Units/Monk/Idle.png", subSprite: "Idle_0");

        public readonly string Path;
        public readonly Vector4 Margin;
        public readonly Vector4 Content;
        /// <summary>Name of one sprite in a sliced sheet; null for single sprites.</summary>
        public readonly string SubSprite;

        public TinyArt(string path, Vector4 margin = default, Vector4 content = default, string subSprite = null)
        {
            Path = path;
            Margin = margin;
            Content = content;
            SubSprite = subSprite;
        }

        public Sprite Sprite
        {
            get
            {
                if (SubSprite == null) return AssetDatabase.LoadAssetAtPath<Sprite>(Path);
                foreach (var asset in AssetDatabase.LoadAllAssetsAtPath(Path))
                    if (asset is Sprite sprite && sprite.name == SubSprite) return sprite;
                return null;
            }
        }
    }
}
