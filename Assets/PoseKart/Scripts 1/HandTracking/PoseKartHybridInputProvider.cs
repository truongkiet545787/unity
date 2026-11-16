using PoseKart.Vehicle;
using Unity.Netcode;
using UnityEngine;
using UnityEngine.InputSystem;

namespace PoseKart.Input
{
    /// <summary>
    /// Composite local-player input: phone/Vuforia supplies steering while the
    /// existing hand provider continues to supply throttle, brake, boost and drift.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class PoseKartHybridInputProvider : MonoBehaviour, ICarInputProvider, IKartGestureInput
    {
        [Header("Input Sources")]
        [Tooltip("Existing component implementing ICarInputProvider, normally PoseKartHandInputProvider.")]
        [SerializeField] private MonoBehaviour handInputSource;
        [Tooltip("Used as keyboard fallback for throttle/brake/drift and as the final steering fallback when AR tracking is unavailable.")]
        [SerializeField] private KeyboardInputProvider keyboardFallback;
        [Tooltip("Scene-level ImageTarget steering source. Online player prefabs cannot serialize this scene reference, so it may be auto-resolved.")]
        [SerializeField] private PoseKartPhoneWheelSteering phoneSteering;

        [Header("Vehicle")]
        [SerializeField] private CarController carController;
        [SerializeField] private NetworkObject networkObject;

        [Header("Activation")]
        [SerializeField] private bool autoAssignToCar = true;
        [SerializeField] private bool onlyWhileHandControlModeIsSelected = true;
        [SerializeField] private bool requireLocalNetworkOwner = true;
        [SerializeField] private bool restorePreviousProviderOnDisable = true;

        [Header("Runtime Debug (Read Only)")]
        [SerializeField] private bool localInputAuthority;
        [SerializeField] private bool sourcesConfigured;
        [SerializeField] private bool assignedToCar;
        [SerializeField] private bool usingKeyboardFallback;

        private ICarInputProvider handInput;
        private IKartGestureInput handGestures;
        private MonoBehaviour previousProvider;

        public float Steering
        {
            get
            {
                if (!IsInputValid)
                    return 0f;

                // Vuforia is the primary steering source. MediaPipe steering is
                // used only after AR tracking is unavailable, never blended with
                // it, so the two sources cannot fight each other.
                if (phoneSteering != null && phoneSteering.IsSteeringAvailable)
                    return phoneSteering.Steering;

                return HandInputValid ? handInput.Steering : 0f;
            }
        }

        public float Throttle => IsInputValid
            ? Mathf.Clamp01(HandInputValid ? handInput.Throttle : KeyboardThrottle)
            : 0f;
        public float Brake => IsInputValid
            ? Mathf.Clamp01(HandInputValid ? handInput.Brake : KeyboardBrake)
            : 0f;
        public bool Boost => IsInputValid && HandInputValid && handInput.Boost;
        public bool Drift => IsInputValid &&
            (HandInputValid
                ? handGestures != null && handGestures.Drift
                : keyboardFallback is IKartGestureInput keyboardGestures && keyboardGestures.Drift);
        public bool IsInputValid =>
            isActiveAndEnabled && CanUseLocalInput &&
            ((phoneSteering != null && phoneSteering.IsSteeringAvailable) ||
             HandInputValid || KeyboardFallbackAvailable);

        public bool IsConfigured => handInput != null && phoneSteering != null && carController != null;
        public bool CanUseLocalInput => HasLocalInputAuthority();
        public PoseKartPhoneWheelSteering PhoneSteering => phoneSteering;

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
            TryAssignToCar();
        }

        private void Start()
        {
            ResolveReferences();
            TryAssignToCar();
        }

        private void LateUpdate()
        {
            ResolveReferences();
            localInputAuthority = HasLocalInputAuthority();
            sourcesConfigured = IsConfigured;
            assignedToCar = carController != null && carController.InputProviderSource == this;
            usingKeyboardFallback = !HandInputValid && KeyboardFallbackAvailable;

            if (autoAssignToCar && ShouldBeActiveInput() && !assignedToCar)
                AssignToCar();
        }

        public bool AssignToCar()
        {
            ResolveReferences();
            if (!IsConfigured || !HasLocalInputAuthority())
                return false;

            if (onlyWhileHandControlModeIsSelected &&
                PoseKartHandInputSwitcher.GlobalMode != PoseKartInputMode.HandControl)
            {
                return false;
            }

            if (carController.InputProviderSource != this && previousProvider == null)
                previousProvider = carController.InputProviderSource;

            carController.SetInputProvider(this);
            assignedToCar = carController.InputProviderSource == this;
            return assignedToCar;
        }

        public void SetPhoneSteering(PoseKartPhoneWheelSteering source)
        {
            phoneSteering = source;
            sourcesConfigured = IsConfigured;
        }

        public void SetHandInputSource(MonoBehaviour source)
        {
            handInputSource = source;
            CacheHandInterfaces();
            sourcesConfigured = IsConfigured;
        }

        private void TryAssignToCar()
        {
            if (autoAssignToCar && ShouldBeActiveInput())
                AssignToCar();
        }

        private bool ShouldBeActiveInput()
        {
            if (!HasLocalInputAuthority())
                return false;

            return !onlyWhileHandControlModeIsSelected ||
                PoseKartHandInputSwitcher.GlobalMode == PoseKartInputMode.HandControl;
        }

        private bool HasLocalInputAuthority()
        {
            if (!requireLocalNetworkOwner)
                return true;

            if (networkObject == null)
                return true;

            NetworkManager manager = NetworkManager.Singleton;
            if (manager == null || !manager.IsListening)
                return true;

            return networkObject.IsSpawned &&
                   networkObject.IsPlayerObject &&
                   networkObject.IsOwner;
        }

        private void ResolveReferences()
        {
            if (carController == null)
                carController = GetComponent<CarController>();
            if (networkObject == null)
                networkObject = GetComponent<NetworkObject>();
            if (handInputSource == null)
                handInputSource = GetComponent<PoseKartHandInputProvider>();
            if (keyboardFallback == null)
                keyboardFallback = GetComponent<KeyboardInputProvider>();
            CacheHandInterfaces();

            if (phoneSteering == null)
            {
                phoneSteering = PoseKartPhoneWheelSteering.Active;
                if (phoneSteering == null)
                    phoneSteering = FindFirstObjectByType<PoseKartPhoneWheelSteering>();
            }

            localInputAuthority = HasLocalInputAuthority();
            sourcesConfigured = IsConfigured;
        }

        private void CacheHandInterfaces()
        {
            handInput = handInputSource as ICarInputProvider;
            handGestures = handInputSource as IKartGestureInput;
        }

        private bool HandInputValid => handInput != null && handInput.IsInputValid;
        private bool KeyboardFallbackAvailable => keyboardFallback != null && Keyboard.current != null;
        private float KeyboardThrottle => KeyboardFallbackAvailable ? keyboardFallback.Throttle : 0f;
        private float KeyboardBrake => KeyboardFallbackAvailable ? keyboardFallback.Brake : 0f;

        private void OnDisable()
        {
            if (restorePreviousProviderOnDisable &&
                carController != null &&
                carController.InputProviderSource == this &&
                previousProvider != null)
            {
                carController.SetInputProvider(previousProvider);
            }

            assignedToCar = false;
        }

        private void OnValidate()
        {
            if (handInputSource != null && !(handInputSource is ICarInputProvider))
            {
                Debug.LogError(
                    $"{nameof(handInputSource)} must implement {nameof(ICarInputProvider)}.",
                    this);
            }
        }
    }
}
