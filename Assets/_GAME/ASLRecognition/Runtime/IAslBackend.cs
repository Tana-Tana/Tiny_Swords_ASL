using System;

namespace AslRecognition
{
    /// <summary>Recognition backend. The WebSocket/Python one is the only implementation today;
    /// an in-engine (Sentis/ONNX) backend can replace it without touching gameplay or UI.</summary>
    public interface IAslBackend : IDisposable
    {
        bool IsConnected { get; }
        /// <summary>Connected and fewer frames awaiting results than allowed.</summary>
        bool CanSendFrame { get; }
        /// <summary>Age of the oldest frame still awaiting its result; 0 if none.</summary>
        double SecondsAwaitingResult { get; }
        string LastError { get; }
        void SetMode(AslMode mode);
        /// <summary>Ignored unless <see cref="CanSendFrame"/>.</summary>
        void SendFrame(byte[] jpeg);
        /// <summary>Main thread only.</summary>
        bool TryDequeue(out AslServerMessage message);
    }
}
