using System;
using SignQuest.UI;
using UnityEngine;

namespace SignQuest.Game
{
    /// <summary>How well a sign blow landed: the score bands of <see cref="SignScoreTiers"/>.</summary>
    public enum StrikeTier
    {
        /// <summary>Under 60: the blow fizzles.</summary>
        Miss,
        Normal,
        Strong,
        Perfect,
    }

    /// <summary>One sign blow, as the fight presenter shows it.</summary>
    public sealed class StrikeInfo
    {
        public StrikeTier Tier;
        public int Score;
        public int Damage;
        public int HpBefore;
        public int HpAfter;
        public int HpMax;
        public string Glyph;
        /// <summary>The time scale to come back to once the blow is shown (the popup's slow motion).</summary>
        public float ResumeTimeScale = 1f;
        public bool Killing => HpAfter <= 0 && Tier != StrikeTier.Miss;

        public static StrikeTier TierOf(int score) => (StrikeTier)SignScoreTiers.Index(score);
    }

    /// <summary>
    /// The world side of a sign fight (camera, characters, effects), implemented outside this assembly
    /// (Assembly-CSharp's SignStrikeDirector). Callbacks are called once when their show ends; a fight cut short
    /// (<see cref="Disengage"/> during a show) drops the pending one, the flow has moved on by then.
    /// </summary>
    public interface ISignStrikePresenter
    {
        /// <summary>Pim starts a fight with <paramref name="monster"/>: intro, then <paramref name="ready"/>.</summary>
        void Engage(Transform monster, string name, int hp, int hpMax, Action ready);

        /// <summary>A hit: the popup steps aside, the blow plays in the world, then <paramref name="done"/>.</summary>
        void Strike(StrikeInfo info, UIScreen popup, Action done);

        /// <summary>A wrong sign: a short reaction on top of the popup.</summary>
        void Fizzle(UIScreen popup);

        /// <summary>The monster's timer ran out while the popup is open.</summary>
        /// <summary>
        /// The monster's timer ran out: the popup steps aside and the monster's blow on Pim plays in the world
        /// (wind-up, hit, Pim's HP draining from <paramref name="hpBefore"/> to <paramref name="hpAfter"/>), then
        /// <paramref name="done"/>; the fight then ends and Pim presses E again to go on.
        /// </summary>
        void MonsterStrike(int damage, int hpBefore, int hpAfter, int hpMax, UIScreen popup, Action done);

        /// <summary>The fight is over (won, left, or another flow took over): camera and HUD go back.</summary>
        void Disengage(bool won);
    }

    /// <summary>World shows outside a fight (chest opening, level-up): Pim, Epic Toon FX bursts and the camera.</summary>
    public interface IWorldStage
    {
        /// <summary>Pim's transform; null when there is no Pim in the scene.</summary>
        Transform Pim { get; }
        /// <summary>Plays the Epic Toon FX effect <paramref name="key"/> (CombatFxLibrary) at <paramref name="at"/>.</summary>
        void Spawn(string key, Vector3 at, float scale = 1f);
        /// <summary>Slides and zooms the camera onto <paramref name="target"/> (a fraction of its normal size).</summary>
        void Focus(Vector3 target, float sizeFraction, float seconds);
        /// <summary>Gives the camera back to its follow target.</summary>
        void Release(float seconds);
    }

    /// <summary>Who shows sign fights in the world and what Pim's HP is: the meeting point of the game and the world scripts.</summary>
    public static class CombatStage
    {
        /// <summary>The fight presenter of the loaded scene; null = the popup works alone (toasts).</summary>
        public static ISignStrikePresenter Presenter;

        /// <summary>World shows outside a fight; null = rewards fly without the chest scene's camera and bursts.</summary>
        public static IWorldStage World;

        /// <summary>The session's services (set by Game or the combat demo).</summary>
        public static GameContext Context;

        /// <summary>The monster Pim is fighting with signs right now (null outside a fight).</summary>
        public static Transform Engaged { get; private set; }

        public static event Action<Transform> EngagedChanged;

        /// <summary>Lowest HP a hit leaves Pim with: monsters never knock Pim out (as the popup's timer rule).</summary>
        public const int MinPlayerHp = 10;

        public static void SetEngaged(Transform monster)
        {
            if (Engaged == monster) return;
            Engaged = monster;
            EngagedChanged?.Invoke(monster);
        }

        /// <summary>A monster hits Pim in the world; returns the HP lost.</summary>
        public static int DamagePlayer(int damage)
        {
            var ctx = Context;
            if (ctx == null || damage <= 0) return 0;
            int before = ctx.Progress.Hp;
            ctx.Progress.Hp = Mathf.Max(MinPlayerHp, before - damage);
            ctx.RefreshHud();
            return before - ctx.Progress.Hp;
        }

        /// <summary>Pim heals (hold H); returns the HP gained (0 when already full or outside a session).</summary>
        public static int HealPlayer(int amount)
        {
            var ctx = Context;
            if (ctx == null || amount <= 0) return 0;
            int before = ctx.Progress.Hp;
            ctx.Progress.Hp = Mathf.Min(ctx.Progress.HpMax, before + amount);
            if (ctx.Progress.Hp != before) ctx.RefreshHud();
            return ctx.Progress.Hp - before;
        }

        public static bool PlayerHpFull => Context == null || Context.Progress.Hp >= Context.Progress.HpMax;

        // Domain reload is off in this project (Enter Play Mode Options): statics survive between Play sessions.
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        internal static void ResetForPlayMode()
        {
            Presenter = null;
            World = null;
            Context = null;
            Engaged = null;
            EngagedChanged = null;
        }
    }
}
