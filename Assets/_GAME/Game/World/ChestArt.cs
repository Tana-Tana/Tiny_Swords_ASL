namespace SignQuest.Game
{
    /// <summary>
    /// The chest sheet Assets/_GAME/Texture/Chest/RPG Chests.png: 9 chest styles side by side, 4 rows from the top =
    /// the lid opening (row 0 closed, row 3 open). Sliced row by row from the top: sprite "RPG Chests_{Index}".
    /// </summary>
    public static class ChestArt
    {
        public const int Styles = 9;
        public const int Frames = 4;

        public static int Index(int style, int frame) => frame * Styles + style;

        /// <summary>Training/fixed chests wooden, letter chests silver, review chests gold.</summary>
        public static int DefaultStyle(ChestLock lockMode) =>
            lockMode == ChestLock.Letter ? 1 : lockMode == ChestLock.Review ? 2 : 0;

        public static int Frame(bool opened) => opened ? Frames - 1 : 0;
    }
}
