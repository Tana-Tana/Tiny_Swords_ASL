using System.Collections.Generic;
using DG.Tweening;
using SignQuest.Game;
using TMPro;
using UnityEngine;

/// <summary>
/// Beaten goblins come back: one minute after a goblin is put away, it respawns at its home spot. For the last 30
/// seconds a countdown stands on that spot (a pulsing ground ring and a big number), so Pim knows when and where.
/// Made on first use; a goblin destroyed meanwhile (the demo's R key) is simply dropped.
/// </summary>
public sealed class GoblinRespawn : MonoBehaviour
{
    public const float RespawnSeconds = 60f;
    public const float CountdownSeconds = 30f;

    private static readonly Color Tint = new Color32(0xB0, 0x5C, 0xFF, 0xFF);

    private sealed class Pending
    {
        public GoblinBrain Brain;
        public MonsterSpot Spot;
        public Vector3 At;
        public float Left;
        public Transform Marker;
        public SpriteRenderer Ring, Fill;
        public RectTransform Label;
        public TMP_Text Number;
        public int Shown = -1;
    }

    private static GoblinRespawn instance;
    private readonly List<Pending> pending = new List<Pending>();

    /// <summary>The app is closing: nothing may be scheduled (or created) any more.</summary>
    public static bool Quitting { get; private set; }

    /// <summary>Debug: makes every pending respawn this many seconds away.</summary>
    public static void DebugSetRemaining(float seconds)
    {
        if (instance == null) return;
        foreach (var p in instance.pending) p.Left = Mathf.Min(p.Left, seconds);
    }

    // Domain reload is off: statics survive between Play sessions.
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetForPlayMode()
    {
        instance = null;
        Quitting = false;
        Application.quitting -= OnQuit;
        Application.quitting += OnQuit;
    }

    private static void OnQuit() => Quitting = true;

    public static void Schedule(GoblinBrain brain, MonsterSpot spot)
    {
        if (Quitting || brain == null) return;
        if (instance == null) instance = new GameObject("GoblinRespawn").AddComponent<GoblinRespawn>();
        foreach (var p in instance.pending)
            if (p.Brain == brain) return;
        instance.pending.Add(new Pending { Brain = brain, Spot = spot, At = brain.Home, Left = RespawnSeconds });
    }

    private void OnDestroy()
    {
        foreach (var p in pending) Clear(p);
        if (instance == this) instance = null;
    }

    private void Update()
    {
        for (int i = pending.Count - 1; i >= 0; i--)
        {
            var p = pending[i];
            // Gone (destroyed), or already back by other means (a new day): stop counting.
            if (p.Brain == null || p.Brain.gameObject.activeSelf)
            {
                Clear(p);
                pending.RemoveAt(i);
                continue;
            }
            p.Left -= Time.deltaTime;
            if (p.Left <= CountdownSeconds) Tick(p);
            if (p.Left > 0f) continue;
            Clear(p);
            pending.RemoveAt(i);
            Bring(p);
        }
    }

    private void Tick(Pending p)
    {
        if (p.Marker == null) Show(p);
        int sec = Mathf.Max(0, Mathf.CeilToInt(p.Left));
        float k = 1f - Mathf.Clamp01(p.Left / CountdownSeconds);
        if (p.Fill != null) p.Fill.color = new Color(Tint.r, Tint.g, Tint.b, Mathf.Lerp(0.15f, 0.45f, k));
        if (p.Fill != null) p.Fill.transform.localScale = Vector3.one * (Mathf.Lerp(0.4f, 2.3f, k) / CombatArt.Circle.bounds.size.x);
        if (sec == p.Shown || p.Number == null) return;
        p.Shown = sec;
        p.Number.text = sec.ToString();
        bool last = sec <= 5;
        if (last) p.Number.color = new Color(1f, 0.45f, 0.4f);
        var rt = p.Number.rectTransform;
        rt.DOKill(true);
        rt.DOPunchScale(Vector3.one * (last ? 0.45f : 0.2f), 0.35f, 6).SetUpdate(true);
    }

    private void Show(Pending p)
    {
        var marker = new GameObject("RespawnMarker").transform;
        marker.position = new Vector3(p.At.x, p.At.y, 0f);
        p.Marker = marker;
        var ground = new GameObject("Ground").transform;
        ground.SetParent(marker, false);
        ground.localScale = new Vector3(1f, AttackTelegraph.Squash, 1f);
        p.Fill = Layer(ground, CombatArt.Circle, new Color(Tint.r, Tint.g, Tint.b, 0.08f), -62);
        p.Ring = Layer(ground, CombatArt.Ring, new Color(Tint.r, Tint.g, Tint.b, 0.9f), -61);
        float ringSize = 2.4f / CombatArt.Ring.bounds.size.x;
        p.Ring.transform.localScale = Vector3.one * ringSize;
        p.Ring.transform.DOScale(ringSize * 1.12f, 0.6f).SetLoops(-1, LoopType.Yoyo).SetEase(Ease.InOutSine).SetLink(p.Ring.gameObject);
        var hud = SignStrikeDirector.Instance != null ? SignStrikeDirector.Instance.Hud : null;
        if (hud != null) (p.Label, p.Number) = hud.Countdown(marker, Vector3.up * 1.1f, "Goblin hồi sinh");
        CombatFx.Spawn("dash", marker.position, 0.8f, 1f);
    }

    private static SpriteRenderer Layer(Transform parent, Sprite sprite, Color color, int order)
    {
        var sr = new GameObject(sprite.name).AddComponent<SpriteRenderer>();
        sr.transform.SetParent(parent, false);
        sr.sprite = sprite;
        sr.color = color;
        sr.sortingLayerName = CombatFx.SortingLayer;
        sr.sortingOrder = order;
        return sr;
    }

    private static void Clear(Pending p)
    {
        if (p.Label != null) Destroy(p.Label.gameObject);
        if (p.Marker != null) Destroy(p.Marker.gameObject);
        p.Label = null;
        p.Marker = null;
    }

    /// <summary>The goblin is back: a magic burst on the spot and it pops up out of it.</summary>
    private static void Bring(Pending p)
    {
        if (p.Spot == null || !p.Spot.Respawn(CombatStage.Context)) return;
        p.Brain.Revive();
        var at = p.Brain.transform.position;
        CombatFx.Spawn("respawn", at, 1f);
        CombatFx.Spawn("respawn2", at + Vector3.up * 0.5f, 1f);
        var t = p.Brain.transform;
        var scale = t.localScale;
        t.localScale = scale * 0.2f;
        t.DOScale(scale, 0.4f).SetEase(Ease.OutBack).SetLink(t.gameObject);
    }
}
