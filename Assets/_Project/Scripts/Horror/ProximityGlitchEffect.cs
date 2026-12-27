using UnityEngine;
using DeadSignal.AI;
using DeadSignal.Audio;
using DeadSignal.Core;
using DeadSignal.Player;

namespace DeadSignal.Horror
{
    /// <summary>
    /// Diegetic wall-penetrating danger feedback: scales radio static crackle
    /// and modulates flashlight flicker intensity based on Stalker proximity.
    /// </summary>
    public class ProximityGlitchEffect : MonoBehaviour
    {
        private const string FlickerChannel = "proximity_glitch";

        [Header("Proximity Thresholds")]
        [SerializeField, Tooltip("Distance (meters) where radio static and flashlight glitches begin.")]
        private float warningRadius = 15.0f;

        [SerializeField, Tooltip("Distance (meters) where static and glitch modulation reach full strength.")]
        private float criticalRadius = 4.0f;

        [Header("Intensity")]
        [SerializeField, Range(0f, 1f), Tooltip("Maximum radio static crackle volume at critical distance.")]
        private float maxStaticVolume = 0.42f;

        [SerializeField, Range(0.1f, 1f), Tooltip("Minimum flashlight multiplier at critical distance (keeps player mostly seeing).")]
        private float minFlashlightMultiplier = 0.35f;

        [SerializeField, Tooltip("Chance per second of a sharp brief flashlight dip inside 6 meters.")]
        private float blackoutPulseChancePerSec = 0.25f;

        [Header("Optional References (Auto-resolved if unassigned)")]
        [SerializeField, Tooltip("Player transform.")]
        private Transform playerTransform;

        [SerializeField, Tooltip("FlashlightController on Player_Rig.")]
        private FlashlightController flashlight;

        [SerializeField, Tooltip("StalkerAI instance.")]
        private StalkerAI stalkerAI;

        private float _noiseSeed;
        private float _sharpDipRemaining;
        private float _stutterCooldown;
        private float _currentDanger;
        [Header("Phase 17 Static Vignette Shader")]
        [SerializeField, Tooltip("Optional Material using DeadSignal/HorrorStaticVignette driven live by proximity danger.")]
        private Material _staticOverlayMat;
        private static readonly int StaticIntensityProp = Shader.PropertyToID("_StaticIntensity");

        public void SetStaticOverlayMaterial(Material mat) => _staticOverlayMat = mat;

        public float CurrentDanger => _currentDanger;
        public float WarningRadius => warningRadius;
        public float CriticalRadius => criticalRadius;

        private void Awake()
        {
            _noiseSeed = Random.Range(0f, 500f);
        }

        private void Start()
        {
            ResolveReferences();
        }

        private void OnDisable()
        {
            ClearEffects();
        }

        private void Update()
        {
            bool playing = GameStateManager.Instance == null || GameStateManager.Instance.IsPlaying;
            if (!playing)
            {
                ClearEffects();
                return;
            }

            if (playerTransform == null || stalkerAI == null || flashlight == null)
            {
                ResolveReferences();
                if (playerTransform == null || stalkerAI == null)
                {
                    ClearEffects();
                    return;
                }
            }

            float dist = Vector3.Distance(playerTransform.position, stalkerAI.transform.position);
            if (dist >= warningRadius)
            {
                ClearEffects();
                return;
            }

            float danger = 1f - Mathf.InverseLerp(criticalRadius, warningRadius, dist);
            _currentDanger = danger;

            if (AudioManager.Instance != null)
            {
                AudioManager.Instance.SetStaticVolume(danger * maxStaticVolume);
            }
            if (_staticOverlayMat != null)
            {
                _staticOverlayMat.SetFloat(StaticIntensityProp, danger * 0.24f);
            }

            if (flashlight != null)
            {
                if (_stutterCooldown > 0f)
                {
                    _stutterCooldown = Mathf.Max(0f, _stutterCooldown - Time.deltaTime);
                }

                if (_sharpDipRemaining > 0f)
                {
                    _sharpDipRemaining -= Time.deltaTime;
                    float wave = Mathf.Sin(Time.time * 55f) > 0f ? 0.14f : 1.0f;
                    flashlight.SetExternalFlicker(FlickerChannel, wave);
                    if (_sharpDipRemaining <= 0f)
                    {
                        flashlight.SetExternalFlicker(FlickerChannel, 1.0f);
                    }
                    return;
                }

                bool alertState = stalkerAI.CurrentState == StalkerState.Search || stalkerAI.CurrentState == StalkerState.Chase;
                if (alertState && dist <= 8.0f && _stutterCooldown <= 0f && Random.value < blackoutPulseChancePerSec * 1.4f * danger * Time.deltaTime)
                {
                    _sharpDipRemaining = Random.Range(0.18f, 0.32f);
                    _stutterCooldown = Random.Range(9.0f, 15.0f);
                    flashlight.SetExternalFlicker(FlickerChannel, 0.14f);
                    return;
                }

                float perlin = Mathf.PerlinNoise(_noiseSeed, Time.time * Mathf.Lerp(8f, 20f, danger));
                float flickerFloor = Mathf.Lerp(0.95f, Mathf.Max(0.55f, minFlashlightMultiplier), danger * 0.65f);
                float mult = Mathf.Lerp(flickerFloor, 1.0f, perlin);
                flashlight.SetExternalFlicker(FlickerChannel, mult);
            }
        }

        public void ClearEffects()
        {
            _currentDanger = 0f;
            _sharpDipRemaining = 0f;
            if (AudioManager.Instance != null)
            {
                AudioManager.Instance.SetStaticVolume(0f);
            }
            if (flashlight != null)
            {
                flashlight.ClearExternalFlicker(FlickerChannel);
            }
            if (_staticOverlayMat != null)
            {
                _staticOverlayMat.SetFloat(StaticIntensityProp, 0f);
            }
        }

        private void ResolveReferences()
        {
            if (playerTransform == null)
            {
                GameObject p = GameObject.FindWithTag("Player");
                if (p != null)
                {
                    playerTransform = p.transform;
                    flashlight = p.GetComponentInChildren<FlashlightController>();
                }
            }
            if (stalkerAI == null)
            {
                stalkerAI = FindFirstObjectByType<StalkerAI>();
            }
        }
    }
}
