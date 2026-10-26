using UnityEngine;

// Vùng trống ngoài thị trấn (chỉ có trang trí) để sau này thả quái vào.
// Do bước "2. Decorations" tạo ra; chỉnh bán kính / vị trí thoải mái.
public class MonsterSpawnArea : MonoBehaviour
{
    public float radius = 4f;
    public int level;   // tầng của khu đất (0..4)

    public Vector3 RandomPoint() => transform.position + (Vector3)(Random.insideUnitCircle * radius);

    private void OnDrawGizmos()
    {
        Gizmos.color = new Color(1f, 0.25f, 0.25f, 0.8f);
        Gizmos.DrawWireSphere(transform.position, radius);
    }
}
