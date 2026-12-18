using DG.Tweening;
using SignQuest;
using SignQuest.Game;
using SignQuest.Audio;
using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>
/// Hold H to heal: Pim stands still in a green healing field, gaining a few HP every tick ("+4" floats up), until
/// the key is let go, HP is full, or he dashes away. Added to the Player by the fight director.
/// </summary>
[RequireComponent(typeof(Player))]
public sealed class PlayerHeal : MonoBehaviour
{
    [SerializeField] private int perTick = 4;
    [SerializeField] private float tickSeconds = 0.3f;
    [SerializeField] private float windUp = 0.2f;

    /// <summary>Debug: acts as if H were held (the MCP capture menu cannot hold a key).</summary>
    public static bool DebugHold;

    // Domain reload is off: statics survive between Play sessions.
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetForPlayMode() => DebugHold = false;

    private static readonly Vector3 Chest = new Vector3(0f, 0.55f, 0f);

    private Player player;
    private GameObject field;
    private bool channeling;
    private bool waitRelease;
    private float timer;
    private int healed;

    private void Awake() => player = GetComponent<Player>();

    private void OnDisable()
    {
        if (channeling) End(false);
    }

    private void Update()
    {
        var keyboard = Keyboard.current;
        bool held = DebugHold || (keyboard != null && keyboard.hKey.isPressed);
        if (!held) waitRelease = false;
        bool can = held && !waitRelease && !GameplayInput.Blocked && !player.Airborne && !player.Dashing;

        if (can && !channeling) Begin();
        else if (!can && channeling) End(false);
        if (!channeling) return;

        // Stay on the field (a knockback may move Pim).
        if (field != null) field.transform.position = transform.position;
        timer -= Time.deltaTime;
        if (timer > 0f) return;
        timer = tickSeconds;
        int got = CombatStage.HealPlayer(perTick);
        if (got <= 0)
        {
            End(true);
            return;
        }
        healed += got;
        CombatFx.Spawn("heal.tick", transform.position + Chest, 1f, 1.2f);
        Hud?.HealNumber(transform.position + Vector3.up * 1.1f, got);
        Sound.Play(SoundKeys.PlayerHeal);
        if (CombatStage.PlayerHpFull) End(true);
    }

    private static CombatHud Hud => SignStrikeDirector.Instance != null ? SignStrikeDirector.Instance.Hud : null;

    private void Begin()
    {
        if (CombatStage.PlayerHpFull)
        {
            waitRelease = true;
            Hud?.WorldHint(transform, Vector3.up * 1.4f, "MÁU ĐẦY!", new Color(0.2f, 0.85f, 0.35f), 0.9f);
            return;
        }
        channeling = true;
        healed = 0;
        timer = windUp;
        player.Rooted = true;
        field = CombatFx.Spawn("heal.field", transform.position, 1f, 0f);
    }

    private void End(bool full)
    {
        channeling = false;
        player.Rooted = false;
        if (field != null) CombatFx.Stop(field, 0.6f);
        field = null;
        if (healed <= 0) return;
        CombatFx.Spawn("heal.burst", transform.position, full ? 1.2f : 0.8f);
        if (full)
        {
            waitRelease = true;
            Hud?.WorldHint(transform, Vector3.up * 1.4f, $"+{healed} HP · ĐẦY!", new Color(0.2f, 0.85f, 0.35f), 1.1f);
        }
        healed = 0;
    }
}
