using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace SignQuest.Game
{
    /// <summary>Đền Ghi Nhớ: wake it with its letter, then save. Pim wakes up here next time the game starts.</summary>
    public sealed class ShrineSpot : Interactable
    {
        [Tooltip("Chữ kích hoạt Đền (kịch bản: C)")]
        [SerializeField] private string activationSign = "C";
        [Tooltip("Chỗ Pim xuất hiện khi vào game (trống = cạnh Đền)")]
        [SerializeField] private Transform respawnPoint;
        [Tooltip("Tầng địa hình của điểm hồi sinh")]
        [SerializeField] private int respawnLevel;
        [SerializeField] private string location = "Làng Khởi Đầu";

        protected override string Source => "shrine";

        public override IEnumerable<SignRef> SignRefs()
        {
            yield return new SignRef(activationSign, null, optional: true);
            yield return new SignRef("YES");
        }

        public string ActivationSign => activationSign;
        public Vector3 RespawnPosition => respawnPoint != null ? respawnPoint.position : transform.position + Vector3.left;
        public int RespawnLevel => respawnLevel;

        public void SetupShrine(string sign, Transform respawn, int level, string place)
        {
            activationSign = sign;
            respawnPoint = respawn;
            respawnLevel = level;
            location = place;
        }

        protected override void Run(GameContext ctx, GameFlows flows)
        {
            int opened = 0, total = 0;
            foreach (var chest in FindObjectsByType<ChestSpot>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                total++;
                if (chest.IsOpened(ctx)) opened++;
            }
            flows.Shrine.Run(new ShrineRequest
            {
                Name = DisplayName, Location = location, ActivationSign = activationSign, EventId = EventId,
                ChestsOpened = opened, ChestsTotal = total,
            }, _ => ctx.RefreshHud());
        }
    }
}
