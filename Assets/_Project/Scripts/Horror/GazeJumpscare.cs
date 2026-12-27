using System.Collections;
using UnityEngine;
using DeadSignal.Audio;
using DeadSignal.Core;
using DeadSignal.Player;

namespace DeadSignal.Horror
{
    /// <summary>
    /// Proximity + gaze cone + clear LOS jumpscare trigger.
    /// Ducks ambience briefly, enables a non-colliding silhouette visual, fires sting + FOV punch + micro-shake,
    /// and cleanly restores camera FOV and hides the visual afterward.
    /// </summary>
    public class GazeJumpscare : MonoBehaviour
    {
        [Header("Identity & Visual")]
        [SerializeField, Tooltip("Unique identifier for this scare trigger.")]
        private string scareId = "Scare_Default";

        [SerializeField, Tooltip("Child visual silhouette enabled briefly during the scare (no colliders).")]
        private GameObject scareVisual;

        [SerializeField, Tooltip("Target transform the player must look toward (defaults to this transform).")]
        private Transform lookTarget;

        [Header("Gaze & Proximity Gating")]
        [SerializeField, Tooltip("Maximum trigger distance in meters.")]
        private float triggerDistance = 6.5f;

        [SerializeField, Range(0.5f, 0.99f), Tooltip("Minimum dot product between camera forward and target direction (~0.85 = 31.7 deg half-cone).")]
        private float lookDotThreshold = 0.85f;

        [SerializeField, Range(0f, 1f), Tooltip("Probability of firing when conditions are met (1.0 for deterministic scares).")]
        private float triggerChance = 1.0f;

        [SerializeField, Tooltip("If true, this scare fires at most once per scene load.")]
        private bool oneShot = true;

        [SerializeField, Tooltip("Solid wall layers blocking line of sight (Environment).")]
        private LayerMask environmentMask;

        [Header("Choreography")]
        [SerializeField, Tooltip("Duration (seconds) to duck ambient audio before/during the scare.")]
        private float ambienceDuckDuration = 0.50f;

        [SerializeField, Range(0f, 1f), Tooltip("Ambient volume multiplier during duck.")]
        private float ambienceDuckLevel = 0.08f;

        [SerializeField, Tooltip("Duration (seconds) the scare visual remains visible.")]
        private float displayDuration = 0.60f;

        [SerializeField, Tooltip("Base camera FOV restored cleanly after the punch.")]
        private float baseFov = 60.0f;

        [SerializeField, Tooltip("Peak FOV during the jumpscare punch.")]
        private float punchFov = 74.0f;

        [SerializeField, Tooltip("Duration (seconds) of the FOV punch curve.")]
        private float fovPunchDuration = 0.22f;

        [SerializeField, Tooltip("Initial micro-shake amplitude in meters.")]
        private float shakeAmplitude = 0.04f;

        [SerializeField, Tooltip("Duration (seconds) of the micro-shake.")]
        private float shakeDuration = 0.28f;

        [SerializeField, Range(0f, 1f), Tooltip("Volume of the procedural jumpscare sting.")]
        private float stingVolume = 0.92f;

        private FirstPersonController _playerController;
        private Camera _playerCamera;
        private bool _hasTriggered;
        private bool _isActive;
        private Coroutine _activeRoutine;

        public string ScareId => scareId;
        public bool HasTriggered => _hasTriggered;
        public bool IsActive => _isActive;
        public float LastDotProduct { get; private set; }
        public float LastDistance { get; private set; } = 999f;
        public GameObject ScareVisual => scareVisual;

        private void Awake()
        {
            if (lookTarget == null)
            {
                lookTarget = transform;
            }
            if (environmentMask.value == 0)
            {
                int envLayer = LayerMask.NameToLayer("Environment");
                if (envLayer >= 0)
                {
                    environmentMask = 1 << envLayer;
                }
            }
            if (scareVisual != null)
            {
                scareVisual.SetActive(false);
            }
        }

        private void OnEnable()
        {
            GameEvents.OnGameRestarted += HandleGameRestarted;
        }

        private void OnDisable()
        {
            GameEvents.OnGameRestarted -= HandleGameRestarted;
            CleanupActiveVisual();
        }

        private void Start()
        {
            ResolvePlayer();
        }

        private void Update()
        {
            if (_isActive || (oneShot && _hasTriggered))
            {
                return;
            }

            if (GameStateManager.Instance != null && !GameStateManager.Instance.IsPlaying)
            {
                return;
            }

            if (ScareDirector.Instance != null && !ScareDirector.Instance.CanTriggerScare())
            {
                return;
            }

            if (_playerController == null || _playerCamera == null)
            {
                ResolvePlayer();
                if (_playerController == null || _playerCamera == null)
                {
                    return;
                }
            }

            if (_playerController.SuppressCameraRotation)
            {
                return;
            }

            Transform camT = _playerCamera.transform;
            Vector3 toTarget = lookTarget.position - camT.position;
            float dist = toTarget.magnitude;
            LastDistance = dist;

            if (dist > triggerDistance || dist < 0.05f)
            {
                LastDotProduct = 0f;
                return;
            }

            Vector3 dir = toTarget / dist;
            float dot = Vector3.Dot(camT.forward, dir);
            LastDotProduct = dot;

            if (dot < lookDotThreshold)
            {
                return;
            }

            // Never fire through Environment walls.
            if (Physics.Raycast(camT.position, dir, dist, environmentMask, QueryTriggerInteraction.Ignore))
            {
                return;
            }

            if (triggerChance < 1f && Random.value > triggerChance)
            {
                _hasTriggered = true;
                return;
            }

            _activeRoutine = StartCoroutine(PlayScareSequence());
        }

        public void ForceReset()
        {
            if (_activeRoutine != null)
            {
                StopCoroutine(_activeRoutine);
                _activeRoutine = null;
            }
            _hasTriggered = false;
            CleanupActiveVisual();
        }

        private IEnumerator PlayScareSequence()
        {
            _hasTriggered = true;
            _isActive = true;

            if (ScareDirector.Instance != null)
            {
                ScareDirector.Instance.SetScareActive(true);
                ScareDirector.Instance.RegisterScareTriggered();
            }

            try
            {
                if (AudioManager.Instance != null)
                {
                    AudioManager.Instance.TriggerAmbienceDuck(ambienceDuckDuration, ambienceDuckLevel);
                    AudioManager.Instance.PlayJumpscareSting(stingVolume);
                }

                if (scareVisual != null)
                {
                    scareVisual.SetActive(true);
                }

                float maxTime = Mathf.Max(displayDuration, Mathf.Max(fovPunchDuration, shakeDuration));
                float elapsed = 0f;
                float peakDelta = punchFov - baseFov;

                while (elapsed < maxTime)
                {
                    elapsed += Time.unscaledDeltaTime;

                    float fovOffset = 0f;
                    if (fovPunchDuration > 0f && elapsed < fovPunchDuration)
                    {
                        float p = elapsed / fovPunchDuration;
                        // Smooth 0 -> 1 -> 0 arch across fovPunchDuration
                        fovOffset = Mathf.Sin(p * Mathf.PI) * peakDelta;
                    }

                    Vector3 shake = Vector3.zero;
                    if (shakeDuration > 0f && elapsed < shakeDuration)
                    {
                        float s = (1f - (elapsed / shakeDuration)) * shakeAmplitude;
                        shake = new Vector3(Random.Range(-s, s), Random.Range(-s, s), 0f);
                    }

                    if (_playerController != null && !_playerController.SuppressCameraRotation)
                    {
                        _playerController.SetExternalCameraModifiers(fovOffset, shake);
                    }

                    if (elapsed >= displayDuration && scareVisual != null && scareVisual.activeSelf)
                    {
                        scareVisual.SetActive(false);
                    }

                    yield return null;
                }
            }
            finally
            {
                CleanupActiveVisual();
                _activeRoutine = null;
            }
        }

        private void CleanupActiveVisual()
        {
            if (scareVisual != null)
            {
                scareVisual.SetActive(false);
            }

            if (_playerController != null && !_playerController.SuppressCameraRotation)
            {
                _playerController.SetExternalCameraModifiers(0f, Vector3.zero);
            }

            if (_isActive)
            {
                _isActive = false;
                if (ScareDirector.Instance != null)
                {
                    ScareDirector.Instance.SetScareActive(false);
                }
            }
        }

        private void ResolvePlayer()
        {
            GameObject p = GameObject.FindWithTag("Player");
            if (p != null)
            {
                _playerController = p.GetComponent<FirstPersonController>();
                _playerCamera = _playerController != null ? _playerController.PlayerCamera : p.GetComponentInChildren<Camera>();
                if (_playerController != null)
                {
                    baseFov = _playerController.BaseFov;
                }
            }
        }

        private void HandleGameRestarted()
        {
            ForceReset();
        }
    }
}
