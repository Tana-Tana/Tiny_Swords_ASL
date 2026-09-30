using System;
using System.Collections.Concurrent;
using System.Diagnostics;
using System.IO;
using System.Net.WebSockets;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using Debug = UnityEngine.Debug;

namespace AslRecognition
{
    public sealed class WebSocketAslBackend : IAslBackend
    {
        private readonly ConcurrentQueue<AslServerMessage> _inbox = new ConcurrentQueue<AslServerMessage>();
        private readonly SemaphoreSlim _sendLock = new SemaphoreSlim(1, 1);
        private readonly Stopwatch _sinceSend = new Stopwatch();
        private ClientWebSocket _socket;
        private CancellationTokenSource _cts;
        private volatile bool _awaiting;
        private volatile string _lastError;
        private volatile bool _receiveLoopEnded;

        public bool IsConnected => _socket != null && !_receiveLoopEnded && _socket.State == WebSocketState.Open;
        public bool IsAwaitingResult => _awaiting;
        public double SecondsAwaitingResult => _awaiting ? _sinceSend.Elapsed.TotalSeconds : 0d;
        public string LastError => _lastError;

        /// <summary>Returns false (never throws) if the server is not accepting connections yet.</summary>
        public async Task<bool> TryConnectAsync(Uri uri, CancellationToken ct)
        {
            var socket = new ClientWebSocket();
            try
            {
                await socket.ConnectAsync(uri, ct).ConfigureAwait(false);
            }
            catch (Exception e) when (e is WebSocketException || e is OperationCanceledException || e is IOException)
            {
                _lastError = DescribeWithInner(e);
                socket.Dispose();
                return false;
            }

            _socket = socket;
            _cts = new CancellationTokenSource();
            _ = ReceiveLoopAsync(_cts.Token);
            return true;
        }

        // WebSocketException usually hides the real cause (refused, handshake status...) in InnerException.
        private static string DescribeWithInner(Exception e)
        {
            var text = $"{e.GetType().Name}: {e.Message}";
            for (var inner = e.InnerException; inner != null; inner = inner.InnerException)
                text += $" -> {inner.GetType().Name}: {inner.Message}";
            return text;
        }

        public void SetMode(AslMode mode)
        {
            if (!IsConnected) return;
            var bytes = Encoding.UTF8.GetBytes(AslProtocol.SetModeCommand(mode));
            _ = SendAsync(new ArraySegment<byte>(bytes), WebSocketMessageType.Text);
        }

        public void SendFrame(byte[] jpeg)
        {
            if (!IsConnected || _awaiting || jpeg == null) return;
            _awaiting = true;
            _sinceSend.Restart();
            _ = SendAsync(new ArraySegment<byte>(jpeg), WebSocketMessageType.Binary);
        }

        public bool TryDequeue(out AslServerMessage message) => _inbox.TryDequeue(out message);

        private async Task SendAsync(ArraySegment<byte> data, WebSocketMessageType type)
        {
            // Capture socket and cts in case Dispose() runs before this continuation executes.
            var socket = _socket;
            var cts = _cts;
            if (socket == null || cts == null)
            {
                _awaiting = false;
                return;
            }

            // ClientWebSocket forbids concurrent SendAsync calls.
            await _sendLock.WaitAsync().ConfigureAwait(false);
            try
            {
                await socket.SendAsync(data, type, true, cts.Token).ConfigureAwait(false);
            }
            catch (Exception e) when (e is WebSocketException || e is OperationCanceledException ||
                                      e is ObjectDisposedException || e is IOException)
            {
                _lastError = "Send failed: " + e.Message;
                _awaiting = false;
            }
            catch (Exception e)
            {
                Debug.LogWarning("[ASL] Send failed: " + e.Message);
                _lastError = "Send failed: " + e.Message;
                _awaiting = false;
            }
            finally
            {
                _sendLock.Release();
            }
        }

        private async Task ReceiveLoopAsync(CancellationToken ct)
        {
            // Capture socket in case Dispose() runs before this continuation executes (mirrors SendAsync).
            var socket = _socket;
            if (socket == null) return;

            var buffer = new byte[64 * 1024];
            var message = new MemoryStream();
            try
            {
                while (!ct.IsCancellationRequested)
                {
                    var result = await socket.ReceiveAsync(new ArraySegment<byte>(buffer), ct).ConfigureAwait(false);
                    if (result.MessageType == WebSocketMessageType.Close)
                    {
                        _lastError = "Server closed the connection";
                        break;
                    }

                    message.Write(buffer, 0, result.Count);
                    if (!result.EndOfMessage) continue;

                    string json = Encoding.UTF8.GetString(message.GetBuffer(), 0, (int)message.Length);
                    message.SetLength(0);
                    Enqueue(json);
                }
            }
            catch (Exception e) when (e is WebSocketException || e is OperationCanceledException ||
                                      e is ObjectDisposedException || e is IOException)
            {
                if (!ct.IsCancellationRequested) _lastError = "Connection lost: " + e.Message;
            }
            finally
            {
                _receiveLoopEnded = true;
                _awaiting = false;
            }
        }

        private void Enqueue(string json)
        {
            AslServerMessage parsed;
            try
            {
                parsed = AslProtocol.Parse(json);
            }
            catch (Exception e)
            {
                // Parse() can throw more than FormatException (e.g. InvalidCastException,
                // ArgumentException) on structurally wrong JSON; never let that end the receive loop.
                Debug.LogWarning("[ASL] Ignoring malformed server message: " + e.Message);
                return;
            }

            if (parsed.Type != AslMessageType.Hello) _awaiting = false;
            _inbox.Enqueue(parsed);
        }

        public void Dispose()
        {
            _cts?.Cancel();
            if (_socket != null)
            {
                _socket.Abort();
                _socket.Dispose();
                _socket = null;
            }
            _cts?.Dispose();
            _cts = null;
        }
    }
}
