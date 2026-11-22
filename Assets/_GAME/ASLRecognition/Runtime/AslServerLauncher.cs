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
        WarmingUp,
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
                string serverDir = Path.Combine(projectRoot, settings.pythonServerDir);
                psi.FileName = ResolvePython(settings.pythonExecutable, serverDir);
                psi.Arguments = "-m asl_server.server " + args;
                psi.WorkingDirectory = serverDir;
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

        /// <summary>
        /// The server's own venv (ASLServer~/.venv, made by setup_venv.ps1) when it exists and the setting is the
        /// default "python"; otherwise the setting as is. The "python" on PATH usually lacks mediapipe/websockets.
        /// </summary>
        private static string ResolvePython(string configured, string serverDir)
        {
            string venvPython = Path.Combine(serverDir, ".venv", "Scripts", "python.exe");
            bool isDefault = string.IsNullOrWhiteSpace(configured) || configured.Trim() == "python";
            if (isDefault && File.Exists(venvPython)) return venvPython;
            if (isDefault)
                Debug.LogWarning("[ASL] ASLServer~/.venv not found, using \"python\" from PATH. " +
                                 "If the server fails with ModuleNotFoundError, run ASLServer~/setup_venv.ps1.");
            return string.IsNullOrWhiteSpace(configured) ? "python" : configured;
        }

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
