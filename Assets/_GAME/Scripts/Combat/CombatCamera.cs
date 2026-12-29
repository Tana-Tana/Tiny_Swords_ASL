using DG.Tweening;
using Unity.Cinemachine;
using UnityEngine;

/// <summary>
/// The fight's camera moves: the Cinemachine camera follows a "focus" point the director slides between Pim and the
/// monster, zooms with the lens, and shakes by jittering that point. Everything is restored on <see cref="End"/>.
/// Without a Cinemachine camera it moves the main camera itself.
/// </summary>
[DefaultExecutionOrder(-200)] // before CinemachineBrain reads the focus in its LateUpdate
public sealed class CombatCamera : MonoBehaviour
{
    private CinemachineCamera vcam;
    private CinemachinePositionComposer composer;
    private Camera plain;
    private Transform focus;
    private Transform savedFollow;
    private float savedSize;
    private Vector3 savedDamping;
    private ScreenComposerSettings savedComposition;
    private Vector3 savedPlainPosition;
    private Vector3 basePosition;
    private Vector3 shake;
    private Tween moveTween, zoomTween, shakeTween;
    private bool active;
    private Transform track;

    public bool Active => active;
    /// <summary>Orthographic size before the fight (the zoom levels are fractions of it).</summary>
    public float BaseSize => savedSize > 0f ? savedSize : 5f;

    public void Begin(Vector3 at)
    {
        if (active) return;
        active = true;
        vcam = FindFirstObjectByType<CinemachineCamera>();
        plain = vcam == null ? Camera.main : null;
        if (focus == null) focus = new GameObject("CombatFocus").transform;
        focus.SetParent(transform, false);
        basePosition = at;
        shake = Vector3.zero;
        if (vcam != null)
        {
            savedFollow = vcam.Follow;
            savedSize = vcam.Lens.OrthographicSize;
            // Start exactly where the camera looks now, so taking over does not jump.
            var brainCam = Camera.main;
            if (brainCam != null) basePosition = new Vector3(brainCam.transform.position.x, brainCam.transform.position.y, 0f);
            focus.position = basePosition;
            composer = vcam.GetComponent<CinemachinePositionComposer>();
            if (composer != null)
            {
                savedDamping = composer.Damping;
                savedComposition = composer.Composition;
                composer.Damping = Vector3.zero;
                var c = composer.Composition;
                c.DeadZone.Enabled = false;
                c.HardLimits.Enabled = false;
                c.ScreenPosition = Vector2.zero;
                composer.Composition = c;
            }
            vcam.Follow = focus;
        }
        else if (plain != null)
        {
            savedSize = plain.orthographicSize;
            savedPlainPosition = plain.transform.position;
            basePosition = new Vector3(savedPlainPosition.x, savedPlainPosition.y, 0f);
        }
    }

    /// <summary>Slides the view to <paramref name="target"/> and zooms to <paramref name="sizeFraction"/> of the base size.</summary>
    public void Focus(Vector3 target, float sizeFraction, float duration, Ease ease = Ease.OutCubic)
    {
        if (!active) return;
        target.z = 0f;
        track = null;
        moveTween?.Kill();
        moveTween = DOTween.To(() => basePosition, v => basePosition = v, target, duration).SetEase(ease).SetUpdate(true);
        Zoom(sizeFraction, duration, ease);
    }

    /// <summary>Keeps the view on <paramref name="target"/> (a shake while Pim keeps moving).</summary>
    public void Track(Transform target)
    {
        moveTween?.Kill();
        track = target;
    }

    public void Zoom(float sizeFraction, float duration, Ease ease = Ease.OutCubic)
    {
        if (!active) return;
        zoomTween?.Kill();
        float size = BaseSize * sizeFraction;
        zoomTween = DOTween.To(GetSize, SetSize, size, duration).SetEase(ease).SetUpdate(true);
    }

    public void Shake(float strength, float duration, int vibrato = 30)
    {
        if (!active) return;
        shakeTween?.Kill();
        shake = Vector3.zero;
        shakeTween = DOTween.Shake(() => shake, v => shake = v, duration, new Vector3(strength, strength, 0f), vibrato, 90f, true)
            .SetUpdate(true).OnComplete(() => shake = Vector3.zero);
    }

    /// <summary>Gives the camera back to its follow target (zooming back over <paramref name="duration"/>).</summary>
    public void End(float duration = 0.35f)
    {
        if (!active) return;
        active = false;
        track = null;
        moveTween?.Kill();
        shakeTween?.Kill();
        zoomTween?.Kill();
        shake = Vector3.zero;
        if (vcam != null)
        {
            var cam = vcam;
            var comp = composer;
            var follow = savedFollow;
            var damping = savedDamping;
            var composition = savedComposition;
            float size = savedSize;
            // Hand back at once (the follow target is where the camera would be anyway), ease only the zoom.
            cam.Follow = follow;
            if (comp != null)
            {
                comp.Damping = damping;
                comp.Composition = composition;
            }
            zoomTween = DOTween.To(() => cam.Lens.OrthographicSize, v =>
            {
                var lens = cam.Lens;
                lens.OrthographicSize = v;
                cam.Lens = lens;
            }, size, duration).SetEase(Ease.OutCubic).SetUpdate(true);
        }
        else if (plain != null)
        {
            var cam = plain;
            zoomTween = DOTween.To(() => cam.orthographicSize, v => cam.orthographicSize = v, savedSize, duration).SetUpdate(true);
            cam.transform.DOMove(savedPlainPosition, duration).SetUpdate(true);
        }
    }

    private float GetSize() => vcam != null ? vcam.Lens.OrthographicSize : plain != null ? plain.orthographicSize : 5f;

    private void SetSize(float v)
    {
        if (vcam != null)
        {
            var lens = vcam.Lens;
            lens.OrthographicSize = v;
            vcam.Lens = lens;
        }
        else if (plain != null)
        {
            plain.orthographicSize = v;
        }
    }

    private void LateUpdate()
    {
        if (!active) return;
        if (track != null) basePosition = new Vector3(track.position.x, track.position.y, 0f);
        var p = basePosition + shake;
        if (vcam != null && focus != null) focus.position = p;
        else if (plain != null) plain.transform.position = new Vector3(p.x, p.y, savedPlainPosition.z);
    }

    private void OnDestroy()
    {
        if (active) End(0f);
        moveTween?.Kill();
        zoomTween?.Kill();
        shakeTween?.Kill();
    }
}
