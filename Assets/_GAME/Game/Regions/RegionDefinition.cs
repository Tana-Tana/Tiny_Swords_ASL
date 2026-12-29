using System.Collections.Generic;
using UnityEngine;

namespace SignQuest.Game
{
    /// <summary>A region of the world edited in the Inspector: its name on the HUD and banner, and its level.</summary>
    [CreateAssetMenu(menuName = "SignQuest/Region", fileName = "Region")]
    public sealed class RegionDefinition : ScriptableObject
    {
        [Tooltip("lang-khoi-dau (event enter:{Id} khi vào lần đầu)")] public string Id;
        [Tooltip("Làng Khởi Đầu")] public string Name;
        [Tooltip("Dòng nhỏ dưới tên trên banner: \"Chương 0\"")] public string Subtitle;
        [Tooltip("CHƯƠNG 0")] public string Chapter;
        [Tooltip("Lv thấp hơn thì cảnh báo khi vào")] public int RecommendedLevel = 1;
        public List<RegionPoint> Points = new List<RegionPoint>();

        public RegionData ToData() => new RegionData
        {
            Id = Id, Name = Name, Subtitle = Subtitle, Chapter = Chapter, RecommendedLevel = RecommendedLevel,
            Points = new List<RegionPoint>(Points ?? new List<RegionPoint>()),
        };
    }
}
