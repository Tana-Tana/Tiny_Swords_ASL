using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace SignQuest.UI
{
    /// <summary>
    /// "Sign to perform" card (UI_LAYOUT_SPEC §2): kind badge, why it was picked, big glyph, optional picture and
    /// the meaning. Letters use the large glyph size, words the smaller one.
    /// </summary>
    public sealed class SignCardView : MonoBehaviour
    {
        [SerializeField] private TMP_Text kindBadge;
        [SerializeField] private TMP_Text reason;
        [SerializeField] private TMP_Text glyph;
        [SerializeField] private Image picture;
        [SerializeField] private TMP_Text meaning;
        [Tooltip("Glyph font size in canvas units (mockup 84 px for letters, 48 px for words).")]
        [SerializeField] private float letterGlyphSize = 126f;
        [SerializeField] private float wordGlyphSize = 72f;

        public static string KindLabel(SignKind kind) => kind == SignKind.Letter ? "CHỮ CÁI" : "TỪ";

        public void Render(SignCardInfo sign)
        {
            kindBadge.text = KindLabel(sign.Kind);
            reason.gameObject.SetActive(!string.IsNullOrEmpty(sign.Reason));
            reason.text = sign.Reason;
            glyph.text = sign.Glyph;
            glyph.fontSize = sign.Kind == SignKind.Letter ? letterGlyphSize : wordGlyphSize;
            picture.gameObject.SetActive(sign.Picture != null);
            picture.sprite = sign.Picture;
            meaning.text = sign.Meaning;
        }
    }
}
