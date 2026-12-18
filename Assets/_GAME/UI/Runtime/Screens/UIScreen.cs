using System;
using UnityEngine;
using SignQuest.Audio;
using UnityEngine.UI;

namespace SignQuest.UI
{
    /// <summary>
    /// A popup or full-screen panel. Popups open through <see cref="UIScreenStack"/> (Esc closes the top one and
    /// world input is blocked while one is open); screens with <see cref="usesStack"/> off, like the HUD or the
    /// new-area banner, are only shown and hidden. Subclass <see cref="UIScreen{TModel}"/> to get Show(model).
    /// </summary>
    public abstract class UIScreen : MonoBehaviour
    {
        [SerializeField] private bool usesStack = true;
        [SerializeField] private bool blocksGameplayInput = true;
        [SerializeField] private bool closeOnEscape = true;
        [Tooltip("Full-screen popups with their own HP and camera (encounter, practice): the HUD hides while open.")]
        [SerializeField] private bool hidesHud;
        [Tooltip("Optional; found in the parents or the scene when empty.")]
        [SerializeField] private UIScreenStack stack;

        public bool UsesStack => usesStack;
        public bool BlocksGameplayInput => usesStack && blocksGameplayInput;
        public bool CloseOnEscape => closeOnEscape;
        public bool HidesHud => usesStack && hidesHud;
        public bool IsOpen { get; private set; }

        public event Action<UIScreen> Opened;
        public event Action<UIScreen> Closed;

        /// <summary>Closes the screen (removes it from the stack for popups).</summary>
        public void Hide()
        {
            if (!IsOpen) return;
            if (usesStack && Stack != null) Stack.Close(this);
            else CloseInternal();
        }

        /// <summary>Esc pressed while this is the top popup. Override to intercept (e.g. ask before leaving a fight).</summary>
        public virtual void OnEscape() => Hide();

        protected void OpenScreen()
        {
            if (usesStack)
            {
                if (Stack == null)
                {
                    Debug.LogError($"[UI] {name}: no UIScreenStack in the scene", this);
                    return;
                }
                Stack.Open(this);
            }
            else
            {
                OpenInternal();
            }
        }

        protected virtual void OnOpened() { }
        protected virtual void OnClosed() { }

        /// <summary>Popups play ui.open / ui.close; the HUD and other always-there screens opt out.</summary>
        protected virtual bool PlaysOpenSound => UsesStack;

        private bool _clickHooked;

        // Every button already in the screen clicks (hooked once, at the first open; no prefab changes).
        private void HookClicks()
        {
            if (_clickHooked) return;
            _clickHooked = true;
            foreach (var button in GetComponentsInChildren<Button>(true)) button.onClick.AddListener(PlayClick);
        }

        private static void PlayClick() => Sound.Play(SoundKeys.UiClick);

        // Deactivated from outside (not through Hide): still counts as closed, so the stack lets go of it.
        // Subclasses use OnClosed instead of declaring their own OnDisable.
        private void OnDisable()
        {
            if (!IsOpen) return;
            IsOpen = false;
            OnClosed();
            if (PlaysOpenSound) Sound.Play(SoundKeys.UiClose);
            Closed?.Invoke(this);
        }

        private UIScreenStack Stack
        {
            get
            {
                if (stack == null) stack = GetComponentInParent<UIScreenStack>(true);
                if (stack == null) stack = UIScreenStack.Instance;
                return stack;
            }
        }

        internal void OpenInternal()
        {
            gameObject.SetActive(true);
            transform.SetAsLastSibling();
            if (IsOpen) return;
            IsOpen = true;
            HookClicks();
            OnOpened();
            // After OnOpened: a screen's own sound (Đền, cảnh báo hầm) plays first and the generic one yields to it.
            if (PlaysOpenSound) Sound.Play(SoundKeys.UiOpen);
            Opened?.Invoke(this);
        }

        internal void CloseInternal()
        {
            if (!IsOpen) return;
            IsOpen = false;
            OnClosed();
            if (PlaysOpenSound) Sound.Play(SoundKeys.UiClose);
            gameObject.SetActive(false);
            Closed?.Invoke(this);
        }
    }

    /// <summary>A screen that renders a pure C# view-model. It only displays; logic lives in presenters/services.</summary>
    public abstract class UIScreen<TModel> : UIScreen
    {
        public TModel Model { get; private set; }

        public void Show(TModel model)
        {
            Model = model;
            Render(model);
            OpenScreen();
        }

        /// <summary>Re-renders after the presenter changed the model (main thread only).</summary>
        public void Refresh()
        {
            if (Model != null) Render(Model);
        }

        protected abstract void Render(TModel model);
    }
}
