using System;
using UnityEngine;
using UnityEngine.InputSystem;

namespace SignQuest.UI
{
    /// <summary>
    /// Opens and closes popups (<see cref="UIScreen"/>), closes the top one on Esc and blocks world input
    /// (<see cref="GameplayInput"/>) while a blocking popup is open. One per scene.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class UIScreenStack : MonoBehaviour
    {
        public static UIScreenStack Instance { get; private set; }

        private readonly ScreenStack<UIScreen> _stack = new ScreenStack<UIScreen>();

        public UIScreen Top => _stack.Top;
        public int Count => _stack.Count;
        /// <summary>True while a popup that blocks world input is open (KeyPrompt hides then).</summary>
        public bool HasBlockingScreen { get; private set; }
        /// <summary>True while a popup that replaces the HUD is open.</summary>
        public bool HidesHud { get; private set; }

        /// <summary>Raised after any popup opens or closes.</summary>
        public event Action Changed;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Debug.LogError($"[UI] Second UIScreenStack on '{name}', disabled. Keep one per scene.", this);
                enabled = false;
                return;
            }
            Instance = this;
        }

        private void OnDestroy()
        {
            if (Instance != this) return;
            Instance = null;
            GameplayInput.SetBlocked(this, false);
        }

        public void Open(UIScreen screen)
        {
            if (screen == null) throw new ArgumentNullException(nameof(screen));
            _stack.Push(screen);
            screen.Closed -= HandleClosedElsewhere;
            screen.Closed += HandleClosedElsewhere;
            screen.OpenInternal();
            OnStackChanged();
        }

        public void Close(UIScreen screen)
        {
            if (screen == null || !_stack.Remove(screen)) return;
            screen.Closed -= HandleClosedElsewhere;
            screen.CloseInternal();
            OnStackChanged();
        }

        public void CloseTop()
        {
            if (Top != null) Close(Top);
        }

        public bool IsOpen(UIScreen screen) => _stack.Contains(screen);

        // A popup disabled from outside (e.g. its GameObject deactivated) still has to leave the stack.
        private void HandleClosedElsewhere(UIScreen screen)
        {
            screen.Closed -= HandleClosedElsewhere;
            if (_stack.Remove(screen)) OnStackChanged();
        }

        private void Update()
        {
            var keyboard = Keyboard.current;
            if (keyboard == null || !keyboard.escapeKey.wasPressedThisFrame) return;
            var top = Top;
            if (top != null && top.CloseOnEscape) top.OnEscape();
        }

        private void OnStackChanged()
        {
            bool blocking = false, hidesHud = false;
            foreach (var screen in _stack.Items)
            {
                blocking |= screen.BlocksGameplayInput;
                hidesHud |= screen.HidesHud;
            }
            HasBlockingScreen = blocking;
            HidesHud = hidesHud;
            GameplayInput.SetBlocked(this, blocking);
            Changed?.Invoke();
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetForPlayMode() => Instance = null;
    }
}
