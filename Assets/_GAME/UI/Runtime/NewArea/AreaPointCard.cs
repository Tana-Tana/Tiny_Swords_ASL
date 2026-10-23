using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace SignQuest.UI
{
    /// <summary>A point of interest on the new-area banner: icon by kind, name, detail; hidden things are dimmed.</summary>
    public sealed class AreaPointCard : MonoBehaviour
    {
        [SerializeField] private Image paper;
        [SerializeField] private Image icon;
        [SerializeField] private TMP_Text title;
        [SerializeField] private TMP_Text detail;
        [Tooltip("Icon per AreaPointKind (Place, Npc, Guard, Chest).")]
        [SerializeField] private Sprite[] kindIcons = new Sprite[4];
        [SerializeField] private Color hiddenTint = new Color(0.84f, 0.76f, 0.64f, 1f);

        public void Render(AreaPoint point)
        {
            paper.color = point.Hidden ? hiddenTint : Color.white;
            int kind = (int)point.Kind;
            var sprite = kind < kindIcons.Length ? kindIcons[kind] : null;
            icon.enabled = sprite != null;
            icon.sprite = sprite;
            title.text = point.Name;
            detail.text = point.Detail;
        }
    }
}
