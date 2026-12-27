using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using DeadSignal.Core;

namespace DeadSignal.Horror
{
    /// <summary>
    /// Dynamically pulses URP ChromaticAberration and tightens Vignette in response to
    /// ScareDirector tension and StalkerState.Chase, always restoring exact base values safely.
    /// </summary>
    public class ChasePostFX : MonoBehaviour
    {
        [Header("References")]
        [SerializeField, Tooltip("Global URP Volume containing ChromaticAberration and Vignette.")]
        private Volume globalVolume;

        [Header("Chromatic Aberration")]
        [SerializeField, Range(0f, 1f), Tooltip("Baseline idle Chromatic Aberration intensity.")]
        private float idleChromaticAberration = 0.08f;

        [SerializeField, Range(0f, 1f), Tooltip("Peak Chromatic Aberration intensity during active Chase.")]
        private float chasePeakChromaticAberration = 0.28f;

        [Header("Vignette Tightening")]
        [SerializeField, Range(0f, 1f), Tooltip("Baseline idle Vignette intensity.")]
        private float idleVignette = 0.28f;

        [SerializeField, Range(0f, 1f), Tooltip("Maximum Vignette intensity at peak Chase.")]
        private float chasePeakVignette = 0.44f;

        [Header("Smoothing")]
        [SerializeField, Tooltip("Interpolation speed per second.")]
        private float lerpSpeed = 4.5f;

        [SerializeField, Tooltip("Subtle pulse speed (rad/sec) while being chased.")]
        private float chasePulseFrequency = 6.2f;

        private ChromaticAberration _chromatic;
        private Vignette _vignette;
        private float _baseChromatic;
        private float _baseVignette;
        private bool _hasCachedBase;
        private bool _isChasing;

        public float CurrentChromaticAberration => _chromatic != null ? _chromatic.intensity.value : 0f;
        public float CurrentVignette => _vignette != null ? _vignette.intensity.value : 0f;
        public float BaseChromaticAberration => _baseChromatic;
        public float BaseVignette => _baseVignette;
        public bool IsChasing => _isChasing;

        private void Awake()
        {
            CacheVolumeOverrides();
        }

        private void OnEnable()
        {
            GameEvents.OnStalkerStateChanged += HandleStalkerStateChanged;
            GameEvents.OnGameRestarted += HandleGameRestarted;
        }

        private void OnDisable()
        {
            GameEvents.OnStalkerStateChanged -= HandleStalkerStateChanged;
            GameEvents.OnGameRestarted -= HandleGameRestarted;
            RestoreBaseValues();
        }

        private void OnDestroy()
        {
            RestoreBaseValues();
        }

        private void Update()
        {
            if (!_hasCachedBase)
            {
                CacheVolumeOverrides();
                if (!_hasCachedBase) return;
            }

            bool playing = GameStateManager.Instance == null || GameStateManager.Instance.IsPlaying;
            if (!playing)
            {
                RestoreBaseValues();
                return;
            }

            float tension = ScareDirector.Instance != null ? ScareDirector.Instance.CurrentTension : 0f;
            float targetCa;
            float targetVig;

            if (_isChasing)
            {
                float pulse = 0.5f + 0.5f * Mathf.Sin(Time.time * chasePulseFrequency);
                targetCa = Mathf.Lerp(Mathf.Max(idleChromaticAberration, 0.16f), chasePeakChromaticAberration, Mathf.Clamp01(0.55f + 0.45f * pulse));
                targetVig = Mathf.Lerp(idleVignette + 0.08f, chasePeakVignette, Mathf.Clamp01(0.50f + 0.50f * pulse));
            }
            else
            {
                // Subtle tension drift while patrolling / investigating without readability loss
                float tSubtle = Mathf.Clamp01(tension) * 0.28f;
                targetCa = Mathf.Lerp(idleChromaticAberration, chasePeakChromaticAberration, tSubtle);
                targetVig = Mathf.Lerp(idleVignette, chasePeakVignette, tSubtle);
            }

            if (_chromatic != null)
            {
                _chromatic.intensity.Override(Mathf.MoveTowards(_chromatic.intensity.value, targetCa, lerpSpeed * Time.deltaTime));
            }
            if (_vignette != null)
            {
                _vignette.intensity.Override(Mathf.MoveTowards(_vignette.intensity.value, targetVig, lerpSpeed * Time.deltaTime));
            }
        }

        public void RestoreBaseValues()
        {
            if (!_hasCachedBase) return;
            if (_chromatic != null) _chromatic.intensity.Override(_baseChromatic);
            if (_vignette != null) _vignette.intensity.Override(_baseVignette);
        }

        public void SetChaseStateForTest(bool chasing)
        {
            _isChasing = chasing;
        }

        private void CacheVolumeOverrides()
        {
            if (globalVolume == null)
            {
                globalVolume = FindFirstObjectByType<Volume>();
            }
            if (globalVolume == null || globalVolume.profile == null)
            {
                // Prefer sharedProfile safely in Edit Mode; runtime .profile creates an isolated instance
                if (globalVolume != null && globalVolume.sharedProfile != null && Application.isPlaying)
                {
                    VolumeProfile prof = globalVolume.profile;
                    prof.TryGet(out _chromatic);
                    prof.TryGet(out _vignette);
                }
                else
                {
                    return;
                }
            }
            else
            {
                VolumeProfile prof = Application.isPlaying ? globalVolume.profile : globalVolume.sharedProfile;
                if (prof == null) return;
                prof.TryGet(out _chromatic);
                prof.TryGet(out _vignette);
            }

            if (_chromatic != null)
            {
                _baseChromatic = idleChromaticAberration;
                _chromatic.intensity.Override(_baseChromatic);
            }
            if (_vignette != null)
            {
                _baseVignette = idleVignette;
                _vignette.intensity.Override(_baseVignette);
            }
            _hasCachedBase = _chromatic != null || _vignette != null;
        }

        private void HandleStalkerStateChanged(StalkerState state)
        {
            _isChasing = state == StalkerState.Chase;
            if (!_isChasing)
            {
                // Snap back gently via Update; on Catch/Caught/Restart snap cleanly
                if (state == StalkerState.Caught || state == StalkerState.Patrol)
                {
                    RestoreBaseValues();
                }
            }
        }

        private void HandleGameRestarted()
        {
            _isChasing = false;
            RestoreBaseValues();
        }
    }
}
