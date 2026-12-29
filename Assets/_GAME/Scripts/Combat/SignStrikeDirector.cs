using System;
using System.Collections.Generic;
using Assets.HeroEditor4D.Common.Scripts.Enums;
using DG.Tweening;
using SignQuest;
using SignQuest.Game;
using SignQuest.UI;
using SignQuest.Audio;
using UnityEngine;

/// <summary>
/// Shows sign fights in the world (<see cref="ISignStrikePresenter"/>): the face-off when Pim presses E, and for
/// every correct sign a short cinematic focused on Pim and the goblin — the popup slides away (it is not closed),
/// praise text pops, the camera pushes in on Pim charging a spell, follows the missile and lands a hit with hit-stop,
/// shake, damage number and the boss bar draining — then the popup slides back with the next sign. The strength of
/// everything follows the blow's tier (normal / strong / perfect); the last blow plays a slow-motion K.O.
/// Also reacts to the goblin's world attacks (hurt / dodge). One per scene, made by <see cref="CombatBootstrap"/>.
/// </summary>
public sealed class SignStrikeDirector : MonoBehaviour, ISignStrikePresenter, IWorldStage
{
    public static SignStrikeDirector Instance { get; private set; }
    /// <summary>A cinematic is playing: world AI waits.</summary>
    public static bool Busy => Instance != null && Instance.busy;

    public CombatHud Hud { get; private set; }

    private const float FightZoom = 0.72f;
    private const float Travel = 0.28f;
    private static readonly Vector3 Chest = Vector3.up * 0.45f;

    /// <summary>How a skill reaches the goblin.</summary>
    private enum Delivery { Shot, Sky, Bolt }

    /// <summary>One random spell per correct sign. FX keys: s.{Id}.charge / fly / big / hit / hit2 / after.</summary>
    private sealed class Skill
    {
        public string Id, Name;
        public Delivery How;
        public Color Tint;
        public float Travel;
        /// <summary>Extra screen shake on impact (the heaviest elements shake harder).</summary>
        public float Shake = 1f;
    }

    private static readonly Skill[] Skills =
    {
        new Skill { Id = "fire", Name = "Hỏa cầu", How = Delivery.Shot, Tint = new Color32(0xFF, 0x8A, 0x1F, 0xFF), Travel = 0.3f },
        new Skill { Id = "meteor", Name = "Thiên thạch", How = Delivery.Sky, Tint = new Color32(0xFF, 0x5A, 0x1F, 0xFF), Travel = 0.5f, Shake = 1.3f },
        new Skill { Id = "poison", Name = "Độc dược", How = Delivery.Shot, Tint = new Color32(0x7C, 0xFF, 0x3A, 0xFF), Travel = 0.34f },
        new Skill { Id = "thunder", Name = "Sấm sét", How = Delivery.Bolt, Tint = new Color32(0x5C, 0xD6, 0xFF, 0xFF), Travel = 0.32f, Shake = 1.2f },
        new Skill { Id = "dark", Name = "Hắc ám", How = Delivery.Shot, Tint = new Color32(0xB0, 0x5C, 0xFF, 0xFF), Travel = 0.36f },
        new Skill { Id = "frost", Name = "Băng giá", How = Delivery.Shot, Tint = new Color32(0x8F, 0xE8, 0xFF, 0xFF), Travel = 0.32f },
    };

    /// <summary>Size of every spell effect: the strongest look that still leaves the goblin and Pim readable.</summary>
    private const float SpellSize = 1.3f;

    /// <summary>Debug: force the next blow to use this skill index (-1 = random).</summary>
    public static int ForcedSkill = -1;
    private int lastSkill = -1;

    private Skill PickSkill()
    {
        if (ForcedSkill >= 0 && ForcedSkill < Skills.Length)
        {
            // One blow only: statics survive play sessions here (no domain reload).
            var forced = Skills[ForcedSkill];
            ForcedSkill = -1;
            return forced;
        }
        int i;
        do i = UnityEngine.Random.Range(0, Skills.Length); while (i == lastSkill);
        lastSkill = i;
        return Skills[i];
    }

    public static string SkillName(int index) => index >= 0 && index < Skills.Length ? Skills[index].Name : "Random";
    public static int SkillCount => Skills.Length;


    private CombatCamera cam;
    private Player player;
    private Transform monster;
    private GoblinBrain brain;
    private Sequence seq;
    private Tween hitStop;
    private bool busy;
    private readonly List<GameObject> loops = new List<GameObject>();

    private UIScreen popup;
    private RectTransform popupRect;
    private CanvasGroup popupGroup;
    private Vector2 popupHome;
    private Tween popupTween;

    public static SignStrikeDirector Ensure()
    {
        if (Instance != null) return Instance;
        return new GameObject("SignStrikeDirector").AddComponent<SignStrikeDirector>();
    }

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;
        Hud = CombatHud.Create(transform);
        cam = gameObject.AddComponent<CombatCamera>();
    }

    private void OnEnable()
    {
        if (Instance != this) return;
        CombatStage.Presenter = this;
        CombatStage.World = this;
    }

    private void OnDisable()
    {
        if (ReferenceEquals(CombatStage.Presenter, this)) CombatStage.Presenter = null;
        if (ReferenceEquals(CombatStage.World, this)) CombatStage.World = null;
    }

    // ---- world shows outside a fight (chest opening, level-up; spec 2026-12-18 reward FX) ----

    Transform IWorldStage.Pim
    {
        get
        {
            if (player == null) player = FindPlayer();
            return player != null ? player.transform : null;
        }
    }

    void IWorldStage.Spawn(string key, Vector3 at, float scale) => CombatFx.Spawn(key, at, scale);

    void IWorldStage.Focus(Vector3 target, float sizeFraction, float seconds)
    {
        if (CombatStage.Engaged != null || cam == null) return; // a fight owns the camera
        if (!cam.Active) cam.Begin(target);
        cam.Focus(target, sizeFraction, seconds);
    }

    void IWorldStage.Release(float seconds)
    {
        if (CombatStage.Engaged != null || cam == null) return;
        cam.End(seconds);
    }

    private void OnDestroy()
    {
        KillAll();
        if (busy) Time.timeScale = 1f;
        GameplayInput.SetBlocked(this, false);
        if (Instance == this) Instance = null;
    }

    private void Update()
    {
        if (player == null) player = FindPlayer();
        if (player != null && playerScale == null) playerScale = player.transform.localScale;
        if (player != null && player.GetComponent<DashFx>() == null) player.gameObject.AddComponent<DashFx>();
        if (player != null && player.GetComponent<PlayerHeal>() == null) player.gameObject.AddComponent<PlayerHeal>();
    }

    /// <summary>Pim's real size: the fight never leaves him scaled (restored at every blow and when the fight ends).</summary>
    private Vector3? playerScale;

    private void RestorePlayerScale()
    {
        if (player != null && playerScale.HasValue) player.transform.localScale = playerScale.Value;
    }

    private static Player FindPlayer()
    {
        var go = GameObject.Find("Player");
        return go != null ? go.GetComponent<Player>() : null;
    }

    // ---- ISignStrikePresenter ----

    public void Engage(Transform target, string name, int hp, int hpMax, Action ready)
    {
        KillAll();
        monster = target;
        brain = target != null ? target.GetComponent<GoblinBrain>() : null;
        player = FindPlayer();
        if (player == null || monster == null)
        {
            ready?.Invoke();
            return;
        }
        SetBusy(true);
        Time.timeScale = 1f;
        var mid = Mid();
        cam.Begin(mid);
        cam.Focus(mid + Vector3.up * 0.3f, FightZoom, 0.5f);
        Hud.Letterbox(64f);
        Hud.ShowBossBar(name, hp, hpMax);
        FaceOff();
        player.Animations.SetState(CharacterState.Ready);
        CombatFx.Spawn("engage", monster.position + Chest, 0.8f);
        Sound.Play(SoundKeys.CombatEngage);
        Hud.Banner("SIGN STANCE!", CombatHud.StrongTop, CombatHud.StrongBottom, 92f, 0.3f);
        Hud.FrameFlash(CombatHud.StrongTop, 1, 0.6f);
        seq = DOTween.Sequence().SetUpdate(true).SetLink(gameObject)
            .AppendInterval(0.9f)
            .AppendCallback(() =>
            {
                seq = null;
                SetBusy(false);
                ready?.Invoke();
            });
    }

    public void Strike(StrikeInfo info, UIScreen screen, Action done)
    {
        KillSequence();
        if (player == null) player = FindPlayer();
        if (player == null || monster == null || info.Tier == StrikeTier.Miss)
        {
            done?.Invoke();
            return;
        }
        SetBusy(true);
        popup = screen;
        Collapse();
        Time.timeScale = 1f;

        RestorePlayerScale();
        var tier = info.Tier;
        // Every blow that lands gets the full show at one fixed, screen-friendly size; only the praise word, the
        // score, the frame colour and the damage number tell how good the sign was.
        const int t = 3;
        const float size = SpellSize;
        var (top, _) = CombatHud.TierColors(tier);
        var skill = PickSkill();
        // Long enough to read the score count up and its tier before any spell effect starts.
        const float reveal = 1.05f;
        // The score counts up and stays on screen a moment before the spell starts.
        Hud.Praise(tier, "{0} điểm · " + skill.Name, reveal, info.Score);
        Hud.FrameFlash(top, tier == StrikeTier.Perfect ? 2 : 1);
        Hud.Letterbox(tier == StrikeTier.Perfect ? 96f : 76f);

        float charge = t == 3 ? 0.65f : t == 2 ? 0.45f : 0.3f;
        float zoom = t == 3 ? 0.6f : t == 2 ? 0.64f : 0.68f;
        GameObject missile = null;

        seq = DOTween.Sequence().SetUpdate(true).SetLink(gameObject);
        seq.AppendInterval(reveal);
        // 1. Pim gathers the sign's power: camera pushes in on him.
        seq.AppendCallback(() =>
        {
            StepBack(0.3f);
            FaceOff();
            player.Animations.SetState(CharacterState.Ready);
            cam.Focus(Vector3.Lerp(StepTarget, monster.position, 0.4f) + Chest, zoom, 0.35f);
            Loop(CombatFx.Spawn($"s.{skill.Id}.charge", player.transform.position + Chest, size, 0f));
            Sound.Play(SoundKeys.SkillCharge);
            TargetZone(monster.position, skill.Tint, size, charge + skill.Travel);
            if (t == 3)
            {
                Loop(CombatFx.Spawn("aura.perfect", player.transform.position, 1f, 0f));
                Sound.Play(SoundKeys.SkillPerfect);
            }
        });
        seq.AppendInterval(charge);
        // 2. Release: attack animation, the missile flies, the camera follows it.
        seq.AppendCallback(() =>
        {
            StopLoops();
            player.Animations.Attack();
            missile = Deliver(skill, size);
            cam.Focus(Vector3.Lerp(player.transform.position, monster.position, 0.6f) + Chest
                      + (skill.How == Delivery.Sky ? Vector3.up * 0.6f : Vector3.zero), zoom * 0.95f, skill.Travel + 0.05f);
        });
        seq.AppendInterval(skill.Travel);
        // 3. Impact.
        seq.AppendCallback(() => Impact(info, skill, size, missile));
        // Let the blast play out (aftermath) before the camera moves on: a slow drift back to show it whole.
        seq.AppendInterval(0.35f);
        seq.AppendCallback(() => cam.Focus(Vector3.Lerp(player.transform.position, monster.position, 0.55f) + Chest + Vector3.up * 0.3f, zoom * 1.08f, 1f));
        seq.AppendInterval(t == 3 ? 1.05f : 0.8f);

        if (info.Killing)
        {
            // 4a. K.O.: slow motion, close-up, death animation, soul and glitter, giant text.
            seq.AppendCallback(() =>
            {
                Time.timeScale = 0.35f;
                cam.Focus(monster.position + Chest, 0.5f, 0.6f);
                KnockOut(skill, size);
                if (brain != null) brain.Die();
                CombatFx.Spawn("death", monster.position + Vector3.up * 0.2f, 1f);
                CombatFx.Spawn("death2", monster.position + Chest, 1f);
                Hud.Banner("K.O.!", CombatHud.PerfectTop, CombatHud.PerfectBottom, 160f, 0.7f);
                Hud.BreakBossBar();
                Hud.FrameFlash(CombatHud.PerfectTop, 2);
            });
            seq.AppendInterval(1.4f);
            seq.AppendCallback(() =>
            {
                Time.timeScale = 1f;
                player.Animations.SetState(CharacterState.Idle);
                cam.Focus(Vector3.Lerp(player.transform.position, monster.position, 0.35f) + Chest, 0.58f, 0.5f);
                // The fight flow pays the reward (MonsterSpot); this only shows it landing on Pim.
                var spot = monster.GetComponent<MonsterSpot>();
                Loot(spot != null ? spot.RewardExp : 0, spot != null ? spot.RewardCoins : 0);
                if (brain != null) brain.FadeOut(0.6f);
            });
            seq.AppendInterval(LootSeconds + 1.1f);
        }
        else
        {
            // 4b. Back to the face-off; the popup slides back up with the next sign.
            seq.AppendCallback(() =>
            {
                cam.Focus(Mid() + Vector3.up * 0.3f, FightZoom, 0.35f);
                Hud.Letterbox(64f);
                FaceOff();
                player.Animations.SetState(CharacterState.Ready);
                Expand();
                Time.timeScale = info.ResumeTimeScale;
            });
            seq.AppendInterval(0.3f);
        }
        seq.AppendCallback(() =>
        {
            seq = null;
            SetBusy(false);
            done?.Invoke();
        });
    }

    /// <summary>Sends the skill toward the goblin; returns the travelling effect (stopped on impact) or null.</summary>
    private GameObject Deliver(Skill skill, float size)
    {
        Sound.Play(SoundKeys.SkillCast(skill.Id));
        var target = monster.position + Chest;
        var from = player.transform.position + Chest;
        GameObject fly;
        switch (skill.How)
        {
            case Delivery.Sky:
            {
                // A meteor out of the sky, diagonally from behind Pim.
                float side = Mathf.Sign(monster.position.x - player.transform.position.x);
                var start = target + new Vector3(-side * 3.2f, 6.5f, 0f);
                fly = CombatFx.Spawn($"s.{skill.Id}.fly", start, size, 3f);
                Aim(fly, target - start);
                fly?.transform.DOMove(target, skill.Travel).SetEase(Ease.InCubic).SetUpdate(true);
                return fly;
            }
            case Delivery.Bolt:
                // The storm gathers above the goblin; the bolt itself falls on impact.
                fly = CombatFx.Spawn($"s.{skill.Id}.fly", monster.position + Vector3.up * 2.6f, size, 3f);
                return fly;
            default:
                var dir = target - from;
                fly = CombatFx.Spawn($"s.{skill.Id}.fly", from + dir.normalized * 0.35f, size, 3f);
                Aim(fly, dir);
                fly?.transform.DOMove(target, skill.Travel).SetEase(Ease.InQuad).SetUpdate(true);
                return fly;
        }
    }

    private static Material lineMaterial;

    /// <summary>A jagged 2D lightning bolt from the sky (glow + white core + side branches), flickering a few times.</summary>
    private void LightningBolt(Vector3 from, Vector3 to, Color color, float size)
    {
        if (lineMaterial == null) lineMaterial = new Material(Shader.Find("Sprites/Default")) { hideFlags = HideFlags.DontSave };
        var root = new GameObject("LightningBolt").transform;
        var lines = new List<LineRenderer>();
        LineRenderer Line(Vector3[] points, float width, Color c, int order)
        {
            var lr = new GameObject("Bolt").AddComponent<LineRenderer>();
            lr.transform.SetParent(root, false);
            lr.sharedMaterial = lineMaterial;
            lr.useWorldSpace = true;
            lr.positionCount = points.Length;
            lr.SetPositions(points);
            lr.widthMultiplier = width;
            lr.startColor = lr.endColor = c;
            lr.numCapVertices = 2;
            lr.numCornerVertices = 2;
            lr.sortingOrder = 29980 + order;
            lines.Add(lr);
            return lr;
        }
        Vector3[] Jag(Vector3 a, Vector3 b, int segments, float spread)
        {
            var pts = new Vector3[segments + 1];
            var side = Vector3.Cross(b - a, Vector3.forward).normalized;
            for (int i = 0; i <= segments; i++)
            {
                float k = i / (float)segments;
                pts[i] = Vector3.Lerp(a, b, k) + (i == 0 || i == segments ? Vector3.zero : side * UnityEngine.Random.Range(-spread, spread));
            }
            return pts;
        }
        void Build()
        {
            foreach (var l in lines) Destroy(l.gameObject);
            lines.Clear();
            var main = Jag(from, to, 12, 0.45f * size);
            Line(main, 0.55f * size, new Color(color.r, color.g, color.b, 0.45f), 0);
            Line(main, 0.16f * size, Color.white, 2);
            for (int b = 0; b < 3; b++)
            {
                var start = main[UnityEngine.Random.Range(3, 9)];
                var end = start + new Vector3(UnityEngine.Random.Range(-1.6f, 1.6f), -UnityEngine.Random.Range(0.8f, 1.8f), 0f) * size;
                var branch = Jag(start, end, 4, 0.25f * size);
                Line(branch, 0.22f * size, new Color(color.r, color.g, color.b, 0.5f), 1);
                Line(branch, 0.06f * size, Color.white, 2);
            }
        }
        Build();
        var seq = DOTween.Sequence().SetUpdate(true).SetLink(root.gameObject);
        for (int i = 0; i < 3; i++)
        {
            seq.AppendInterval(0.06f);
            seq.AppendCallback(() => root.gameObject.SetActive(false));
            seq.AppendInterval(0.03f);
            seq.AppendCallback(() => { Build(); root.gameObject.SetActive(true); });
        }
        float a = 1f;
        seq.Append(DOTween.To(() => a, v =>
        {
            a = v;
            foreach (var l in lines)
            {
                var c = l.startColor;
                c.a = Mathf.Min(c.a, v);
                l.startColor = l.endColor = c;
            }
        }, 0f, 0.2f));
        seq.OnComplete(() => Destroy(root.gameObject));
    }

    private static void Aim(GameObject fx, Vector3 dir)
    {
        if (fx != null && dir.sqrMagnitude > 0f) fx.transform.rotation = Quaternion.LookRotation(dir.normalized, Vector3.back);
    }

    private void Impact(StrikeInfo info, Skill skill, float size, GameObject missile)
    {
        if (monster == null) return;
        const int t = 3; // full show for every landed blow
        if (missile != null) CombatFx.Stop(missile, 0.3f);
        var at = monster.position + Chest;
        if (skill.How == Delivery.Bolt) LightningBolt(monster.position + Vector3.up * 7f, at, skill.Tint, size);
        // The headline blast rises from the goblin's feet; the element's own bursts pile on top of it.
        CombatFx.Spawn($"s.{skill.Id}.big", monster.position, size);
        Sound.Play(SoundKeys.SkillImpact(skill.Id));
        CombatFx.Spawn($"s.{skill.Id}.hit", skill.How == Delivery.Bolt ? monster.position : at, size);
        CombatFx.Spawn($"s.{skill.Id}.hit2", at, size);
        CombatFx.Spawn($"s.{skill.Id}.after", monster.position, size);
        CombatFx.Spawn(Key("impact", t), at, size * 0.8f);
        var (tierTop, _) = CombatHud.TierColors(info.Tier);
        WorldBurst(at, skill.Tint, tierTop, 1.9f * size * (t == 3 ? 1.2f : 1f));
        Hud.ImpactLines(skill.Tint, t == 3 ? 0.34f : t == 2 ? 0.26f : 0.2f);
        if (t >= 2) CombatFx.Spawn(Key("word", t), at + Vector3.up * 0.8f, 1f);
        if (t == 3)
        {
            CombatFx.Spawn("stun", monster.position + Vector3.up * 1.05f, 1f, 1.6f);
            Sound.Play(SoundKeys.CombatStun);
        }
        HitStop(0.18f);
        // Screen shake: a hard jolt, then a rumble while the blast is still rolling.
        float jolt = 0.55f * skill.Shake;
        cam.Shake(jolt, t == 3 ? 0.55f : 0.4f, 40);
        DOVirtual.DelayedCall(t == 3 ? 0.55f : 0.4f, () => { if (cam.Active) cam.Shake(jolt * 0.35f, 0.6f, 25); }).SetUpdate(true).SetLink(gameObject);
        if (brain != null) brain.TakeHit(player.transform.position, t == 3 ? 0.6f : t == 2 ? 0.4f : 0.25f);
        else monster.DOPunchScale(Vector3.one * 0.2f, 0.25f, 8);
        Hud.DamageNumber(monster.position + Vector3.up * 1.2f, info.Damage, info.Tier);
        Hud.SetBossHp(info.HpAfter, info.HpMax, true);
        if (t >= 2) Hud.FrameFlash(Color.white, 1, 0.45f);
    }

    /// <summary>
    /// The finishing blow's extra show: a second, bigger blast of the spell's element, a golden pillar and nova,
    /// confetti, a BOOM word, the hardest shake of the fight with a rumble, a long hit-stop, white flashes and speed lines.
    /// </summary>
    private void KnockOut(Skill skill, float size)
    {
        var feet = monster.position;
        var at = feet + Chest;
        float big = size * 1.2f;
        HitStop(0.22f);
        CombatFx.Spawn($"s.{skill.Id}.big", feet, big);
        Sound.Play(SoundKeys.SkillImpact(skill.Id));
        Sound.Play(SoundKeys.CombatKo);
        CombatFx.Spawn($"s.{skill.Id}.hit", at, big);
        CombatFx.Spawn("ko.nova", at, 1f);
        CombatFx.Spawn("ko.pillar", feet, 1f);
        CombatFx.Spawn("ko.ring", feet, 1f);
        CombatFx.Spawn("ko.word", at + Vector3.up * 1.1f, 1f);
        DOVirtual.DelayedCall(0.35f, () => CombatFx.Spawn("ko.confetti", at + Vector3.up * 0.4f, 1f)).SetUpdate(true).SetLink(gameObject);
        WorldBurst(at, skill.Tint, CombatHud.PerfectTop, 4.2f);
        Hud.ImpactLines(skill.Tint, 0.6f);
        Hud.FrameFlash(Color.white, 3, 0.8f);
        cam.Shake(0.75f, 0.7f, 45);
        DOVirtual.DelayedCall(0.7f, () => { if (cam.Active) cam.Shake(0.25f, 0.9f, 25); }).SetUpdate(true).SetLink(gameObject);
        monster.DOPunchScale(new Vector3(0.35f, 0.35f, 0f), 0.5f, 8).SetUpdate(true);
    }

    private const float LootSeconds = 0.95f;

    /// <summary>
    /// The beaten goblin's loot: gold coins and blue EXP orbs burst out of him and arc into Pim; when they land Pim
    /// glows (golden pillar, coin blast, glitter), "+20 EXP / +5 COIN" pops over him and the reward is paid.
    /// </summary>
    private void Loot(int exp, int coins)
    {
        if (player == null || monster == null) return;
        Sound.Play(SoundKeys.CombatLoot);
        var from = monster.position + Chest;
        var target = player.transform;
        int coinBits = Mathf.Clamp(coins + 3, 5, 10), expBits = 6;
        for (int i = 0; i < coinBits + expBits; i++)
        {
            bool isCoin = i < coinBits;
            var sr = new GameObject(isCoin ? "LootCoin" : "LootExp").AddComponent<SpriteRenderer>();
            sr.sprite = isCoin ? CombatArt.Coin : CombatArt.Glow;
            sr.color = isCoin ? Color.white : new Color(0.45f, 0.85f, 1f);
            sr.sortingLayerName = CombatFx.SortingLayer;
            sr.sortingOrder = CombatFx.SortingOrder + 10;
            var tr = sr.transform;
            tr.position = from;
            float d = isCoin ? 0.32f : 0.42f;
            tr.localScale = Vector3.one * (d / sr.sprite.bounds.size.x);
            if (!isCoin)
            {
                var core = new GameObject("Core").AddComponent<SpriteRenderer>();
                core.sprite = CombatArt.Star;
                core.sortingLayerName = CombatFx.SortingLayer;
                core.sortingOrder = sr.sortingOrder + 1;
                core.transform.SetParent(tr, false);
                core.transform.localScale = Vector3.one * (sr.sprite.bounds.size.x * 0.45f / core.sprite.bounds.size.x);
            }
            // Burst out around the goblin, hang a beat, then fly into Pim's chest.
            var pop = from + (Vector3)(UnityEngine.Random.insideUnitCircle.normalized * UnityEngine.Random.Range(0.6f, 1.3f)) + Vector3.up * 0.4f;
            float delay = i * 0.03f;
            var s = DOTween.Sequence().SetUpdate(true).SetLink(tr.gameObject);
            s.AppendInterval(delay);
            s.Append(tr.DOJump(pop, 0.6f, 1, 0.32f).SetEase(Ease.OutQuad));
            if (isCoin) s.Join(tr.DOScaleX(-tr.localScale.x, 0.16f).SetLoops(4, LoopType.Yoyo));
            s.AppendInterval(0.12f);
            float fly = LootSeconds - 0.44f - delay;
            s.Append(DOTween.To(() => 0f, k =>
            {
                if (target == null) return;
                var end = target.position + Chest;
                var mid = Vector3.Lerp(pop, end, 0.5f) + Vector3.up * 1.2f;
                tr.position = Vector3.Lerp(Vector3.Lerp(pop, mid, k), Vector3.Lerp(mid, end, k), k);
            }, 1f, Mathf.Max(0.2f, fly)).SetEase(Ease.InQuad));
            s.OnComplete(() =>
            {
                Destroy(tr.gameObject);
            });
        }
        DOVirtual.DelayedCall(LootSeconds, () =>
        {
            if (player == null) return;
            var feet = player.transform.position;
            CombatFx.Spawn("loot.glow", feet, 1f);
            CombatFx.Spawn("loot.coins", feet + Chest, 1f);
            CombatFx.Spawn("loot.spark", feet + Chest, 1f);
            CombatFx.Spawn("victory", feet, 1f);
            Hud.RewardPop(player.transform, exp, coins);
            Hud.FrameFlash(CombatHud.PerfectTop, 1, 0.5f);
        }).SetUpdate(true).SetLink(gameObject);
    }

    /// <summary>
    /// Pim's own attack zone on the goblin's feet: a wide ring in the skill's colour closes in on him while the spell
    /// charges and flies (lands exactly on impact), over a faint filling disc and a pulsing lock-on ring.
    /// </summary>
    private void TargetZone(Vector3 feet, Color tint, float size, float seconds)
    {
        var root = new GameObject("TargetZone").transform;
        feet.z = 0f;
        root.position = feet;
        root.localScale = new Vector3(1f, AttackTelegraph.Squash, 1f);
        SpriteRenderer Layer(Sprite sprite, Color color, int order)
        {
            var sr = new GameObject(sprite.name).AddComponent<SpriteRenderer>();
            sr.transform.SetParent(root, false);
            sr.sprite = sprite;
            sr.color = color;
            sr.sortingLayerName = CombatFx.SortingLayer;
            sr.sortingOrder = order;
            return sr;
        }
        float D(Sprite sp, float diameter) => diameter / sp.bounds.size.x;
        float end = 1.9f * size, start = end * 2.4f;
        var fill = Layer(CombatArt.Circle, new Color(tint.r, tint.g, tint.b, 0f), -62);
        var outer = Layer(CombatArt.Ring, new Color(tint.r, tint.g, tint.b, 0f), -61);
        var inner = Layer(CombatArt.Ring, new Color(1f, 1f, 1f, 0f), -60);
        fill.transform.localScale = Vector3.one * D(CombatArt.Circle, end);
        outer.transform.localScale = Vector3.one * D(CombatArt.Ring, start);
        inner.transform.localScale = Vector3.one * D(CombatArt.Ring, end * 0.55f);
        var seq = DOTween.Sequence().SetUpdate(true).SetLink(root.gameObject);
        seq.Join(outer.DOFade(1f, 0.15f));
        seq.Join(outer.transform.DOScale(D(CombatArt.Ring, end), seconds).SetEase(Ease.InQuad));
        seq.Join(fill.DOFade(0.35f, seconds).SetEase(Ease.InQuad));
        seq.Join(inner.DOFade(0.8f, 0.2f));
        seq.Join(inner.transform.DOScale(D(CombatArt.Ring, end * 0.8f), 0.3f).SetLoops(Mathf.Max(1, Mathf.RoundToInt(seconds / 0.3f)), LoopType.Yoyo));
        // Impact: the zone flashes white and blows outward.
        seq.Append(outer.DOColor(Color.white, 0.05f));
        seq.Append(root.DOScale(new Vector3(1.5f, AttackTelegraph.Squash * 1.5f, 1f), 0.3f).SetEase(Ease.OutCubic));
        seq.Join(outer.DOFade(0f, 0.3f));
        seq.Join(fill.DOFade(0f, 0.25f));
        seq.Join(inner.DOFade(0f, 0.15f));
        seq.OnComplete(() => Destroy(root.gameObject));
    }

    /// <summary>Procedural hit flash at the impact point: a spinning sun burst, a white core and a shock ring.</summary>
    private void WorldBurst(Vector3 at, Color top, Color bottom, float size)
    {
        var root = new GameObject("HitBurst").transform;
        root.position = at;
        SpriteRenderer Layer(Sprite sprite, Color color, int order)
        {
            var sr = new GameObject(sprite.name).AddComponent<SpriteRenderer>();
            sr.transform.SetParent(root, false);
            sr.sprite = sprite;
            sr.color = color;
            sr.sortingOrder = 29990 + order;
            return sr;
        }
        float unit = 1f / CombatArt.Burst.bounds.size.x;
        var burst = Layer(CombatArt.Burst, new Color(top.r, top.g, top.b, 0.7f), 0);
        var core = Layer(CombatArt.Glow, Color.white, 1);
        var ring = Layer(CombatArt.Ring, bottom, 2);
        burst.transform.localScale = Vector3.one * (size * 0.4f * unit);
        core.color = new Color(1f, 1f, 1f, 0.45f);
        core.transform.localScale = Vector3.one * (size * 0.5f / CombatArt.Glow.bounds.size.x);
        ring.transform.localScale = Vector3.one * (size * 0.2f / CombatArt.Ring.bounds.size.x);
        var seq = DOTween.Sequence().SetUpdate(true).SetLink(root.gameObject);
        seq.Join(burst.transform.DOScale(size * unit, 0.12f).SetEase(Ease.OutBack));
        seq.Join(burst.transform.DORotate(new Vector3(0f, 0f, -90f), 0.5f, RotateMode.FastBeyond360));
        seq.Join(ring.transform.DOScale(size * 1.3f / CombatArt.Ring.bounds.size.x, 0.4f).SetEase(Ease.OutCubic));
        seq.Join(core.transform.DOScale(0f, 0.25f).SetEase(Ease.InQuad).SetDelay(0.06f));
        float a = 1f;
        seq.Insert(0.12f, DOTween.To(() => a, v =>
        {
            a = v;
            burst.color = new Color(top.r, top.g, top.b, 0.7f * v);
            ring.color = new Color(bottom.r, bottom.g, bottom.b, v);
        }, 0f, 0.38f));
        seq.OnComplete(() => Destroy(root.gameObject));
    }

    public void Fizzle(UIScreen screen)
    {
        Sound.Play(SoundKeys.SkillFizzle);
        Hud.Praise(StrikeTier.Miss);
        Hud.FrameFlash(CombatHud.MissBottom, 1, 0.7f);
        if (screen != null && screen.transform is RectTransform rt) rt.ShakeUI(0.35f, 14f, 24);
    }

    /// <summary>Seconds the goblin rests after its blow ends a fight: Pim's window to press E and go on.</summary>
    private const float RestAfterStrike = 4f;
    private bool struckOut;

    /// <summary>
    /// The goblin's timer ran out: the popup steps aside, a red zone grows under Pim, the goblin lunges and slams
    /// him (shake, red flash, knockback), "-10" and Pim's HP bar draining over him; then the fight ends and the
    /// goblin rests while "E · Đánh tiếp!" shows over it.
    /// </summary>
    public void MonsterStrike(int damage, int hpBefore, int hpAfter, int hpMax, UIScreen screen, Action done)
    {
        if (player == null || monster == null)
        {
            done?.Invoke();
            return;
        }
        KillSequence();
        SetBusy(true);
        popup = screen;
        Collapse();
        Time.timeScale = 1f;
        struckOut = true;
        var telegraph = AttackTelegraph.Create();
        Vector3 goblinFrom = monster.position;
        Vector3 lungeTo = Vector3.zero;
        // Pim may stand far off (he steps back to cast): the goblin first runs up close, on the line between them
        // (ground both already stand on), winds up next to him, then a short lunge.
        Vector3 Toward(float gap)
        {
            var p = player.transform.position;
            Vector3 d = monster.position - p;
            return d.magnitude <= gap ? monster.position : p + d.normalized * gap;
        }
        const float CloseGap = 1.1f, LungeGap = 0.6f;
        float run = Mathf.Clamp(Vector3.Distance(monster.position, Toward(CloseGap)) / 7f, 0f, 0.4f);

        seq = DOTween.Sequence().SetUpdate(true).SetLink(gameObject);
        seq.AppendCallback(() =>
        {
            FaceOff();
            player.Animations.SetState(CharacterState.Ready);
            cam.Focus(Vector3.Lerp(player.transform.position, monster.position, 0.3f) + Vector3.up * 0.3f, 0.6f, 0.3f);
            Hud.Letterbox(84f);
            Hud.Banner("HẾT GIỜ!", new Color(1f, 0.6f, 0.5f), new Color(0.9f, 0.15f, 0.15f), 90f, 0.5f);
            if (run > 0f) monster.DOMove(Toward(CloseGap), run).SetEase(Ease.OutQuad).SetUpdate(true);
        });
        seq.AppendInterval(run);
        seq.AppendCallback(() =>
        {
            FaceOff();
            telegraph.Play(player.transform.position, 1.3f, 0.65f);
            monster.DOPunchScale(new Vector3(0.12f, -0.1f, 0f), 0.55f, 4).SetUpdate(true);
        });
        seq.AppendInterval(0.65f);
        // The lunge: a short hop into Pim and the slam.
        seq.AppendCallback(() =>
        {
            lungeTo = Toward(LungeGap);
            monster.DOJump(lungeTo, 0.3f, 1, 0.12f).SetEase(Ease.OutQuad).SetUpdate(true);
        });
        seq.AppendInterval(0.12f);
        seq.AppendCallback(() =>
        {
            telegraph.Release();
            var at = player.transform.position;
            if (brain != null) brain.CinematicSwing(at);
            CombatFx.Spawn("player.hurt", at + Chest, 1.3f);
            Sound.Play(SoundKeys.PlayerHurt);
            CombatFx.Spawn("impact.strong", at + Chest, 0.8f);
            player.Animations.Hit();
            Vector2 away = ((Vector2)(at - lungeTo)).normalized;
            player.Knockback(away == Vector2.zero ? Vector2.down : away, 0.6f);
            HitStop(0.12f);
            cam.Shake(0.4f, 0.45f, 35);
            Hud.FrameFlash(new Color(1f, 0.15f, 0.15f), 2);
            Hud.ImpactLines(new Color(1f, 0.25f, 0.2f), 0.25f);
            Hud.DamageNumber(at + Vector3.up * 1.2f, damage, StrikeTier.Miss);
            Hud.PlayerHp(player.transform, hpBefore, hpAfter, hpMax);
        });
        seq.AppendInterval(0.9f);
        // The goblin steps back to where it stood; the fight stops here.
        seq.AppendCallback(() =>
        {
            monster.DOMove(Vector3.Lerp(goblinFrom, monster.position, 0.4f), 0.35f).SetEase(Ease.OutQuad).SetUpdate(true);
            player.Animations.SetState(CharacterState.Ready);
        });
        seq.AppendInterval(0.45f);
        seq.AppendCallback(() =>
        {
            if (telegraph != null) Destroy(telegraph.gameObject, 0.5f);
            seq = null;
            SetBusy(false);
            done?.Invoke();
        });
    }

    public void Disengage(bool won)
    {
        // The goblin's blow ended the fight: it rests, so Pim has time to press E and go on.
        if (struckOut && !won && brain != null) brain.Rest(RestAfterStrike);
        if (won) Sound.Play(SoundKeys.CombatVictory);
        struckOut = false;
        KillAll();
        RestorePopup();
        cam.End();
        Hud.Letterbox(0f);
        Hud.HideBossBar(won ? 0.4f : 0f);
        RestorePlayerScale();
        if (player != null) player.RefreshAnimation();
        monster = null;
        brain = null;
        popup = null;
        SetBusy(false);
    }

    // ---- world attacks (GoblinBrain) ----

    public void OnWorldHit(Player target, Vector3 from, int damage)
    {
        if (target == null) return;
        Vector2 away = ((Vector2)(target.transform.position - from)).normalized;
        target.Knockback(away == Vector2.zero ? Vector2.down : away, 0.55f);
        target.Animations.Hit();
        CombatFx.Spawn("player.hurt", target.transform.position + Chest, 0.8f);
        Sound.Play(SoundKeys.PlayerHurt);
        Hud.FrameFlash(new Color(1f, 0.15f, 0.15f), 1);
        Hud.DamageNumber(target.transform.position + Vector3.up * 1.2f, damage, StrikeTier.Miss);
    }

    public void OnWorldDodge(Player target)
    {
        if (target == null) return;
        Sound.Play(SoundKeys.PlayerDodge);
        Hud.WorldHint(target.transform, Vector3.up * 1.4f, "NÉ ĐẸP!", CombatHud.NormalBottom, 0.9f);
    }

    public void WorldShake(float strength, float duration)
    {
        if (cam.Active) cam.Shake(strength, duration);
        else
        {
            var mid = Camera.main != null ? Camera.main.transform.position : Vector3.zero;
            cam.Begin(mid);
            if (player != null) cam.Track(player.transform);
            cam.Shake(strength, duration);
            DOVirtual.DelayedCall(duration, () =>
            {
                if (CombatStage.Engaged == null && !busy) cam.End(0f);
            }, true).SetLink(gameObject);
        }
    }

    // ---- helpers ----

    private static string Key(string what, int tier) =>
        what + "." + (tier >= 3 ? "perfect" : tier == 2 ? "strong" : "normal");

    private Vector3 Mid() => (player.transform.position + monster.position) * 0.5f;

    /// <summary>Space Pim keeps from the goblin while casting, so the whole spell (charge, flight, blast) is in view.</summary>
    private const float CastGap = 3.4f;
    private Vector3 StepTarget;

    /// <summary>
    /// A short hop away from the goblin when Pim is too close to show the spell. Only onto ground he could walk to on
    /// his level (no water, no ledge, no prop or soldier in the way); tries straight back first, then the sides.
    /// </summary>
    private void StepBack(float seconds)
    {
        var from = player.transform.position;
        StepTarget = from;
        Vector2 away = from - monster.position;
        float need = CastGap - away.magnitude;
        if (need <= 0.1f) return;
        float sx = Mathf.Abs(away.x) > 0.15f ? Mathf.Sign(away.x) : 1f;
        float sy = Mathf.Abs(away.y) > 0.15f ? Mathf.Sign(away.y) : 1f;
        Vector2[] dirs =
        {
            new Vector2(sx, 0f), new Vector2(sx, sy).normalized, new Vector2(sx, -sy).normalized,
            new Vector2(0f, sy), new Vector2(0f, -sy),
        };
        var elevation = FindAnyObjectByType<ElevationManager>();
        Vector2 best = Vector2.zero;
        float bestGain = 0.25f;
        foreach (var dir in dirs)
        {
            float free = FreeDistance(from, dir, need + 0.6f, elevation);
            // Gain = how much farther from the goblin this spot is (moving sideways gains less).
            var spot = (Vector2)from + dir * Mathf.Min(free, need / Mathf.Max(0.35f, Vector2.Dot(dir, away.normalized)));
            float gain = Vector2.Distance(spot, monster.position) - away.magnitude;
            if (gain > bestGain + 0.05f)
            {
                bestGain = gain;
                best = spot;
            }
        }
        if (best == Vector2.zero) return;
        StepTarget = best;
        player.transform.DOKill();
        player.transform.DOJump(StepTarget, 0.25f, 1, seconds).SetEase(Ease.OutQuad).SetUpdate(true).SetLink(player.gameObject);
        CombatFx.Spawn("dash", from, 0.6f, 1f);
    }

    /// <summary>How far Pim can go along <paramref name="dir"/>: walkable ground on his level and nothing solid in the way.</summary>
    private float FreeDistance(Vector2 from, Vector2 dir, float max, ElevationManager elevation)
    {
        const float step = 0.12f;
        // Keep the feet clear of the edge: the whole foot box must stay on walkable ground.
        float margin = player.Feet != null ? Mathf.Max(player.Feet.bounds.extents.x, player.Feet.bounds.extents.y) + 0.1f : 0.3f;
        int level = elevation != null ? elevation.CurrentLevel : 0;
        float free = 0f;
        for (float d = step; d <= max; d += step)
        {
            var p = from + dir * d;
            if (elevation != null && (!elevation.IsWalkable(p, level) || !elevation.IsWalkable(p + dir * margin, level))) break;
            free = d;
        }
        if (player.Feet != null && free > 0f)
        {
            var hits = new RaycastHit2D[6];
            var filter = new ContactFilter2D { useTriggers = false };
            int n = player.Feet.Cast(dir, filter, hits, free + 0.1f);
            for (int i = 0; i < n; i++)
            {
                var t = hits[i].collider.transform;
                if (t == monster || t.IsChildOf(monster)) continue;
                free = Mathf.Min(free, Mathf.Max(0f, hits[i].distance - 0.1f));
            }
        }
        return free;
    }

    private void FaceOff()
    {
        if (player == null || monster == null) return;
        player.FaceTowards(monster.position - player.transform.position);
        if (brain != null) brain.FaceTowards(player.transform.position);
    }

    private void SetBusy(bool value)
    {
        busy = value;
        GameplayInput.SetBlocked(this, value);
    }

    private void HitStop(float seconds)
    {
        hitStop?.Kill();
        float resume = Time.timeScale;
        Time.timeScale = 0.03f;
        hitStop = DOVirtual.DelayedCall(seconds, () => Time.timeScale = resume, true).SetLink(gameObject);
    }

    private void Loop(GameObject fx)
    {
        if (fx != null) loops.Add(fx);
    }

    private void StopLoops()
    {
        foreach (var fx in loops) CombatFx.Stop(fx, 0.6f);
        loops.Clear();
    }

    private void KillSequence()
    {
        seq?.Kill();
        seq = null;
        hitStop?.Kill();
        hitStop = null;
        StopLoops();
    }

    private void KillAll()
    {
        KillSequence();
        popupTween?.Kill();
    }

    // ---- the popup steps aside during a blow (it stays open) ----

    private void Collapse()
    {
        if (popup == null) return;
        if (popupRect != (RectTransform)popup.transform)
        {
            popupRect = (RectTransform)popup.transform;
            popupHome = popupRect.anchoredPosition;
            popupGroup = popup.GetComponent<CanvasGroup>();
            if (popupGroup == null) popupGroup = popup.gameObject.AddComponent<CanvasGroup>();
        }
        popupTween?.Kill();
        popupGroup.blocksRaycasts = false;
        var rt = popupRect;
        var group = popupGroup;
        popupTween = DOTween.Sequence()
            .Join(DOTween.To(() => group.alpha, a => group.alpha = a, 0f, 0.2f))
            .Join(DOTween.To(() => rt.anchoredPosition, v => rt.anchoredPosition = v, popupHome + new Vector2(0f, -110f), 0.22f).SetEase(Ease.InCubic))
            .SetUpdate(true).SetLink(gameObject);
    }

    private void Expand()
    {
        if (popupRect == null || popupGroup == null) return;
        popupTween?.Kill();
        var rt = popupRect;
        var group = popupGroup;
        popupTween = DOTween.Sequence()
            .Join(DOTween.To(() => group.alpha, a => group.alpha = a, 1f, 0.22f))
            .Join(DOTween.To(() => rt.anchoredPosition, v => rt.anchoredPosition = v, popupHome, 0.3f).SetEase(Ease.OutBack))
            .SetUpdate(true).SetLink(gameObject)
            .OnComplete(() => group.blocksRaycasts = true);
    }

    private void RestorePopup()
    {
        popupTween?.Kill();
        if (popupRect != null) popupRect.anchoredPosition = popupHome;
        if (popupGroup != null)
        {
            popupGroup.alpha = 1f;
            popupGroup.blocksRaycasts = true;
        }
    }
}
