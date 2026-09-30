using System;

namespace AslRecognition
{
    /// <summary>Recognition backend. The WebSocket/Python one is the only implementation today;
    /// an in-engine (Sentis/ONNX) backend can replace it without touching gameplay or UI.</summary>
    public interface IAslBackend : IDisposable
    {
        bool IsConnected { get; }
        bool IsAwaitingResult { get; }
        double SecondsAwaitingResult { get; }
        string LastError { get; }
        void SetMode(AslMode mode);
        /// <summary>Ignored while a previous frame is still awaiting its result.</summary>
        void SendFrame(byte[] jpeg);
        /// <summary>Main thread only.</summary>
        bool TryDequeue(out AslServerMessage message);
    }
}
