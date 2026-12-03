using System;
using System.Collections;
using System.Diagnostics;
using System.IO;
using System.Net;
using System.Net.Sockets;
using System.Text;
using UnityEngine;

namespace PoseKart.Input
{
    /// <summary>
    /// Starts the MediaPipe hand-tracking process when Play Mode / race begins
    /// and stops only the process that this component started when exiting.
    /// Runs hidden and streams preview frames to Unity UI over UDP by default.
    /// </summary>
    [DisallowMultipleComponent]
    [DefaultExecutionOrder(-100)]
    public sealed class PoseKartHandTrackingProcessLauncher : MonoBehaviour
    {
        [Header("Launch")]
        [SerializeField] private bool startOnPlay = true;
        [SerializeField] private bool stopProcessOnExit = true;
        [SerializeField, Min(0f)] private float startDelaySeconds = 1f;

        [Header("Embedded Preview & Window")]
        [Tooltip("Hide the external Python console and OpenCV window completely.")]
        [SerializeField] private bool hideExternalWindow = true;
        [Tooltip("Stream a 320x240 JPEG preview into Unity UI over UDP.")]
        [SerializeField] private bool streamPreviewToUnity = true;
        [SerializeField] private int udpPort = 5052;
        [SerializeField] private int previewPort = 5053;
        [SerializeField] private int commandPort = 5054;

        [Header("Python / Executable")]
        [Tooltip("Use 'python' when Python is available on PATH, or assign the full path to python.exe.")]
        [SerializeField] private string pythonExecutable = "python";
        [Tooltip("Leave empty to auto-resolve StreamingAssets/HandTracking or <project root>/HandTracking.")]
        [SerializeField] private string handTrackingDirectory = "";
        [SerializeField] private string handTrackingScript = "hand_control.py";
        [SerializeField] private string packagedExecutableName = "hand_control.exe";
        [SerializeField] private int cameraIndex = 0;

        [Header("Runtime Debug (Read Only)")]
        [SerializeField] private bool processRunning;
        [SerializeField] private int processId = -1;
        [SerializeField] private string resolvedScriptPath;
        [SerializeField] private string lastLaunchError;

        [NonSerialized] private Process handTrackingProcess;
        [NonSerialized] private Coroutine launchCoroutine;
        [NonSerialized] private bool isStopping;

        private void Start()
        {
            // This scene is configured for MediaPipe-only gameplay. Persist the
            // mode before the network player is spawned so its input switcher
            // selects hand control on the first frame.
            PoseKartHandInputSwitcher.SetGlobalControlMode(PoseKartInputMode.HandControl);

            if (startOnPlay)
                launchCoroutine = StartCoroutine(LaunchAfterDelay());
        }

        private IEnumerator LaunchAfterDelay()
        {
            if (startDelaySeconds > 0f)
                yield return new WaitForSecondsRealtime(startDelaySeconds);

            LaunchProcess();
            launchCoroutine = null;
        }

        public void LaunchProcess()
        {
            if (handTrackingProcess != null && !handTrackingProcess.HasExited)
                return;

            lastLaunchError = string.Empty;
            processRunning = false;
            processId = -1;

            if (!TryResolveLaunchTarget(out string workingDir, out string targetFile, out bool isExecutable))
            {
                SetLaunchError($"HandTracking executable/script not found in StreamingAssets or {ResolveDirectory()}.");
                return;
            }

            resolvedScriptPath = targetFile;

            try
            {
                StringBuilder argsBuilder = new StringBuilder();
                if (!isExecutable)
                {
                    argsBuilder.Append(QuoteArgument(targetFile));
                    argsBuilder.Append(' ');
                }

                argsBuilder.Append($"--camera-index {Mathf.Max(0, cameraIndex)} ");
                argsBuilder.Append($"--udp-port {udpPort} --preview-port {previewPort} --command-port {commandPort}");

                if (hideExternalWindow)
                    argsBuilder.Append(" --no-window");
                if (streamPreviewToUnity)
                    argsBuilder.Append(" --stream-preview");

                string executable = isExecutable
                    ? targetFile
                    : (string.IsNullOrWhiteSpace(pythonExecutable) ? "python" : pythonExecutable);

                ProcessStartInfo startInfo = new ProcessStartInfo
                {
                    FileName = executable,
                    Arguments = argsBuilder.ToString(),
                    WorkingDirectory = workingDir,
                    UseShellExecute = false,
                    CreateNoWindow = hideExternalWindow,
                    WindowStyle = hideExternalWindow ? ProcessWindowStyle.Hidden : ProcessWindowStyle.Normal
                };

                handTrackingProcess = Process.Start(startInfo);
                if (handTrackingProcess == null)
                {
                    SetLaunchError("Hand tracking process could not be started.");
                    return;
                }

                processId = handTrackingProcess.Id;
                processRunning = true;
                UnityEngine.Debug.Log(
                    $"[PoseKartHandTrackingProcessLauncher] Started hand tracking PID {processId} " +
                    $"(hidden={hideExternalWindow}, preview={streamPreviewToUnity}, camera={Mathf.Max(0, cameraIndex)}).",
                    this);
            }
            catch (Exception exception)
            {
                SetLaunchError($"Could not start hand tracking: {exception.Message}");
            }
        }

        public void StopProcess()
        {
            if (launchCoroutine != null)
            {
                StopCoroutine(launchCoroutine);
                launchCoroutine = null;
            }

            if (isStopping)
                return;

            isStopping = true;
            processRunning = false;

            if (handTrackingProcess == null)
            {
                isStopping = false;
                return;
            }

            try
            {
                if (!handTrackingProcess.HasExited)
                {
                    TrySendGracefulQuit();
                    if (!handTrackingProcess.WaitForExit(350))
                    {
                        handTrackingProcess.Kill();
                        handTrackingProcess.WaitForExit(1000);
                    }
                }
            }
            catch (Exception exception)
            {
                UnityEngine.Debug.LogWarning(
                    $"[PoseKartHandTrackingProcessLauncher] Could not stop PID {processId}: {exception.Message}",
                    this);
            }
            finally
            {
                handTrackingProcess.Dispose();
                handTrackingProcess = null;
                processId = -1;
                isStopping = false;
            }
        }

        private void TrySendGracefulQuit()
        {
            try
            {
                using (UdpClient client = new UdpClient())
                {
                    byte[] payload = Encoding.UTF8.GetBytes("QUIT");
                    client.Send(payload, payload.Length, new IPEndPoint(IPAddress.Loopback, commandPort));
                }
            }
            catch
            {
                // Fallback to Kill() if UDP quit fails.
            }
        }

        private void Update()
        {
            if (handTrackingProcess == null || !processRunning)
                return;

            if (handTrackingProcess.HasExited)
            {
                processRunning = false;
                lastLaunchError = $"Hand tracking exited with code {handTrackingProcess.ExitCode}.";
            }
        }

        private void OnApplicationQuit()
        {
            if (stopProcessOnExit)
                StopProcess();
        }

        private void OnDestroy()
        {
            if (stopProcessOnExit)
                StopProcess();
        }

        private bool TryResolveLaunchTarget(out string workingDir, out string targetFile, out bool isExecutable)
        {
            string exeName = string.IsNullOrWhiteSpace(packagedExecutableName) ? "hand_control.exe" : packagedExecutableName;
            string scriptName = string.IsNullOrWhiteSpace(handTrackingScript) ? "hand_control.py" : handTrackingScript;

            if (!string.IsNullOrWhiteSpace(handTrackingDirectory))
            {
                string explicitDir = Path.GetFullPath(handTrackingDirectory);
                if (TryFindInDirectory(explicitDir, exeName, scriptName, out workingDir, out targetFile, out isExecutable))
                    return true;
            }

            string streamingDir = Path.Combine(Application.streamingAssetsPath, "HandTracking");
            string rootDir = ResolveDirectory();

            // 1. Always prefer packaged standalone .exe in StreamingAssets if present.
            if (TryFindExecutableInDirectory(streamingDir, exeName, out workingDir, out targetFile))
            {
                isExecutable = true;
                return true;
            }

            // 2. In the Unity Editor, prefer <project root>/HandTracking so script edits take effect directly.
            if (Application.isEditor &&
                TryFindInDirectory(rootDir, exeName, scriptName, out workingDir, out targetFile, out isExecutable))
            {
                return true;
            }

            // 3. In standalone builds (or fallback), use StreamingAssets/HandTracking/hand_control.py.
            if (TryFindInDirectory(streamingDir, exeName, scriptName, out workingDir, out targetFile, out isExecutable))
                return true;

            if (TryFindInDirectory(rootDir, exeName, scriptName, out workingDir, out targetFile, out isExecutable))
                return true;

            workingDir = rootDir;
            targetFile = Path.Combine(rootDir, scriptName);
            isExecutable = false;
            return false;
        }

        private static bool TryFindExecutableInDirectory(
            string directory,
            string exeName,
            out string workingDir,
            out string targetFile)
        {
            workingDir = directory;
            targetFile = string.Empty;

            if (string.IsNullOrEmpty(directory) || !Directory.Exists(directory))
                return false;

            string exePath = Path.Combine(directory, exeName);
            if (!File.Exists(exePath))
                return false;

            targetFile = exePath;
            return true;
        }

        private static bool TryFindInDirectory(
            string directory,
            string exeName,
            string scriptName,
            out string workingDir,
            out string targetFile,
            out bool isExecutable)
        {
            workingDir = directory;
            targetFile = string.Empty;
            isExecutable = false;

            if (string.IsNullOrEmpty(directory) || !Directory.Exists(directory))
                return false;

            string exePath = Path.Combine(directory, exeName);
            if (File.Exists(exePath))
            {
                targetFile = exePath;
                isExecutable = true;
                return true;
            }

            string scriptPath = Path.Combine(directory, scriptName);
            if (File.Exists(scriptPath))
            {
                targetFile = scriptPath;
                isExecutable = false;
                return true;
            }

            return false;
        }

        private string ResolveDirectory()
        {
            if (!string.IsNullOrWhiteSpace(handTrackingDirectory))
                return Path.GetFullPath(handTrackingDirectory);

            DirectoryInfo projectRoot = Directory.GetParent(Application.dataPath);
            return Path.Combine(
                projectRoot != null ? projectRoot.FullName : Application.dataPath,
                "HandTracking");
        }

        private void SetLaunchError(string message)
        {
            lastLaunchError = message;
            UnityEngine.Debug.LogError($"[PoseKartHandTrackingProcessLauncher] {message}", this);
        }

        private static string QuoteArgument(string value)
        {
            return $"\"{value.Replace("\"", "\\\"")}\"";
        }

        private void OnValidate()
        {
            startDelaySeconds = Mathf.Max(0f, startDelaySeconds);
            cameraIndex = Mathf.Max(0, cameraIndex);
        }
    }
}
