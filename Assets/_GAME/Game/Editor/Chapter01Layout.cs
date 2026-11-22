using UnityEngine;

namespace SignQuest.Game.Editor
{
    /// <summary>
    /// Where Chapter 0–1 content goes on Map.unity (world units; levels are the map's height levels). Surveyed on the
    /// map (standable grass, no cliff, no collision, clear of buildings) and approved by Tân on 2026-11-16. The
    /// builder only uses these for objects it creates: positions tuned by hand in the content scene stay.
    /// </summary>
    public static class Chapter01Layout
    {
        // ---- regions (boxes, xMin/yMin → xMax/yMax) ----
        public static readonly Rect Village = Rect.MinMaxRect(9f, -17f, 30f, 6f);
        public static readonly Rect Outskirts = Rect.MinMaxRect(-14f, -18f, 9f, 6f);
        public static readonly Rect Castle = Rect.MinMaxRect(-2f, 6f, 32f, 26f);
        public static readonly Rect Island = Rect.MinMaxRect(34f, -20f, 50f, -10f);
        public static readonly Rect Dungeon = Rect.MinMaxRect(40f, -52f, 66f, -28f);

        // ---- Làng Khởi Đầu (M01–M03 spots kept from the demo) ----
        public static readonly Vector3 Nanny = new Vector3(22.8f, -7.4f, 0f);
        public static readonly Vector3 Villager1 = new Vector3(21.0f, -10.2f, 0f);
        public static readonly Vector3 Villager2 = new Vector3(23.6f, -9.2f, 0f);
        public static readonly Vector3 TrainingChest = new Vector3(17.6f, -9.9f, 0f);
        public static readonly Vector3 Station = new Vector3(23.5f, 2.6f, 0f);
        public static readonly Vector3 StationSign = new Vector3(23.5f, 4.95f, 0f);
        public static readonly Vector3 Shrine = new Vector3(25.5f, -4.5f, 0f);
        public static readonly Vector3 ShrineRespawn = new Vector3(24.5f, -4.5f, 0f);
        public const int ShrineRespawnLevel = 0;
        public static readonly Vector3 ShrineSign = new Vector3(25.5f, -3.0f, 0f);
        public static readonly Vector3 LetterChest = new Vector3(13.5f, -4.5f, 0f);
        public static readonly Vector3[] ReviewChests =
        {
            new Vector3(12.5f, -11.5f, 0f), new Vector3(14.5f, -11.5f, 0f), new Vector3(16.5f, -11.5f, 0f),
        };
        public static readonly Vector3 DungeonDoor = new Vector3(10.5f, -14.5f, 0f);
        public static readonly Vector3 DungeonDoorSign = new Vector3(10.5f, -13.0f, 0f);
        /// <summary>Where the way back from the dungeon puts Pim, next to the door.</summary>
        public static readonly Vector3 BackFromDungeon = new Vector3(8.5f, -13.5f, 0f);
        public const int BackFromDungeonLevel = 0;

        // ---- Lâu Đài Bình Minh ----
        public static readonly Vector3 Guard = new Vector3(18.5f, 4.5f, 0f);
        public static readonly Vector3 Herald = new Vector3(9.5f, 12.5f, 0f);
        public static readonly Vector3 Mage = new Vector3(14.5f, 8.5f, 0f);
        public static readonly Vector3 Academy = new Vector3(17.5f, 8.5f, 0f);
        public static readonly Vector3 AcademySign = new Vector3(17.5f, 12.0f, 0f);

        // ---- Bìa Làng ----
        public static readonly Vector3 NannyBesieged = new Vector3(5.5f, -5.5f, 0f);
        /// <summary>Where the demo's goblin stood; the v2 upgrade only moves it if it is still here.</summary>
        public static readonly Vector3 OldGoblin = new Vector3(13.0f, -3.8f, 0f);
        public static readonly Vector3 Goblin1 = new Vector3(3.5f, -7.5f, 0f);
        public static readonly Vector3 Goblin2 = new Vector3(1.5f, -10.5f, 0f);
        public static readonly Vector3 WanderingGoblin = new Vector3(1.5f, -14.5f, 0f);

        // ---- Đảo Nhỏ ----
        public static readonly Vector3 HiddenChest = new Vector3(40.5f, -13.5f, 0f);

        // ---- Hầm D1 ----
        public static readonly Vector3 DungeonArrival = new Vector3(51.5f, -38.5f, 0f);
        public const int DungeonArrivalLevel = 2;
        public static readonly Vector3 WayBack = new Vector3(48.5f, -37.5f, 0f);
        public static readonly Vector3 RuneDoor = new Vector3(54.5f, -39.5f, 0f);
        public static readonly Vector3 PairRoom = new Vector3(58.5f, -41.5f, 0f);
        public static readonly Vector3 EarthSeal = new Vector3(59.5f, -46.5f, 0f);
        public static readonly Vector3 RootBug = new Vector3(52.5f, -43.5f, 0f);
    }
}
