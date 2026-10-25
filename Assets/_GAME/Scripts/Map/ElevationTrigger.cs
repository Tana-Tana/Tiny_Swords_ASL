using UnityEngine;

// Đặt trên ô trên cùng của cầu thang.
// Vào ô → lên tầng `level`. Rời ô về phía mặt cỏ → giữ tầng; rời về phía khác → xuống tầng dưới.
[RequireComponent(typeof(BoxCollider2D))]
public class ElevationTrigger : MonoBehaviour
{
    [SerializeField] private int level;
    [SerializeField] private int plateauSide;   // +1: mặt cỏ ở bên phải cầu thang, -1: bên trái
    [SerializeField] private ElevationManager manager;

    private void OnTriggerEnter2D(Collider2D other)
    {
        var body = GetPlayerBody(other);
        if (body) manager.SetLevel(level, body.gameObject);
    }

    private void OnTriggerExit2D(Collider2D other)
    {
        var body = GetPlayerBody(other);
        if (!body) return;

        var dx = (body.position.x - transform.position.x) * plateauSide;
        manager.SetLevel(dx > 0.25f ? level : level - 1, body.gameObject);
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
