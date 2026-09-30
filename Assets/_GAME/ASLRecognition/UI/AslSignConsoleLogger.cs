using UnityEngine;

namespace AslRecognition
{
    /// <summary>Logs every stable sign to the Console, e.g. "[ASL] Alphabet: A (0.97)".</summary>
    public sealed class AslSignConsoleLogger : MonoBehaviour
    {
        [SerializeField] private AslRecognizer recognizer;

        private void OnEnable()
        {
            if (recognizer != null) recognizer.OnSignRecognized += Log;
        }

        private void OnDisable()
        {
            if (recognizer != null) recognizer.OnSignRecognized -= Log;
        }

        private static void Log(AslSign sign) => Debug.Log("[ASL] " + sign);
    }
}
