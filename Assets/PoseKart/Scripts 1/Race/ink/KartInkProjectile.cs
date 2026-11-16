using PoseKart.Vehicle;
using UnityEngine;

namespace PoseKart.Race
{
    /// <summary>
    /// Lightweight, swept, homing arcade ink projectile. Detects target hits
    /// directly instead of relying on high-speed OnTriggerEnter messages.
    /// Does not modify CarController, camera or other item prefabs.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class KartInkProjectile : MonoBehaviour
    {
        private CarController owner;
        private CarController target;
        private float speed;
        private float expiresAt;
        private float blindDuration;
        private float aiSteeringWobble;
        private float aiThrottleMultiplier;
        private Vector3 lastKnownTargetPoint;
        private float launchTime;
        private float trackingStrength;
        private float maximumTurnDegreesPerSecond;
        private float targetPredictionStrength;
        private float maximumPredictionTime;
        private Material visualMaterial;
        private bool configured;

        private const float HitRadius = 2.0f;

        public static bool Launch(CarController source, CarController victim,
            float shotSpeed, float lifetime, float duration, float aiWobble, float aiThrottle,
            GameObject customPrefab = null, Transform muzzlePoint = null,
            Vector3 requestedSpawnPosition = default,
            Quaternion requestedSpawnRotation = default,
            bool hasRequestedSpawnPose = false)
        {
            if (source == null || source.TargetBody == null ||
                victim == null || victim.TargetBody == null)
                return false;

            bool onlineRace = PoseKartNetworkItemBridge.IsOnlineRace;
            if (onlineRace)
            {
                Unity.Netcode.NetworkManager networkManager =
                    Unity.Netcode.NetworkManager.Singleton;

                if (networkManager == null ||
                    !networkManager.IsListening ||
                    !networkManager.IsServer)
                {
                    Debug.LogError(
                        "[KartInkProjectile] Online Ink activation rejected: " +
                        "the Server network is not listening.",
                        source
                    );
                    return false;
                }
            }

            if (customPrefab == null)
            {
                customPrefab = Resources.Load<GameObject>("OFFICAL_INK");
            }

            Vector3 origin;
            Quaternion initialRotation;

            bool acceptedRequestedPose = onlineRace &&
                hasRequestedSpawnPose &&
                IsFinite(requestedSpawnPosition) &&
                IsFinite(requestedSpawnRotation) &&
                Vector3.Distance(
                    requestedSpawnPosition,
                    source.transform.position) <= 8f;

            if (acceptedRequestedPose)
            {
                origin = requestedSpawnPosition;
                initialRotation = requestedSpawnRotation;
            }
            else if (muzzlePoint != null)
            {
                origin = muzzlePoint.position;
                Vector3 toVictim = (victim.TargetBody.worldCenterOfMass - origin).normalized;
                initialRotation = toVictim.sqrMagnitude > 0.001f ? Quaternion.LookRotation(toVictim) : muzzlePoint.rotation;
            }
            else
            {
                origin = source.TargetBody.worldCenterOfMass +
                    source.transform.forward * 1.6f + Vector3.up * 1.1f;
                initialRotation = source.transform.rotation;
            }

            GameObject shot;
            KartInkProjectile projectile;

            if (customPrefab != null)
            {
                shot = Instantiate(customPrefab, origin, initialRotation);
                shot.name = "Ink_CannonBall";
                projectile = shot.GetComponent<KartInkProjectile>();
                if (projectile == null && onlineRace)
                {
                    Debug.LogError(
                        "[KartInkProjectile] Online Ink prefab is missing " +
                        "KartInkProjectile.",
                        shot
                    );
                    Destroy(shot);
                    return false;
                }

                if (projectile == null)
                    projectile = shot.AddComponent<KartInkProjectile>();
                projectile.Configure(source, victim, shotSpeed, lifetime, duration, aiWobble, aiThrottle, hasCustomVisual: true);
            }
            else
            {
                if (onlineRace)
                {
                    Debug.LogError(
                        "[KartInkProjectile] Online Ink prefab is missing.",
                        source
                    );
                    return false;
                }

                shot = new GameObject("Ink_CannonBall");
                shot.transform.position = origin;
                shot.transform.rotation = initialRotation;
                projectile = shot.AddComponent<KartInkProjectile>();
                projectile.Configure(source, victim, shotSpeed, lifetime, duration, aiWobble, aiThrottle, hasCustomVisual: false);
            }

            // Preserve the visible owner's muzzle direction for the first
            // rendered frame. Homing guidance takes over on the next physics
            // tick, matching the missile's existing launch presentation.
            if (acceptedRequestedPose)
                shot.transform.rotation = initialRotation;

            if (onlineRace)
            {
                var netObj = shot.GetComponent<Unity.Netcode.NetworkObject>();
                var netTransform =
                    shot.GetComponent<Unity.Netcode.Components.NetworkTransform>();

                if (netObj == null || netTransform == null ||
                    !netObj.enabled || !netTransform.enabled)
                {
                    Debug.LogError(
                        "[KartInkProjectile] Online Ink prefab must have enabled " +
                        "NetworkObject and NetworkTransform.",
                        shot
                    );
                    Destroy(shot);
                    return false;
                }

                try
                {
                    if (!netObj.IsSpawned)
                        netObj.Spawn(true);

                    if (!netObj.IsSpawned)
                    {
                        Debug.LogError(
                            "[KartInkProjectile] Online Ink NetworkObject.Spawn " +
                            "did not produce a spawned object.",
                            shot
                        );
                        Destroy(shot);
                        return false;
                    }
                }
                catch (System.Exception exception)
                {
                    Debug.LogException(exception, shot);
                    Destroy(shot);
                    return false;
                }
            }

            // Caster Feedback: Ink wave burst from muzzlePoint (or rear exhaust fallback) + juicy "SPLAT!" sound
            Vector3 burstPos = acceptedRequestedPose
                ? origin
                : (muzzlePoint != null ? muzzlePoint.position : origin);
            KartParticleEffect.Burst(burstPos, new Color(0.14f, 0.04f, 0.22f, 0.95f), 32);
            KartParticleEffect.Burst(burstPos + Vector3.up * 0.2f, new Color(0.03f, 0.02f, 0.05f, 0.95f), 24);
            PlaySplatSound(burstPos);

            Debug.Log($"[Ink] LAUNCH HOMING {source.name} -> {victim.name} from {(muzzlePoint != null ? muzzlePoint.name : "CenterOfMass")}", source);
            return true;
        }
        private void Start()
        {
            // Re-apply the prefab visual state after the network clone has
            // completed its first frame. This only plays existing prefab VFX;
            // it does not create a duplicate particle effect.
            PlayPrefabVisualEffects();

            ParticleSystem[] systems =
                GetComponentsInChildren<ParticleSystem>(true);

            for (int i = 0; i < systems.Length; i++)
            {
                ParticleSystem ps = systems[i];

                if (ps == null ||
                    !ps.gameObject.activeInHierarchy)
                {
                    continue;
                }

                if (!ps.isPlaying)
                {
                    ps.Play(true);
                }
            }

            TrailRenderer[] trails =
                GetComponentsInChildren<TrailRenderer>(true);

            if (trails.Length == 0)
            {
                // Client clone không chạy Configure(),
                // nên tự tạo fallback trail ở đây.
                AddDarkTrail();
            }
            else
            {
                for (int i = 0; i < trails.Length; i++)
                {
                    if (trails[i] == null)
                        continue;

                    trails[i].Clear();
                    trails[i].emitting = true;
                }
            }
        }
        private void Awake()
        {
            PlayPrefabVisualEffects();
        }

        private void PlayPrefabVisualEffects()
        {
            ParticleSystem[] particles =
                GetComponentsInChildren<ParticleSystem>(true);

            foreach (ParticleSystem ps in particles)
            {
                if (ps == null)
                    continue;

                if (!ps.gameObject.activeSelf)
                    ps.gameObject.SetActive(true);

                ps.Play(true);
            }

            foreach (Renderer renderer in GetComponentsInChildren<Renderer>(true))
            {
                if (renderer != null)
                    renderer.enabled = true;
            }

            TrailRenderer[] trails =
                GetComponentsInChildren<TrailRenderer>(true);

            if (trails.Length == 0)
            {
                // Client clone không chạy Configure(),
                // nên tạo trail cosmetic ngay từ Awake.
                AddDarkTrail();
                return;
            }

            foreach (TrailRenderer trail in trails)
            {
                if (trail == null)
                    continue;

                trail.Clear();
                trail.emitting = true;
            }
        }
        private void Configure(CarController source, CarController victim,
            float shotSpeed, float lifetime, float duration, float aiWobble, float aiThrottle,
            bool hasCustomVisual)
        {
            owner = source;
            target = victim;
            speed = Mathf.Max(1f, shotSpeed);
            blindDuration = Mathf.Max(0.25f, duration);
            aiSteeringWobble = aiWobble;
            aiThrottleMultiplier = aiThrottle;

            launchTime = Time.time;
            lastKnownTargetPoint = GetAimPoint(victim);

            expiresAt = launchTime + Mathf.Max(0.5f, lifetime);
            // Match the homing missile's readable arcade guidance: smooth steering
            // with a turn-rate cap and a small amount of target leading.
            trackingStrength = 18f;
            maximumTurnDegreesPerSecond = 210f;
            targetPredictionStrength = 0.55f;
            maximumPredictionTime = 0.9f;

            Vector3 launchHeading = lastKnownTargetPoint - transform.position;
            if (launchHeading.sqrMagnitude > 0.0001f)
            {
                transform.rotation = Quaternion.LookRotation(
                    launchHeading.normalized,
                    Vector3.up);
            }

            if (!hasCustomVisual)
            {
                BuildVisual();
            }
            else
            {
                if (GetComponentInChildren<TrailRenderer>() == null)
                {
                    AddDarkTrail();
                }
            }

            // Ensure colliders are triggers
            foreach (Collider c in GetComponentsInChildren<Collider>())
            {
                if (c != null) c.isTrigger = true;
            }

            configured = true;
        }

        private void BuildVisual()
        {
            Shader shader = Shader.Find("Universal Render Pipeline/Lit");
            if (shader == null) shader = Shader.Find("Universal Render Pipeline/Unlit");
            if (shader == null) shader = Shader.Find("Unlit/Color");
            if (shader == null) shader = Shader.Find("Sprites/Default");
            if (shader != null)
            {
                visualMaterial = new Material(shader);
                visualMaterial.name = "CannonBall_Black_Runtime_Material";
                Color ink = new Color(0.05f, 0.055f, 0.065f, 1f);
                if (visualMaterial.HasProperty("_BaseColor")) visualMaterial.SetColor("_BaseColor", ink);
                if (visualMaterial.HasProperty("_Color")) visualMaterial.SetColor("_Color", ink);
                if (visualMaterial.HasProperty("_Metallic")) visualMaterial.SetFloat("_Metallic", 0.8f);
                if (visualMaterial.HasProperty("_Smoothness")) visualMaterial.SetFloat("_Smoothness", 0.6f);
            }

            GameObject blob = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            blob.name = "CannonBall_Mesh";
            blob.transform.SetParent(transform, false);
            blob.transform.localScale = Vector3.one * 0.72f;
            Collider collider = blob.GetComponent<Collider>();
            if (collider != null)
            {
                collider.isTrigger = true;
            }
            MeshRenderer renderer = blob.GetComponent<MeshRenderer>();
            if (renderer != null && visualMaterial != null)
                renderer.sharedMaterial = visualMaterial;

            AddDarkTrail();
        }

        private void AddDarkTrail()
        {
            TrailRenderer trail =
                GetComponent<TrailRenderer>();

            if (trail != null)
            {
                trail.Clear();
                trail.emitting = true;
                return;
            }

            trail =
                gameObject.AddComponent<TrailRenderer>();
            trail.time = 0.55f;
            trail.minVertexDistance = 0.1f;
            trail.startWidth = 0.42f;
            trail.endWidth = 0.02f;
            trail.startColor = new Color(0.04f, 0.04f, 0.06f, 0.95f);
            trail.endColor = new Color(0.02f, 0.02f, 0.03f, 0f);
            trail.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            trail.receiveShadows = false;

            Shader shader = Shader.Find("Universal Render Pipeline/Unlit");
            if (shader == null) shader = Shader.Find("Sprites/Default");
            if (shader != null)
            {
                Material trailMat = new Material(shader);
                Color ink = new Color(0.03f, 0.03f, 0.05f, 0.9f);
                if (trailMat.HasProperty("_BaseColor")) trailMat.SetColor("_BaseColor", ink);
                if (trailMat.HasProperty("_Color")) trailMat.SetColor("_Color", ink);
                trail.sharedMaterial = trailMat;
            }
        }
        private void OnEnable()
        {
            ParticleSystem[] particles =
                GetComponentsInChildren<ParticleSystem>(true);

            foreach (ParticleSystem ps in particles)
            {
                if (ps == null)
                    continue;

                if (!ps.gameObject.activeSelf)
                    ps.gameObject.SetActive(true);

                ps.Play(true);
            }

            TrailRenderer[] trails =
                GetComponentsInChildren<TrailRenderer>(true);

            foreach (TrailRenderer trail in trails)
            {
                if (trail == null)
                    continue;

                trail.Clear();
                trail.emitting = true;
            }
        }
        private static Vector3 GetAimPoint(CarController car)
        {
            return car.TargetBody != null
                ? car.TargetBody.worldCenterOfMass + Vector3.up * 0.25f
                : car.transform.position + Vector3.up;
        }

        private static bool IsFinite(Vector3 value)
        {
            return !float.IsNaN(value.x) && !float.IsInfinity(value.x) &&
                   !float.IsNaN(value.y) && !float.IsInfinity(value.y) &&
                   !float.IsNaN(value.z) && !float.IsInfinity(value.z);
        }

        private static bool IsFinite(Quaternion value)
        {
            return IsFinite(new Vector3(value.x, value.y, value.z)) &&
                   !float.IsNaN(value.w) && !float.IsInfinity(value.w);
        }

        private void FixedUpdate()
        {
            if (!configured) return;

            if (PoseKartNetworkItemBridge.IsOnlineRace && Unity.Netcode.NetworkManager.Singleton != null && !Unity.Netcode.NetworkManager.Singleton.IsServer)
                return;
            if (Time.time >= expiresAt || owner == null)
            {
                Destroy(gameObject);
                return;
            }

            bool isTargetValid = target != null && target.TargetBody != null &&
                (PoseKartNetworkItemBridge.IsOnlineRace ? target.gameObject.activeInHierarchy : target.isActiveAndEnabled);
            if (isTargetValid)
            {
                RaceParticipant racer = target.GetComponent<RaceParticipant>();
                if (racer == null || !racer.Finished)
                {
                    lastKnownTargetPoint = GetAimPoint(target);
                }
            }

            Vector3 from = transform.position;
            Vector3 currentDirection = transform.forward;
            if (currentDirection.sqrMagnitude < 0.0001f)
                currentDirection = lastKnownTargetPoint - from;
            if (currentDirection.sqrMagnitude < 0.0001f)
                currentDirection = Vector3.forward;
            currentDirection.Normalize();

            Vector3 desiredDirection = currentDirection;
            if (target != null && target.TargetBody != null)
            {
                Vector3 destination = PredictTargetPosition(from, lastKnownTargetPoint);
                Vector3 delta = destination - from;
                if (delta.sqrMagnitude > 0.0001f)
                    desiredDirection = delta.normalized;
            }
            else
            {
                Vector3 delta = lastKnownTargetPoint - from;
                if (delta.sqrMagnitude > 0.0001f)
                    desiredDirection = delta.normalized;
            }

            float turnBlend = 1f - Mathf.Exp(-trackingStrength * Time.fixedDeltaTime);
            Vector3 blendedDirection = Vector3.Slerp(
                currentDirection,
                desiredDirection,
                turnBlend).normalized;
            Vector3 flightDirection = Vector3.RotateTowards(
                currentDirection,
                blendedDirection,
                maximumTurnDegreesPerSecond * Mathf.Deg2Rad * Time.fixedDeltaTime,
                0f).normalized;

            if (flightDirection.sqrMagnitude < 0.0001f)
                flightDirection = desiredDirection;

            float travel = speed * Time.fixedDeltaTime;
            Vector3 nextPosition = from + flightDirection * travel;
            Vector3 actualFlightDirection = nextPosition - from;
            if (actualFlightDirection.sqrMagnitude > 0.0001f)
            {
                transform.SetPositionAndRotation(
                    nextPosition,
                    Quaternion.LookRotation(actualFlightDirection.normalized, Vector3.up));
            }

            bool hitProximity = target != null && target.TargetBody != null &&
                (DistancePointToSegmentSquared(
                    target.TargetBody.worldCenterOfMass,
                    from,
                    nextPosition) <= HitRadius * HitRadius);

            if (hitProximity)
            {
                Vector3 impactPoint = GetAimPoint(target);
                transform.position = impactPoint;

                if (PoseKartNetworkItemBridge.IsOnlineRace)
                {
                    if (isTargetValid)
                    {
                        var bridge = target.GetComponent<PoseKartNetworkItemBridge>();
                        if (bridge != null)
                        {
                            bridge.ServerApplyInkHit(
                                impactPoint,
                                blindDuration,
                                aiSteeringWobble,
                                aiThrottleMultiplier,
                                owner
                            );
                        }
                    }

                    if (Unity.Netcode.NetworkManager.Singleton != null && Unity.Netcode.NetworkManager.Singleton.IsServer)
                    {
                        var netObj = GetComponent<Unity.Netcode.NetworkObject>();
                        if (netObj != null && netObj.IsSpawned)
                        {
                            netObj.Despawn(true);
                            return;
                        }
                    }

                    Destroy(gameObject);
                    return;
                }

                bool applied = false;
                if (target != null && target.isActiveAndEnabled)
                {
                    applied = KartInkStatus.TryApply(target, blindDuration,
                        aiSteeringWobble, aiThrottleMultiplier, impactPoint);
                    Debug.Log($"[Ink] HOMING IMPACT {target.name} | applied={applied}", target);
                }

                PoseKart.Audio.AudioManager.PlayMissileImpact(impactPoint);
                KartParticleEffect.Burst(impactPoint,
                    applied ? new Color(0.05f, 0.06f, 0.1f, 1f)
                            : new Color(0.22f, 0.86f, 1f, 1f),
                    applied ? 32 : 18);

                Destroy(gameObject);
                return;
            }
        }

        private Vector3 PredictTargetPosition(Vector3 projectilePosition, Vector3 targetPosition)
        {
            if (targetPredictionStrength <= 0f || maximumPredictionTime <= 0f ||
                target == null || target.TargetBody == null)
                return targetPosition;

            Vector3 relative = targetPosition - projectilePosition;
            Vector3 targetVelocity = target.TargetBody.linearVelocity;
            float distance = relative.magnitude;
            if (distance <= 0.01f || targetVelocity.sqrMagnitude <= 0.0001f)
                return targetPosition;

            float interceptTime = distance / Mathf.Max(1f, speed);
            float a = Vector3.Dot(targetVelocity, targetVelocity) - speed * speed;
            float b = 2f * Vector3.Dot(relative, targetVelocity);
            float c = Vector3.Dot(relative, relative);

            if (Mathf.Abs(a) < 0.0001f)
            {
                if (Mathf.Abs(b) > 0.0001f)
                    interceptTime = -c / b;
            }
            else
            {
                float discriminant = b * b - 4f * a * c;
                if (discriminant >= 0f)
                {
                    float root = Mathf.Sqrt(discriminant);
                    float t0 = (-b - root) / (2f * a);
                    float t1 = (-b + root) / (2f * a);
                    if (t0 > 0f && t1 > 0f)
                        interceptTime = Mathf.Min(t0, t1);
                    else if (t0 > 0f)
                        interceptTime = t0;
                    else if (t1 > 0f)
                        interceptTime = t1;
                }
            }

            if (float.IsNaN(interceptTime) || float.IsInfinity(interceptTime) || interceptTime < 0f)
                interceptTime = distance / Mathf.Max(1f, speed);

            interceptTime = Mathf.Clamp(
                interceptTime * targetPredictionStrength,
                0f,
                maximumPredictionTime);
            return targetPosition + targetVelocity * interceptTime;
        }

        private static float DistancePointToSegmentSquared(
            Vector3 point,
            Vector3 segmentStart,
            Vector3 segmentEnd)
        {
            Vector3 segment = segmentEnd - segmentStart;
            float lengthSquared = segment.sqrMagnitude;
            if (lengthSquared <= 0.0001f)
                return (point - segmentStart).sqrMagnitude;

            float t = Mathf.Clamp01(
                Vector3.Dot(point - segmentStart, segment) / lengthSquared);
            Vector3 closest = segmentStart + segment * t;
            return (point - closest).sqrMagnitude;
        }

        private static AudioClip splatClip;
        private static void PlaySplatSound(Vector3 position)
        {
            if (splatClip == null)
            {
                int sampleRate = 44100;
                float duration = 0.16f;
                int count = Mathf.CeilToInt(sampleRate * duration);
                float[] samples = new float[count];

                for (int i = 0; i < count; i++)
                {
                    float t = (float)i / sampleRate;
                    float progress = t / duration;
                    // Downward frequency sweep from 360Hz down to 65Hz (gooey splat)
                    float freq = Mathf.Lerp(360f, 65f, progress);
                    float noise = (Random.value * 2f - 1f) * 0.22f;
                    float envelope = Mathf.Sin(progress * Mathf.PI) * Mathf.Clamp01(1f - progress * 0.75f);
                    samples[i] = (Mathf.Sin(2f * Mathf.PI * freq * t) + noise) * envelope * 0.85f;
                }

                splatClip = AudioClip.Create("Ink_Splat_Procedural", count, 1, sampleRate, false);
                splatClip.SetData(samples, 0);
            }

            AudioSource.PlayClipAtPoint(splatClip, position, 0.9f);
        }

        private void OnDestroy()
        {
            if (visualMaterial != null)
                Destroy(visualMaterial);
        }
    }
}
