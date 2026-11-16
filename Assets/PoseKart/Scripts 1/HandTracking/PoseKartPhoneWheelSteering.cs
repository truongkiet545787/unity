using UnityEngine;
using UnityEngine.InputSystem;
using Vuforia;

namespace PoseKart.Input
{
    /// <summary>
    /// Converts the roll of a tracked phone ImageTarget into normalized steering.
    /// Attach it to the existing ImageTarget. It listens to Vuforia's target status
    /// directly and also exposes NotifyTargetFound/NotifyTargetLost for the existing
    /// UnityEvents. It never opens or owns a webcam.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class PoseKartPhoneWheelSteering : MonoBehaviour
    {
        public enum MarkerUpAxis
        {
            Up,
            Right,
            Down,
            Left
        }

        [Header("Tracking References")]
        [Tooltip("The Vuforia ImageTarget transform. Leave empty when this script is attached directly to the ImageTarget.")]
        [SerializeField] private Transform trackedTarget;
        [Tooltip("Vuforia observer used as a safety source for target-lost state. Auto-resolved from this GameObject.")]
        [SerializeField] private ObserverBehaviour observerBehaviour;
        [Tooltip("The Vuforia ARCamera/observer transform. Required so marker roll is measured in camera space.")]
        [SerializeField] private Transform observerTransform;
        [Tooltip("Choose the marker-local axis that points toward the top edge of the phone image.")]
        [SerializeField] private MarkerUpAxis markerUpAxis = MarkerUpAxis.Up;

        [Header("Steering Tuning")]
        [SerializeField, Range(0f, 20f)] private float deadZoneDegrees = 3f;
        [Tooltip("Marker roll that produces full steering after the dead zone.")]
        [SerializeField, Range(10f, 90f)] private float fullSteeringAngleDegrees = 35f;
        [SerializeField, Range(0f, 0.5f)] private float smoothingTime = 0.06f;
        [SerializeField] private bool invertSteering;

        [Header("Calibration")]
        [Tooltip("Calibrate automatically the first time the target is found in this session.")]
        [SerializeField] private bool autoCalibrateOnFirstFound = true;
        [SerializeField, Range(0f, 1f)] private float autoCalibrationDelay = 0.25f;
        [Tooltip("F4 recalibrates while the target is visible. Disable if another system owns F4.")]
        [SerializeField] private bool allowF4Calibration = true;

        [Header("Target Lost Safety")]
        [Tooltip("Immediately returns steering to neutral when Vuforia loses the marker.")]
        [SerializeField] private bool snapToNeutralWhenLost = true;
        [Tooltip("Keeps the last valid steering briefly during a transient Vuforia tracking drop.")]
        [SerializeField, Range(0f, 0.5f)] private float lostTrackingGraceSeconds = 0.12f;
        [SerializeField, Min(0.1f)] private float lostTargetReturnSpeed = 8f;

        [Header("Runtime Debug (Read Only)")]
        [SerializeField] private bool targetTracked;
        [SerializeField] private bool neutralCalibrated;
        [SerializeField] private float rawRollDegrees;
        [SerializeField] private float neutralRollDegrees;
        [SerializeField] private float rollDeltaDegrees;
        [SerializeField, Range(-1f, 1f)] private float steering;

        private float steeringVelocity;
        private bool pendingAutoCalibration;
        private float autoCalibrateAt;
        private float lastValidPoseTime = -999f;

        public static PoseKartPhoneWheelSteering Active { get; private set; }

        public float Steering => IsSteeringAvailable ? steering : 0f;
        public bool IsTargetTracked => targetTracked;
        public bool IsNeutralCalibrated => neutralCalibrated;
        public bool IsSteeringAvailable => isActiveAndEnabled && neutralCalibrated &&
            (targetTracked || IsWithinLostTrackingGrace());
        public float RawRollDegrees => rawRollDegrees;
        public float NeutralRollDegrees => neutralRollDegrees;

        private void Reset()
        {
            trackedTarget = transform;
        }

        private void Awake()
        {
            if (trackedTarget == null)
                trackedTarget = transform;
            if (observerBehaviour == null)
                observerBehaviour = GetComponent<ObserverBehaviour>();
        }

        private void OnEnable()
        {
            if (Active == null || Active == this)
                Active = this;

            if (observerBehaviour != null)
                observerBehaviour.OnTargetStatusChanged += OnVuforiaTargetStatusChanged;
        }

        private void Update()
        {
            RefreshTrackingStateFromVuforia();

            if (allowF4Calibration && Keyboard.current != null &&
                Keyboard.current.f4Key.wasPressedThisFrame)
            {
                CalibrateNeutral();
            }

            if (!targetTracked || !TryGetRawRoll(out float measuredRoll))
            {
                ReturnToNeutral();
                return;
            }

            rawRollDegrees = measuredRoll;
            lastValidPoseTime = Time.unscaledTime;
            if (pendingAutoCalibration && Time.unscaledTime >= autoCalibrateAt)
            {
                pendingAutoCalibration = false;
                CalibrateNeutral();
            }

            if (!neutralCalibrated)
            {
                ReturnToNeutral();
                return;
            }

            rollDeltaDegrees = Mathf.DeltaAngle(neutralRollDegrees, rawRollDegrees);
            float magnitude = Mathf.Abs(rollDeltaDegrees);
            float targetSteering = 0f;
            if (magnitude > deadZoneDegrees)
            {
                float usableRange = Mathf.Max(0.1f, fullSteeringAngleDegrees - deadZoneDegrees);
                float normalized = Mathf.Clamp01((magnitude - deadZoneDegrees) / usableRange);
                targetSteering = normalized * Mathf.Sign(rollDeltaDegrees);
            }

            if (invertSteering)
                targetSteering = -targetSteering;

            if (smoothingTime <= 0.0001f)
            {
                steering = targetSteering;
                steeringVelocity = 0f;
            }
            else
            {
                // Exponential response keeps the filter responsive at different
                // frame rates and avoids the extra tail from SmoothDamp.
                float response = 1f - Mathf.Exp(
                    -Time.unscaledDeltaTime / Mathf.Max(0.0001f, smoothingTime));
                steering = Mathf.Lerp(steering, targetSteering, response);
                steeringVelocity = 0f;
            }

            steering = Mathf.Clamp(steering, -1f, 1f);
        }

        /// <summary>Assign this to Vuforia's Target Found UnityEvent.</summary>
        public void NotifyTargetFound()
        {
            SetTrackingState(true);
        }

        /// <summary>Assign this to Vuforia's Target Lost UnityEvent.</summary>
        public void NotifyTargetLost()
        {
            SetTrackingState(false);
        }

        public void SetTargetTracked(bool tracked)
        {
            if (tracked)
                NotifyTargetFound();
            else
                NotifyTargetLost();
        }

        [ContextMenu("Calibrate Phone Neutral")]
        public void CalibrateNeutral()
        {
            if (!targetTracked || !TryGetRawRoll(out float measuredRoll))
                return;

            rawRollDegrees = measuredRoll;
            neutralRollDegrees = measuredRoll;
            rollDeltaDegrees = 0f;
            neutralCalibrated = true;
            pendingAutoCalibration = false;
            ForceNeutral();
        }

        [ContextMenu("Clear Phone Neutral Calibration")]
        public void ClearNeutralCalibration()
        {
            neutralCalibrated = false;
            pendingAutoCalibration = false;
            ForceNeutral();
        }

        private bool TryGetRawRoll(out float roll)
        {
            roll = 0f;
            if (trackedTarget == null || observerTransform == null)
                return false;

            Vector3 viewForward = observerTransform.forward;
            Vector3 referenceUp = Vector3.ProjectOnPlane(observerTransform.up, viewForward);
            Vector3 markerUp = Vector3.ProjectOnPlane(GetMarkerUpVector(), viewForward);
            if (referenceUp.sqrMagnitude <= 0.000001f || markerUp.sqrMagnitude <= 0.000001f)
                return false;

            referenceUp.Normalize();
            markerUp.Normalize();
            roll = Vector3.SignedAngle(referenceUp, markerUp, viewForward);
            return !float.IsNaN(roll) && !float.IsInfinity(roll);
        }

        private Vector3 GetMarkerUpVector()
        {
            switch (markerUpAxis)
            {
                case MarkerUpAxis.Right: return trackedTarget.right;
                case MarkerUpAxis.Down: return -trackedTarget.up;
                case MarkerUpAxis.Left: return -trackedTarget.right;
                default: return trackedTarget.up;
            }
        }

        private void ReturnToNeutral()
        {
            rollDeltaDegrees = 0f;
            if (IsWithinLostTrackingGrace())
            {
                // Do not inject a sudden neutral command for a one-frame target
                // drop. Hybrid input can continue with the last AR value or fall
                // back to MediaPipe once this grace period expires.
                steeringVelocity = 0f;
                return;
            }

            if (snapToNeutralWhenLost)
            {
                ForceNeutral();
                return;
            }

            steering = Mathf.MoveTowards(
                steering,
                0f,
                lostTargetReturnSpeed * Mathf.Max(0f, Time.unscaledDeltaTime));
            if (Mathf.Approximately(steering, 0f))
                steeringVelocity = 0f;
        }

        private void ForceNeutral()
        {
            steering = 0f;
            steeringVelocity = 0f;
            rollDeltaDegrees = 0f;
        }

        private bool IsWithinLostTrackingGrace()
        {
            return !targetTracked && neutralCalibrated &&
                Time.unscaledTime - lastValidPoseTime <= lostTrackingGraceSeconds;
        }

        private void OnVuforiaTargetStatusChanged(ObserverBehaviour behaviour, TargetStatus status)
        {
            SetTrackingState(IsUsableTrackingStatus(status.Status));
        }

        private void RefreshTrackingStateFromVuforia()
        {
            if (observerBehaviour == null)
                return;

            SetTrackingState(IsUsableTrackingStatus(observerBehaviour.TargetStatus.Status));
        }

        private void SetTrackingState(bool tracked)
        {
            if (targetTracked == tracked)
                return;

            targetTracked = tracked;
            if (tracked)
            {
                if (autoCalibrateOnFirstFound && !neutralCalibrated)
                {
                    pendingAutoCalibration = true;
                    autoCalibrateAt = Time.unscaledTime + autoCalibrationDelay;
                }
            }
            else
            {
                pendingAutoCalibration = false;
            }
        }

        private static bool IsUsableTrackingStatus(Status status)
        {
            return status == Status.TRACKED || status == Status.EXTENDED_TRACKED;
        }

        private void OnDisable()
        {
            if (observerBehaviour != null)
                observerBehaviour.OnTargetStatusChanged -= OnVuforiaTargetStatusChanged;

            targetTracked = false;
            pendingAutoCalibration = false;
            lastValidPoseTime = -999f;
            ForceNeutral();
            if (Active == this)
                Active = null;
        }

        private void OnValidate()
        {
            deadZoneDegrees = Mathf.Max(0f, deadZoneDegrees);
            fullSteeringAngleDegrees = Mathf.Max(deadZoneDegrees + 0.1f, fullSteeringAngleDegrees);
            smoothingTime = Mathf.Max(0f, smoothingTime);
            lostTrackingGraceSeconds = Mathf.Max(0f, lostTrackingGraceSeconds);
            lostTargetReturnSpeed = Mathf.Max(0.1f, lostTargetReturnSpeed);
        }
    }
}
