using UnityEditor;

/// <summary>Play-mode helpers for the CombatDemo scene, also used to screenshot the fight through MCP.</summary>
public static class CombatDebugMenu
{
    private const string Root = "Tools/SignQuest/Combat/Debug/";

    [MenuItem(Root + "Engage goblin")]
    private static void Engage() => CombatDemo.Instance?.DebugEngage();

    [MenuItem(Root + "Provoke goblin attack")]
    private static void Provoke() => CombatDemo.Instance?.DebugProvoke();

    [MenuItem(Root + "Blow Miss")] private static void Miss() => CombatDemo.Instance?.DebugForce(40);
    [MenuItem(Root + "Blow Normal")] private static void Normal() => CombatDemo.Instance?.DebugForce(68);
    [MenuItem(Root + "Blow Strong")] private static void Strong() => CombatDemo.Instance?.DebugForce(82);
    [MenuItem(Root + "Blow Perfect")] private static void Perfect() => CombatDemo.Instance?.DebugForce(96);

    [MenuItem(Root + "Capture 16 frames (0.15 s)")]
    private static void Capture() => CombatCaptureBurst.Begin(0.15f, 16);

    [MenuItem(Root + "Perfect + capture")]
    private static void PerfectCapture()
    {
        CombatCaptureBurst.Begin(0.2f, 20, 1.6f);
        CombatDemo.Instance?.DebugForce(96);
    }

    [MenuItem(Root + "Strong + capture")]
    private static void StrongCapture()
    {
        CombatCaptureBurst.Begin(0.15f, 16);
        CombatDemo.Instance?.DebugForce(82);
    }

    [MenuItem(Root + "Normal + capture")]
    private static void NormalCapture()
    {
        CombatCaptureBurst.Begin(0.15f, 14);
        CombatDemo.Instance?.DebugForce(68);
    }

    [MenuItem(Root + "Engage + capture")]
    private static void EngageCapture()
    {
        CombatCaptureBurst.Begin(0.15f, 10);
        CombatDemo.Instance?.DebugEngage();
    }

    [MenuItem(Root + "Log fonts")]
    private static void LogFonts()
    {
        var d = SignStrikeDirector.Instance;
        UnityEngine.Debug.Log("[CombatFonts] " + (d != null && d.Hud != null ? d.Hud.DebugFonts() : "no hud"));
    }

    [MenuItem(Root + "Skill/fire + perfect capture")]
    private static void Skill0() { SignStrikeDirector.ForcedSkill = 0; CombatCaptureBurst.Begin(0.15f, 16, 0.6f); CombatDemo.Instance?.DebugForce(96); }

    [MenuItem(Root + "Skill/meteor + perfect capture")]
    private static void Skill1() { SignStrikeDirector.ForcedSkill = 1; CombatCaptureBurst.Begin(0.15f, 16, 0.6f); CombatDemo.Instance?.DebugForce(96); }

    [MenuItem(Root + "Skill/poison + perfect capture")]
    private static void Skill2() { SignStrikeDirector.ForcedSkill = 2; CombatCaptureBurst.Begin(0.15f, 16, 0.6f); CombatDemo.Instance?.DebugForce(96); }

    [MenuItem(Root + "Skill/thunder + perfect capture")]
    private static void Skill3() { SignStrikeDirector.ForcedSkill = 3; CombatCaptureBurst.Begin(0.15f, 16, 0.6f); CombatDemo.Instance?.DebugForce(96); }

    [MenuItem(Root + "Skill/dark + perfect capture")]
    private static void Skill4() { SignStrikeDirector.ForcedSkill = 4; CombatCaptureBurst.Begin(0.15f, 16, 0.6f); CombatDemo.Instance?.DebugForce(96); }

    [MenuItem(Root + "Skill/frost + perfect capture")]
    private static void Skill5() { SignStrikeDirector.ForcedSkill = 5; CombatCaptureBurst.Begin(0.15f, 16, 0.6f); CombatDemo.Instance?.DebugForce(96); }

    [MenuItem(Root + "Skill/random")]
    private static void SkillRandom() => SignStrikeDirector.ForcedSkill = -1;

    [MenuItem(Root + "Texts + capture")]
    private static void TextsCapture()
    {
        var d = SignStrikeDirector.Instance;
        if (d == null) return;
        CombatCaptureBurst.Begin(0.12f, 8);
        d.Hud.Praise(SignQuest.Game.StrikeTier.Perfect, "96 điểm");
        var cam = UnityEngine.Camera.main;
        if (cam != null)
        {
            var c = cam.transform.position;
            d.Hud.DamageNumber(new UnityEngine.Vector3(c.x - 2f, c.y - 1f, 0f), 14, SignQuest.Game.StrikeTier.Perfect);
            d.Hud.DamageNumber(new UnityEngine.Vector3(c.x + 2f, c.y - 1f, 0f), 10, SignQuest.Game.StrikeTier.Strong);
        }
    }

    [MenuItem(Root + "Notice icon + capture")]
    private static void NoticeCapture()
    {
        var goblin = UnityEngine.Object.FindFirstObjectByType<GoblinBrain>();
        if (goblin == null) return;
        CombatCaptureBurst.Begin(0.1f, 8);
        CombatFx.Spawn("notice", goblin.transform.position + UnityEngine.Vector3.up * 1.65f, 1f, 1.2f);
    }

    [MenuItem(Root + "Provoke + capture")]
    private static void ProvokeCapture()
    {
        CombatCaptureBurst.Begin(0.12f, 16);
        CombatDemo.Instance?.DebugProvoke();
    }

    [MenuItem(Root + "Heal: hurt 50 then hold H 2.5 s + capture")]
    private static void HealCapture()
    {
        SignQuest.Game.CombatStage.DamagePlayer(50);
        PlayerHeal.DebugHold = true;
        CombatCaptureBurst.Begin(0.2f, 14, 0.1f);
        DG.Tweening.DOVirtual.DelayedCall(2.5f, () => PlayerHeal.DebugHold = false);
    }

    [MenuItem(Root + "Heal: release")]
    private static void HealRelease() => PlayerHeal.DebugHold = false;

    [MenuItem(Root + "Respawn: jump to countdown (30 s) + capture")]
    private static void RespawnCountdown()
    {
        GoblinRespawn.DebugSetRemaining(30.5f);
        CombatCaptureBurst.Begin(0.5f, 8, 0.3f);
    }

    [MenuItem(Root + "Respawn: in 2 s + capture")]
    private static void RespawnNow()
    {
        GoblinRespawn.DebugSetRemaining(2f);
        CombatCaptureBurst.Begin(0.2f, 16, 0.5f);
    }

    [MenuItem(Root + "Monster timeout + capture")]
    private static void TimeoutCapture()
    {
        CombatCaptureBurst.Begin(0.2f, 20, 0.1f);
        CombatDemo.Instance?.DebugTimeOut();
    }
}
