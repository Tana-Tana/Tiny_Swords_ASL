using System;

namespace SignQuest.Game
{
    /// <summary>The popup flows of a play session, handed to interactables.</summary>
    public sealed class GameFlows : IDisposable
    {
        public LessonFlow Lessons;
        public DialogueFlow Dialogue;
        public EncounterFlow Encounter;
        public PracticeFlow Practice;
        public BookFlow Book;
        public ShrineFlow Shrine;
        public AcademyFlow Academy;
        public DungeonGateFlow DungeonGate;
        /// <summary>T0, the camera check (null in scenes without its screen).</summary>
        public CameraCheckFlow CameraCheck;

        /// <summary>F5 / F6 on stage: a made-up right / wrong attempt on whichever popup waits for a sign on top.</summary>
        public bool TryForce(bool correct) =>
            (CameraCheck != null && CameraCheck.TryForce(correct)) ||
            Lessons.TryForce(correct) || Encounter.TryForce(correct) || Dialogue.TryForce(correct) || Practice.TryForce(correct) ||
            (Shrine != null && Shrine.TryForce(correct)) || (DungeonGate != null && DungeonGate.TryForce(correct));

        public void Dispose()
        {
            Lessons?.Dispose();
            Dialogue?.Dispose();
            Encounter?.Dispose();
            Practice?.Dispose();
            Shrine?.Dispose();
            DungeonGate?.Dispose();
        }
    }
}
