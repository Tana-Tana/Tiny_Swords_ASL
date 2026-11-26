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
        public static readonly Rect Village = Rect.MinMaxRect(9f, -28f, 30f, 6f);
        /// <summary>Tiền sảnh Hầm Rễ Cây: the south-west corner below the outskirts, where the dungeon tower stands.</summary>
        public static readonly Rect Antechamber = Rect.MinMaxRect(2f, -28f, 9f, -19f);
        public static readonly Rect Outskirts = Rect.MinMaxRect(-14f, -18f, 9f, 6f);
        public static readonly Rect Castle = Rect.MinMaxRect(-2f, 6f, 32f, 26f);
        public static readonly Rect Island = Rect.MinMaxRect(34f, -20f, 50f, -10f);
        public static readonly Rect Dungeon = Rect.MinMaxRect(40f, -52f, 66f, -28f);

        // ---- Pim's start (Map.unity's Player) ----

        /// <summary>The widest open patch near Bà Vú (a 5×5 square of level-0 grass, measured on the map 2026-11-26).</summary>
        public static readonly Vector3 Spawn = new Vector3(18.5f, -8.5f, 0f);
        public const int SpawnLevel = 0;
        /// <summary>Cells around the spawn kept free of spots, so the first screen is not crowded.</summary>
        public const int SpawnClearRadius = 2;

        // ---- Làng Khởi Đầu (M01–M03 spots kept from the demo) ----
        public static readonly Vector3 Nanny = new Vector3(22.5f, -7.5f, 0f);
        public static readonly Vector3 Villager1 = new Vector3(24.5f, -4.5f, 0f);
        public static readonly Vector3 Villager2 = new Vector3(22.5f, -20.5f, 0f);
        public static readonly Vector3 TrainingChest = new Vector3(11.5f, -7.5f, 0f);
        public static readonly Vector3 Station = new Vector3(23.5f, 2.6f, 0f);
        public static readonly Vector3 StationSign = new Vector3(23.5f, 4.95f, 0f);
        public static readonly Vector3 Shrine = new Vector3(28.5f, 2.5f, 0f);
        public static readonly Vector3 ShrineRespawn = new Vector3(28.5f, 1.0f, 0f);
        public const int ShrineRespawnLevel = 0;
        public static readonly Vector3 ShrineSign = new Vector3(28.5f, 8.1f, 0f);
        public static readonly Vector3 LetterChest = new Vector3(9.5f, -3.5f, 0f);
        /// <summary>Spread over the village (south, north-east, west), not in a row: finding them is part of the daily loop.</summary>
        public static readonly Vector3[] ReviewChests =
        {
            new Vector3(15.5f, -20.5f, 0f), new Vector3(25.5f, 4.5f, 0f), new Vector3(5.5f, -5.5f, 0f),
        };
        public static readonly Vector3 DungeonDoor = new Vector3(8.5f, -24.5f, 0f);
        public static readonly Vector3 DungeonDoorSign = new Vector3(8.5f, -19.9f, 0f);
        // Chương 0 v3 (kịch bản game chi tiết, M01–M05). Placed on the map by Tools/SignQuest/Map/Place Chapter Content
        // On Map (SpotPlanner, 2026-11-26): standable grass with room around, chests apart, all reachable from the spawn.
        public static readonly Vector3 AlphabetBoard = new Vector3(21.5f, -4.5f, 0f);
        public static readonly Vector3 AlphabetBoardSign = new Vector3(21.5f, -3.1f, 0f);
        public static readonly Vector3 Villager3 = new Vector3(10.5f, -13.5f, 0f);
        public static readonly Vector3 OldMan = new Vector3(13.5f, -3.5f, 0f);
        public static readonly Vector3 Chief = new Vector3(20.5f, 2.5f, 0f);
        /// <summary>The goblin that stole Bà Vú's cake: the demo goblin's old spot, west of the village (surveyed).</summary>
        public static readonly Vector3 StrayGoblin = new Vector3(11.5f, 0.5f, 0f);
        /// <summary>Tiền sảnh Hầm Rễ Cây: the rune door (I) next to the dungeon door; the dungeon itself opens at M10.</summary>
        public static readonly Vector3 AntechamberDoor = new Vector3(11.5f, -25.5f, 0f);

        /// <summary>Where the way back from the dungeon puts Pim, next to the door.</summary>
        public static readonly Vector3 BackFromDungeon = new Vector3(8.5f, -26.0f, 0f);
        public const int BackFromDungeonLevel = 0;

        // ---- Lâu Đài Bình Minh ----
        public static readonly Vector3 Guard = new Vector3(18.5f, 4.5f, 0f);
        public static readonly Vector3 Herald = new Vector3(9.5f, 12.5f, 0f);
        public static readonly Vector3 Mage = new Vector3(14.5f, 8.5f, 0f);
        public static readonly Vector3 Academy = new Vector3(17.5f, 8.5f, 0f);
        public static readonly Vector3 AcademySign = new Vector3(17.5f, 12.0f, 0f);

        // ---- Bìa Làng ----
        public static readonly Vector3 NannyBesieged = new Vector3(3.5f, -7.5f, 0f);
        /// <summary>Where the demo's goblin stood; the v2 upgrade only moves it if it is still here.</summary>
        public static readonly Vector3 OldGoblin = new Vector3(13.0f, -3.8f, 0f);
        public static readonly Vector3 Goblin1 = new Vector3(0.5f, -7.5f, 0f);
        public static readonly Vector3 Goblin2 = new Vector3(4.5f, -11.5f, 0f);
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
