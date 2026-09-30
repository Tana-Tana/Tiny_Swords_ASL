namespace AslRecognition
{
    public enum AslMessageType
    {
        Hello,
        Result,
        Error
    }

    public sealed class AslServerMessage
    {
        public AslMessageType Type { get; }
        public AslHello Hello { get; }
        public AslPrediction Prediction { get; }
        public string Error { get; }

        private AslServerMessage(AslMessageType type, AslHello hello, AslPrediction prediction, string error)
        {
            Type = type;
            Hello = hello;
            Prediction = prediction;
            Error = error;
        }

        public static AslServerMessage ForHello(AslHello hello) =>
            new AslServerMessage(AslMessageType.Hello, hello, null, null);

        public static AslServerMessage ForResult(AslPrediction prediction) =>
            new AslServerMessage(AslMessageType.Result, null, prediction, null);

        public static AslServerMessage ForError(string error) =>
            new AslServerMessage(AslMessageType.Error, null, null, error);
    }
}
