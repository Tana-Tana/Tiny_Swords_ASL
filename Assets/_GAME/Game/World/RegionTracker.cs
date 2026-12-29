using System;
using System.Linq;
using SignQuest.UI;
using UnityEngine;

namespace SignQuest.Game
{
    /// <summary>
    /// Follows where Pim is: the region's name on the HUD, its banner and <c>enter:{id}</c> event the first time, a
    /// toast when Pim is under its recommended level, and the "Chương 2" banner outside the chapter. Never blocks.
    /// </summary>
    public sealed class RegionTracker : MonoBehaviour
    {
        private GameContext _ctx;
        private Transform _player;
        private NewAreaBanner _banner;
        private Action<string> _setAreaName;
        private RegionMap _map;
        private RegionData _current;
        private bool _outside;
        private float _outsideShownAt = float.NegativeInfinity;
        private readonly RegionWarnings _warnings = new RegionWarnings();

        public RegionData Current => _current;

        /// <summary>Pim moved into another region (null = outside every region).</summary>
        public event Action<RegionData> Changed;

        public void Init(GameContext ctx, Transform player, NewAreaBanner banner, Action<string> setAreaName)
        {
            _ctx = ctx;
            _player = player;
            _banner = banner;
            _setAreaName = setAreaName;
            var areas = FindObjectsByType<AreaTrigger>(FindObjectsSortMode.None)
                .Where(a => a.Region != null)
                .Select(a => (a.Region.ToData(), a.WorldRect))
                .ToList();
            // One data object per definition, so "same region" compares by reference.
            var byId = areas.GroupBy(a => a.Item1.Id).ToDictionary(g => g.Key ?? "", g => g.First().Item1);
            _map = new RegionMap(areas.Select(a => (byId[a.Item1.Id ?? ""], a.WorldRect)));
            _current = null;
            _outside = false;
        }

        private void Update()
        {
            if (_map == null || _player == null || _map.Areas.Count == 0) return;
            var region = _map.Locate(_player.position);
            if (region == null)
            {
                if (_outside) return;
                _outside = true;
                _current = null;
                Changed?.Invoke(null);
                _setAreaName?.Invoke(RegionRules.OutsideName);
                if (RegionRules.ShowOutsideBanner(Time.unscaledTime, _outsideShownAt))
                {
                    _outsideShownAt = Time.unscaledTime;
                    ShowBanner(RegionRules.OutsideBanner());
                }
                return;
            }
            _outside = false;
            if (region == _current) return;
            _current = region;
            Changed?.Invoke(region);
            _setAreaName?.Invoke(region.Name);
            if (_ctx.Progress.Flags.Add("visited:" + region.Id))
            {
                ShowBanner(RegionRules.Banner(region));
                _ctx.Events.Raise("enter:" + region.Id);
            }
            string warning = RegionRules.LevelWarning(region, _ctx.Progress.Level);
            if (warning != null && _warnings.ShouldWarn(region.Id)) Toast.Show(warning);
        }

        private void ShowBanner(NewAreaModel model)
        {
            if (_banner != null && !GameplayInput.Blocked) _banner.Show(model);
        }
    }
}
