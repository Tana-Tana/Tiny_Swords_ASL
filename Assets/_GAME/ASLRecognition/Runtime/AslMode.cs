namespace AslRecognition
{
    public enum AslMode
    {
        Alphabet,
        Words
    }

    public static class AslModeExtensions
    {
        public static string ToWire(this AslMode mode) => mode == AslMode.Alphabet ? "alphabet" : "words";

        public static bool TryParseWire(string value, out AslMode mode)
        {
            switch (value)
            {
                case "alphabet": mode = AslMode.Alphabet; return true;
                case "words": mode = AslMode.Words; return true;
                default: mode = default; return false;
            }
        }
    }
}
