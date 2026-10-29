using System.Linq;
using UnityEngine;
using UnityEngine.Tilemaps;

// Mây trôi chậm theo trục X, ra khỏi vùng thì quay lại phía bên kia.
// Trên biển hiện rõ; bay qua đất thì mờ dần để không che tile map.
public class CloudDrift : MonoBehaviour
{
    [SerializeField] private Vector2 speedRange = new(0.15f, 0.45f);
    [SerializeField] private float minX = -110f;
    [SerializeField] private float maxX = 110f;
    [SerializeField] private float seaAlpha = 1f;
    [SerializeField] private float landAlpha = 0.4f;
    [SerializeField] private float fadeSpeed = 0.6f;

    private float speed;
    private float checkTimer;
    private float targetAlpha = 1f;
    private SpriteRenderer sr;
    private Tilemap[] grounds;

    private void Start()
    {
        speed = Random.Range(speedRange.x, speedRange.y);
        sr = GetComponentInChildren<SpriteRenderer>();
        grounds = FindGrounds();
        SnapAlpha();
    }

    private void Update()
    {
        var p = transform.position;
        p.x += speed * Time.deltaTime;
        if (p.x > maxX) p.x = minX;
        transform.position = p;

        checkTimer -= Time.deltaTime;
        if (checkTimer <= 0f)
        {
            checkTimer = 0.25f;
            targetAlpha = OverLand() ? landAlpha : seaAlpha;
        }
        if (sr)
        {
            var c = sr.color;
            c.a = Mathf.MoveTowards(c.a, targetAlpha, fadeSpeed * Time.deltaTime);
            sr.color = c;
        }
    }

    public void Configure(float left, float right)
    {
        minX = left;
        maxX = right;
    }

    // đặt độ trong ngay theo vị trí hiện tại (dùng cả lúc rải mây trong Editor)
    public void SnapAlpha(Tilemap[] mapGrounds = null)
    {
        if (!sr) sr = GetComponentInChildren<SpriteRenderer>();
        if (mapGrounds != null) grounds = mapGrounds;
        else if (grounds == null || grounds.Length == 0) grounds = FindGrounds();
        targetAlpha = OverLand() ? landAlpha : seaAlpha;
        if (!sr) return;
        var c = sr.color;
        c.a = targetAlpha;
        sr.color = c;
    }

    private bool OverLand()
    {
        if (grounds == null || grounds.Length == 0) return false;
        var c = transform.position + Vector3.up * 0.6f;
        var samples = new[] { c, c + Vector3.left * 2.5f, c + Vector3.right * 2.5f, c + Vector3.up * 0.8f, c + Vector3.down * 0.8f };
        var hits = samples.Count(s => grounds.Any(g => g.HasTile(g.WorldToCell(s))));
        return hits >= 2;
    }

    private static Tilemap[] FindGrounds()
    {
        var map = FindAnyObjectByType<ElevationManager>();
        return map ? map.GetComponentsInChildren<Tilemap>(true).Where(t => t.name.EndsWith("_Ground")).ToArray() : new Tilemap[0];
    }
}
