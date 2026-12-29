using System.Collections;
using DG.Tweening;
using UnityEngine;
using UnityEngine.Rendering;

/// <summary>
/// Pim's dash look: three cyan after-images (frozen copies of the side of the character that is showing) fading
/// behind him, and a puff at his feet. Added to the Player by the fight director.
/// </summary>
[RequireComponent(typeof(Player))]
public sealed class DashFx : MonoBehaviour
{
    [SerializeField] private int ghosts = 3;
    [SerializeField] private float interval = 0.045f;
    [SerializeField] private float fade = 0.3f;
    [SerializeField] private Color tint = new Color(0.45f, 0.9f, 1f, 0.6f);

    private Player player;

    private void Awake() => player = GetComponent<Player>();

    private void OnEnable() => player.Dashed += OnDashed;

    private void OnDisable() => player.Dashed -= OnDashed;

    private void OnDashed(Vector2 direction)
    {
        CombatFx.Spawn("dash", transform.position, 0.6f, 1f);
        StartCoroutine(Ghosts());
    }

    private IEnumerator Ghosts()
    {
        for (int i = 0; i < ghosts; i++)
        {
            Ghost(i);
            yield return new WaitForSeconds(interval);
        }
    }

    private void Ghost(int index)
    {
        var side = player.Character != null && player.Character.Active != null ? player.Character.Active.transform : null;
        if (side == null) return;
        var copy = Instantiate(side.gameObject, side.position, side.rotation);
        copy.name = "DashGhost";
        copy.transform.localScale = side.lossyScale;
        // Keep only the drawing: no animator, no character scripts.
        foreach (var mb in copy.GetComponentsInChildren<MonoBehaviour>(true)) DestroyImmediate(mb);
        foreach (var animator in copy.GetComponentsInChildren<Animator>(true)) DestroyImmediate(animator);
        var group = copy.GetComponent<SortingGroup>();
        if (group == null) group = copy.AddComponent<SortingGroup>();
        group.sortingLayerName = ElevationManager.ActorLayer;
        group.sortingOrder = PlayerElevation.TopOrder - 1 - index;
        var renderers = copy.GetComponentsInChildren<SpriteRenderer>(true);
        var colors = new Color[renderers.Length];
        float start = tint.a * (1f - index * 0.22f);
        for (int i = 0; i < renderers.Length; i++)
        {
            colors[i] = new Color(tint.r, tint.g, tint.b, renderers[i].color.a);
            renderers[i].color = new Color(tint.r, tint.g, tint.b, colors[i].a * start);
        }
        float a = start;
        DOTween.To(() => a, v =>
            {
                a = v;
                for (int i = 0; i < renderers.Length; i++)
                    if (renderers[i] != null) renderers[i].color = new Color(colors[i].r, colors[i].g, colors[i].b, colors[i].a * v);
            }, 0f, fade)
            .SetLink(copy)
            .OnComplete(() => Destroy(copy));
    }
}
