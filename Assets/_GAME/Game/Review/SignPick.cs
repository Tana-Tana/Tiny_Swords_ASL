namespace SignQuest.Game
{
    /// <summary>A sign chosen for the player and the reason shown on its card ("ĐẾN HẠN", "CHỮ MỚI").</summary>
    public readonly struct SignPick
    {
        public readonly string Glyph;
        public readonly string Reason;
        /// <summary>Not in the book yet: the game teaches it first.</summary>
        public readonly bool IsNew;

        public SignPick(string glyph, string reason, bool isNew = false)
        {
            Glyph = glyph;
            Reason = reason;
            IsNew = isNew;
        }

        public override string ToString() => $"{Glyph} ({Reason}{(IsNew ? ", new" : "")})";
    }

    public enum ChestMode
    {
        /// <summary>Rương Chữ: a letter the player already signs well.</summary>
        Letter,
        /// <summary>Rương Ôn: the weakest sign.</summary>
        Review,
    }

    public enum PickContext
    {
        Encounter,
        Chest,
        Station,
    }

    /// <summary>
    /// Forces picks (demo stage only): return false to let the rules decide. <c>spotId</c> is the event id of the object
    /// asking (a goblin, a chest), or null.
    /// </summary>
    public interface ISignQueueOverride
    {
        bool TryNext(PickContext context, string spotId, out string glyph);
    }
}
