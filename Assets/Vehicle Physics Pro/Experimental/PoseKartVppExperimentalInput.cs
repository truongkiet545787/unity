using UnityEngine;
using UnityEngine.InputSystem;
using VehiclePhysics;

namespace PoseKart.Experimental
{
    /// <summary>
    /// Test-only keyboard bridge for the isolated VPP experiment.
    /// It bypasses project axis configuration and feeds WASD directly into VPP's external inputs.
    /// </summary>
    [DisallowMultipleComponent]
    [RequireComponent(typeof(VPStandardInput))]
    public sealed class PoseKartVppExperimentalInput : MonoBehaviour
    {
        [SerializeField, Min(0.1f)] private float steeringResponse = 8f;
        [SerializeField, Min(0f)] private float autoStartDuration = 1f;

        private VPStandardInput vppInput;
        private float ignitionTimer;

        private void Awake()
        {
            vppInput = GetComponent<VPStandardInput>();
        }

        private void OnEnable()
        {
            if (vppInput == null)
            {
                vppInput = GetComponent<VPStandardInput>();
            }

            if (vppInput == null)
            {
                return;
            }

            // Keep VPP's own input path enabled. The external values below are
            // additive/overridable inputs in VPStandardInput; disabling the
            // input channels also disables the channel that consumes them in
            // some VPP builds.
            ignitionTimer = 0f;
            vppInput.externalIgnition = VPStandardInput.IgnitionKey.Start;
        }

        private void Update()
        {
            if (vppInput == null)
            {
                return;
            }

            Keyboard keyboard = Keyboard.current;
            ignitionTimer += Time.unscaledDeltaTime;

            if (keyboard == null)
            {
                vppInput.externalIgnition = ignitionTimer < autoStartDuration
                    ? VPStandardInput.IgnitionKey.Start
                    : VPStandardInput.IgnitionKey.AccOn;
                return;
            }

            float targetSteer = 0f;
            if (keyboard.aKey.isPressed || keyboard.leftArrowKey.isPressed)
            {
                targetSteer -= 1f;
            }

            if (keyboard.dKey.isPressed || keyboard.rightArrowKey.isPressed)
            {
                targetSteer += 1f;
            }

            bool accelerate = keyboard.wKey.isPressed || keyboard.upArrowKey.isPressed;
            bool brake = keyboard.sKey.isPressed || keyboard.downArrowKey.isPressed;

            vppInput.externalSteer = Mathf.MoveTowards(
                vppInput.externalSteer,
                targetSteer,
                steeringResponse * Time.deltaTime);
            vppInput.externalThrottle = accelerate ? 1f : 0f;
            vppInput.externalBrake = brake ? 1f : 0f;
            // Holding W also requests the starter, so the test scene works
            // without requiring the VPP demo's separate K ignition key.
            bool startEngine = accelerate || keyboard.kKey.isPressed || ignitionTimer < autoStartDuration;
            vppInput.externalIgnition = startEngine
                ? VPStandardInput.IgnitionKey.Start
                : VPStandardInput.IgnitionKey.AccOn;
        }

        private void OnDisable()
        {
            if (vppInput == null)
            {
                return;
            }

            vppInput.externalSteer = 0f;
            vppInput.externalThrottle = 0f;
            vppInput.externalBrake = 0f;
            vppInput.externalIgnition = VPStandardInput.IgnitionKey.Off;
        }
    }
}
