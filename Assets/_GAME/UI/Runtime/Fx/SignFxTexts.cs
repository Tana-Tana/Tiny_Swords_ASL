using System;
using UnityEngine;

namespace SignQuest.UI
{
    /// <summary>
    /// Every word the sign feedback shows, editable in Resources/SignFxLibrary (Inspector). A list gives one entry
    /// at random each time; an empty list or a blank entry falls back to the built-in text, and a broken format
    /// ("{0" …) to the built-in format, so a typo never blanks or breaks the effect.
    /// </summary>
    [Serializable]
    public sealed class SignFxTexts
    {
        [Header("Stamp (chọn ngẫu nhiên 1 câu trong danh sách)")]
        [Tooltip("Ký đúng, ≥ 90 điểm")] public string[] Perfect = { "HOÀN HẢO!" };
        [Tooltip("Ký đúng, ≥ 75 điểm")] public string[] Strong = { "TUYỆT!" };
        [Tooltip("Ký đúng, ≥ 60 điểm")] public string[] Pass = { "ĐÚNG RỒI!" };
        [Tooltip("Lần đúng cuối của bài Học (đủ 3/3)")] public string[] Learned = { "ĐÃ THUỘC!" };
        [Tooltip("Ký sai")] public string[] Wrong = { "CHƯA ĐÚNG" };
        [Tooltip("Máy không chắc")] public string[] Unsure = { "?" };

        [Header("Dòng phụ dưới stamp ({0} = giá trị)")]
        [Tooltip("{0} = điểm")] public string ScoreLine = "{0} điểm";
        [Tooltip("{0} = chữ máy thấy")] public string SeenLine = "Máy thấy: <b>{0}</b>";
        public string UnsureLine = "Giữ tay rõ trong khung";

        [Header("Combo ở Trạm Luyện Tập")]
        [Tooltip("3 lần đúng liên tiếp")] public string[] Combo3 = { "Tốt lắm!" };
        [Tooltip("5 lần đúng liên tiếp")] public string[] Combo5 = { "Xuất sắc!" };
        [Tooltip("10 lần trở lên (mỗi 5 lần)")] public string[] Combo10 = { "Đỉnh cao!" };
        [Tooltip("{0} = số lần đúng liên tiếp")] public string ComboCounter = "Combo x{0}";

        [Header("Giới thiệu ký hiệu mới")]
        public string NextSignBanner = "KÝ HIỆU TIẾP THEO";
        [Tooltip("Mở rương xong, chuyển sang ký cảm ơn")] public string ThanksBanner = "NHẬN QUÀ XONG · CẢM ƠN NÀO";

        [Header("Phần thưởng (chữ Bangers chỉ có in hoa)")]
        [Tooltip("{0} = số coin")] public string CoinGain = "+{0} COIN";
        [Tooltip("{0} = số EXP")] public string ExpGain = "+{0} EXP";
        [Tooltip("{0} = cấp mới")] public string LevelUp = "LÊN CẤP {0}!";

        private static readonly SignFxTexts Defaults = new SignFxTexts();

        public string Coin(int coins) => Format(CoinGain, coins, Defaults.CoinGain);
        public string ExpText(int exp) => Format(ExpGain, exp, Defaults.ExpGain);
        public string Level(int level) => Format(LevelUp, level, Defaults.LevelUp);
        private static readonly System.Random Rng = new System.Random();

        /// <summary>The praise of a combo milestone level (1 = 3 in a row, 2 = 5, 3 = 10 and more).</summary>
        public string ComboPraise(int level) =>
            level >= 3 ? Pick(Combo10, Defaults.Combo10)
            : level == 2 ? Pick(Combo5, Defaults.Combo5)
            : Pick(Combo3, Defaults.Combo3);

        public string Counter(int streak) => Format(ComboCounter, streak, Defaults.ComboCounter);

        /// <summary>A random non-blank entry of <paramref name="list"/>, else the first of <paramref name="fallback"/>.</summary>
        public static string Pick(string[] list, string[] fallback)
        {
            int usable = 0;
            if (list != null)
                foreach (var s in list)
                    if (!string.IsNullOrWhiteSpace(s)) usable++;
            if (usable == 0) return fallback != null && fallback.Length > 0 ? fallback[0] : "";
            int n;
            lock (Rng) n = Rng.Next(usable);
            foreach (var s in list)
            {
                if (string.IsNullOrWhiteSpace(s)) continue;
                if (n-- == 0) return s;
            }
            return fallback[0];
        }

        /// <summary><paramref name="format"/> with <paramref name="value"/>; a broken format uses <paramref name="fallback"/>.</summary>
        public static string Format(string format, object value, string fallback)
        {
            if (string.IsNullOrWhiteSpace(format)) format = fallback;
            try
            {
                return string.Format(format, value);
            }
            catch (FormatException)
            {
                return string.Format(fallback, value);
            }
        }

        internal static SignFxTexts Default => Defaults;
    }

    /// <summary>Font look and colours of the feedback (top → bottom gradients), editable in the library.</summary>
    [Serializable]
    public sealed class SignFxVisuals
    {
        // Same palette as the goblin fight's PERFECT!/GREAT!/GOOD! and +EXP/+COIN (CombatHud).
        [Header("Màu (gradient trên → dưới), cùng bảng màu chữ khen goblin, +EXP, +COIN")]
        [Tooltip("HOÀN HẢO!, ĐÃ THUỘC! (như PERFECT!)")] public Color PerfectTop = new Color32(0xFF, 0xF1, 0x4D, 0xFF);
        public Color PerfectBottom = new Color32(0xFF, 0x4F, 0xB8, 0xFF);
        [Tooltip("TUYỆT! (như GREAT!)")] public Color StrongTop = new Color32(0xFF, 0xC8, 0x3D, 0xFF);
        public Color StrongBottom = new Color32(0xFF, 0x4A, 0x1F, 0xFF);
        [Tooltip("ĐÚNG RỒI! (như GOOD!)")] public Color OkTop = new Color32(0x9B, 0xFF, 0x6B, 0xFF);
        public Color OkBottom = new Color32(0x1F, 0xB5, 0xFF, 0xFF);
        [Tooltip("CHƯA ĐÚNG")] public Color WrongTop = new Color32(0xFF, 0xC2, 0xCC, 0xFF);
        public Color WrongBottom = new Color32(0xE6, 0x2E, 0x45, 0xFF);
        [Tooltip("? (như MISS!)")] public Color UnsureTop = new Color32(0xE8, 0xE8, 0xE8, 0xFF);
        public Color UnsureBottom = new Color32(0x7C, 0x80, 0x8C, 0xFF);
        [Tooltip("Câu khen combo, nhãn Combo xN (như +COIN)")] public Color PraiseTop = new Color(1f, 0.95f, 0.55f);
        public Color PraiseBottom = new Color(1f, 0.6f, 0.1f);
        [Tooltip("Băng rôn \"KÝ HIỆU TIẾP THEO\" (như +COIN)")] public Color BannerTop = new Color(1f, 0.95f, 0.55f);
        public Color BannerBottom = new Color(1f, 0.6f, 0.1f);
        [Tooltip("Ký hiệu to giữa màn hình (như +EXP)")] public Color GlyphTop = new Color(0.75f, 1f, 1f);
        public Color GlyphBottom = new Color(0.2f, 0.65f, 1f);
        [Tooltip("Dòng phụ, nghĩa của ký hiệu")] public Color LineColor = Color.white;
        [Tooltip("+N COIN (như +COIN của goblin)")] public Color CoinTop = new Color(1f, 0.95f, 0.55f);
        public Color CoinBottom = new Color(1f, 0.6f, 0.1f);
        [Tooltip("+N EXP (như +EXP của goblin)")] public Color ExpTop = new Color(0.75f, 1f, 1f);
        public Color ExpBottom = new Color(0.2f, 0.65f, 1f);
        [Tooltip("Màu tô ngôi sao EXP bay lên thanh EXP")] public Color ExpTint = new Color(0.45f, 0.85f, 1f);

        [Header("Chữ hoạt hình (viền mực, chữ béo, bóng đổ)")]
        [Tooltip("Màu viền và bóng")] public Color Ink = new Color32(0x2A, 0x14, 0x3D, 0xFF);
        [Range(0f, 1f)] public float StampOutline = 0.42f;
        [Range(-1f, 1f)] public float StampDilate = 0.18f;
        [Tooltip("Dòng phụ, nghĩa, nhãn combo")] [Range(0f, 1f)] public float TextOutline = 0.24f;
        [Range(-1f, 1f)] public float TextDilate = 0f;
        [Tooltip("Độ lệch bóng đổ (x, y)")] public Vector2 ShadowOffset = new Vector2(0.35f, -1f);
    }

    /// <summary>Sizes (reference 1920×1080 px) and durations (seconds, real time) of the feedback.</summary>
    [Serializable]
    public sealed class SignFxLayout
    {
        [Header("Stamp kết quả")]
        [Tooltip("Cỡ chữ = tỉ lệ × chiều cao khung camera")] public float StampSizeRatio = 0.32f;
        public float StampMinSize = 44f;
        public float StampMaxSize = 150f;
        [Tooltip("Cỡ emoji = tỉ lệ × chiều cao khung camera")] public float EmojiSizeRatio = 0.5f;
        public float EmojiMinSize = 90f;
        public float EmojiMaxSize = 160f;
        public float LineMinSize = 28f;
        public float LineMaxSize = 40f;
        public float FrameThickness = 8f;
        [Tooltip("Thời gian stamp đập xuống")] public float StampPop = 0.18f;
        [Tooltip("Thời gian giữ trên màn hình")] public float ResultHold = 0.6f;
        public float ResultFade = 0.25f;

        [Header("Giới thiệu ký hiệu mới")]
        public float BannerSize = 56f;
        public float LetterSize = 260f;
        [Tooltip("Từ dài hơn 2 ký tự")] public float WordSize = 140f;
        public float MeaningSize = 44f;
        [Range(0f, 1f)] public float DimAlpha = 0.35f;
        public float IntroPop = 0.25f;
        public float IntroHold = 0.35f;
        [Tooltip("Thời gian bay về thẻ")] public float IntroFly = 0.2f;

        [Header("Combo")]
        public float CounterSize = 48f;
        public float PraiseSize = 120f;
        [Tooltip("Chờ sau stamp rồi mới khen")] public float PraiseDelay = 0.3f;
        public float PraiseHold = 1.1f;

        [Header("Phần thưởng (bay lên HUD)")]
        public int CoinPiecesMin = 3;
        public int CoinPiecesMax = 12;
        [Tooltip("Mỗi món EXP ≈ bao nhiêu EXP")] public int ExpPerPiece = 5;
        public int ExpPiecesMin = 3;
        public int ExpPiecesMax = 10;
        public float PieceSize = 56f;
        [Tooltip("Thời gian món kho báu bung ra")] public float PieceBurst = 0.25f;
        [Tooltip("Khoảng cách giữa 2 món bay")] public float PieceStagger = 0.04f;
        [Tooltip("Thời gian bay lên HUD")] public float PieceFly = 0.55f;
        public float GainSize = 48f;
        public float GainHold = 0.8f;
        public float LevelUpSize = 130f;
        public float LevelUpHold = 1.2f;

        [Header("Rương (cảnh mở trong world)")]
        [Tooltip("Zoom = tỉ lệ × cỡ camera gốc")] public float ChestZoom = 0.55f;
        public float ChestFocus = 0.4f;
        public float ChestShake = 0.35f;
        [Tooltip("Thời gian mỗi khung nắp")] public float ChestFrame = 0.06f;
        [Tooltip("Thời gian món nhảy ra thành đống")] public float PileJump = 0.6f;
        [Tooltip("Giữ đống kho báu lấp lánh")] public float PileSparkle = 0.4f;
        public float ChestRelease = 0.4f;
        [Tooltip("Cỡ món kho báu trong world (đơn vị world)")] public float PileWorldSize = 0.32f;
        [Tooltip("Bán kính đống kho báu quanh rương (đơn vị world)")] public float PileRadius = 0.9f;
    }
}
