using System.Collections.Generic;
using UnityEngine;

// Bố cục thị trấn do Tools > Tiny Swords > Populate > 1. Town & Buildings tạo ra:
// tâm + bán kính thị trấn, các ô đường đi và sân trước cửa công trình chính.
// Các bước trang trí / người đọc lại để không đặt đồ chắn đường.
public class TownLayout : MonoBehaviour
{
    public Vector3 center;
    public float radius;
    public List<Vector2Int> pathCells = new();    // ô lưới (toạ độ tilemap)
    public List<Vector2Int> plazaCells = new();   // sân trước cửa công trình chính
    public List<Transform> landmarks = new();     // công trình chính theo thứ tự ưu tiên (Castle trước)

    private void OnDrawGizmosSelected()
    {
        Gizmos.color = new Color(1f, 0.8f, 0.2f, 0.6f);
        foreach (var c in pathCells) Gizmos.DrawCube(new Vector3(c.x + 0.5f, c.y + 0.5f, 0), new Vector3(0.9f, 0.9f, 0.01f));
        Gizmos.color = new Color(0.2f, 0.8f, 1f, 0.5f);
        foreach (var c in plazaCells) Gizmos.DrawCube(new Vector3(c.x + 0.5f, c.y + 0.5f, 0), new Vector3(0.9f, 0.9f, 0.01f));
        Gizmos.color = Color.yellow;
        Gizmos.DrawWireSphere(center, radius);
    }
}
