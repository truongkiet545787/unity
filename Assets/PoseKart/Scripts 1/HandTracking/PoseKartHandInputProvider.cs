using UnityEngine;
using UnityEngine.InputSystem;
using PoseKart.AI;
using PoseKart.Vehicle;
using PoseKart.Race;

namespace PoseKart.Input
{
    /// <summary>
    /// Implements ICarInputProvider for MediaPipe hand tracking.
    /// Bridges the UDP receiver with CarController and KartItemInventory, and provides
    /// Smart Steering (Lane-Assist) along the track RacingLine so hand steering stays
    /// responsive inside the road while preventing the kart from flying off-track.
    /// Drift is handled automatically by CarController's auto_drift mechanic.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class PoseKartHandInputProvider : MonoBehaviour, ICarInputProvider, IKartGestureInput
    {
        [Header("Receiver Reference")]
        [SerializeField] private PoseKartHandUdpReceiver receiver;

        [Header("Vehicle References")]
        [SerializeField] private CarController carController;
        [SerializeField] private KartItemInventory itemInventory;
        [SerializeField] private CarResetController resetController;

        [Header("Smart Steering (Lane-Assist)")]
        [Tooltip("Giữ xe bám đường đua theo RacingLine khi dùng Hand Tracking (vẫn cho phép lạng trái/phải tự do trong lòng đường).")]
        [SerializeField] private bool enableSmartSteering = true;
        [Tooltip("Phím tắt bật/tắt nhanh Smart Steering trong khi đua.")]
        [SerializeField] private Key toggleSmartSteeringKey = Key.F4;
        [SerializeField] private RacingLine racingLine;
        [Tooltip("Nửa bề rộng vùng tự do quanh tim đường (m). Trong vùng này người chơi đánh lái tự do.")]
        [SerializeField, Range(0.5f, 4f)] private float freeLaneHalfWidth = 1.8f;
        [Tooltip("Nửa bề rộng hành lang tối đa (m) trước khi lực kéo vào đường đạt mức tối đa.")]
        [SerializeField, Range(1.5f, 6f)] private float maxCorridorHalfWidth = 3.4f;
        [Tooltip("Mức phụ ôm cua nhẹ ở giữa đường khi tay người chơi thả lỏng.")]
        [SerializeField, Range(0f, 0.6f)] private float curveFollowAssist = 0.24f;
        [Tooltip("Mức can thiệp tối đa khi xe sắp lao ra khỏi mép đường.")]
        [SerializeField, Range(0.3f, 1f)] private float maxBoundaryAssist = 0.92f;
        [Tooltip("Thời gian dự đoán vị trí xe phía trước (giây) để kéo lái sớm trước khi chạm mép.")]
        [SerializeField, Range(0f, 0.6f)] private float boundaryPredictionSeconds = 0.25f;
        [SerializeField, Range(4f, 16f)] private float minLookAheadDistance = 7f;
        [SerializeField, Range(8f, 25f)] private float maxLookAheadDistance = 14f;
        [SerializeField, Range(15f, 60f)] private float steerAngleScaleDegrees = 32f;
        [Tooltip("Giảm nhẹ ga khi xe đang sát mép đường để kịp quay đầu vào trong.")]
        [SerializeField, Range(0.4f, 1f)] private float edgeThrottleFloor = 0.65f;

        [Header("Speed Governor")]
        [Tooltip("Tự giảm ga khi đang bẻ lái để xe dễ kiểm soát hơn.")]
        [SerializeField] private bool enableCornerThrottleReduction = true;
        [Tooltip("Tỉ lệ ga còn lại khi steering đạt mức tối đa.")]
        [SerializeField, Range(0.25f, 1f)] private float cornerThrottleAtFullSteering = 0.72f;

        [Header("Runtime Debug (Read Only)")]
        [InspectorName("Receiver Active")]
        [SerializeField] private bool debugReceiverActive;
        [InspectorName("Steering Output")]
        [SerializeField, Range(-1f, 1f)] private float debugSteering;
        [InspectorName("Raw Hand Steering")]
        [SerializeField, Range(-1f, 1f)] private float debugRawSteering;
        [InspectorName("Lane Assist Weight")]
        [SerializeField, Range(0f, 1f)] private float debugAssistWeight;
        [InspectorName("Track Lateral Offset (m)")]
        [SerializeField] private float debugLateralOffset;
        [InspectorName("Throttle Output")]
        [SerializeField, Range(0f, 1f)] private float debugThrottle;
        [InspectorName("Brake Output")]
        [SerializeField, Range(0f, 1f)] private float debugBrake;
        [InspectorName("Drift Active")]
        [SerializeField] private bool debugDrift;
        [InspectorName("Last Nitro Event ID")]
        [SerializeField] private int debugLastNitroId;
        [InspectorName("Last Item Event ID")]
        [SerializeField] private int debugLastItemId;

        // Sequence trackers for discrete triggers
        private int lastNitroId = 0;
        private int lastItemId = 0;

        // Smart steering state
        private int trackedWaypointIndex = -1;
        private float cachedAssistedSteering = 0f;
        private float currentEdgeFactor = 0f;
        private float currentHeadingErrorDeg = 0f;
        private bool hasTrackAlignment = false;

        // ICarInputProvider Contract
        public float RawSteering =>
            receiver != null && receiver.IsTracking ? Mathf.Clamp(receiver.Steering, -1f, 1f) : 0f;

        public float TrackLateralOffset => debugLateralOffset;
        public float TrackHeadingErrorDeg => currentHeadingErrorDeg;
        public bool HasTrackAlignment => hasTrackAlignment && enableSmartSteering;

        public bool IsNearTrackCenterForDriftRelease(float maxCenterOffset = 1.35f, float maxHeadingErrorDeg = 22f)
        {
            return HasTrackAlignment &&
                   Mathf.Abs(debugLateralOffset) <= maxCenterOffset &&
                   Mathf.Abs(currentHeadingErrorDeg) <= maxHeadingErrorDeg;
        }

        public float Steering
        {
            get
            {
                if (receiver == null || !receiver.IsTracking)
                    return 0f;

                return enableSmartSteering ? cachedAssistedSteering : receiver.Steering;
            }
        }

        public float Throttle
        {
            get
            {
                if (receiver == null || !receiver.IsTracking) return 0f;
                float throttle = Mathf.Clamp01(receiver.Throttle);
                if (enableCornerThrottleReduction)
                {
                    float steering01 = Mathf.Clamp01(Mathf.Abs(Steering));
                    float cornerScale = Mathf.Lerp(1f, cornerThrottleAtFullSteering, steering01);
                    throttle *= cornerScale;
                }

                if (enableSmartSteering && currentEdgeFactor > 0.55f)
                {
                    float edgeTrim01 = Mathf.InverseLerp(0.55f, 1f, currentEdgeFactor);
                    throttle *= Mathf.Lerp(1f, edgeThrottleFloor, edgeTrim01);
                }

                return throttle;
            }
        }

        public float Brake => receiver != null && receiver.IsTracking ? receiver.Brake : 0f;
        public bool Boost => false;
        public bool IsInputValid => isActiveAndEnabled && receiver != null && receiver.IsTracking;

        // Drift gesture is intentionally removed from Hand Tracking; CarController handles auto_drift.
        public bool Drift => false;

        public bool SmartSteeringEnabled
        {
            get => enableSmartSteering;
            set => enableSmartSteering = value;
        }

        private void Reset()
        {
            ResolveReferences();
        }

        private void Awake()
        {
            ResolveReferences();
        }

        private void OnEnable()
        {
            ResolveReferences();
            trackedWaypointIndex = -1;
            cachedAssistedSteering = 0f;
            currentEdgeFactor = 0f;
            currentHeadingErrorDeg = 0f;
            hasTrackAlignment = false;

            // Đảm bảo đồng bộ ID mới nhất khi bật component để không kích hoạt cử chỉ cũ
            if (receiver != null)
            {
                lastNitroId = receiver.NitroPressId;
                lastItemId = receiver.ItemPressId;
            }
        }

        private void ResolveReferences()
        {
            if (carController == null) carController = GetComponent<CarController>();
            if (itemInventory == null) itemInventory = GetComponent<KartItemInventory>();
            if (resetController == null) resetController = GetComponent<CarResetController>();
            if (racingLine == null) racingLine = FindFirstObjectByType<RacingLine>();

            if (receiver == null)
            {
                receiver = GetComponent<PoseKartHandUdpReceiver>();
                if (receiver == null)
                {
                    receiver = FindFirstObjectByType<PoseKartHandUdpReceiver>();
                }
            }
        }

        private void FixedUpdate()
        {
            UpdateSmartSteering(Time.fixedDeltaTime);
        }

        private void Update()
        {
            Keyboard keyboard = Keyboard.current;
            if (keyboard != null)
            {
                // 1. Phím R dự phòng trên bàn phím để hồi phục xe khi lật hoặc kẹt
                if (keyboard.rKey.wasPressedThisFrame && resetController != null)
                {
                    resetController.ResetVehicle();
                    trackedWaypointIndex = -1;
                }

                if (toggleSmartSteeringKey != Key.None && keyboard[toggleSmartSteeringKey].wasPressedThisFrame)
                {
                    enableSmartSteering = !enableSmartSteering;
                }
            }

            if (receiver == null)
            {
                receiver = FindFirstObjectByType<PoseKartHandUdpReceiver>();
                if (receiver == null) return;
            }

            // 2. Xử lý sự kiện kích hoạt Nitro (Discrete Event từ Python)
            if (receiver.NitroPressId > lastNitroId)
            {
                lastNitroId = receiver.NitroPressId;
                if (carController != null && carController.ControlEnabled && receiver.IsTracking)
                {
                    carController.UseStoredNitro();
                }
            }
            else if (receiver.NitroPressId < lastNitroId)
            {
                lastNitroId = receiver.NitroPressId;
            }

            // 3. Xử lý sự kiện dùng vật phẩm (Discrete Event từ Python)
            if (receiver.ItemPressId > lastItemId)
            {
                lastItemId = receiver.ItemPressId;
                if (itemInventory != null && receiver.IsTracking)
                {
                    itemInventory.UseItem();
                }
            }
            else if (receiver.ItemPressId < lastItemId)
            {
                lastItemId = receiver.ItemPressId;
            }

            // 4. Cập nhật các trường hiển thị trong Inspector
            RefreshDebugValues();
        }

        private void UpdateSmartSteering(float dt)
        {
            if (receiver == null || !receiver.IsTracking)
            {
                cachedAssistedSteering = 0f;
                currentEdgeFactor = 0f;
                debugAssistWeight = 0f;
                currentHeadingErrorDeg = 0f;
                hasTrackAlignment = false;
                return;
            }

            float rawSteer = Mathf.Clamp(receiver.Steering, -1f, 1f);
            debugRawSteering = rawSteer;

            if (!enableSmartSteering || carController == null || !carController.IsGrounded || carController.IsAirAction)
            {
                cachedAssistedSteering = rawSteer;
                currentEdgeFactor = 0f;
                debugAssistWeight = 0f;
                currentHeadingErrorDeg = 0f;
                hasTrackAlignment = false;
                return;
            }

            if (racingLine == null)
                racingLine = FindFirstObjectByType<RacingLine>();

            if (racingLine == null || !racingLine.IsConfigured || carController.ForwardSpeed < 1f)
            {
                cachedAssistedSteering = rawSteer;
                currentEdgeFactor = 0f;
                debugAssistWeight = 0f;
                currentHeadingErrorDeg = 0f;
                hasTrackAlignment = false;
                return;
            }

            Vector3 pos = carController.transform.position;
            if (trackedWaypointIndex < 0 || trackedWaypointIndex >= racingLine.Count ||
                Vector3.Distance(pos, racingLine.GetPosition(trackedWaypointIndex)) > 28f)
            {
                trackedWaypointIndex = racingLine.FindNextWaypoint(pos);
            }
            else
            {
                racingLine.AdvanceProgress(ref trackedWaypointIndex, pos, 5f);
            }

            int count = racingLine.Count;
            int prevIndex = (trackedWaypointIndex - 1 + count) % count;
            Vector3 prevPos = racingLine.GetPosition(prevIndex);
            Vector3 nextPos = racingLine.GetPosition(trackedWaypointIndex);

            Vector3 segDir = nextPos - prevPos;
            segDir.y = 0f;
            if (segDir.sqrMagnitude < 0.0001f)
                segDir = carController.transform.forward;
            else
                segDir.Normalize();

            Vector3 trackRight = Vector3.Cross(Vector3.up, segDir).normalized;

            Vector3 toCar = pos - prevPos;
            toCar.y = 0f;
            float lateralOffset = Vector3.Dot(toCar, trackRight);
            debugLateralOffset = lateralOffset;

            Vector3 predictedPos = pos;
            if (carController.TargetBody != null && boundaryPredictionSeconds > 0f)
            {
                Vector3 vel = carController.TargetBody.linearVelocity;
                vel.y = 0f;
                predictedPos += vel * boundaryPredictionSeconds;
            }

            Vector3 toPredicted = predictedPos - prevPos;
            toPredicted.y = 0f;
            float predictedLateral = Vector3.Dot(toPredicted, trackRight);

            float outerLimit = Mathf.Max(freeLaneHalfWidth + 0.25f, maxCorridorHalfWidth);
            float rawEdgeFactor = Mathf.InverseLerp(freeLaneHalfWidth, outerLimit, Mathf.Abs(predictedLateral));
            currentEdgeFactor = rawEdgeFactor;

            bool steeringBackTowardCenter =
                (predictedLateral > 0f && rawSteer < -0.08f) ||
                (predictedLateral < 0f && rawSteer > 0.08f);

            float effectiveEdge = steeringBackTowardCenter ? rawEdgeFactor * 0.25f : rawEdgeFactor;

            float speed01 = Mathf.Clamp01(carController.ForwardSpeed / Mathf.Max(1f, carController.MaxForwardSpeed));
            float lookAhead = Mathf.Lerp(minLookAheadDistance, maxLookAheadDistance, speed01);
            Vector3 lookAheadPoint = racingLine.GetLookAheadPoint(trackedWaypointIndex, pos, lookAhead);

            // Preserve the player's chosen lane offset inside the safe corridor; pull back inside when nearing the edge.
            float preservedLaneOffset = Mathf.Clamp(lateralOffset, -freeLaneHalfWidth, freeLaneHalfWidth) * (1f - rawEdgeFactor * 0.85f);
            Vector3 assistedTarget = lookAheadPoint + trackRight * preservedLaneOffset;

            Vector3 carForward = carController.transform.forward;
            carForward.y = 0f;
            if (carForward.sqrMagnitude < 0.0001f)
                carForward = segDir;
            else
                carForward.Normalize();

            currentHeadingErrorDeg = Vector3.SignedAngle(carForward, segDir, Vector3.up);
            hasTrackAlignment = true;

            Vector3 toTarget = assistedTarget - pos;
            toTarget.y = 0f;
            float trackSteer = toTarget.sqrMagnitude > 0.0001f
                ? Mathf.Clamp(Vector3.SignedAngle(carForward, toTarget.normalized, Vector3.up) / Mathf.Max(10f, steerAngleScaleDegrees), -1f, 1f)
                : 0f;

            // Gentle curve assist when steering neutrally in center; strong guard when nearing the road edge.
            float centerAssist = curveFollowAssist * (1f - Mathf.Clamp01(Mathf.Abs(rawSteer) * 0.75f));
            float assistWeight = Mathf.Clamp01(Mathf.Lerp(centerAssist, maxBoundaryAssist, effectiveEdge));
            debugAssistWeight = assistWeight;

            float targetSteer = Mathf.Clamp(Mathf.Lerp(rawSteer, trackSteer, assistWeight), -1f, 1f);
            float blendSpeed = 1f - Mathf.Exp(-14f * Mathf.Max(0.001f, dt));
            cachedAssistedSteering = Mathf.Lerp(cachedAssistedSteering, targetSteer, blendSpeed);
        }

        private void RefreshDebugValues()
        {
            debugReceiverActive = receiver != null && receiver.IsConnected;
            debugSteering = Steering;
            debugThrottle = Throttle;
            debugBrake = Brake;
            debugDrift = Drift;
            debugLastNitroId = lastNitroId;
            debugLastItemId = lastItemId;
        }
    }
}
