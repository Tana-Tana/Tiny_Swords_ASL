using System;
using System.Collections.Generic;
using System.Linq;

namespace SignQuest.Game
{
    /// <summary>
    /// Checks the chapter's content without playing it: signs that cannot be asked, quest steps nothing completes,
    /// interactables raising the same event, quests chained in a loop, and things placed outside every region.
    /// </summary>
    public static class ContentValidator
    {
        /// <summary>Events raised by the flows themselves, not by an interactable.</summary>
        private static readonly string[] FlowEvents = { "book:open", "station:done", CameraCheckFlow.EventId };

        public static List<ContentIssue> Validate(ContentSnapshot s)
        {
            var issues = new List<ContentIssue>();
            var catalog = s.Catalog ?? new SignCatalog(null);
            var spots = s.Spots ?? new List<SpotInfo>();
            var quests = s.Quests ?? new List<QuestData>();
            var map = new RegionMap(s.Areas);

            // 1. Signs that cannot be asked.
            foreach (var spot in spots)
            foreach (var sign in spot.Signs ?? new List<SignRef>())
            {
                if (string.IsNullOrWhiteSpace(sign.Sign) || catalog.Resolve(sign.Sign, sign.Fallback) != null) continue;
                string fallback = string.IsNullOrWhiteSpace(sign.Fallback) ? "không có fallback" : $"fallback {sign.Fallback} cũng không dùng được";
                Add(issues, sign.Optional ? IssueLevel.Warning : IssueLevel.Error, spot.Name,
                    $"ký hiệu {sign.Sign} không dùng được (tắt hoặc model không có), {fallback}");
            }

            // 2. Quest steps nothing completes.
            var raised = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            foreach (var spot in spots)
            foreach (var e in spot.Raises ?? new List<string>())
                if (!string.IsNullOrWhiteSpace(e)) raised.Add(e.Trim());
            foreach (var e in FlowEvents) raised.Add(e);
            foreach (var sign in catalog.Usable()) raised.Add("learn:" + sign.Glyph);
            foreach (var (region, _) in map.Areas) raised.Add("enter:" + region.Id);
            foreach (var quest in quests)
                for (int i = 0; i < quest.Steps.Count; i++)
                {
                    string on = quest.Steps[i].CompleteOn?.Trim();
                    if (string.IsNullOrEmpty(on)) Add(issues, IssueLevel.Error, $"{quest.Id} bước {i + 1}", "chưa có CompleteOn");
                    else if (!raised.Contains(on)) Add(issues, IssueLevel.Error, $"{quest.Id} bước {i + 1}", $"không điểm nào phát event {on}");
                }

            // 3. Two interactables raising the same event.
            foreach (var group in spots.Where(p => !string.IsNullOrWhiteSpace(p.EventId))
                         .GroupBy(p => p.EventId.Trim(), StringComparer.OrdinalIgnoreCase).Where(g => g.Count() > 1))
                Add(issues, IssueLevel.Error, string.Join(", ", group.Select(p => p.Name)), $"cùng EventId {group.Key}");

            // 4. Quest ids: repeated, or a chain that loops.
            foreach (var group in quests.Where(q => !string.IsNullOrEmpty(q.Id))
                         .GroupBy(q => q.Id, StringComparer.OrdinalIgnoreCase).Where(g => g.Count() > 1))
                Add(issues, IssueLevel.Error, group.Key, "Id quest trùng");
            var byId = quests.Where(q => !string.IsNullOrEmpty(q.Id))
                .GroupBy(q => q.Id, StringComparer.OrdinalIgnoreCase).ToDictionary(g => g.Key, g => g.First(), StringComparer.OrdinalIgnoreCase);
            var reported = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            foreach (var start in byId.Values)
            {
                var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
                var q = start;
                while (q != null && seen.Add(q.Id))
                    q = !string.IsNullOrEmpty(q.NextId) && byId.TryGetValue(q.NextId, out var next) ? next : null;
                if (q == null || !reported.Add(q.Id)) continue;
                foreach (var id in seen) reported.Add(id);
                Add(issues, IssueLevel.Error, q.Id, "chuỗi quest nối vòng (Next quay lại quest trước)");
            }

            // 5. Placed outside every region.
            if (map.Areas.Count > 0)
            {
                foreach (var spot in spots.Where(p => map.Locate(p.Position) == null))
                    Add(issues, IssueLevel.Warning, spot.Name, $"nằm ngoài mọi vùng ({spot.Position.x:0.#}, {spot.Position.y:0.#})");
                foreach (var d in s.Destinations ?? new List<UnityEngine.Vector2>())
                    if (map.Locate(d) == null) Add(issues, IssueLevel.Warning, "điểm dịch chuyển", $"({d.x:0.#}, {d.y:0.#}) nằm ngoài mọi vùng");
            }
            return issues;
        }

        private static void Add(List<ContentIssue> issues, IssueLevel level, string where, string message) =>
            issues.Add(new ContentIssue { Level = level, Where = where, Message = message });
    }
}
