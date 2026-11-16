using UnityEngine;
using UnityEngine.UI;
using Vuforia;

namespace PoseKart.Input
{
    /// <summary>
    /// Displays frames owned by Vuforia in a Unity RawImage without opening a
    /// second WebCamTexture. This keeps ImageTarget tracking and the preview on
    /// the same laptop webcam stream.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class PoseKartVuforiaCameraPreview : MonoBehaviour
    {
        [Header("Preview")]
        [SerializeField] private RawImage previewImage;
        [SerializeField] private bool flipVertically = true;
        [SerializeField] private bool mirrorHorizontally = false;
        [SerializeField, Range(5f, 60f)] private float maximumPreviewFps = 30f;

        [Header("Runtime Debug (Read Only)")]
        [SerializeField] private bool frameFormatEnabled;
        [SerializeField] private Vector2Int frameSize;

        private Texture2D frameTexture;
        private float nextFrameTime;
        private float nextEnableAttempt;
        private VuforiaApplication application;
        private bool applicationEventsSubscribed;

        private void Awake()
        {
            if (previewImage == null)
                previewImage = GetComponent<RawImage>();
        }

        private void OnEnable()
        {
            TrySubscribeToVuforia();
        }

        private void Update()
        {
            // Vuforia can finish creating its singleton after this UI object has
            // already enabled. Keep retrying instead of leaving the preview black.
            if (!applicationEventsSubscribed)
                TrySubscribeToVuforia();

            if (previewImage == null)
                return;

            VuforiaBehaviour behaviour = VuforiaBehaviour.Instance;
            if (behaviour == null || behaviour.CameraDevice == null)
                return;

            // Prefer the texture Vuforia is already using for its video
            // background. This keeps the preview on the same camera stream and
            // also works on platforms where GetCameraImage is unavailable.
            if (TryUseVideoBackgroundTexture(behaviour))
                return;

            if (!frameFormatEnabled)
            {
                // CameraDevice can become available before VuforiaApplication's
                // IsRunning flag is observed by this UI object (especially when
                // the scene is entered while Vuforia is already starting). Do
                // not gate the retry on that flag; CameraDevice is the source
                // of truth for whether a frame format can be enabled.
                if (Time.unscaledTime >= nextEnableAttempt)
                {
                    nextEnableAttempt = Time.unscaledTime + 0.5f;
                    TryEnableFrameFormat();
                }

                return;
            }

            float interval = 1f / Mathf.Max(5f, maximumPreviewFps);
            if (Time.unscaledTime < nextFrameTime)
                return;
            nextFrameTime = Time.unscaledTime + interval;

            Vuforia.Image image = behaviour.CameraDevice.GetCameraImage(PixelFormat.RGBA8888);
            if (image == null || image.Width <= 0 || image.Height <= 0)
                return;

            EnsureTexture(image.Width, image.Height);
            image.CopyToTexture(frameTexture, flipVertically);

            previewImage.texture = frameTexture;
            previewImage.uvRect = mirrorHorizontally
                ? new Rect(1f, 0f, -1f, 1f)
                : new Rect(0f, 0f, 1f, 1f);
        }

        private bool TryUseVideoBackgroundTexture(VuforiaBehaviour behaviour)
        {
            Texture videoBackgroundTexture = behaviour.VideoBackground != null
                ? behaviour.VideoBackground.VideoBackgroundTexture
                : null;

            if (videoBackgroundTexture == null)
                return false;

            previewImage.texture = videoBackgroundTexture;
            previewImage.uvRect = new Rect(
                mirrorHorizontally ? 1f : 0f,
                flipVertically ? 1f : 0f,
                mirrorHorizontally ? -1f : 1f,
                flipVertically ? -1f : 1f);
            return true;
        }

        private void HandleVuforiaStarted()
        {
            nextEnableAttempt = 0f;
            TryEnableFrameFormat();
        }

        private void TrySubscribeToVuforia()
        {
            if (applicationEventsSubscribed)
                return;

            application = VuforiaApplication.Instance;
            if (application == null)
                return;

            application.OnVuforiaStarted += HandleVuforiaStarted;
            application.OnVuforiaStopped += HandleVuforiaStopped;
            applicationEventsSubscribed = true;

            if (application.IsRunning)
                HandleVuforiaStarted();
        }

        private void TryEnableFrameFormat()
        {
            VuforiaBehaviour behaviour = VuforiaBehaviour.Instance;
            if (behaviour == null || behaviour.CameraDevice == null)
                return;

            frameFormatEnabled = behaviour.CameraDevice.SetFrameFormat(
                PixelFormat.RGBA8888,
                true);
            if (!frameFormatEnabled)
                nextEnableAttempt = Time.unscaledTime + 0.5f;
            nextFrameTime = 0f;
        }

        private void HandleVuforiaStopped()
        {
            frameFormatEnabled = false;
            frameSize = Vector2Int.zero;
        }

        private void EnsureTexture(int width, int height)
        {
            if (frameTexture != null && frameTexture.width == width && frameTexture.height == height)
                return;

            if (frameTexture != null)
                Destroy(frameTexture);

            frameTexture = new Texture2D(width, height, TextureFormat.RGBA32, false)
            {
                name = "Vuforia Camera Preview (Runtime)",
                filterMode = FilterMode.Bilinear,
                wrapMode = TextureWrapMode.Clamp
            };
            frameSize = new Vector2Int(width, height);
        }

        private void OnDisable()
        {
            if (applicationEventsSubscribed && application != null)
            {
                application.OnVuforiaStarted -= HandleVuforiaStarted;
                application.OnVuforiaStopped -= HandleVuforiaStopped;
            }
            applicationEventsSubscribed = false;

            VuforiaBehaviour behaviour = VuforiaBehaviour.Instance;
            if (frameFormatEnabled && behaviour != null && behaviour.CameraDevice != null)
                behaviour.CameraDevice.SetFrameFormat(PixelFormat.RGBA8888, false);

            frameFormatEnabled = false;
            if (frameTexture != null)
            {
                Destroy(frameTexture);
                frameTexture = null;
            }
        }

        private void OnValidate()
        {
            maximumPreviewFps = Mathf.Clamp(maximumPreviewFps, 5f, 60f);
        }
    }
}
