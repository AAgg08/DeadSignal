using UnityEngine;
using DeadSignal.Audio;
using DeadSignal.Core;

namespace DeadSignal.Player
{
    /// <summary>
    /// Handheld flashlight controller with smooth rotational Slerp lag, F toggle,
    /// external flicker hook for horror effects, and optional battery drain.
    /// </summary>
    public class FlashlightController : MonoBehaviour
    {
        [Header("References")]
        [SerializeField, Tooltip("Spot Light representing the flashlight beam.")]
        private Light spotLight;

        [SerializeField, Tooltip("Camera transform the flashlight follows and lags behind.")]
        private Transform followTarget;

        [SerializeField, Tooltip("Optional GameInput reference. Falls back to GameInput.Instance.")]
        private GameInput gameInput;

        [Header("Beam Settings (URP calibrated)")]
        [SerializeField, Tooltip("Base URP Spot Light intensity when switched on.")]
        private float baseIntensity = 38.0f;

        [SerializeField, Tooltip("Beam range in meters.")]
        private float beamRange = 20.0f;

        [SerializeField, Tooltip("Outer spot angle in degrees.")]
        private float outerSpotAngle = 52.0f;

        [SerializeField, Tooltip("Inner spot angle in degrees.")]
        private float innerSpotAngle = 26.0f;

        [SerializeField, Tooltip("Light color tint (slightly cool halogen LED).")]
        private Color beamColor = new Color(0.95f, 0.96f, 0.90f, 1f);

        [Header("Handheld Feel")]
        [SerializeField, Tooltip("Local offset from camera (right, up, forward) so beam feels handheld without clipping.")]
        private Vector3 handheldOffset = new Vector3(0.18f, -0.14f, 0.25f);

        [SerializeField, Tooltip("Rotational damping speed for smooth lag behind camera turns.")]
        private float followSlerpSpeed = 14.0f;

        [Header("State & Optional Battery")]
        [SerializeField, Tooltip("Whether the flashlight starts switched ON when Play begins.")]
        private bool startOn = true;

        [SerializeField, Tooltip("If true, battery drains while the flashlight is on.")]
        private bool useBattery = false;

        [SerializeField, Tooltip("Maximum battery charge.")]
        private float maxBattery = 100f;

        [SerializeField, Tooltip("Battery units drained per second while on.")]
        private float drainPerSecond = 2.0f;

        private bool _isOn;
        private float _currentBattery;
        private float _externalFlickerMultiplier = 1f;
        private readonly System.Collections.Generic.Dictionary<string, float> _flickerChannels = new System.Collections.Generic.Dictionary<string, float>();

        public bool IsOn => _isOn;
        public float BaseIntensity => baseIntensity;
        public float CurrentFlickerMultiplier => _externalFlickerMultiplier;
        public float CurrentBattery => _currentBattery;
        public float NormalizedBattery => maxBattery > 0f ? _currentBattery / maxBattery : 1f;
        public bool UseBattery => useBattery;

        public void SetUseBattery(bool enabled)
        {
            useBattery = enabled;
        }

        private void Awake()
        {
            if (spotLight == null)
            {
                spotLight = GetComponent<Light>();
            }

            if (followTarget == null && transform.parent != null)
            {
                followTarget = transform.parent;
            }

            _currentBattery = maxBattery;
            ApplyLightConfig();
            SetFlashlightOn(startOn, false);
        }

        private void Start()
        {
            if (gameInput == null)
            {
                gameInput = GameInput.Instance;
            }

            if (followTarget != null)
            {
                transform.position = followTarget.TransformPoint(handheldOffset);
                transform.rotation = followTarget.rotation;
            }
        }

        private void Update()
        {
            bool playing = GameStateManager.Instance == null || GameStateManager.Instance.IsPlaying;
            GameInput input = gameInput != null ? gameInput : GameInput.Instance;

            if (playing && input != null && input.FlashlightPressed)
            {
                Toggle();
            }

            if (useBattery && _isOn && playing)
            {
                _currentBattery = Mathf.Max(0f, _currentBattery - drainPerSecond * Time.deltaTime);
                if (_currentBattery <= 0f)
                {
                    SetFlashlightOn(false, true);
                }
            }

            if (spotLight != null)
            {
                spotLight.enabled = _isOn;
                if (_isOn)
                {
                    spotLight.intensity = baseIntensity * Mathf.Max(0f, _externalFlickerMultiplier);
                }
            }
        }

        private void LateUpdate()
        {
            if (followTarget == null)
            {
                return;
            }

            Vector3 targetPos = followTarget.TransformPoint(handheldOffset);
            transform.position = targetPos;
            transform.rotation = Quaternion.Slerp(
                transform.rotation,
                followTarget.rotation,
                1f - Mathf.Exp(-followSlerpSpeed * Time.deltaTime));
        }

        public void Toggle()
        {
            if (!_isOn && useBattery && _currentBattery <= 0f)
            {
                AudioManager.Instance?.PlayFlashlightClick(0.3f);
                return;
            }

            SetFlashlightOn(!_isOn, true);
        }

        public void SetFlashlightOn(bool on, bool playSound = true)
        {
            _isOn = on;
            if (spotLight != null)
            {
                spotLight.enabled = _isOn;
            }

            if (playSound)
            {
                AudioManager.Instance?.PlayFlashlightClick();
            }
        }

        public void SetExternalFlicker(float intensityMultiplier)
        {
            SetExternalFlicker("default", intensityMultiplier);
        }

        /// <summary>
        /// Named-channel flicker combiner so multiple horror systems never overwrite each other.
        /// Effective multiplier is the minimum across all active channels.
        /// </summary>
        public void SetExternalFlicker(string channel, float intensityMultiplier)
        {
            if (string.IsNullOrEmpty(channel))
            {
                channel = "default";
            }
            _flickerChannels[channel] = Mathf.Clamp(intensityMultiplier, 0f, 1.5f);
            RecomputeFlickerMultiplier();
        }

        public void ClearExternalFlicker(string channel)
        {
            if (string.IsNullOrEmpty(channel))
            {
                return;
            }
            if (_flickerChannels.Remove(channel))
            {
                RecomputeFlickerMultiplier();
            }
        }

        private void RecomputeFlickerMultiplier()
        {
            if (_flickerChannels.Count == 0)
            {
                _externalFlickerMultiplier = 1f;
                return;
            }

            float minVal = 1.5f;
            foreach (float v in _flickerChannels.Values)
            {
                if (v < minVal)
                {
                    minVal = v;
                }
            }
            _externalFlickerMultiplier = minVal;
        }

        public void RechargeBattery(float amount)
        {
            _currentBattery = Mathf.Clamp(_currentBattery + amount, 0f, maxBattery);
        }

        private void ApplyLightConfig()
        {
            if (spotLight == null)
            {
                return;
            }

            spotLight.type = LightType.Spot;
            spotLight.range = beamRange;
            spotLight.spotAngle = outerSpotAngle;
            spotLight.innerSpotAngle = innerSpotAngle;
            spotLight.intensity = baseIntensity;
            spotLight.color = beamColor;
            spotLight.shadows = LightShadows.Soft;
            spotLight.renderMode = LightRenderMode.ForcePixel;
        }
    }
}
