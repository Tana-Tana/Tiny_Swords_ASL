using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace SignQuest.UI.TestScenes
{
    public sealed class DemoPopupModel
    {
        public string Title;
        public string Body;
    }

    /// <summary>Minimal popup to exercise <see cref="UIScreenStack"/> (Esc, stacking, input lock) in UITest_Foundation.</summary>
    public sealed class DemoPopupScreen : UIScreen<DemoPopupModel>
    {
        [SerializeField] private TMP_Text title;
        [SerializeField] private TMP_Text body;
        [SerializeField] private Button closeButton;

        private void Awake() => closeButton.onClick.AddListener(Hide);

        protected override void Render(DemoPopupModel model)
        {
            title.text = model.Title;
            body.text = model.Body;
        }
    }
}
