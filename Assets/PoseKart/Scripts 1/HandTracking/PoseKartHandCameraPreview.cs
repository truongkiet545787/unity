using System;
using System.Net;
using System.Net.Sockets;
using System.Text;
using System.Threading;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace PoseKart.Input
{
    /// <summary>
    /// Receives compressed JPEG hand-tracking camera frames streamed over UDP
    /// from the hidden Python MediaPipe process and displays them inside a Unity
    /// RawImage (no external OpenCV window needed). Also forwards calibration
    /// commands back to Python.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class PoseKartHandCameraPreview : MonoBehaviour
    {
        private static readonly byte[] PacketMagic = { (byte)'P', (byte)'K', (byte)'F', (byte)'G' };
        private const int HeaderSize = 8;

        [Header("UI References")]
        [SerializeField] private RawImage previewImage;
        [SerializeField] private GameObject frameRoot;
        [SerializeField] private bool hideWhenDisconnected = false;
        [SerializeField] private bool hideInKeyboardMode = false;

        [Header("Network Configuration")]
        [SerializeField] private string host = "127.0.0.1";
        [SerializeField] private int previewPort = 5053;
        [SerializeField] private int commandPort = 5054;
        [SerializeField, Range(0.2f, 5f)] private float frameTimeoutSeconds = 1.5f;

        [Header("Shortcuts (Inside Unity Game)")]
        [SerializeField] private bool enableKeyboardShortcuts = true;
        [SerializeField] private Key toggleVisibilityKey = Key.F1;
        [SerializeField] private Key calibrateKey = Key.F3;
        [SerializeField] private Key invertSteeringKey = Key.F5;
        [SerializeField] private Key toggleComfortModeKey = Key.F6;
        [SerializeField] private Key resetCalibrationKey = Key.F7;

        [Header("Runtime Debug (Read Only)")]
        [SerializeField] private bool previewConnected;
        [SerializeField] private uint lastFrameSequence;
        [SerializeField] private Vector2Int frameResolution;
        [SerializeField] private bool userHidden;

        private UdpClient receiveClient;
        private UdpClient commandClient;
        private Thread receiveThread;
        private volatile bool isRunning;
        private readonly object frameLock = new object();
        private readonly System.Diagnostics.Stopwatch stopwatch = new System.Diagnostics.Stopwatch();

        private byte[] pendingJpegBytes;
        private uint pendingSequence;
        private bool hasNewFrame;
        private float lastFrameTime = -100f;
        private Texture2D previewTexture;
        private IPEndPoint commandEndpoint;

        public bool PreviewConnected => previewConnected;
        public bool IsVisible => !userHidden;

        private void Reset()
        {
            ResolveReferences();
        }

        private void Awake()
        {
            ResolveReferences();
            if (previewImage != null && previewTexture == null)
            {
                previewImage.texture = null;
                previewImage.color = new Color(0.05f, 0.08f, 0.12f, 1f);
            }
        }

        private void OnEnable()
        {
            ResolveReferences();
            StartReceiver();
        }

        private void Start()
        {
            ResolveReferences();
            if (!isRunning)
                StartReceiver();
            UpdateVisibility();
        }

        private void ResolveReferences()
        {
            if (previewImage == null)
                previewImage = GetComponent<RawImage>();

            if (frameRoot == null)
                frameRoot = transform.parent != null ? transform.parent.gameObject : gameObject;
        }

        public void StartReceiver()
        {
            if (isRunning)
                return;

            try
            {
                if (!stopwatch.IsRunning)
                    stopwatch.Start();

                isRunning = true;
                receiveClient = new UdpClient();
                receiveClient.Client.SetSocketOption(SocketOptionLevel.Socket, SocketOptionName.ReuseAddress, true);
                receiveClient.Client.ReceiveBufferSize = 262144;
                receiveClient.Client.Bind(new IPEndPoint(IPAddress.Any, previewPort));

                commandClient = new UdpClient();
                IPAddress targetIp = IPAddress.TryParse(host, out IPAddress parsed) ? parsed : IPAddress.Loopback;
                commandEndpoint = new IPEndPoint(targetIp, commandPort);

                receiveThread = new Thread(ReceiveLoop)
                {
                    IsBackground = true,
                    Name = "PoseKart_CameraPreview_UDP"
                };
                receiveThread.Start();
            }
            catch (Exception ex)
            {
                isRunning = false;
                Debug.LogWarning($"[PoseKartHandCameraPreview] Could not open preview UDP port {previewPort}: {ex.Message}", this);
            }
        }

        private void ReceiveLoop()
        {
            IPEndPoint remote = new IPEndPoint(IPAddress.Any, 0);

            while (isRunning)
            {
                try
                {
                    if (receiveClient == null || receiveClient.Client == null)
                        break;

                    byte[] packet = receiveClient.Receive(ref remote);
                    if (packet == null || packet.Length <= HeaderSize)
                        continue;

                    if (packet[0] != PacketMagic[0] ||
                        packet[1] != PacketMagic[1] ||
                        packet[2] != PacketMagic[2] ||
                        packet[3] != PacketMagic[3])
                    {
                        continue;
                    }

                    uint seq = BitConverter.ToUInt32(packet, 4);
                    int jpgLength = packet.Length - HeaderSize;
                    byte[] jpgCopy = new byte[jpgLength];
                    Buffer.BlockCopy(packet, HeaderSize, jpgCopy, 0, jpgLength);

                    float now = (float)stopwatch.Elapsed.TotalSeconds;
                    lock (frameLock)
                    {
                        pendingJpegBytes = jpgCopy;
                        pendingSequence = seq;
                        lastFrameTime = now;
                        hasNewFrame = true;
                    }
                }
                catch (SocketException)
                {
                    break;
                }
                catch
                {
                    // Keep receiving on transient errors.
                }
            }
        }

        private void Update()
        {
            HandleShortcuts();

            byte[] jpgBytes = null;
            uint seq = 0;
            float frameAge = 999f;

            lock (frameLock)
            {
                frameAge = (float)stopwatch.Elapsed.TotalSeconds - lastFrameTime;
                if (hasNewFrame && pendingJpegBytes != null)
                {
                    jpgBytes = pendingJpegBytes;
                    seq = pendingSequence;
                    pendingJpegBytes = null;
                    hasNewFrame = false;
                }
            }

            previewConnected = lastFrameTime > 0f && frameAge <= frameTimeoutSeconds;

            if (jpgBytes != null && previewImage != null)
            {
                if (previewTexture == null)
                {
                    previewTexture = new Texture2D(2, 2, TextureFormat.RGB24, false)
                    {
                        name = "PoseKartHandPreviewTex",
                        wrapMode = TextureWrapMode.Clamp,
                        filterMode = FilterMode.Bilinear
                    };
                }

                if (previewTexture.LoadImage(jpgBytes, false))
                {
                    lastFrameSequence = seq;
                    frameResolution = new Vector2Int(previewTexture.width, previewTexture.height);
                    previewImage.texture = previewTexture;
                    previewImage.uvRect = new Rect(0f, 0f, 1f, 1f);
                    previewImage.color = Color.white;
                }
            }

            UpdateVisibility();
        }

        private void HandleShortcuts()
        {
            if (!enableKeyboardShortcuts)
                return;

            Keyboard kb = Keyboard.current;
            if (kb == null)
                return;

            if (toggleVisibilityKey != Key.None && kb[toggleVisibilityKey].wasPressedThisFrame)
            {
                userHidden = !userHidden;
                UpdateVisibility();
            }

            if (calibrateKey != Key.None && kb[calibrateKey].wasPressedThisFrame)
                Calibrate();

            if (invertSteeringKey != Key.None && kb[invertSteeringKey].wasPressedThisFrame)
                ToggleInvertSteering();

            if (toggleComfortModeKey != Key.None && kb[toggleComfortModeKey].wasPressedThisFrame)
                ToggleComfortMode();

            if (resetCalibrationKey != Key.None && kb[resetCalibrationKey].wasPressedThisFrame)
                ResetCalibration();
        }

        private void UpdateVisibility()
        {
            if (frameRoot == null)
                return;

            bool shouldShow = !userHidden;
            if (hideInKeyboardMode && PoseKartHandInputSwitcher.GlobalMode == PoseKartInputMode.Keyboard)
                shouldShow = false;
            if (hideWhenDisconnected && !previewConnected)
                shouldShow = false;

            if (frameRoot != gameObject && frameRoot.activeSelf != shouldShow)
                frameRoot.SetActive(shouldShow);
            else if (previewImage != null && frameRoot == gameObject && previewImage.enabled != shouldShow)
                previewImage.enabled = shouldShow;
        }

        public void Calibrate() => SendCommand("C");
        public void ResetCalibration() => SendCommand("R");
        public void ToggleInvertSteering() => SendCommand("I");
        public void ToggleComfortMode() => SendCommand("M");

        public void SendCommand(string command)
        {
            if (string.IsNullOrWhiteSpace(command) || commandClient == null || commandEndpoint == null)
                return;

            try
            {
                byte[] bytes = Encoding.UTF8.GetBytes(command.Trim());
                commandClient.Send(bytes, bytes.Length, commandEndpoint);
            }
            catch
            {
                // Ignore transient loopback send errors.
            }
        }

        public void StopReceiver()
        {
            isRunning = false;

            if (receiveClient != null)
            {
                try
                {
                    receiveClient.Close();
                    receiveClient.Dispose();
                }
                catch { }
                receiveClient = null;
            }

            if (commandClient != null)
            {
                try
                {
                    commandClient.Close();
                    commandClient.Dispose();
                }
                catch { }
                commandClient = null;
            }

            if (receiveThread != null && receiveThread.IsAlive)
            {
                try { receiveThread.Join(150); } catch { }
                receiveThread = null;
            }
        }

        private void OnDisable()
        {
            StopReceiver();
        }

        private void OnDestroy()
        {
            StopReceiver();
            if (previewTexture != null)
            {
                Destroy(previewTexture);
                previewTexture = null;
            }
        }
    }
}
