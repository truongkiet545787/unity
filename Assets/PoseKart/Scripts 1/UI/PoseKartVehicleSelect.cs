
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using UnityEngine.SceneManagement;
using System.Collections;
using PoseKart.Vehicle;

namespace PoseKart.UI
{
    public sealed class PoseKartVehicleSelect : MonoBehaviour
    {

        private const string DefaultTargetScene = "PoseKart_OnlineLobby";

        [Header("Scene Transition")]
        [SerializeField] private string targetScene = DefaultTargetScene;

        [Header("Preview")]
        [SerializeField] private PoseKartVehiclePaint preview;
        [Header("Default Panels")]
        [SerializeField] private GameObject controlGuidePanel;
        [Header("Labels")]
        [SerializeField] private Text vehicleName;
        [SerializeField] private Text colorName;

        [Header("Buttons")]
        [SerializeField] private Button previousVehicle;
        [SerializeField] private Button nextVehicle;
        [SerializeField] private Button previousColor;
        [SerializeField] private Button nextColor;
        [SerializeField] private Button startRace;

        [Header("Vehicle Change Animation")]
        [Tooltip("How far the preview platform and vehicle lower before swapping models.")]
        [SerializeField, Min(0f)] private float vehicleChangeDropDistance = 3.4f;
        [Tooltip("Total time for the old vehicle to drop and the hydraulic lift to shoot the new one up.")]
        [SerializeField, Min(0.1f)] private float vehicleChangeDuration = 0.68f;
        [SerializeField, Min(0f)] private float vehicleChangeHoldDuration = 0.04f;
        [Tooltip("Vertical launch height above the platform before free-fall.")]
        [SerializeField, Min(0f)] private float vehicleArrivalHopHeight = 0.90f;
        [Tooltip("Shorter duration gives stronger gravitational acceleration so the kart feels heavy.")]
        [SerializeField, Min(0.05f)] private float vehicleArrivalFallDuration = 0.25f;

        [Header("Heavy Touchdown Feel")]
        [SerializeField, Min(0.05f)] private float landingSettleDuration = 0.32f;
        [Tooltip("How far the hydraulic platform compresses downward under the falling kart's weight.")]
        [SerializeField, Range(0f, 0.35f)] private float landingPlatformSink = 0.11f;
        [SerializeField, Range(0f, 0.25f)] private float landingSquashY = 0.10f;
        [SerializeField, Range(0f, 15f)] private float launchNoseUpDegrees = 6f;
        [SerializeField, Range(0f, 12f)] private float landingNoseDipDegrees = 4.5f;
        [SerializeField, Range(0f, 0.15f)] private float landingCameraImpulse = 0.045f;
        [SerializeField] private bool emitLandingDust = true;
        [SerializeField] private AudioSource landingAudioSource;
        [SerializeField] private AudioClip landingImpactClip;

        private int selectedVehicle;
        private int selectedColor;

        private bool started;
        private bool listenersBound;
        private bool raceLoading;
        private Coroutine vehicleChangeRoutine;
        private Vector3 previewBaseLocalPosition;
        private Quaternion previewBaseLocalRotation = Quaternion.identity;
        private Vector3 previewBaseLocalScale = Vector3.one;
        private bool previewBasePositionCached;
        private Transform replacableSpinner;
        private Vector3 spinnerBaseWorldPosition;
        private bool spinnerBasePositionCached;

        public void Configure(
            PoseKartVehiclePaint paint,
            Text vehicleLabel,
            Text colorLabel,
            Button vehicleLeft,
            Button vehicleRight,
            Button colorLeft,
            Button colorRight,
            Button start)
        {
            UnbindButtons();

            preview = paint;
            vehicleName = vehicleLabel;
            colorName = colorLabel;

            previousVehicle = vehicleLeft;
            nextVehicle = vehicleRight;
            previousColor = colorLeft;
            nextColor = colorRight;
            startRace = start;

            // Also works if Configure is called after Start.
            if (started)
                TryInitialize();
        }

        private void Start()
        {
            started = true;

            // The current game instance owns its own selection. PlayerPrefs is
            // used only if the player has not chosen a vehicle this run.
            PoseKartLocalVehicleSelection.Get(
                out selectedVehicle, out selectedColor);

            TryInitialize();
        }

        private void TryInitialize()
        {
            if (preview == null ||
                vehicleName == null ||
                colorName == null ||
                previousVehicle == null ||
                nextVehicle == null ||
                previousColor == null ||
                nextColor == null ||
                startRace == null)
            {
                Debug.LogError(
                    "[PoseKartVehicleSelect] Missing Inspector references. " +
                    "Check Preview, both Text labels and all five Buttons. " +
                    "If another script calls Configure(), check the objects passed into it.",
                    this);

                return;
            }

            if (preview.VehicleCount <= 0 || preview.ColorCount <= 0)
            {
                Debug.LogError(
                    "[PoseKartVehicleSelect] Preview has no available vehicles or colors.",
                    preview);

                return;
            }

            CachePreviewPosition();

            selectedVehicle = Mathf.Clamp(
                selectedVehicle, 0, preview.VehicleCount - 1);

            selectedColor = Mathf.Clamp(
                selectedColor, 0, preview.ColorCount - 1);

            if (!listenersBound)
            {
                previousVehicle.onClick.AddListener(PreviousVehicle);
                nextVehicle.onClick.AddListener(NextVehicle);

                previousColor.onClick.AddListener(PreviousColor);
                nextColor.onClick.AddListener(NextColor);

                startRace.onClick.AddListener(StartRace);

                listenersBound = true;
            }

            Refresh();

            // Build the graphics settings entry on this scene's existing Canvas.
            // The helper is idempotent, so re-initializing Vehicle Select cannot
            // create duplicate panels or buttons.
            PoseKartGraphicsSettingsUI.AttachToCanvas(GetComponent<Canvas>());

            // Khi vừa vào scene, hiển thị preview xe và ẩn bảng hướng dẫn.
            if (preview != null)
                preview.gameObject.SetActive(true);

            if (controlGuidePanel != null)
                controlGuidePanel.SetActive(false);
            // Khi vào màn chọn xe bằng tay cầm,
            // tự focus vào nút đổi xe bên phải.
            if (EventSystem.current != null &&
                EventSystem.current.currentSelectedGameObject == null)
            {
                EventSystem.current.SetSelectedGameObject(
                    nextVehicle.gameObject
                );
            }
        }

        private void PreviousVehicle()
        {
            if (preview == null || preview.VehicleCount <= 0)
                return;

            if (vehicleChangeRoutine != null)
                return;

            int nextVehicle =
                (selectedVehicle + preview.VehicleCount - 1)
                % preview.VehicleCount;

            ChangeVehicle(nextVehicle);
        }

        private void NextVehicle()
        {
            if (preview == null || preview.VehicleCount <= 0)
                return;

            if (vehicleChangeRoutine != null)
                return;

            int nextVehicle =
                (selectedVehicle + 1) % preview.VehicleCount;

            ChangeVehicle(nextVehicle);
        }

        private void ChangeVehicle(int nextVehicle)
        {
            if (nextVehicle == selectedVehicle)
                return;

            selectedVehicle = Mathf.Clamp(nextVehicle, 0, preview.VehicleCount - 1);
            RefreshLabels();
            vehicleChangeRoutine = StartCoroutine(AnimateVehicleChange());
        }

        private void PreviousColor()
        {
            if (preview == null || preview.ColorCount <= 0)
                return;

            if (vehicleChangeRoutine != null)
                return;

            selectedColor =
                (selectedColor + preview.ColorCount - 1)
                % preview.ColorCount;

            Refresh();
        }

        private void NextColor()
        {
            if (preview == null || preview.ColorCount <= 0)
                return;

            if (vehicleChangeRoutine != null)
                return;

            selectedColor =
                (selectedColor + 1) % preview.ColorCount;

            Refresh();
        }

        private void Refresh()
        {
            if (preview == null || vehicleName == null || colorName == null)
                return;

            preview.Apply(selectedVehicle, selectedColor);

            RefreshLabels();
        }

        private void RefreshLabels()
        {
            if (preview == null || vehicleName == null || colorName == null)
                return;

            vehicleName.text =
                "TYPE  /  " +
                PoseKartVehiclePaint.VehicleNames[selectedVehicle];

            colorName.text =
                "COLOR  /  " +
                preview.GetColorName(selectedColor);
        }

        private void CachePreviewPosition()
        {
            if (preview == null || previewBasePositionCached)
            {
                ResolveSpinner();
                return;
            }

            previewBaseLocalPosition = preview.transform.localPosition;
            previewBaseLocalRotation = preview.transform.localRotation;
            previewBaseLocalScale = preview.transform.localScale;
            previewBasePositionCached = true;
            ResolveSpinner();
        }

        private void ResolveSpinner()
        {
            if (replacableSpinner == null)
            {
                GameObject spinnerObject = GameObject.Find("ReplacableSpinner");
                if (spinnerObject != null)
                    replacableSpinner = spinnerObject.transform;
            }

            if (replacableSpinner != null && !spinnerBasePositionCached)
            {
                spinnerBaseWorldPosition = replacableSpinner.position;
                spinnerBasePositionCached = true;
            }
        }

        private IEnumerator AnimateVehicleChange()
        {
            CachePreviewPosition();

            VehiclePreviewRotator rotator = null;
            if (replacableSpinner != null)
                rotator = replacableSpinner.GetComponent<VehiclePreviewRotator>();
            if (rotator == null && preview != null)
                rotator = preview.GetComponentInParent<VehiclePreviewRotator>();
            rotator?.SetRotation(false);

            bool isChildOfSpinner = preview != null && replacableSpinner != null &&
                preview.transform.IsChildOf(replacableSpinner);

            float dropDuration = Mathf.Max(0.06f, vehicleChangeDuration * 0.45f);
            float riseDuration = Mathf.Max(0.08f, vehicleChangeDuration * 0.55f);

            // 1. Drop platform + old vehicle down out of sight (heavy EaseIn).
            yield return AnimatePhase(
                dropDuration,
                t =>
                {
                    float easeIn = t * t;
                    SetPlatformAndHop(
                        vehicleChangeDropDistance * easeIn,
                        0f,
                        0f,
                        Vector3.one,
                        isChildOfSpinner);
                });

            // 2. Swap vehicle while hidden below.
            preview.Apply(selectedVehicle, selectedColor);

            if (vehicleChangeHoldDuration > 0f)
                yield return new WaitForSecondsRealtime(vehicleChangeHoldDuration);

            // 3. Hydraulic lift rockets up (fast EaseOut) and launches new vehicle above it with slight nose-up & stretch.
            yield return AnimatePhase(
                riseDuration,
                t =>
                {
                    float spinnerEase = 1f - Mathf.Pow(1f - t, 3f);
                    float carEase = 1f - Mathf.Pow(1f - t, 2.2f);
                    float spinnerDrop = vehicleChangeDropDistance * (1f - spinnerEase);

                    // Compute car world height above its resting height so child scale (e.g. 200x parent) stays accurate.
                    float baseWorldY = -spinnerDrop;
                    float targetPeakWorldY = vehicleArrivalHopHeight;
                    float currentWorldY = Mathf.LerpUnclamped(-vehicleChangeDropDistance, targetPeakWorldY, carEase);
                    float hopAbovePlatform = currentWorldY - baseWorldY;

                    float stretch = Mathf.Sin(t * Mathf.PI) * 0.045f;
                    float pitch = -launchNoseUpDegrees * Mathf.Sin(t * Mathf.PI * 0.85f);
                    Vector3 scale = new Vector3(1f - stretch * 0.4f, 1f + stretch, 1f - stretch * 0.4f);

                    SetPlatformAndHop(
                        spinnerDrop,
                        hopAbovePlatform,
                        pitch,
                        scale,
                        isChildOfSpinner);
                });

            // 4. Heavy gravitational free-fall onto the platform (cap floaty legacy duration so fall feels heavy).
            float startFallPitch = -launchNoseUpDegrees * 0.45f;
            float impactPitch = landingNoseDipDegrees * 0.6f;
            float fallDuration = Mathf.Clamp(vehicleArrivalFallDuration, 0.05f, 0.26f);
            yield return AnimatePhase(
                fallDuration,
                t =>
                {
                    float gravityCurve = Mathf.Pow(t, 2.25f);
                    float hopAbovePlatform = Mathf.LerpUnclamped(vehicleArrivalHopHeight, 0f, gravityCurve);
                    float pitch = Mathf.Lerp(startFallPitch, impactPitch, gravityCurve);
                    float airStretch = t * 0.03f;
                    Vector3 scale = new Vector3(1f - airStretch * 0.35f, 1f + airStretch, 1f - airStretch * 0.35f);

                    SetPlatformAndHop(
                        0f,
                        hopAbovePlatform,
                        pitch,
                        scale,
                        isChildOfSpinner);
                });

            // 5. Heavy touchdown: hydraulic platform sinks under weight, body squashes + pitches, dust & camera thud.
            TriggerTouchdownEffects();

            UnityEngine.Camera cam = UnityEngine.Camera.main;
            Vector3 baseCamPos = cam != null ? cam.transform.position : Vector3.zero;

            yield return AnimatePhase(
                Mathf.Max(0.05f, landingSettleDuration),
                t =>
                {
                    // Single heavily damped compression pulse: peaks fast at ~0.12s, zero rubbery bounce.
                    float envelope = Mathf.Sin(t * Mathf.PI) * Mathf.Exp(-3.5f * t);
                    float platformSink = landingPlatformSink * envelope * 2.1f;

                    float squash = Mathf.Sin(t * Mathf.PI) * Mathf.Exp(-4.2f * t) * landingSquashY * 2.1f;
                    float widthExpand = 1f + squash * 0.55f;
                    Vector3 scale = new Vector3(widthExpand, Mathf.Max(0.75f, 1f - squash), widthExpand);

                    float dipEnvelope = Mathf.Sin(t * Mathf.PI) * Mathf.Exp(-3.8f * t) * 1.9f;
                    float pitch = landingNoseDipDegrees * dipEnvelope;

                    SetPlatformAndHop(
                        platformSink,
                        0f,
                        pitch,
                        scale,
                        isChildOfSpinner);

                    if (cam != null && landingCameraImpulse > 0f)
                    {
                        float camEnvelope = Mathf.Sin(t * Mathf.PI * 2.5f) * Mathf.Exp(-9f * t);
                        cam.transform.position = baseCamPos + Vector3.down * (landingCameraImpulse * camEnvelope);
                    }
                });

            if (cam != null)
                cam.transform.position = baseCamPos;

            RestoreRestPose();
            rotator?.SetRotation(true);
            vehicleChangeRoutine = null;
        }

        private IEnumerator AnimatePhase(float duration, System.Action<float> onTick)
        {
            float elapsed = 0f;
            while (elapsed < duration)
            {
                elapsed += Time.unscaledDeltaTime;
                onTick?.Invoke(Mathf.Clamp01(elapsed / duration));
                yield return null;
            }
            onTick?.Invoke(1f);
        }

        private void SetPlatformAndHop(
            float spinnerDropMeters,
            float worldHopAbovePlatformMeters,
            float pitchDegrees,
            Vector3 scaleMultiplier,
            bool isChildOfSpinner)
        {
            if (replacableSpinner != null && spinnerBasePositionCached)
            {
                replacableSpinner.position = spinnerBaseWorldPosition + Vector3.down * spinnerDropMeters;
            }

            if (preview != null)
            {
                if (isChildOfSpinner && preview.transform.parent != null)
                {
                    Vector3 localHop = preview.transform.parent.InverseTransformVector(Vector3.up * worldHopAbovePlatformMeters);
                    preview.transform.localPosition = previewBaseLocalPosition + localHop;
                }
                else
                {
                    Vector3 localHop = preview.transform.parent != null
                        ? preview.transform.parent.InverseTransformVector(Vector3.up * (worldHopAbovePlatformMeters - spinnerDropMeters))
                        : Vector3.up * (worldHopAbovePlatformMeters - spinnerDropMeters);
                    preview.transform.localPosition = previewBaseLocalPosition + localHop;
                }

                preview.transform.localRotation = previewBaseLocalRotation * Quaternion.AngleAxis(pitchDegrees, Vector3.right);
                preview.transform.localScale = Vector3.Scale(previewBaseLocalScale, scaleMultiplier);
            }
        }

        private void RestoreRestPose()
        {
            if (replacableSpinner != null && spinnerBasePositionCached)
            {
                replacableSpinner.position = spinnerBaseWorldPosition;
            }

            if (preview != null)
            {
                preview.transform.localPosition = previewBaseLocalPosition;
                preview.transform.localRotation = previewBaseLocalRotation;
                preview.transform.localScale = previewBaseLocalScale;
            }
        }

        private void TriggerTouchdownEffects()
        {
            if (emitLandingDust && preview != null)
            {
                Vector3 contactPoint = replacableSpinner != null
                    ? replacableSpinner.position + Vector3.up * 0.08f
                    : preview.transform.position;
                KartParticleEffect.Burst(contactPoint, new Color(0.84f, 0.80f, 0.72f, 0.50f), 14);
            }

            if (landingAudioSource != null && landingImpactClip != null)
            {
                landingAudioSource.PlayOneShot(landingImpactClip);
            }
        }

        private void StartRace()
        {
            if (raceLoading)
                return;

            string sceneToLoad = string.IsNullOrEmpty(targetScene) ? DefaultTargetScene : targetScene;

            if (!Application.CanStreamedLevelBeLoaded(sceneToLoad))
            {
                if (vehicleName != null)
                    vehicleName.text =
                        sceneToLoad + " is not in Build Settings";

                return;
            }

            raceLoading = true;

            // Commit BEFORE scene load. A shared PlayerPrefs store in multiple
            // editor players must not overwrite this running player's choice.
            PoseKartLocalVehicleSelection.Choose(selectedVehicle, selectedColor);
            Debug.Log($"[VehicleSelect] LOCAL CHOICE committed: vehicle={selectedVehicle}, color={selectedColor}", this);

            // Remember for next game launch (not the live online sync source).
            PlayerPrefs.SetInt(
                PoseKartVehiclePaint.VehiclePreferenceKey,
                selectedVehicle);

            PlayerPrefs.SetInt(
                PoseKartVehiclePaint.ColorPreferenceKey,
                selectedColor);

            PlayerPrefs.Save();

            if (Unity.Netcode.NetworkManager.Singleton != null &&
                Unity.Netcode.NetworkManager.Singleton.IsListening &&
                Unity.Netcode.NetworkManager.Singleton.IsServer)
            {
                Unity.Netcode.NetworkManager.Singleton.SceneManager.LoadScene(
                    sceneToLoad,
                    LoadSceneMode.Single);
            }
            else
            {
                SceneManager.LoadScene(sceneToLoad);
            }
        }

        private void UnbindButtons()
        {
            if (!listenersBound)
                return;

            if (previousVehicle != null)
                previousVehicle.onClick.RemoveListener(PreviousVehicle);

            if (nextVehicle != null)
                nextVehicle.onClick.RemoveListener(NextVehicle);

            if (previousColor != null)
                previousColor.onClick.RemoveListener(PreviousColor);

            if (nextColor != null)
                nextColor.onClick.RemoveListener(NextColor);

            if (startRace != null)
                startRace.onClick.RemoveListener(StartRace);

            listenersBound = false;
        }

        private void OnDestroy()
        {
            if (vehicleChangeRoutine != null)
                StopCoroutine(vehicleChangeRoutine);

            UnbindButtons();
        }
    }
}
