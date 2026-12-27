using UnityEngine;
using DeadSignal.AI;
using DeadSignal.Audio;
using DeadSignal.Core;

namespace DeadSignal.Horror
{
    /// <summary>
    /// Global tension director managing dread floor escalation, dynamic drone & heartbeat modulation,
    /// active scare locking, and the global scare cooldown gate.
    /// </summary>
    public class ScareDirector : MonoBehaviour
    {
        public static ScareDirector Instance { get; private set; }

        [Header("Difficulty Override (Optional)")]
        [SerializeField, Tooltip("Optional difficulty ScriptableObject; falls back to Inspector values if null.")]
        private GameDifficultyConfig difficultyConfig;

        [Header("Tension Tuning")]
        [SerializeField, Tooltip("Minimum tension floor added per installed Power Cell.")]
        private float tensionFloorPerCell = 0.22f;

        [SerializeField, Tooltip("Distance in meters where Stalker proximity begins raising tension.")]
        private float proximityTensionStartDistance = 16.0f;

        [SerializeField, Tooltip("Distance in meters where Stalker proximity reaches maximum contribution.")]
        private float proximityTensionMaxDistance = 3.5f;

        [SerializeField, Tooltip("Maximum tension bonus contributed by Stalker proximity.")]
        private float maxProximityTensionBonus = 0.55f;

        [SerializeField, Tooltip("Tension bonus added when Stalker is actively chasing.")]
        private float chaseTensionBonus = 0.35f;

        [SerializeField, Tooltip("Tension bonus added when Stalker is investigating or searching.")]
        private float alertTensionBonus = 0.15f;

        [SerializeField, Tooltip("Speed per second at which tension rises toward its target.")]
        private float tensionRiseSpeed = 0.55f;

        [SerializeField, Tooltip("Speed per second at which tension decays when safe (slower keeps dread lingering).")]
        private float tensionDecaySpeed = 0.14f;

        [Header("Cooldown & Events")]
        [SerializeField, Tooltip("Minimum cooldown (seconds) between any two ambient or gaze scares.")]
        private float globalScareCooldown = 28.0f;

        [SerializeField, Tooltip("Minimum delta before emitting GameEvents.OnTensionChanged.")]
        private float tensionEventThreshold = 0.01f;

        [SerializeField, Tooltip("If true, starts the scene with a full global scare cooldown.")]
        private bool startWithFullCooldown = false;

        [Header("Audio Modulation")]
        [SerializeField, Range(0f, 1f), Tooltip("Tension drone volume at tension 0.0.")]
        private float droneMinVolume = 0.10f;

        [SerializeField, Range(0f, 1f), Tooltip("Tension drone volume at tension 1.0.")]
        private float droneMaxVolume = 0.55f;

        [SerializeField, Range(0f, 1f), Tooltip("Tension threshold below which heartbeat stays silent.")]
        private float heartbeatMinTension = 0.25f;

        [SerializeField, Range(0f, 1f), Tooltip("Maximum heartbeat volume at tension 1.0.")]
        private float heartbeatMaxVolume = 0.65f;

        [SerializeField, Tooltip("Heartbeat BPM at heartbeat threshold.")]
        private float heartbeatMinBpm = 62f;

        [SerializeField, Tooltip("Heartbeat BPM at tension 1.0.")]
        private float heartbeatMaxBpm = 128f;

        [Header("Optional References (Auto-resolved if unassigned)")]
        [SerializeField, Tooltip("Player transform used for Stalker proximity distance.")]
        private Transform playerTransform;

        [SerializeField, Tooltip("StalkerAI component used for state and distance.")]
        private StalkerAI stalkerAI;

        private float _currentTension;
        private float _lastEmittedTension = -1f;
        private float _cooldownRemaining;
        private int _installedCells;
        private StalkerState _currentStalkerState = StalkerState.Patrol;
        private bool _isScareActive;
        private float _stalkerDistance = 999f;
        private float _heartbeatTimer;

        [Header("Phase 12 Dead Air Silence Beats")]
        [SerializeField, Tooltip("Minimum tension required before Dead Air silence beats can trigger.")]
        private float deadAirMinTension = 0.45f;

        [SerializeField, Tooltip("Minimum cooldown (seconds) between Dead Air silence beats.")]
        private float deadAirCooldownMin = 45.0f;

        [SerializeField, Tooltip("Maximum cooldown (seconds) between Dead Air silence beats.")]
        private float deadAirCooldownMax = 75.0f;

        private float _deadAirCooldownRemaining = 22f;
        private float _deadAirTimer;
        private float _deadAirTotal;
        private float _deadAirHold;
        private bool _isDeadAirActive;
        private int _deadAirCount;
        private DeadSignal.Player.FirstPersonController _playerFpc;
        private DeadSignal.Player.PlayerStealthState _playerStealth;

        public bool IsDeadAirActive => _isDeadAirActive;
        public int DeadAirCount => _deadAirCount;

        public float CurrentTension => _currentTension;
        public float BaseTensionFloor => Mathf.Clamp01(_installedCells * tensionFloorPerCell);
        public float CooldownRemaining => _cooldownRemaining;
        public int InstalledCells => _installedCells;
        public float StalkerDistance => _stalkerDistance;
        public StalkerState CurrentStalkerState => _currentStalkerState;
        public bool IsScareActive => _isScareActive;
        public float GlobalScareCooldown => globalScareCooldown;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;
            ResetState();
        }

        private void OnEnable()
        {
            GameEvents.OnPowerCellInstalled += HandlePowerCellInstalled;
            GameEvents.OnStalkerStateChanged += HandleStalkerStateChanged;
            GameEvents.OnPlayerCaught += HandlePlayerCaught;
            GameEvents.OnGameRestarted += HandleGameRestarted;
        }

        private void OnDisable()
        {
            GameEvents.OnPowerCellInstalled -= HandlePowerCellInstalled;
            GameEvents.OnStalkerStateChanged -= HandleStalkerStateChanged;
            GameEvents.OnPlayerCaught -= HandlePlayerCaught;
            GameEvents.OnGameRestarted -= HandleGameRestarted;
        }

        private void OnDestroy()
        {
            if (Instance == this)
            {
                Instance = null;
            }
        }

        private void Start()
        {
            ResolveReferences();
            if (difficultyConfig != null) ApplyDifficulty(difficultyConfig);
            else if (GameDifficultyConfig.ActiveConfig != null) ApplyDifficulty(GameDifficultyConfig.ActiveConfig);
            _currentTension = BaseTensionFloor;
            ApplyAudioModulation();
            EmitTensionIfChanged(true);
        }

        public void ApplyDifficulty(GameDifficultyConfig config)
        {
            if (config == null) return;
            difficultyConfig = config;
            tensionFloorPerCell = config.TensionFloorPerCell;
            tensionRiseSpeed = config.TensionRiseSpeed;
            tensionDecaySpeed = config.TensionDecaySpeed;
            globalScareCooldown = config.ScareCooldownSeconds;
            AmbientScareSpawner spawner = GetComponent<AmbientScareSpawner>();
            if (spawner != null) spawner.ApplyDifficulty(config);
        }

        private void Update()
        {
            bool playing = GameStateManager.Instance == null || GameStateManager.Instance.IsPlaying;
            if (!playing)
            {
                return;
            }

            if (_cooldownRemaining > 0f)
            {
                _cooldownRemaining = Mathf.Max(0f, _cooldownRemaining - Time.deltaTime);
            }

            UpdateStalkerDistance();

            float baseFloor = BaseTensionFloor;
            float proximityFactor = 1f - Mathf.InverseLerp(proximityTensionMaxDistance, proximityTensionStartDistance, _stalkerDistance);
            float stateBonus = 0f;
            if (_currentStalkerState == StalkerState.Chase)
            {
                stateBonus = chaseTensionBonus;
            }
            else if (_currentStalkerState == StalkerState.Investigate || _currentStalkerState == StalkerState.Search)
            {
                stateBonus = alertTensionBonus;
            }

            float targetTension = Mathf.Clamp(baseFloor + proximityFactor * maxProximityTensionBonus + stateBonus, baseFloor, 1.0f);
            float speed = targetTension >= _currentTension ? tensionRiseSpeed : tensionDecaySpeed;
            _currentTension = Mathf.MoveTowards(_currentTension, targetTension, speed * Time.deltaTime);

            EmitTensionIfChanged(false);
            TickDeadAir();
            UpdatePlayerBreathing();
            ApplyAudioModulation();
            TickHeartbeat();
        }

        public void TriggerDeadAirForTest(float holdSeconds = 4.0f)
        {
            _isDeadAirActive = true;
            _deadAirCount++;
            _deadAirTimer = 0f;
            _deadAirHold = Mathf.Max(0.5f, holdSeconds);
            _deadAirTotal = 0.8f + _deadAirHold + 1.4f;
            _deadAirCooldownRemaining = Random.Range(deadAirCooldownMin, deadAirCooldownMax);
        }

        private void TickDeadAir()
        {
            if (AudioManager.Instance == null) return;

            if (_currentStalkerState == StalkerState.Chase)
            {
                if (_isDeadAirActive)
                {
                    _isDeadAirActive = false;
                    AudioManager.Instance.SetDeadAirMultiplier(1f);
                }
                return;
            }

            if (_isDeadAirActive)
            {
                _deadAirTimer += Time.deltaTime;
                const float fadeOut = 0.8f;
                const float fadeIn = 1.4f;
                float m;
                if (_deadAirTimer < fadeOut)
                    m = Mathf.Lerp(1f, 0.04f, _deadAirTimer / fadeOut);
                else if (_deadAirTimer < fadeOut + _deadAirHold)
                    m = 0.04f;
                else if (_deadAirTimer < _deadAirTotal)
                    m = Mathf.Lerp(0.04f, 1f, (_deadAirTimer - fadeOut - _deadAirHold) / fadeIn);
                else
                {
                    m = 1f;
                    _isDeadAirActive = false;
                }
                AudioManager.Instance.SetDeadAirMultiplier(m);
                return;
            }

            if (_deadAirCooldownRemaining > 0f)
            {
                _deadAirCooldownRemaining -= Time.deltaTime;
            }
            else if (_currentTension >= deadAirMinTension)
            {
                TriggerDeadAirForTest(Random.Range(3.5f, 5.5f));
            }
        }

        private void UpdatePlayerBreathing()
        {
            if (AudioManager.Instance == null) return;
            if (_playerFpc == null && playerTransform != null)
            {
                _playerFpc = playerTransform.GetComponent<DeadSignal.Player.FirstPersonController>();
                _playerStealth = playerTransform.GetComponent<DeadSignal.Player.PlayerStealthState>();
            }
            float want = 0f;
            if (_currentStalkerState == StalkerState.Chase) want = Mathf.Max(want, 0.85f);
            if (_playerFpc != null && _playerFpc.NormalizedStamina < 0.35f)
            {
                want = Mathf.Max(want, 1f - (_playerFpc.NormalizedStamina / 0.35f));
            }
            if (_playerStealth != null && _playerStealth.IsHidden && _stalkerDistance < 8.0f)
            {
                want = Mathf.Max(want, Mathf.Lerp(0.35f, 0.92f, 1f - (_stalkerDistance / 8.0f)));
            }
            AudioManager.Instance.SetPlayerBreathState(want);
        }

        public bool CanTriggerScare(bool ignoreTensionLimit = false)
        {
            if (GameStateManager.Instance != null && !GameStateManager.Instance.IsPlaying)
            {
                return false;
            }
            if (_isScareActive || _cooldownRemaining > 0f)
            {
                return false;
            }
            if (_currentStalkerState == StalkerState.Catching || _currentStalkerState == StalkerState.Caught)
            {
                return false;
            }
            return true;
        }

        public void RegisterScareTriggered(float customCooldown = -1f)
        {
            _cooldownRemaining = customCooldown > 0f ? customCooldown : globalScareCooldown;
        }

        public void SetScareActive(bool active)
        {
            _isScareActive = active;
        }

        public void ForceResetCooldown()
        {
            _cooldownRemaining = 0f;
        }

        private void ResetState()
        {
            _installedCells = 0;
            _currentTension = 0f;
            _lastEmittedTension = -1f;
            _cooldownRemaining = startWithFullCooldown ? globalScareCooldown : 0f;
            _currentStalkerState = StalkerState.Patrol;
            _isScareActive = false;
            _heartbeatTimer = 0f;
            _isDeadAirActive = false;
            _deadAirTimer = 0f;
            _deadAirCooldownRemaining = 22f;
            AudioManager.Instance?.SetDeadAirMultiplier(1f);
            AudioManager.Instance?.SetPlayerBreathState(0f);
        }

        private void ResolveReferences()
        {
            if (playerTransform == null)
            {
                GameObject p = GameObject.FindWithTag("Player");
                if (p != null)
                {
                    playerTransform = p.transform;
                }
            }

            if (stalkerAI == null)
            {
                stalkerAI = FindFirstObjectByType<StalkerAI>();
            }
        }

        private void UpdateStalkerDistance()
        {
            if (playerTransform == null || stalkerAI == null)
            {
                ResolveReferences();
            }

            if (playerTransform != null && stalkerAI != null)
            {
                _stalkerDistance = Vector3.Distance(playerTransform.position, stalkerAI.transform.position);
            }
            else
            {
                _stalkerDistance = 999f;
            }
        }

        private void ApplyAudioModulation()
        {
            if (AudioManager.Instance == null)
            {
                return;
            }

            float droneVol = Mathf.Lerp(droneMinVolume, droneMaxVolume, _currentTension);
            float dronePitch = Mathf.Lerp(0.94f, 1.14f, _currentTension);
            AudioManager.Instance.SetDroneVolume(droneVol, dronePitch);
        }

        private void TickHeartbeat()
        {
            if (AudioManager.Instance == null || _currentTension < heartbeatMinTension)
            {
                _heartbeatTimer = 0f;
                return;
            }

            float t = Mathf.InverseLerp(heartbeatMinTension, 1.0f, _currentTension);
            float bpm = Mathf.Lerp(heartbeatMinBpm, heartbeatMaxBpm, t);
            float interval = 60f / Mathf.Max(40f, bpm);

            _heartbeatTimer -= Time.deltaTime;
            if (_heartbeatTimer <= 0f)
            {
                _heartbeatTimer = interval;
                float vol = Mathf.Lerp(0.12f, heartbeatMaxVolume, t);
                float pitch = Mathf.Lerp(0.92f, 1.18f, t);
                float cutoff = _currentStalkerState == StalkerState.Chase
                    ? Mathf.Lerp(900f, 1850f, t)
                    : Mathf.Lerp(190f, 780f, t);
                AudioManager.Instance.SetHeartbeatFilterCutoff(cutoff);
                AudioManager.Instance.PlayHeartbeatPulse(vol, pitch);
            }
        }

        private void EmitTensionIfChanged(bool force)
        {
            if (force || Mathf.Abs(_currentTension - _lastEmittedTension) >= tensionEventThreshold)
            {
                _lastEmittedTension = _currentTension;
                GameEvents.EmitTensionChanged(_currentTension);
            }
        }

        private void HandlePowerCellInstalled(int count)
        {
            _installedCells = Mathf.Clamp(count, 0, 3);
            if (_currentTension < BaseTensionFloor)
            {
                _currentTension = BaseTensionFloor;
                EmitTensionIfChanged(true);
            }
        }

        private void HandleStalkerStateChanged(StalkerState state)
        {
            _currentStalkerState = state;
        }

        private void HandlePlayerCaught()
        {
            _isScareActive = false;
        }

        private void HandleGameRestarted()
        {
            ResetState();
            ApplyAudioModulation();
            EmitTensionIfChanged(true);
        }
    }
}
