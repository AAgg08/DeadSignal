using UnityEngine;
using DeadSignal.AI;
using DeadSignal.Core;

namespace DeadSignal.Horror
{
    /// <summary>
    /// Controls practical room/corridor point lights with calm normal dips
    /// and proximity-reactive erratic flicker + occasional blackouts when Stalker is near.
    /// </summary>
    [RequireComponent(typeof(Light))]
    public class LightFlicker : MonoBehaviour
    {
        [Header("Alert Detection")]
        [SerializeField, Tooltip("Distance from Stalker in meters where erratic alert flicker begins.")]
        private float alertDistance = 15.0f;

        [Header("Normal Mode")]
        [SerializeField, Tooltip("Minimum seconds between rare normal micro-dips.")]
        private float normalDipMinInterval = 6.0f;

        [SerializeField, Tooltip("Maximum seconds between rare normal micro-dips.")]
        private float normalDipMaxInterval = 14.0f;

        [SerializeField, Range(0.2f, 1f), Tooltip("Minimum multiplier during a gentle normal micro-dip.")]
        private float normalDipFloor = 0.65f;

        [Header("Alert Mode")]
        [SerializeField, Tooltip("Perlin noise speed during alert flicker.")]
        private float alertNoiseSpeed = 16.0f;

        [SerializeField, Range(0f, 1f), Tooltip("Minimum intensity multiplier during strong alert flicker.")]
        private float alertMinMultiplier = 0.18f;

        [SerializeField, Tooltip("Probability per second of a brief blackout dip while Stalker is very close.")]
        private float blackoutChancePerSecond = 0.22f;

        [Header("Optional Emissive Tube Sync")]
        [SerializeField, Tooltip("Optional emissive tube/bulb renderers synced to this light's flicker via MaterialPropertyBlock.")]
        private Renderer[] syncedEmissiveRenderers;

        [SerializeField, Tooltip("Base emissive tint applied to synced tubes.")]
        private Color syncedEmissionColor = new Color(0.86f, 0.92f, 0.96f, 1f);

        [SerializeField, Tooltip("HDR emission multiplier at full light intensity.")]
        private float syncedEmissionIntensity = 2.6f;

        private Light _light;
        private StalkerAI _stalker;
        private MaterialPropertyBlock _mpb;
        private static readonly int EmissionColorProp = Shader.PropertyToID("_EmissionColor");
        private Color _baseColor;
        private float _baseIntensity;
        private bool _hasColorOverride;
        private Color _overrideColor;
        private float _overridePulseSpeed = 3.2f;
        private float _overrideMinMult = 0.25f;
        private float _pulseRateScale = 1f;
        private float _noiseSeed;
        private float _nextNormalDipTimer;
        private float _normalDipDurationRemaining;
        private float _blackoutRemaining;
        private float _currentMultiplier = 1f;
        private bool _isAlertMode;

        public float BaseIntensity => _baseIntensity;
        public float CurrentMultiplier => _currentMultiplier;
        public bool IsAlertMode => _isAlertMode;
        public bool IsBlackedOut => _blackoutRemaining > 0f;

        private void Awake()
        {
            _light = GetComponent<Light>();
            _baseIntensity = _light.intensity;
            _baseColor = _light.color;
            _noiseSeed = Random.Range(0f, 1000f);
            _nextNormalDipTimer = Random.Range(normalDipMinInterval, normalDipMaxInterval);
        }

        private void Start()
        {
            _stalker = FindFirstObjectByType<StalkerAI>();
        }

        private void OnDisable()
        {
            RestoreBaseIntensity();
        }

        private void Update()
        {
            bool playing = GameStateManager.Instance == null || GameStateManager.Instance.IsPlaying;
            if (!playing)
            {
                RestoreBaseIntensity();
                return;
            }

            if (_blackoutRemaining > 0f)
            {
                _blackoutRemaining -= Time.deltaTime;
                ApplyMultiplier(0f);
                return;
            }

            if (_hasColorOverride)
            {
                float w = 0.5f + 0.5f * Mathf.Sin(Time.time * _overridePulseSpeed);
                if (_light != null) _light.color = _overrideColor;
                ApplyMultiplier(Mathf.Lerp(_overrideMinMult, 1.15f, w));
                return;
            }

            if (_stalker == null)
            {
                _stalker = FindFirstObjectByType<StalkerAI>();
            }

            float dist = _stalker != null ? Vector3.Distance(transform.position, _stalker.transform.position) : 999f;
            _isAlertMode = dist <= alertDistance;

            if (_isAlertMode)
            {
                float prox = 1f - Mathf.InverseLerp(3.0f, alertDistance, dist);
                float n = Mathf.PerlinNoise(_noiseSeed, Time.time * alertNoiseSpeed);
                float flicker = Mathf.Lerp(1f, Mathf.Lerp(alertMinMultiplier, 1.05f, n), Mathf.Max(0.35f, prox));

                if (prox > 0.35f && Random.value < blackoutChancePerSecond * prox * Time.deltaTime)
                {
                    TriggerBlackout(Random.Range(0.35f, 0.55f));
                    ApplyMultiplier(0f);
                    return;
                }

                ApplyMultiplier(flicker);
            }
            else
            {
                if (_normalDipDurationRemaining > 0f)
                {
                    _normalDipDurationRemaining -= Time.deltaTime;
                    ApplyMultiplier(normalDipFloor + Random.Range(0f, 0.15f));
                    return;
                }

                _nextNormalDipTimer -= Time.deltaTime * _pulseRateScale;
                if (_nextNormalDipTimer <= 0f)
                {
                    _nextNormalDipTimer = Random.Range(normalDipMinInterval, normalDipMaxInterval);
                    _normalDipDurationRemaining = Random.Range(0.08f, 0.18f);
                    ApplyMultiplier(normalDipFloor);
                    return;
                }

                ApplyMultiplier(1f);
            }
        }

        public void TriggerBlackout(float duration)
        {
            _blackoutRemaining = Mathf.Max(_blackoutRemaining, Mathf.Max(0.05f, duration));
            ApplyMultiplier(0f);
        }

        public void SetOverrideColorAndPulse(Color color, float speed, float minMult)
        {
            _hasColorOverride = true;
            _overrideColor = color;
            _overridePulseSpeed = Mathf.Max(0.2f, speed);
            _overrideMinMult = Mathf.Clamp01(minMult);
        }

        public void SetPulseRateScale(float scale)
        {
            _pulseRateScale = Mathf.Clamp(scale, 0.25f, 4.0f);
        }

        public void ClearOverride()
        {
            _hasColorOverride = false;
            _pulseRateScale = 1f;
            if (_light != null)
            {
                _light.color = _baseColor;
                _light.intensity = _baseIntensity;
            }
        }

        public void RestoreBaseIntensity()
        {
            _currentMultiplier = 1f;
            if (_light != null)
            {
                _light.intensity = _baseIntensity;
            }
        }

        private void ApplyMultiplier(float mult)
        {
            _currentMultiplier = Mathf.Clamp(mult, 0f, 1.25f);
            if (_light != null)
            {
                _light.intensity = _baseIntensity * _currentMultiplier;
            }
            if (syncedEmissiveRenderers != null && syncedEmissiveRenderers.Length > 0)
            {
                if (_mpb == null) _mpb = new MaterialPropertyBlock();
                Color c = syncedEmissionColor * (syncedEmissionIntensity * _currentMultiplier);
                for (int i = 0; i < syncedEmissiveRenderers.Length; i++)
                {
                    Renderer r = syncedEmissiveRenderers[i];
                    if (r == null) continue;
                    r.GetPropertyBlock(_mpb);
                    _mpb.SetColor(EmissionColorProp, c);
                    r.SetPropertyBlock(_mpb);
                }
            }
        }
    }
}
