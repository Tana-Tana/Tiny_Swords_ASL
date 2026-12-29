using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace SignQuest.UI
{
    public enum AttemptResult
    {
        /// <summary>Slot not reached yet.</summary>
        Empty,
        /// <summary>The slot the next attempt fills.</summary>
        Next,
        Ok,
        Wrong,
        Uncertain,
    }

    /// <summary>
    /// Row of round attempt marks (UI_LAYOUT_SPEC §2): the 3 "sign it right 3 times" dots of a lesson, or the last
    /// 10 attempts in practice. Cells already in the prefab are reused; more are cloned from the first.
    /// </summary>
    public sealed class AttemptDots : MonoBehaviour
    {
        [SerializeField] private List<Image> cells = new List<Image>();
        // The temporary body font has no ✓ / ✕: √ and × stand in until Be Vietnam Pro is added.
        [SerializeField] private string okMark = "√";
        [SerializeField] private string wrongMark = "×";
        [SerializeField] private string uncertainMark = "?";
        [Tooltip("Filled dot (sliced rounded rect) and the ring drawn for open slots.")]
        [SerializeField] private Sprite discSprite;
        [SerializeField] private Sprite ringSprite;

        public void Render(IReadOnlyList<AttemptResult> results)
        {
            while (cells.Count < results.Count)
                cells.Add(Instantiate(cells[0], cells[0].transform.parent));
            for (int i = 0; i < cells.Count; i++)
            {
                bool used = i < results.Count;
                cells[i].gameObject.SetActive(used);
                if (used) RenderCell(cells[i], results[i]);
            }
        }

        private void RenderCell(Image cell, AttemptResult result)
        {
            var mark = cell.GetComponentInChildren<TMP_Text>(true);
            var markColor = mark.GetComponent<ThemeColor>();
            var fill = cell.GetComponent<ThemeColor>();
            bool filled = result == AttemptResult.Ok || result == AttemptResult.Wrong || result == AttemptResult.Uncertain;
            cell.sprite = filled ? discSprite : ringSprite;
            cell.type = filled ? Image.Type.Sliced : Image.Type.Simple;
            fill.Token = filled ? FillColor(result) : result == AttemptResult.Next ? ThemeToken.Gold : ThemeToken.ParchmentDark;
            mark.text = MarkText(result);
            markColor.Token = ThemeToken.White;
        }

        public static ThemeToken FillColor(AttemptResult result) =>
            result == AttemptResult.Ok ? ThemeToken.Good : result == AttemptResult.Wrong ? ThemeToken.HpRed : ThemeToken.Unsure;

        private string MarkText(AttemptResult result)
        {
            switch (result)
            {
                case AttemptResult.Ok: return okMark;
                case AttemptResult.Wrong: return wrongMark;
                case AttemptResult.Uncertain: return uncertainMark;
                default: return "";
            }
        }
    }
}
