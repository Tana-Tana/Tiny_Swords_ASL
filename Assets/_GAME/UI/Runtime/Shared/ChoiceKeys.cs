using UnityEngine.InputSystem;

namespace SignQuest.UI
{
    /// <summary>
    /// Keys 1 / 2 / 3 answer a popup's choices. With Ctrl or Alt held they are not an answer: Ctrl+1…9 is the demo's
    /// scene jump, and the popup under it must not act on the same key.
    /// </summary>
    public static class ChoiceKeys
    {
        /// <summary>The choice pressed this frame (0-based), or -1.</summary>
        public static int Pressed(Keyboard keyboard) =>
            keyboard == null
                ? -1
                : Index(keyboard.ctrlKey.isPressed || keyboard.altKey.isPressed, keyboard.digit1Key.wasPressedThisFrame,
                    keyboard.digit2Key.wasPressedThisFrame, keyboard.digit3Key.wasPressedThisFrame);

        public static int Index(bool modifierHeld, bool digit1, bool digit2, bool digit3)
        {
            if (modifierHeld) return -1;
            if (digit1) return 0;
            if (digit2) return 1;
            if (digit3) return 2;
            return -1;
        }
    }
}
