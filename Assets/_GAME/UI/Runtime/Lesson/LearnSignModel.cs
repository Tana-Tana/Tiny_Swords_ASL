using System.Collections.Generic;
using UnityEngine.Video;

namespace SignQuest.UI
{
    /// <summary>Everything the lesson shows about one sign (UI_LAYOUT_SPEC §3.4, SignDefinition in GDD 10.5).</summary>
    public sealed class SignLessonInfo
    {
        public SignKind Kind;
        public string Glyph;
        public string Meaning;
        /// <summary>Hình tay: "Chữ C, lòng tay hướng vào người".</summary>
        public string Handshape;
        /// <summary>Vị trí: "Ngực trên".</summary>
        public string Location;
        /// <summary>Chuyển động: "Vuốt thẳng xuống một lần".</summary>
        public string Movement;
        /// <summary>Sign often confused with this one; empty hides the box.</summary>
        public string ConfusableGlyph;
        public string ConfusableNote;
        /// <summary>First-time reward ("+5 coin · +15 EXP"); empty hides it.</summary>
        public string FirstReward;
        /// <summary>Sample video, front view. Null: the video box says there is none yet.</summary>
        public VideoClip Video;
        /// <summary>Same sign filmed at 45°; null disables the angle button.</summary>
        public VideoClip VideoAngle;
    }

    /// <summary>The "learn a new sign" popup: sign it right <see cref="RequiredCorrect"/> times to add it to the book.</summary>
    public sealed class LearnSignModel
    {
        /// <summary>Why the lesson opened: "Goblin mang một ký hiệu bạn chưa học. Học xong sẽ quay lại trận."</summary>
        public string Context;
        public SignLessonInfo Lesson;
        public int RequiredCorrect = 3;
        public int CorrectCount;
        /// <summary>Score of the last attempt; -1 before the first.</summary>
        public int LastScore = -1;
        /// <summary>Feedback on the last attempt (rich text).</summary>
        public string Feedback;
        public int CameraFps;

        public bool IsLearned => CorrectCount >= RequiredCorrect;

        /// <summary>The progress dots: one ✓ per right attempt, then the next slot, then empty ones.</summary>
        public List<AttemptResult> Dots()
        {
            var dots = new List<AttemptResult>(RequiredCorrect);
            for (int i = 0; i < RequiredCorrect; i++)
                dots.Add(i < CorrectCount ? AttemptResult.Ok : i == CorrectCount ? AttemptResult.Next : AttemptResult.Empty);
            return dots;
        }

        /// <summary>Color of the last score by band: red below 60, gold 60–74, green from 75.</summary>
        public static ThemeToken ScoreColor(int score) =>
            score < SignScoreTiers.Pass ? ThemeToken.HpRed : score < SignScoreTiers.Strong ? ThemeToken.HintBorder : ThemeToken.Good;

        /// <summary>"Ký đúng thêm 1 lần" style remainder.</summary>
        public int Remaining => RequiredCorrect > CorrectCount ? RequiredCorrect - CorrectCount : 0;
    }
}
