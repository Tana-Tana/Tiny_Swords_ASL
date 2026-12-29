using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

namespace SignQuest.UI.TestScenes
{
    /// <summary>
    /// UITest_NewArea: V and G walk into an area and show the "VÙNG MỚI" banner (NewLocation.dc.html values for
    /// Lâu đài Bình Minh). The HUD stays usable underneath.
    /// </summary>
    public sealed class UITestNewAreaController : MonoBehaviour
    {
        [SerializeField] private HudExploreScreen hud;
        [SerializeField] private NewAreaBanner banner;
        [SerializeField] private GameObject help;

        /// <summary>Lâu đài Bình Minh, as in the mockup.</summary>
        public static NewAreaModel CastleSample() => new NewAreaModel
        {
            Name = "Lâu đài Bình Minh",
            Subtitle = "Plateau phía bắc làng · Chương 1",
            Points = new List<AreaPoint>
            {
                new AreaPoint { Kind = AreaPointKind.Place, Name = "Học Viện Phép", Detail = "Dạy chữ A–I" },
                new AreaPoint { Kind = AreaPointKind.Npc, Name = "Pháp sư Lam", Detail = "Giao quest M05, M06" },
                new AreaPoint { Kind = AreaPointKind.Guard, Name = "Lính gác cổng", Detail = "Ký POLICE rồi PLEASE" },
                new AreaPoint
                {
                    Kind = AreaPointKind.Chest, Name = "Rương ẩn ×1", Detail = "Gần stairs phía nam", Hidden = true,
                },
            },
        };

        /// <summary>A smaller area: two points, so the grid is not full.</summary>
        public static NewAreaModel CampSample() => new NewAreaModel
        {
            Name = "Trại quái Tây",
            Subtitle = "Rìa rừng phía tây · Chương 1",
            Points = new List<AreaPoint>
            {
                new AreaPoint { Kind = AreaPointKind.Npc, Name = "Goblin Torch ×3", Detail = "Mang chữ T, HUNGRY" },
                new AreaPoint { Kind = AreaPointKind.Chest, Name = "Rương Chữ", Detail = "Sau lều lớn" },
            },
        };

        private void Start()
        {
            hud.Show(UITestHudExploreController.SampleModel());
            help.SetActive(false);
            banner.Show(CastleSample());
        }

        /// <summary>Screenshots: the castle banner, kept on screen (call with SendMessage).</summary>
        public void PinCastleSample()
        {
            banner.Show(CastleSample());
            banner.Pin();
        }

        private void Update()
        {
            var keyboard = Keyboard.current;
            if (keyboard == null) return;
            if (keyboard.f1Key.wasPressedThisFrame) help.SetActive(!help.activeSelf);
            if (GameplayInput.Blocked) return;
            if (keyboard.vKey.wasPressedThisFrame) banner.Show(CastleSample());
            if (keyboard.gKey.wasPressedThisFrame) banner.Show(CampSample());
        }
    }
}
