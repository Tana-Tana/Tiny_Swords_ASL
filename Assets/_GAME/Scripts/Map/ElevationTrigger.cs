using UnityEngine;

// Đặt trên ô trên cùng của cầu thang, box phủ cả 2 ô dốc (đỉnh + chân).
// Bước lên dốc → lên tầng `level` (đổi bộ va chạm ngay, không đợi tới đỉnh). Rời dốc về phía mặt cỏ → giữ tầng; rời về phía khác → xuống tầng dưới.
[RequireComponent(typeof(BoxCollider2D))]
public class ElevationTrigger : MonoBehaviour
{
    public static readonly Vector2 StairSize = new(0.9f, 1.9f);
    public static readonly Vector2 StairOffset = new(0f, -0.5f);

    [SerializeField] private int level;
    [SerializeField] private int plateauSide;   // +1: mặt cỏ ở bên phải cầu thang, -1: bên trái
    [SerializeField] private ElevationManager manager;

    private void OnTriggerEnter2D(Collider2D other)
    {
        var body = GetPlayerBody(other);
        if (body) manager.SetLevel(level);
    }

    private void OnTriggerExit2D(Collider2D other)
    {
        var body = GetPlayerBody(other);
        if (!body) return;

        var dx = (body.position.x - transform.position.x) * plateauSide;
        manager.SetLevel(dx > 0.25f ? level : level - 1);
    }

    private static Rigidbody2D GetPlayerBody(Collider2D other)
    {
        var body = other.attachedRigidbody;
        return body && body.GetComponent<Player>() ? body : null;
    }

    public void Configure(int targetLevel, int side, ElevationManager owner)
    {
        level = targetLevel;
        plateauSide = side;
        manager = owner;
    }
}
