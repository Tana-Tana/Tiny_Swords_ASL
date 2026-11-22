using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace SignQuest.Game
{
    /// <summary>Học Viện: opens the lesson board of its set (kịch bản: B, C, L, I).</summary>
    public sealed class AcademySpot : Interactable
    {
        [Tooltip("Bộ chữ dạy theo thứ tự")]
        [SerializeField] private string[] lessonSet = { "B", "C", "L", "I" };
        [SerializeField] private string title = "HỌC VIỆN · LÂU ĐÀI BÌNH MINH";
        [SerializeField] private string teacher = "Pháp sư Lam";

        protected override string Source => "academy";

        public override IEnumerable<SignRef> SignRefs() =>
            (lessonSet ?? new string[0]).Where(s => !string.IsNullOrEmpty(s)).Select(s => new SignRef(s, null, optional: true));

        public string[] LessonSet => lessonSet;

        public void SetupAcademy(string[] set, string boardTitle, string teacherName)
        {
            lessonSet = set;
            title = boardTitle;
            teacher = teacherName;
        }

        protected override void Run(GameContext ctx, GameFlows flows) =>
            flows.Academy.Open(new AcademyRequest { LessonSet = lessonSet, Title = title, Teacher = teacher, EventId = EventId });
    }
}
