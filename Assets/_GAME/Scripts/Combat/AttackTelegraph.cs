using DG.Tweening;
using SignQuest.Audio;
using UnityEngine;

/// <summary>
/// The red zone a monster paints on the ground before it swings: a faint ring shows the full reach at once, the
/// filled disc grows to it over the wind-up and its rim blinks faster near the end. Squashed vertically to lie on the
/// top-down ground; drawn under the characters (Default layer, negative order).
/// </summary>
public sealed class AttackTelegraph : MonoBehaviour
{
    public const float Squash = 0.62f;
    private static readonly Color Zone = new Color32(0xFF, 0x2E, 0x2E, 0xFF);

    private SpriteRenderer glow, fill, ring, rim, shock;
    private float radius, duration, elapsed;
    private bool running;

    public bool Running => running;
    /// <summary>0..1 of the wind-up.</summary>
    public float Progress => duration > 0f ? Mathf.Clamp01(elapsed / duration) : 1f;

    public static AttackTelegraph Create()
    {
        var go = new GameObject("AttackTelegraph");
        var t = go.AddComponent<AttackTelegraph>();
        t.glow = t.Layer("Glow", CombatArt.Glow, -61);
        t.fill = t.Layer("Fill", CombatArt.Circle, -60);
        t.ring = t.Layer("Reach", CombatArt.Ring, -59);
        t.rim = t.Layer("Rim", CombatArt.Ring, -58);
        t.shock = t.Layer("Shock", CombatArt.Ring, -57);
        go.SetActive(false);
        return t;
    }

    private SpriteRenderer Layer(string name, Sprite sprite, int order)
    {
        var go = new GameObject(name);
        go.transform.SetParent(transform, false);
        var sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = sprite;
        sr.sortingLayerName = CombatFx.SortingLayer;
        sr.sortingOrder = order;
        return sr;
    }

    public void Play(Vector3 center, float reach, float windUp)
    {
        Sound.Play(SoundKeys.GoblinWindup);
        transform.DOKill();
        center.z = 0f;
        transform.position = center;
        transform.localScale = new Vector3(1f, Squash, 1f);
        radius = reach;
        duration = windUp;
        elapsed = 0f;
        running = true;
        gameObject.SetActive(true);
        ring.transform.localScale = Vector3.one * (reach * 2f);
        rim.transform.localScale = Vector3.one * (reach * 2f);
        glow.transform.localScale = Vector3.one * (reach * 2.6f);
        fill.transform.localScale = Vector3.zero;
        shock.color = Color.clear;
        Apply();
    }

    /// <summary>The swing lands: a white flash of the whole zone, then it fades.</summary>
    public void Release()
    {
        running = false;
        fill.transform.localScale = Vector3.one * (radius * 2f);
        fill.color = new Color(1f, 0.95f, 0.9f, 0.85f);
        rim.color = Color.white;
        ring.color = new Color(1f, 1f, 1f, 0.6f);
        // Shock wave running out past the zone.
        shock.transform.localScale = Vector3.one * (radius * 2f);
        shock.color = new Color(1f, 0.9f, 0.6f, 1f);
        shock.transform.DOScale(radius * 3.4f, 0.35f).SetEase(Ease.OutCubic).SetLink(gameObject);
        float s = 1f;
        DOTween.To(() => s, v => { s = v; shock.color = new Color(1f, 0.9f, 0.6f, v); }, 0f, 0.35f).SetLink(gameObject);
        float a = 1f;
        DOTween.To(() => a, v =>
            {
                a = v;
                fill.color = new Color(1f, Mathf.Lerp(0.3f, 0.95f, v), Mathf.Lerp(0.3f, 0.9f, v), 0.85f * v);
                rim.color = new Color(1f, 1f, 1f, v);
                ring.color = new Color(1f, 1f, 1f, 0.6f * v);
                glow.color = new Color(1f, 0.4f, 0.3f, 0.5f * v);
            }, 0f, 0.4f)
            .SetTarget(transform).SetLink(gameObject)
            .OnComplete(() => gameObject.SetActive(false));
        transform.DOScale(new Vector3(1.12f, Squash * 1.12f, 1f), 0.3f).SetEase(Ease.OutCubic);
    }

    public void Cancel()
    {
        running = false;
        transform.DOKill();
        gameObject.SetActive(false);
    }

    /// <summary>Whether a point on the ground is inside the full zone (the ellipse of the reach).</summary>
    public bool Contains(Vector2 point)
    {
        Vector2 d = point - (Vector2)transform.position;
        d.y /= Squash;
        return d.magnitude <= radius;
    }

    private void Update()
    {
        if (!running) return;
        elapsed += Time.deltaTime;
        Apply();
    }

    private void Apply()
    {
        float p = Progress;
        fill.transform.localScale = Vector3.one * (radius * 2f * Mathf.Lerp(0.08f, 1f, EaseOut(p)));
        fill.color = new Color(Zone.r, Zone.g, Zone.b, Mathf.Lerp(0.35f, 0.7f, p));
        ring.color = new Color(Zone.r, Zone.g * 0.6f, Zone.b * 0.6f, 0.9f);
        glow.color = new Color(Zone.r, 0.15f, 0.1f, Mathf.Lerp(0.15f, 0.45f, p));
        // Blinks faster as the swing nears: 3 Hz → 12 Hz.
        float freq = Mathf.Lerp(3f, 12f, p * p);
        float blink = 0.5f + 0.5f * Mathf.Sin(elapsed * freq * Mathf.PI * 2f);
        rim.color = new Color(1f, Mathf.Lerp(0.3f, 0.9f, blink), Mathf.Lerp(0.2f, 0.6f, blink), Mathf.Lerp(0.5f, 1f, blink));
    }

    private static float EaseOut(float t) => 1f - (1f - t) * (1f - t);
}
