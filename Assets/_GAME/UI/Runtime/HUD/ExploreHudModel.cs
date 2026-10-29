using System.Collections.Generic;
using UnityEngine;

namespace SignQuest.UI
{
    /// <summary>What the exploration HUD shows (UI_LAYOUT_SPEC §3.1). Filled by the game, rendered by <see cref="HudExploreScreen"/>.</summary>
    public sealed class ExploreHudModel
    {
        public PlayerStatus Player = new PlayerStatus();
        /// <summary>Tracked quest; null hides the tracker.</summary>
        public QuestTrackerInfo Quest;
        /// <summary>Area name on the minimap ("Làng Khởi Đầu").</summary>
        public string AreaName;
        /// <summary>Last recognized sign under the camera; null before the first one.</summary>
        public LastSignInfo LastSign;
        /// <summary>Camera frame rate for the "CAM · 30 fps" label; 0 hides the number.</summary>
        public int CameraFps;
    }

    public sealed class PlayerStatus
    {
        /// <summary>Portrait in the HUD frame; null keeps the prefab's default (a Tiny Swords avatar).</summary>
        public Sprite Portrait;
        public int Level = 1;
        public int Hp;
        public int HpMax = 1;
        public int Exp;
        /// <summary>EXP needed for the next level.</summary>
        public int ExpMax = 1;
        public int Coins;
    }

    public enum QuestStepState
    {
        Done,
        /// <summary>The step being worked on.</summary>
        Current,
        /// <summary>Later step, shown muted.</summary>
        Upcoming,
    }

    public sealed class QuestStep
    {
        public string Text;
        public QuestStepState State;

        public QuestStep(string text, QuestStepState state)
        {
            Text = text;
            State = state;
        }
    }

    public sealed class QuestTrackerInfo
    {
        /// <summary>"QUEST CHÍNH · CHƯƠNG 1".</summary>
        public string Category;
        /// <summary>"M07".</summary>
        public string Id;
        public string Title;
        public List<QuestStep> Steps = new List<QuestStep>();
    }

    public sealed class LastSignInfo
    {
        public string Glyph;
        /// <summary>Sign score 0–100.</summary>
        public int Score;
    }

    /// <summary>HUD texts and ratios, kept out of the view so they can be tested.</summary>
    public static class HudFormat
    {
        /// <summary>Scores below this did not count (combat: "Tịt đòn", chest: "Vẫn khoá").</summary>
        public const int PassScore = SignScoreTiers.Pass;

        public static string Hp(PlayerStatus p) => $"HP {p.Hp} / {p.HpMax}";
        public static string Exp(PlayerStatus p) => $"EXP {p.Exp} / {p.ExpMax}";
        public static string Level(PlayerStatus p) => $"Lv {p.Level}";
        public static string Camera(int fps) => fps > 0 ? $"CAM · {fps} fps" : "CAM";

        /// <summary><paramref name="value"/> / <paramref name="max"/> clamped to 0..1; 0 when max ≤ 0.</summary>
        public static float Ratio(int value, int max) => max > 0 ? Mathf.Clamp01((float)value / max) : 0f;

        public static bool Passed(int score) => score >= PassScore;
    }
}
