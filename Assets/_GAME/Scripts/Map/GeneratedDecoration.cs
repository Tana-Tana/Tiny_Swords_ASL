using UnityEngine;

// Đánh dấu prop do các nút Tools > Tiny Swords > Populate sinh ra.
// Mỗi nút chạy lại chỉ xoá prop cùng loại của nó; prop đặt tay được giữ nguyên.
[DisallowMultipleComponent]
public class GeneratedDecoration : MonoBehaviour
{
    public enum Kind { Decoration, Building, Unit, Npc }

    public Kind kind;
    public bool landmark;      // công trình đặc trưng (Castle / Barracks / Monastery)
    public string faction;     // màu phe: Black, Blue, Purple, Red, Yellow
}
