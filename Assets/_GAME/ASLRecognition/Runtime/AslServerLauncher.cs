using System;
using System.Diagnostics;
using System.IO;
using System.Net;
using System.Net.Sockets;
using UnityEngine;
using Debug = UnityEngine.Debug;

namespace AslRecognition
{
    /// <summary>Startup progress the server reports on stdout, in order.</summary>
    public enum ServerStartupStage
    {
        None,
        ImportingLibraries,
        LoadingModels,
        Ready
    }

    /// <summary>Starts/stops the Python recognition server process.</summary>
    public sealed class AslServerLauncher : IDisposable
    {
        private Process _process;
        // Written by the stdout reader thread, read on the main thread.
        private volatile ServerStartupStage _stage;

        public int Port { get; private set; }

        /// <summary>False in External mode: nothing is launched, so there is no stdout to watch.</summary>
        public bool ReportsStartupStage { get; private set; }

        /// <summary>Latest stage seen on the launched server's stdout.</summary>
        public ServerStartupStage Stage => _stage;

        /// <summary>True once a launched process has died. Always false in External mode.</summary>
        public bool HasExited
        {
            get
            {
                try { return _process != null && _process.HasExited; }
                catch (InvalidOperationException) { return true; }
            }
        }

        public void Start(AslSettings settings)
        {
            Stop();
            _stage = ServerStartupStage.None;
            var mode = settings.EffectiveLaunchMode;
            ReportsStartupStage = mode != ServerLaunchMode.External;
            if (mode == ServerLaunchMode.External)
            {
                Port = settings.externalPort;
                return;
            }

            Port = FindFreePort();
            string args = $"--port {Port} --parent-pid {Process.GetCurrentProcess().Id}";
            string projectRoot = Path.GetFullPath(Path.Combine(Application.dataPath, ".."));
            var psi = new ProcessStartInfo
            {
                UseShellExecute = false,
                CreateNoWindow = true,
                RedirectStandardOutput = true,
                RedirectStandardError = true
            };

            if (mode == ServerLaunchMode.PythonScript)
            {
                psi.FileName = settings.pythonExecutable;
                psi.Arguments = "-m asl_server.server " + args;
                psi.WorkingDirectory = Path.Combine(projectRoot, settings.pythonServerDir);
            }
            else
            {
                string exe = Application.isEditor
                    ? Path.Combine(projectRoot, settings.editorBundledExePath)
                    : Path.Combine(Application.streamingAssetsPath, settings.bundledExeRelativePath);
                if (!File.Exists(exe))
                    throw new FileNotFoundException("ASL server executable not found. Run ASLServer~/build.ps1.", exe);
                psi.FileName = exe;
                psi.Arguments = args;
                psi.WorkingDirectory = Path.GetDirectoryName(exe);
            }

            psi.EnvironmentVariables["PYTHONUNBUFFERED"] = "1";
            psi.EnvironmentVariables["PYTHONIOENCODING"] = "utf-8";
            // Force the torch backend regardless of any KERAS_BACKEND set on the user's machine
            // (asl_server/__init__.py uses setdefault, so an external tensorflow/jax value would win).
            psi.EnvironmentVariables["KERAS_BACKEND"] = "torch";

            _process = new Process { StartInfo = psi };
            // Debug.Log is thread-safe; these handlers run on thread-pool threads.
            _process.OutputDataReceived += (_, e) =>
            {
                if (e.Data == null) return;
                Debug.Log("[ASLServer] " + e.Data);
                var stage = AslProtocol.ParseStartupLine(e.Data);
                if (stage > _stage) _stage = stage;
            };
            _process.ErrorDataReceived += (_, e) => { if (e.Data != null) Debug.Log("[ASLServer:stderr] " + e.Data); };
            _process.Start();
            _process.BeginOutputReadLine();
            _process.BeginErrorReadLine();
            Debug.Log($"[ASL] Started server ({mode}) on port {Port}: {psi.FileName} {psi.Arguments}");
        }

        public void Stop()
        {
            if (_process == null) return;
            try
            {
                if (!_process.HasExited)
                {
                    _process.Kill();
                    _process.WaitForExit(2000);
                }
            }
            catch (InvalidOperationException)
            {
                // Process already gone.
            }
            catch (System.ComponentModel.Win32Exception ex)
            {
                // Process exited between HasExited check and Kill().
                Debug.LogWarning("[ASL] " + ex.Message);
            }
            finally
            {
                _process.Dispose();
                _process = null;
            }
        }

        public void Dispose() => Stop();

        private static int FindFreePort()
        {
            var listener = new TcpListener(IPAddress.Loopback, 0);
            listener.Start();
            int port = ((IPEndPoint)listener.LocalEndpoint).Port;
            listener.Stop();
            return port;
        }
    }
}
