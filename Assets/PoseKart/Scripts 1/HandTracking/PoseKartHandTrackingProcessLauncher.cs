using System;
using System.Collections;
using System.Diagnostics;
using System.IO;
using UnityEngine;

namespace PoseKart.Input
{
    /// <summary>
    /// Starts the external MediaPipe hand-tracking process when Play Mode
    /// begins and stops only the process that this component started when the
    /// scene exits. The process sends its input to UDP port 5052.
    /// </summary>
    [DisallowMultipleComponent]
    [DefaultExecutionOrder(-100)]
    public sealed class PoseKartHandTrackingProcessLauncher : MonoBehaviour
    {
        [Header("Launch")]
        [SerializeField] private bool startOnPlay = true;
        [SerializeField] private bool stopProcessOnExit = true;
        [SerializeField, Min(0f)] private float startDelaySeconds = 1f;

        [Header("Python")]
        [Tooltip("Use 'python' when Python is available on PATH, or assign the full path to python.exe.")]
        [SerializeField] private string pythonExecutable = "python";
        [Tooltip("Leave empty to use <project root>/HandTracking.")]
        [SerializeField] private string handTrackingDirectory = "";
        [SerializeField] private string handTrackingScript = "hand_control.py";
        [Tooltip("Vuforia normally owns camera 0. Use a second physical camera here, commonly index 1.")]
        [SerializeField] private int cameraIndex = 1;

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

            string directory = ResolveDirectory();
            resolvedScriptPath = Path.Combine(directory, handTrackingScript);

            if (!Directory.Exists(directory))
            {
                SetLaunchError($"HandTracking directory not found: {directory}");
                return;
            }

            if (!File.Exists(resolvedScriptPath))
            {
                SetLaunchError($"Hand tracking script not found: {resolvedScriptPath}");
                return;
            }

            try
            {
                ProcessStartInfo startInfo = new ProcessStartInfo
                {
                    FileName = string.IsNullOrWhiteSpace(pythonExecutable) ? "python" : pythonExecutable,
                    Arguments = $"{QuoteArgument(resolvedScriptPath)} --camera-index {Mathf.Max(0, cameraIndex)}",
                    WorkingDirectory = directory,
                    UseShellExecute = false,
                    CreateNoWindow = false,
                    WindowStyle = ProcessWindowStyle.Normal
                };

                handTrackingProcess = Process.Start(startInfo);
                if (handTrackingProcess == null)
                {
                    SetLaunchError("Python process could not be started.");
                    return;
                }

                processId = handTrackingProcess.Id;
                processRunning = true;
                UnityEngine.Debug.Log(
                    $"[PoseKartHandTrackingProcessLauncher] Started hand tracking PID {processId} " +
                    $"with camera index {Mathf.Max(0, cameraIndex)}.",
                    this);
            }
            catch (Exception exception)
            {
                SetLaunchError($"Could not start Python: {exception.Message}");
            }
        }

        public void StopProcess()
        {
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
                    handTrackingProcess.Kill();
                    handTrackingProcess.WaitForExit(1000);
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
