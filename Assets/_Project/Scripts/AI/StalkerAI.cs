using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;
using DeadSignal.Audio;
using DeadSignal.Core;
using DeadSignal.Player;

namespace DeadSignal.AI
{
    /// <summary>
    /// Sound-reactive Stalker AI finite state machine: Patrol, Investigate, Chase, Search, and Caught sequence.
    /// Supports Power Cell escalation, East Lab dynamic waypoint expansion, anti-stuck watchdog, and spatial audio.
    /// </summary>
    [RequireComponent(typeof(NavMeshAgent))]
    [RequireComponent(typeof(StalkerHearing))]
    [RequireComponent(typeof(StalkerVision))]
    public class StalkerAI : MonoBehaviour
    {
        [Header("References")]
        [SerializeField, Tooltip("Visual silhouette root driven for subtle procedural gait sway and chase lean.")]
        private Transform visualRoot;

        [SerializeField, Tooltip("Optional articulated head pivot for twitchy asymmetric tilt.")]
        private Transform headPivot;

        [SerializeField, Tooltip("Optional articulated chest/ribcage pivot for breathing expansion.")]
        private Transform chestPivot;

        [SerializeField, Tooltip("Optional left arm pivot for uneven stalking swing.")]
        private Transform armLeftPivot;

        [SerializeField, Tooltip("Optional right arm pivot for uneven stalking swing.")]
        private Transform armRightPivot;

        [SerializeField, Tooltip("Optional left thigh bone/pivot for organic stride.")]
        private Transform thighLeftPivot;

        [SerializeField, Tooltip("Optional right thigh bone/pivot for organic stride.")]
        private Transform thighRightPivot;

        [SerializeField, Tooltip("Optional left shin bone/pivot for knee bend.")]
        private Transform shinLeftPivot;

        [SerializeField, Tooltip("Optional right shin bone/pivot for knee bend.")]
        private Transform shinRightPivot;

        [SerializeField, Tooltip("Optional inner chest ember renderer pulsed faintly when chasing.")]
        private Renderer chestEmberRenderer;

        [SerializeField, Tooltip("Optional Unity Animator driving exported Blender skeletal clips.")]
        private Animator subjectAnimator;

        [SerializeField, Tooltip("3D spatial AudioSource used for Stalker footsteps and metallic alert cues.")]
        private AudioSource spatialAudio;

        [Header("Difficulty Override (Optional)")]
        [SerializeField, Tooltip("Optional difficulty ScriptableObject; falls back to Inspector values if null.")]
        private GameDifficultyConfig difficultyConfig;

        [Header("Waypoints")]
        [SerializeField, Tooltip("Active patrol waypoints (auto-populated from Level_Waypoints/Waypoints_Accessible if empty).")]
        private List<Transform> activeWaypoints = new List<Transform>();

        [SerializeField, Tooltip("Locked East Lab & NE Loop waypoints appended when unlocked via GameEvents.OnDoorUnlocked.")]
        private List<Transform> eastLabWaypoints = new List<Transform>();

        [Header("Base Speeds (m/s) & Escalation")]
        [SerializeField, Tooltip("Base patrol movement speed.")]
        private float patrolSpeed = 2.2f;

        [SerializeField, Tooltip("Base investigate movement speed.")]
        private float investigateSpeed = 3.8f;

        [SerializeField, Tooltip("Base chase movement speed.")]
        private float chaseSpeed = 5.1f;

        [SerializeField, Tooltip("Speed bonus added to all states per installed Power Cell.")]
        private float speedBonusPerPowerCell = 0.35f;

        [Header("Timers (seconds)")]
        [SerializeField, Tooltip("Minimum idle pause at patrol waypoints.")]
        private float patrolPauseMin = 1.0f;

        [SerializeField, Tooltip("Maximum idle pause at patrol waypoints.")]
        private float patrolPauseMax = 2.5f;

        [SerializeField, Tooltip("Base duration spent scanning left/right when investigating a sound.")]
        private float investigatePauseDuration = 4.0f;

        [SerializeField, Tooltip("Reduction applied to investigate pause per installed Power Cell.")]
        private float investigatePauseReductionPerCell = 0.5f;

        [SerializeField, Tooltip("Minimum floor for investigate pause duration.")]
        private float minInvestigatePause = 2.0f;

        [SerializeField, Tooltip("Grace period in Chase after losing line-of-sight before entering Search.")]
        private float chaseLosGraceDuration = 3.0f;

        [SerializeField, Tooltip("Duration spent sweeping last known position in Search before returning to Patrol.")]
        private float searchDuration = 5.0f;

        [SerializeField, Tooltip("Repath interval while actively chasing the player.")]
        private float chaseRepathInterval = 0.15f;

        [Header("Catch Sequence")]
        [SerializeField, Tooltip("Distance in meters (with direct LOS) required to catch the player.")]
        private float catchDistance = 1.8f;

        [SerializeField, Tooltip("Total duration of the camera-snap caught sequence before emitting OnPlayerCaught.")]
        private float caughtSequenceDuration = 0.9f;

        [SerializeField, Tooltip("Peak FOV during the caught sequence punch.")]
        private float caughtPeakFov = 75f;

        [SerializeField, Tooltip("Initial local camera shake amplitude during the caught sequence.")]
        private float caughtShakeAmplitude = 0.045f;

        [Header("Anti-Stuck Watchdog")]
        [SerializeField, Tooltip("Time window (seconds) to check for movement stall.")]
        private float stuckCheckDuration = 3.0f;

        [SerializeField, Tooltip("Minimum displacement (meters) expected within the watchdog window.")]
        private float stuckMinDisplacement = 0.45f;

        [Header("Procedural Audio Cadence")]
        [SerializeField, Tooltip("Distance (meters) between heavy footsteps while patrolling.")]
        private float patrolStepStride = 1.35f;

        [SerializeField, Tooltip("Distance (meters) between heavy footsteps while investigating.")]
        private float investigateStepStride = 1.15f;

        [SerializeField, Tooltip("Distance (meters) between heavy footsteps while chasing.")]
        private float chaseStepStride = 0.95f;

        [SerializeField, Tooltip("Cooldown (seconds) between metallic alert cues.")]
        private float alertCueCooldown = 0.4f;

        [Header("Look Sweep & Visual Sway")]
        [SerializeField, Tooltip("Yaw sweep amplitude (degrees) when scanning in Investigate/Search.")]
        private float sweepAngleDegrees = 55f;

        [SerializeField, Tooltip("Yaw sweep speed (radians/sec) when scanning.")]
        private float sweepSpeed = 1.75f;

        [Header("Smart Hunter — Memory, Intercept, Locker Check & Anti-Cheese")]
        [SerializeField, Tooltip("Minimum cooldown (seconds) before a patrol waypoint is preferred again.")]
        private float waypointRevisitCooldown = 22.0f;

        [SerializeField, Tooltip("Minimum velocity extrapolation lead time (seconds) when losing LOS in Chase.")]
        private float interceptLeadMin = 0.8f;

        [SerializeField, Tooltip("Maximum velocity extrapolation lead time (seconds) when losing LOS in Chase.")]
        private float interceptLeadMax = 1.2f;

        [SerializeField, Tooltip("Radius (meters) around Search point within which Subject-04 checks a nearby HidingLocker.")]
        private float lockerCheckRadius = 6.0f;

        [SerializeField, Tooltip("Duration (seconds) Subject-04 stares at a HidingLocker slit while breathing/scanning.")]
        private float lockerCheckDuration = 1.85f;

        [SerializeField, Tooltip("Brief predatory corner-entry hesitation (seconds) when losing LOS before lunging into Search.")]
        private float cornerHesitationDuration = 0.45f;

        [SerializeField, Tooltip("Cooldown (seconds) before re-checking the same locker.")]
        private float lockerCheckCooldown = 25.0f;

        [SerializeField, Tooltip("Distance (meters) player must relocate to reset linger anti-cheese timer.")]
        private float playerLingerRadius = 4.5f;

        [SerializeField, Tooltip("Seconds lingering safely in one zone before distant patrols bias gently closer.")]
        private float playerLingerThreshold = 16.0f;

        [Header("Gizmos")]
        [SerializeField, Tooltip("Show AI vision cone, sightlines, path, and waypoints when selected in Scene view.")]
        private bool drawGizmos = true;

        private NavMeshAgent _agent;
        private StalkerHearing _hearing;
        private StalkerVision _vision;

        private StalkerState _state = StalkerState.Patrol;
        private int _installedCells;
        private bool _eastLabUnlocked;
        private bool _isCatching;
        private bool _playerCaughtEmitted;

        private int _currentWaypointIndex = -1;
        private int _lastWaypointIndex = -1;
        private bool _isWaitingAtPoint;
        private float _pauseTimer;
        private float _sweepTime;
        private float _sweepBaseYaw;
        private float _chaseRepathTimer;
        private float _searchTimer;
        private float _alertCooldownTimer;

        private Vector3 _investigateTarget;
        private float _currentInvestigateLoudness;
        private float _stepAccumulator;
        private float _gaitTime;
        private float _breathTime;
        private float _headTwitchTimer;
        private float _headTwitchTargetRoll;
        private float _headTwitchCurrentRoll;
        private Vector3 _visualBaseLocalPos;
        private Quaternion _visualBaseLocalRot;
        private Quaternion _headBaseLocalRot = Quaternion.identity;
        private Vector3 _chestBaseLocalScale = Vector3.one;
        private Quaternion _armLBaseLocalRot = Quaternion.identity;
        private Quaternion _armRBaseLocalRot = Quaternion.identity;
        private Quaternion _thighLBaseLocalRot = Quaternion.identity;
        private Quaternion _thighRBaseLocalRot = Quaternion.identity;
        private Quaternion _shinLBaseLocalRot = Quaternion.identity;
        private Quaternion _shinRBaseLocalRot = Quaternion.identity;
        private MaterialPropertyBlock _emberMpb;
        private static readonly int EmberEmissionProp = Shader.PropertyToID("_EmissionColor");
        private static readonly int AnimStateHash = Animator.StringToHash("State");
        private static readonly int AnimSpeedHash = Animator.StringToHash("Speed");
        private static readonly int AnimCheckingLockerHash = Animator.StringToHash("IsCheckingLocker");
        private static readonly int AnimPeekingHash = Animator.StringToHash("IsPeeking");
        private static readonly int AnimCaughtHash = Animator.StringToHash("Caught");
        private float[] _waypointWeights = new float[32];

        private Vector3 _stuckAnchorPos;
        private float _stuckTimer;
        private float _partialChaseTimer;

        private readonly List<Transform> _tempValidWaypoints = new List<Transform>();
        private readonly Dictionary<Transform, float> _waypointLastVisited = new Dictionary<Transform, float>();
        private readonly Dictionary<int, float> _roomLastVisited = new Dictionary<int, float>();
        private readonly Dictionary<Transform, float> _lockerLastChecked = new Dictionary<Transform, float>();
        private readonly List<Transform> _cachedLockers = new List<Transform>();
        private NavMeshPath _pathCheck;

        // Smart Hunter runtime state
        private Vector3 _prevPlayerPos;
        private bool _hasPrevPlayerPos;
        private Vector3 _estimatedPlayerVelocity;
        private Vector3 _lastPredictedIntercept;
        private bool _usedInterceptPrediction;

        private bool _isWalkingToLocker;
        private bool _isCheckingLocker;
        private Transform _targetLocker;
        private float _cornerHesitationTimer;
        private float _raspBreathTimer;
        private float _lockerCheckTimer;
        private int _lockerCheckCount;

        private Vector3 _playerLingerAnchor;
        private bool _hasLingerAnchor;
        private float _playerLingerSeconds;
        private bool _antiCheeseBiasActive;

        public StalkerState CurrentState => _state;
        public int InstalledCells => _installedCells;
        public int ActiveWaypointCount => activeWaypoints.Count;
        public int EastLabWaypointCount => eastLabWaypoints.Count;
        public bool IsEastLabUnlocked => _eastLabUnlocked;
        public int VisitedWaypointCount => _waypointLastVisited.Count;
        public Vector3 LastPredictedIntercept => _lastPredictedIntercept;
        public bool UsedInterceptPrediction => _usedInterceptPrediction;
        private AudioLowPassFilter _spatialLowPass;
        private float _occlusionTimer;
        private int _envMaskCache;
        private float _currentOcclusionCutoff = 22000f;

        public float CurrentAudioOcclusionCutoff => _currentOcclusionCutoff;

        public bool IsCheckingLocker => _isCheckingLocker;
        public bool IsWalkingToLocker => _isWalkingToLocker;
        public string CurrentCheckedLockerName => _targetLocker != null ? _targetLocker.name : string.Empty;
        public int LockerCheckCount => _lockerCheckCount;
        public float PlayerLingerSeconds => _playerLingerSeconds;
        public bool AntiCheeseBiasActive => _antiCheeseBiasActive;

        public float CurrentPatrolSpeed => patrolSpeed + speedBonusPerPowerCell * _installedCells;
        public float CurrentInvestigateSpeed => investigateSpeed + speedBonusPerPowerCell * _installedCells;
        public float CurrentChaseSpeed => chaseSpeed + speedBonusPerPowerCell * _installedCells;
        public float CurrentInvestigatePause => Mathf.Max(minInvestigatePause, investigatePauseDuration - investigatePauseReductionPerCell * _installedCells);
        public float RemainingSearchTimer => _searchTimer;
        public float RemainingPauseTimer => _pauseTimer;
        public float DistanceToPlayer => _vision != null ? _vision.DistanceToPlayer : 999f;
        public bool IsCatching => _isCatching;
        public NavMeshAgent Agent => _agent;
        public StalkerVision Vision => _vision;

        private void Awake()
        {
            _agent = GetComponent<NavMeshAgent>();
            _hearing = GetComponent<StalkerHearing>();
            _vision = GetComponent<StalkerVision>();
            _pathCheck = new NavMeshPath();

            if (spatialAudio == null)
            {
                spatialAudio = GetComponent<AudioSource>();
            }
            if (spatialAudio != null)
            {
                _spatialLowPass = spatialAudio.GetComponent<AudioLowPassFilter>();
                if (_spatialLowPass == null)
                {
                    _spatialLowPass = spatialAudio.gameObject.AddComponent<AudioLowPassFilter>();
                }
                _spatialLowPass.cutoffFrequency = 22000f;
            }
            int envLayer = LayerMask.NameToLayer("Environment");
            _envMaskCache = envLayer >= 0 ? (1 << envLayer) : 0;
            if (visualRoot == null)
            {
                visualRoot = transform.Find("Visual_Root");
            }
            if (visualRoot != null)
            {
                _visualBaseLocalPos = visualRoot.localPosition;
                _visualBaseLocalRot = visualRoot.localRotation;
                if (headPivot == null) headPivot = visualRoot.Find("Head_Pivot");
                if (chestPivot == null) chestPivot = visualRoot.Find("Chest_Pivot");
                if (armLeftPivot == null) armLeftPivot = visualRoot.Find("Arm_L_Pivot");
                if (armRightPivot == null) armRightPivot = visualRoot.Find("Arm_R_Pivot");
            }
            if (headPivot != null) _headBaseLocalRot = headPivot.localRotation;
            if (chestPivot != null) _chestBaseLocalScale = chestPivot.localScale;
            if (armLeftPivot != null) _armLBaseLocalRot = armLeftPivot.localRotation;
            if (armRightPivot != null) _armRBaseLocalRot = armRightPivot.localRotation;
            if (thighLeftPivot != null) _thighLBaseLocalRot = thighLeftPivot.localRotation;
            if (thighRightPivot != null) _thighRBaseLocalRot = thighRightPivot.localRotation;
            if (shinLeftPivot != null) _shinLBaseLocalRot = shinLeftPivot.localRotation;
            if (shinRightPivot != null) _shinRBaseLocalRot = shinRightPivot.localRotation;
            _headTwitchTimer = Random.Range(0.9f, 2.4f);

            ConfigureAgentDefaults();
            if (difficultyConfig != null)
            {
                ApplyDifficulty(difficultyConfig);
            }
            else if (GameDifficultyConfig.ActiveConfig != null)
            {
                ApplyDifficulty(GameDifficultyConfig.ActiveConfig);
            }
            AutoPopulateWaypointsIfEmpty();
        }

        public void ApplyDifficulty(GameDifficultyConfig config)
        {
            if (config == null) return;
            difficultyConfig = config;
            patrolSpeed = config.StalkerPatrolSpeed;
            investigateSpeed = config.StalkerInvestigateSpeed;
            chaseSpeed = config.StalkerChaseSpeed;
            speedBonusPerPowerCell = config.SpeedEscalationPerCell;
            if (_vision != null) _vision.ApplyDifficulty(config);
            if (_hearing != null) _hearing.ApplyDifficulty(config);
            ApplyStateSpeedAndBraking();
        }

        private void OnEnable()
        {
            if (_hearing != null)
            {
                _hearing.OnNoiseHeard += HandleNoiseHeard;
            }
            GameEvents.OnPowerCellInstalled += HandlePowerCellInstalled;
            GameEvents.OnDoorUnlocked += HandleDoorUnlocked;
        }

        private void OnDisable()
        {
            if (_hearing != null)
            {
                _hearing.OnNoiseHeard -= HandleNoiseHeard;
            }
            GameEvents.OnPowerCellInstalled -= HandlePowerCellInstalled;
            GameEvents.OnDoorUnlocked -= HandleDoorUnlocked;
        }

        private void Start()
        {
            if (NavMesh.SamplePosition(transform.position, out NavMeshHit hit, 2.0f, NavMesh.AllAreas))
            {
                _agent.Warp(hit.position);
            }

            CacheHidingLockers();
            _stuckAnchorPos = transform.position;
            ApplyStateSpeedAndBraking();
            GameEvents.EmitStalkerStateChanged(_state);
            PickNextPatrolWaypoint();
        }

        private void CacheHidingLockers()
        {
            _cachedLockers.Clear();
            GameObject[] spots = GameObject.FindGameObjectsWithTag("HidingSpot");
            for (int i = 0; i < spots.Length; i++)
            {
                if (spots[i] != null && !_cachedLockers.Contains(spots[i].transform))
                {
                    _cachedLockers.Add(spots[i].transform);
                }
            }
        }

        private void Update()
        {
            if (_isCatching)
            {
                return;
            }

            bool playing = GameStateManager.Instance == null || GameStateManager.Instance.IsPlaying;
            if (!playing)
            {
                if (_agent != null && _agent.isOnNavMesh)
                {
                    _agent.isStopped = true;
                }
                return;
            }

            if (_agent != null && _agent.isOnNavMesh && !_isWaitingAtPoint)
            {
                _agent.isStopped = false;
            }

            if (_alertCooldownTimer > 0f)
            {
                _alertCooldownTimer -= Time.deltaTime;
            }

            _vision.TickVision(Time.deltaTime);
            UpdatePlayerTracking(Time.deltaTime);

            switch (_state)
            {
                case StalkerState.Patrol:
                    TickPatrol();
                    break;
                case StalkerState.Investigate:
                    TickInvestigate();
                    break;
                case StalkerState.Chase:
                    TickChase();
                    break;
                case StalkerState.Search:
                    TickSearch();
                    break;
            }

            UpdateFootstepAudio();
            UpdateProceduralGait();
            TickAudioOcclusion();
            UpdateAntiStuckWatchdog();
        }

        private void ConfigureAgentDefaults()
        {
            _agent.agentTypeID = 0;
            _agent.radius = 0.45f;
            _agent.height = 2.0f;
            _agent.speed = patrolSpeed;
            _agent.angularSpeed = 360f;
            _agent.acceleration = 14f;
            _agent.stoppingDistance = 0.65f;
            _agent.autoBraking = true;
            _agent.obstacleAvoidanceType = ObstacleAvoidanceType.HighQualityObstacleAvoidance;
            _agent.areaMask = NavMesh.AllAreas;
        }

        private void AutoPopulateWaypointsIfEmpty()
        {
            GameObject wpRoot = GameObject.Find("Level_Waypoints");
            if (wpRoot == null)
            {
                return;
            }

            if (activeWaypoints.Count == 0)
            {
                Transform accessible = wpRoot.transform.Find("Waypoints_Accessible");
                if (accessible != null)
                {
                    for (int i = 0; i < accessible.childCount; i++)
                    {
                        activeWaypoints.Add(accessible.GetChild(i));
                    }
                }
            }

            if (eastLabWaypoints.Count == 0)
            {
                Transform eastGroup = wpRoot.transform.Find("Waypoints_EastLab_Locked");
                if (eastGroup != null)
                {
                    for (int i = 0; i < eastGroup.childCount; i++)
                    {
                        eastLabWaypoints.Add(eastGroup.GetChild(i));
                    }
                }
            }
        }

        private void UpdatePlayerTracking(float dt)
        {
            if (_vision == null || _vision.PlayerTransform == null || dt <= 0.0001f)
            {
                return;
            }

            Vector3 pPos = _vision.PlayerTransform.position;
            if (!_hasPrevPlayerPos)
            {
                _prevPlayerPos = pPos;
                _hasPrevPlayerPos = true;
            }
            else
            {
                Vector3 rawVel = (pPos - _prevPlayerPos) / dt;
                rawVel.y = 0f;
                // Ignore teleports (e.g. entering/exiting locker or respawn)
                if (rawVel.sqrMagnitude < 100f)
                {
                    _estimatedPlayerVelocity = Vector3.Lerp(_estimatedPlayerVelocity, rawVel, Mathf.Clamp01(dt * 7.5f));
                }
                _prevPlayerPos = pPos;
            }

            // Anti-cheese lingering tracker (only biases patrol choice; never cheats vision or teleports)
            if (!_hasLingerAnchor)
            {
                _playerLingerAnchor = pPos;
                _hasLingerAnchor = true;
                _playerLingerSeconds = 0f;
            }
            else if (Vector3.Distance(pPos, _playerLingerAnchor) >= playerLingerRadius)
            {
                _playerLingerAnchor = pPos;
                _playerLingerSeconds = 0f;
                _antiCheeseBiasActive = false;
            }
            else
            {
                _playerLingerSeconds += dt;
                _antiCheeseBiasActive = _playerLingerSeconds >= playerLingerThreshold;
            }
        }

        private void TickPatrol()
        {
            if (_vision.CanSeePlayer)
            {
                EnterChase(true);
                return;
            }

            if (_isWaitingAtPoint)
            {
                _pauseTimer -= Time.deltaTime;
                if (_pauseTimer <= 0f)
                {
                    _isWaitingAtPoint = false;
                    PickNextPatrolWaypoint();
                }
                return;
            }

            if (HasArrived())
            {
                if (_currentWaypointIndex >= 0 && _currentWaypointIndex < activeWaypoints.Count)
                {
                    MarkWaypointVisited(activeWaypoints[_currentWaypointIndex]);
                }
                _isWaitingAtPoint = true;
                _pauseTimer = Random.Range(patrolPauseMin, patrolPauseMax);
                _agent.isStopped = true;
                ResetWatchdog();
            }
        }

        private void TickInvestigate()
        {
            if (_vision.CanSeePlayer)
            {
                EnterChase(true);
                return;
            }

            if (_isWaitingAtPoint)
            {
                ApplyLookSweep();
                _pauseTimer -= Time.deltaTime;
                if (_pauseTimer <= 0f)
                {
                    _isWaitingAtPoint = false;
                    TransitionToState(StalkerState.Patrol);
                    PickNextPatrolWaypoint();
                }
                return;
            }

            if (HasArrived())
            {
                BeginInvestigatePause();
            }
        }

        private void TickChase()
        {
            if (_vision.DistanceToPlayer <= catchDistance && _vision.HasDirectCatchLOS)
            {
                StartCoroutine(CaughtSequence());
                return;
            }

            if (_vision.TimeSinceLastSeen >= chaseLosGraceDuration)
            {
                Vector3 predicted = ComputeInterceptPrediction(_vision.LastSeenPosition);
                _cornerHesitationTimer = cornerHesitationDuration;
                EnterSearch(predicted);
                return;
            }

            _chaseRepathTimer -= Time.deltaTime;
            if (_chaseRepathTimer <= 0f)
            {
                _chaseRepathTimer = chaseRepathInterval;
                Vector3 target = _vision.CanSeePlayer && _vision.PlayerTransform != null
                    ? _vision.PlayerTransform.position
                    : _vision.LastSeenPosition;

                if (NavMesh.SamplePosition(target, out NavMeshHit hit, 2.5f, NavMesh.AllAreas))
                {
                    _agent.SetDestination(hit.position);
                }

                if (_agent.pathStatus == NavMeshPathStatus.PathPartial)
                {
                    _partialChaseTimer += chaseRepathInterval;
                    if (_partialChaseTimer >= stuckCheckDuration)
                    {
                        _partialChaseTimer = 0f;
                        EnterSearch(_agent.destination);
                    }
                }
                else
                {
                    _partialChaseTimer = 0f;
                }
            }
        }

        private void TickSearch()
        {
            if (_vision.CanSeePlayer)
            {
                _cornerHesitationTimer = 0f;
                ClearLockerCheckState();
                EnterChase(true);
                return;
            }

            // Menacing 0.45s corner-entry hesitation before lunging down the predicted path
            if (_cornerHesitationTimer > 0f)
            {
                _cornerHesitationTimer -= Time.deltaTime;
                if (_agent != null && _agent.isOnNavMesh) _agent.isStopped = true;
                TickProximityRaspBreath(0.88f);
                return;
            }
            if (_agent != null && _agent.isOnNavMesh && _agent.isStopped && !_isCheckingLocker && !_isWaitingAtPoint)
            {
                _agent.isStopped = false;
            }

            TickProximityRaspBreath(_isCheckingLocker ? 0.95f : 0.65f);

            // Phase A: Actively staring & breathing in front of a nearby HidingLocker door slit
            if (_isCheckingLocker)
            {
                FaceTargetYaw(_targetLocker != null ? _targetLocker.position : transform.position + transform.forward, 8.0f);
                // Subtle predatory head scan while staring through the slit
                _sweepTime += Time.deltaTime * (sweepSpeed * 0.85f);
                transform.rotation = Quaternion.Euler(0f, _sweepBaseYaw + Mathf.Sin(_sweepTime) * 18f, 0f);
                _lockerCheckTimer -= Time.deltaTime;
                if (_lockerCheckTimer <= 0f)
                {
                    ClearLockerCheckState();
                    _isWaitingAtPoint = false;
                    TransitionToState(StalkerState.Patrol);
                    PickNextPatrolWaypoint();
                }
                return;
            }

            // Phase B: Walking up to a nearby locker inside Search
            if (_isWalkingToLocker)
            {
                if (HasArrived())
                {
                    _isWalkingToLocker = false;
                    _isCheckingLocker = true;
                    _lockerCheckTimer = lockerCheckDuration;
                    _lockerCheckCount++;
                    if (_targetLocker != null)
                    {
                        _lockerLastChecked[_targetLocker] = Time.time;
                        Vector3 toLocker = _targetLocker.position - transform.position;
                        toLocker.y = 0f;
                        if (toLocker.sqrMagnitude > 0.01f)
                        {
                            _sweepBaseYaw = Quaternion.LookRotation(toLocker.normalized).eulerAngles.y;
                            transform.rotation = Quaternion.Euler(0f, _sweepBaseYaw, 0f);
                        }
                    }
                    else
                    {
                        _sweepBaseYaw = transform.eulerAngles.y;
                    }
                    _sweepTime = 0f;
                    _agent.isStopped = true;
                    PlayAlertCue();
                    AudioManager.Instance?.PlayStalkerRaspBreathAtPoint(transform.position + Vector3.up * 1.55f, 0.85f, 15f);
                    if (_vision != null && _vision.PlayerStealth != null && _vision.PlayerStealth.IsHidden && _vision.DistanceToPlayer <= 4.5f)
                    {
                        AdaptiveAudioMixer.Instance?.TriggerBark("locker_near");
                    }
                    ResetWatchdog();
                }
                return;
            }

            if (_isWaitingAtPoint)
            {
                ApplyLookSweep();
                _searchTimer -= Time.deltaTime;
                if (_searchTimer <= 0f)
                {
                    _isWaitingAtPoint = false;
                    TransitionToState(StalkerState.Patrol);
                    PickNextPatrolWaypoint();
                }
                return;
            }

            if (HasArrived())
            {
                if (TryBeginNearbyLockerCheck(transform.position))
                {
                    return;
                }
                _isWaitingAtPoint = true;
                _searchTimer = searchDuration;
                _sweepBaseYaw = transform.eulerAngles.y;
                _sweepTime = 0f;
                _agent.isStopped = true;
                ResetWatchdog();
            }
        }

        private void TickProximityRaspBreath(float stateGain)
        {
            if (_vision == null || AudioManager.Instance == null) return;
            float dist = _vision.DistanceToPlayer;
            if (dist > 14.5f) return;

            _raspBreathTimer -= Time.deltaTime;
            if (_raspBreathTimer > 0f) return;

            _raspBreathTimer = _isCheckingLocker ? Random.Range(2.1f, 2.7f) : Random.Range(2.8f, 3.8f);
            float prox = 1f - Mathf.InverseLerp(2.0f, 14.5f, dist);
            float vol = Mathf.Clamp01(0.24f + prox * 0.72f) * stateGain;
            AudioManager.Instance.PlayStalkerRaspBreathAtPoint(transform.position + Vector3.up * 1.6f, vol, 16f);
        }

        private Vector3 ComputeInterceptPrediction(Vector3 lastSeenPos)
        {
            _usedInterceptPrediction = false;
            Vector3 vel = _estimatedPlayerVelocity;
            if (vel.sqrMagnitude < 0.25f)
            {
                _lastPredictedIntercept = lastSeenPos;
                return lastSeenPos;
            }

            float lead = Random.Range(interceptLeadMin, interceptLeadMax);
            Vector3 extrapolated = lastSeenPos + vel * lead;
            Vector3 chosen = extrapolated;

            // Bias gently toward the nearest accessible doorway/waypoint aligned with player heading
            float bestScore = float.MaxValue;
            Vector3 moveDir = vel.normalized;
            for (int i = 0; i < activeWaypoints.Count; i++)
            {
                Transform wp = activeWaypoints[i];
                if (wp == null) continue;
                Vector3 toWp = wp.position - lastSeenPos;
                toWp.y = 0f;
                float distToExtrap = Vector3.Distance(wp.position, extrapolated);
                if (distToExtrap < 6.0f && Vector3.Dot(moveDir, toWp.normalized) > 0.35f)
                {
                    if (distToExtrap < bestScore && NavMesh.SamplePosition(wp.position, out NavMeshHit wpHit, 1.5f, NavMesh.AllAreas))
                    {
                        bestScore = distToExtrap;
                        chosen = wpHit.position;
                    }
                }
            }

            if (NavMesh.SamplePosition(chosen, out NavMeshHit finalHit, 2.5f, NavMesh.AllAreas))
            {
                _lastPredictedIntercept = finalHit.position;
                _usedInterceptPrediction = true;
                return finalHit.position;
            }

            _lastPredictedIntercept = lastSeenPos;
            return lastSeenPos;
        }

        public bool TryBeginNearbyLockerCheck(Vector3 originPos)
        {
            if (_cachedLockers.Count == 0) CacheHidingLockers();

            Transform best = null;
            float bestDist = lockerCheckRadius;
            float now = Time.time;

            for (int i = 0; i < _cachedLockers.Count; i++)
            {
                Transform lk = _cachedLockers[i];
                if (lk == null) continue;
                if (_lockerLastChecked.TryGetValue(lk, out float lastT) && now - lastT < lockerCheckCooldown) continue;
                float d = Vector3.Distance(originPos, lk.position);
                if (d <= bestDist)
                {
                    bestDist = d;
                    best = lk;
                }
            }

            if (best == null) return false;

            Vector3 standPos = best.position + best.forward * 1.25f;
            Transform outside = best.Find("OutsideAnchor");
            if (outside != null) standPos = outside.position;

            if (!NavMesh.SamplePosition(standPos, out NavMeshHit hit, 1.8f, NavMesh.AllAreas)) return false;

            _targetLocker = best;
            _isWaitingAtPoint = false;
            _isWalkingToLocker = true;
            _isCheckingLocker = false;
            _agent.isStopped = false;
            _agent.ResetPath();
            _agent.SetDestination(hit.position);
            ResetWatchdog();
            return true;
        }

        private void ClearLockerCheckState()
        {
            _isWalkingToLocker = false;
            _isCheckingLocker = false;
            _targetLocker = null;
            _lockerCheckTimer = 0f;
        }

        private void FaceTargetYaw(Vector3 worldTarget, float turnSpeed)
        {
            Vector3 dir = worldTarget - transform.position;
            dir.y = 0f;
            if (dir.sqrMagnitude < 0.001f) return;
            Quaternion targetRot = Quaternion.LookRotation(dir.normalized);
            transform.rotation = Quaternion.Slerp(transform.rotation, targetRot, Time.deltaTime * turnSpeed);
        }

        private void MarkWaypointVisited(Transform wp)
        {
            if (wp == null) return;
            float now = Time.time;
            _waypointLastVisited[wp] = now;
            _roomLastVisited[GetRoomBucket(wp.position)] = now;
        }

        private static int GetRoomBucket(Vector3 pos)
        {
            if (pos.x < -10f && pos.z < 5f) return 1;      // West Medbay
            if (pos.x < -6f && pos.z >= 5f) return 2;      // NW Loop
            if (pos.x > 10f && pos.z < 5f) return 3;       // East Lab
            if (pos.x > 6f && pos.z >= 5f) return 4;       // NE Loop
            if (pos.z >= 10f) return 5;                    // North Storage
            if (Mathf.Abs(pos.x) <= 6f && Mathf.Abs(pos.z) <= 6f) return 0; // Main Hub
            return 6;                                      // Corridors
        }

        public void InjectTestVelocity(Vector3 vel)
        {
            _estimatedPlayerVelocity = vel;
        }

        public Vector3 TestComputeIntercept(Vector3 lastSeenPos)
        {
            return ComputeInterceptPrediction(lastSeenPos);
        }

        public void ForceSearchAt(Vector3 worldPos)
        {
            EnterSearch(worldPos);
        }

        private void HandleNoiseHeard(Vector3 position, float effectiveRadius, float perceivedLoudness, NoiseType type)
        {
            if (_isCatching || _state == StalkerState.Chase)
            {
                return;
            }

            bool isPowerCellOrHigh = effectiveRadius >= 18f || type == NoiseType.PowerCell;
            if (_state == StalkerState.Investigate && !isPowerCellOrHigh && perceivedLoudness <= _currentInvestigateLoudness)
            {
                return;
            }

            if (NavMesh.SamplePosition(position, out NavMeshHit hit, 2.5f, NavMesh.AllAreas))
            {
                _investigateTarget = hit.position;
                _currentInvestigateLoudness = perceivedLoudness;
                _isWaitingAtPoint = false;
                TransitionToState(StalkerState.Investigate);
                _agent.isStopped = false;
                _agent.ResetPath();
                _agent.SetDestination(_investigateTarget);
                ResetWatchdog();
            }
        }

        private void HandlePowerCellInstalled(int count)
        {
            _installedCells = Mathf.Clamp(count, 0, 3);
            ApplyStateSpeedAndBraking();
        }

        private void HandleDoorUnlocked(string doorId)
        {
            if (_eastLabUnlocked || string.IsNullOrEmpty(doorId))
            {
                return;
            }

            string lower = doorId.ToLowerInvariant();
            if (lower.Contains("east") || lower.Contains("keycard") || lower.Contains("latch"))
            {
                _eastLabUnlocked = true;
                for (int i = 0; i < eastLabWaypoints.Count; i++)
                {
                    Transform wp = eastLabWaypoints[i];
                    if (wp != null && !activeWaypoints.Contains(wp))
                    {
                        activeWaypoints.Add(wp);
                    }
                }
            }
        }

        private void EnterChase(bool playAlert)
        {
            _isWaitingAtPoint = false;
            _chaseRepathTimer = 0f;
            _partialChaseTimer = 0f;
            TransitionToState(StalkerState.Chase);
            if (_agent.isOnNavMesh)
            {
                _agent.isStopped = false;
                if (_vision.PlayerTransform != null)
                {
                    _agent.SetDestination(_vision.PlayerTransform.position);
                }
            }

            if (playAlert && _alertCooldownTimer <= 0f)
            {
                PlayAlertCue();
                _alertCooldownTimer = alertCueCooldown;
            }
            ResetWatchdog();
        }

        private void EnterSearch(Vector3 targetPosition)
        {
            ClearLockerCheckState();
            _isWaitingAtPoint = false;
            _searchTimer = searchDuration;
            TransitionToState(StalkerState.Search);

            // Immediately queue nearby locker inspection if within range!
            if (TryBeginNearbyLockerCheck(targetPosition))
            {
                return;
            }

            if (NavMesh.SamplePosition(targetPosition, out NavMeshHit hit, 2.5f, NavMesh.AllAreas))
            {
                _agent.isStopped = false;
                _agent.SetDestination(hit.position);
            }
            else
            {
                _isWaitingAtPoint = true;
                _sweepBaseYaw = transform.eulerAngles.y;
                _sweepTime = 0f;
                _agent.isStopped = true;
            }
            ResetWatchdog();
        }

        private void BeginInvestigatePause()
        {
            _isWaitingAtPoint = true;
            _pauseTimer = CurrentInvestigatePause;
            _sweepBaseYaw = transform.eulerAngles.y;
            _sweepTime = 0f;
            _agent.isStopped = true;
            ResetWatchdog();
        }

        private void ApplyLookSweep()
        {
            _sweepTime += Time.deltaTime * sweepSpeed;
            float offset = Mathf.Sin(_sweepTime) * sweepAngleDegrees;
            transform.rotation = Quaternion.Euler(0f, _sweepBaseYaw + offset, 0f);
        }

        private void TransitionToState(StalkerState next)
        {
            if (_state == next)
            {
                return;
            }

            _state = next;
            ApplyStateSpeedAndBraking();
            GameEvents.EmitStalkerStateChanged(_state);
        }

        private void ApplyStateSpeedAndBraking()
        {
            if (_agent == null)
            {
                return;
            }

            switch (_state)
            {
                case StalkerState.Patrol:
                    _agent.speed = CurrentPatrolSpeed;
                    _agent.stoppingDistance = 0.65f;
                    _agent.autoBraking = true;
                    break;
                case StalkerState.Investigate:
                case StalkerState.Search:
                    _agent.speed = CurrentInvestigateSpeed;
                    _agent.stoppingDistance = 0.65f;
                    _agent.autoBraking = true;
                    break;
                case StalkerState.Chase:
                    _agent.speed = CurrentChaseSpeed;
                    _agent.stoppingDistance = 0.2f;
                    _agent.autoBraking = false;
                    break;
                case StalkerState.Catching:
                case StalkerState.Caught:
                    _agent.speed = 0f;
                    _agent.autoBraking = true;
                    break;
            }
        }

        private void PickNextPatrolWaypoint()
        {
            if (!_agent.isOnNavMesh || activeWaypoints.Count == 0)
            {
                return;
            }

            _tempValidWaypoints.Clear();
            for (int i = 0; i < activeWaypoints.Count; i++)
            {
                Transform wp = activeWaypoints[i];
                if (wp == null)
                {
                    continue;
                }

                if (_agent.CalculatePath(wp.position, _pathCheck) && _pathCheck.status == NavMeshPathStatus.PathComplete)
                {
                    _tempValidWaypoints.Add(wp);
                }
            }

            if (_tempValidWaypoints.Count == 0)
            {
                return;
            }

            Transform chosen;
            if (_tempValidWaypoints.Count == 1)
            {
                chosen = _tempValidWaypoints[0];
            }
            else
            {
                // Smart Search Memory + Room Weights + Anti-Cheese Linger Bias
                Transform prev = (_lastWaypointIndex >= 0 && _lastWaypointIndex < activeWaypoints.Count)
                    ? activeWaypoints[_lastWaypointIndex]
                    : null;
                int currentRoom = GetRoomBucket(transform.position);
                float now = Time.time;
                float totalWeight = 0f;
                float[] weights = _waypointWeights;
                if (weights.Length < _tempValidWaypoints.Count)
                {
                    weights = new float[_tempValidWaypoints.Count];
                    _waypointWeights = weights;
                }
                Vector3 lingerPos = _vision != null && _vision.PlayerTransform != null ? _vision.PlayerTransform.position : transform.position;

                for (int i = 0; i < _tempValidWaypoints.Count; i++)
                {
                    Transform wp = _tempValidWaypoints[i];
                    if (wp == prev)
                    {
                        weights[i] = 0.05f; // Never ping-pong the exact previous waypoint
                        totalWeight += weights[i];
                        continue;
                    }

                    float timeSinceWp = _waypointLastVisited.TryGetValue(wp, out float tWp) ? (now - tWp) : 999f;
                    int room = GetRoomBucket(wp.position);
                    float timeSinceRoom = _roomLastVisited.TryGetValue(room, out float tRm) ? (now - tRm) : 999f;

                    float w = 1.0f;
                    // Strongly reward unvisited waypoints & rooms past cooldown
                    w *= timeSinceWp >= waypointRevisitCooldown ? 2.4f : Mathf.Lerp(0.18f, 1.0f, timeSinceWp / Mathf.Max(1f, waypointRevisitCooldown));
                    if (room == currentRoom) w *= 0.42f;
                    else if (timeSinceRoom >= waypointRevisitCooldown * 0.85f) w *= 1.9f;

                    // Gentle dynamic director anti-cheese bias when player lingers in one zone
                    if (_antiCheeseBiasActive)
                    {
                        float distToPlayer = Vector3.Distance(wp.position, lingerPos);
                        if (distToPlayer < 11.0f) w *= 2.8f;
                        else if (distToPlayer < 16.0f) w *= 1.45f;
                    }

                    weights[i] = Mathf.Max(0.05f, w);
                    totalWeight += weights[i];
                }

                float roll = Random.value * totalWeight;
                float acc = 0f;
                chosen = _tempValidWaypoints[_tempValidWaypoints.Count - 1];
                for (int i = 0; i < _tempValidWaypoints.Count; i++)
                {
                    acc += weights[i];
                    if (roll <= acc)
                    {
                        chosen = _tempValidWaypoints[i];
                        break;
                    }
                }
            }

            _lastWaypointIndex = _currentWaypointIndex;
            _currentWaypointIndex = activeWaypoints.IndexOf(chosen);
            MarkWaypointVisited(chosen);
            _agent.isStopped = false;
            _agent.SetDestination(chosen.position);
            ResetWatchdog();
        }

        private bool HasArrived()
        {
            if (!_agent.isOnNavMesh || _agent.pathPending)
            {
                return false;
            }

            return _agent.remainingDistance <= Mathf.Max(_agent.stoppingDistance + 0.1f, 0.7f);
        }

        private void UpdateAntiStuckWatchdog()
        {
            if (_isWaitingAtPoint || !_agent.isOnNavMesh || _agent.isStopped || !_agent.hasPath)
            {
                ResetWatchdog();
                return;
            }

            _stuckTimer += Time.deltaTime;
            if (_stuckTimer < stuckCheckDuration)
            {
                return;
            }

            float moved = Vector3.Distance(transform.position, _stuckAnchorPos);
            ResetWatchdog();

            if (moved >= stuckMinDisplacement)
            {
                return;
            }

            if (_state == StalkerState.Patrol)
            {
                PickNextPatrolWaypoint();
            }
            else if (_state == StalkerState.Investigate)
            {
                BeginInvestigatePause();
            }
            else if (_state == StalkerState.Search)
            {
                _isWaitingAtPoint = true;
                _searchTimer = Mathf.Min(_searchTimer, searchDuration);
                _sweepBaseYaw = transform.eulerAngles.y;
                _sweepTime = 0f;
                _agent.isStopped = true;
            }
            else if (_state == StalkerState.Chase)
            {
                _agent.ResetPath();
                _chaseRepathTimer = 0f;
            }
        }

        private void ResetWatchdog()
        {
            _stuckAnchorPos = transform.position;
            _stuckTimer = 0f;
        }

        private void UpdateFootstepAudio()
        {
            if (!_agent.isOnNavMesh || _isWaitingAtPoint || _agent.isStopped)
            {
                _stepAccumulator = 0f;
                return;
            }

            float speed = _agent.velocity.magnitude;
            if (speed < 0.25f)
            {
                return;
            }

            _stepAccumulator += speed * Time.deltaTime;
            float stride = _state == StalkerState.Chase ? chaseStepStride
                : (_state == StalkerState.Investigate || _state == StalkerState.Search ? investigateStepStride : patrolStepStride);

            if (_stepAccumulator >= stride)
            {
                _stepAccumulator -= stride;
                float vol = _state == StalkerState.Chase ? 0.85f
                    : (_state == StalkerState.Investigate || _state == StalkerState.Search ? 0.55f : 0.35f);
                PlaySpatialFootstep(vol);
            }
        }

        private void TickAudioOcclusion()
        {
            if (_spatialLowPass == null || _vision == null || _vision.PlayerTransform == null || _envMaskCache == 0)
            {
                return;
            }

            _occlusionTimer -= Time.deltaTime;
            if (_occlusionTimer > 0f)
            {
                return;
            }
            _occlusionTimer = 0.15f;

            Vector3 from = transform.position + Vector3.up * 1.4f;
            Vector3 to = _vision.PlayerTransform.position + Vector3.up * 1.4f;
            Vector3 delta = to - from;
            float dist = delta.magnitude;
            if (dist < 0.25f)
            {
                _currentOcclusionCutoff = 22000f;
            }
            else
            {
                bool blocked = Physics.Raycast(from, delta / dist, dist, _envMaskCache, QueryTriggerInteraction.Ignore);
                float targetHz = blocked ? 550f : 22000f;
                _currentOcclusionCutoff = Mathf.Lerp(_currentOcclusionCutoff, targetHz, 0.55f);
            }
            _spatialLowPass.cutoffFrequency = _currentOcclusionCutoff;
        }

        private void UpdateProceduralGait()
        {
            if (visualRoot == null)
            {
                return;
            }

            float dt = Time.deltaTime;
            float speed = _agent != null ? _agent.velocity.magnitude : 0f;
            if (subjectAnimator != null)
            {
                subjectAnimator.SetInteger(AnimStateHash, (int)_state);
                subjectAnimator.SetFloat(AnimSpeedHash, speed);
                subjectAnimator.SetBool(AnimCheckingLockerHash, _isCheckingLocker);
                subjectAnimator.SetBool(AnimPeekingHash, _cornerHesitationTimer > 0f);
                // Keep additive chest ember glow alive alongside Blender skeletal clips
                if (chestEmberRenderer != null)
                {
                    if (_emberMpb == null) _emberMpb = new MaterialPropertyBlock();
                    _breathTime += Time.deltaTime * (_state == StalkerState.Chase ? 3.2f : 1.5f);
                    float emberWave = 0.65f + 0.35f * Mathf.Sin(_breathTime * 1.4f);
                    float baseGlow = _state == StalkerState.Chase ? 3.4f : (_state == StalkerState.Search ? 1.8f : 0.85f);
                    chestEmberRenderer.GetPropertyBlock(_emberMpb);
                    _emberMpb.SetColor(EmberEmissionProp, new Color(1.0f, 0.20f, 0.08f, 1f) * (baseGlow * emberWave));
                    chestEmberRenderer.SetPropertyBlock(_emberMpb);
                }
                return;
            }
            float speedNorm = Mathf.Clamp01(speed / Mathf.Max(0.1f, chaseSpeed));
            if (speed > 0.2f)
            {
                _gaitTime += dt * Mathf.Lerp(4.2f, 10.2f, speedNorm);
            }
            _breathTime += dt * (_state == StalkerState.Chase ? 3.2f : (_isCheckingLocker ? 2.6f : 1.35f));

            // Asymmetric stalking limp + predator crouch-lean during Chase
            float limpHarmonic = speed > 0.2f ? (Mathf.Abs(Mathf.Sin(_gaitTime)) * 0.75f + Mathf.Abs(Mathf.Sin(_gaitTime * 0.5f)) * 0.25f) : 0f;
            float bobY = limpHarmonic * (0.055f * (0.35f + 0.65f * speedNorm));
            float crouchDrop = _state == StalkerState.Chase ? -0.09f : (_isCheckingLocker ? -0.05f : 0f);
            float swayZ = speed > 0.2f ? Mathf.Sin(_gaitTime * 0.5f) * (3.8f * speedNorm) + 1.4f * speedNorm : 0f;
            float targetLeanX = _state == StalkerState.Chase ? 18f : (_isCheckingLocker ? 15f : (_state == StalkerState.Investigate || _state == StalkerState.Search ? 8f : 4f));

            visualRoot.localPosition = _visualBaseLocalPos + new Vector3(0f, bobY + crouchDrop, 0f);
            Quaternion targetRot = _visualBaseLocalRot * Quaternion.Euler(targetLeanX, 0f, swayZ);
            visualRoot.localRotation = Quaternion.Slerp(visualRoot.localRotation, targetRot, dt * 6f);

            // Breathing ribcage expansion
            if (chestPivot != null)
            {
                float pulse = Mathf.Sin(_breathTime);
                float amp = _state == StalkerState.Chase ? 0.055f : (_isCheckingLocker ? 0.068f : 0.028f);
                chestPivot.localScale = new Vector3(
                    _chestBaseLocalScale.x * (1f + pulse * amp),
                    _chestBaseLocalScale.y * (1f + pulse * amp * 0.35f),
                    _chestBaseLocalScale.z * (1f + pulse * amp * 1.15f));
            }

            // Twitchy asymmetric head tilt
            if (headPivot != null)
            {
                _headTwitchTimer -= dt;
                if (_headTwitchTimer <= 0f)
                {
                    _headTwitchTimer = _state == StalkerState.Chase ? Random.Range(0.25f, 0.85f) : Random.Range(1.2f, 3.1f);
                    _headTwitchTargetRoll = Random.Range(-13f, 13f);
                }
                float snapSpeed = _state == StalkerState.Chase ? 16f : 11f;
                _headTwitchCurrentRoll = Mathf.Lerp(_headTwitchCurrentRoll, _headTwitchTargetRoll, dt * snapSpeed);
                float headPitch = _state == StalkerState.Chase ? -14f : 4f;
                float headYaw = _state == StalkerState.Investigate || _state == StalkerState.Search ? Mathf.Sin(_breathTime * 1.7f) * 9f : 0f;
                headPivot.localRotation = _headBaseLocalRot * Quaternion.Euler(headPitch, headYaw, _headTwitchCurrentRoll);
            }

            // Uneven arm swing
            if (armLeftPivot != null)
            {
                float swingL = speed > 0.2f ? Mathf.Sin(_gaitTime * 0.5f) * (20f * speedNorm) : Mathf.Sin(_breathTime) * 2.5f;
                float reachL = _state == StalkerState.Chase ? -26f : -6f;
                armLeftPivot.localRotation = _armLBaseLocalRot * Quaternion.Euler(swingL + reachL, 0f, -4f);
            }
            if (armRightPivot != null)
            {
                float swingR = speed > 0.2f ? -Mathf.Sin(_gaitTime * 0.5f + 0.35f) * (15f * speedNorm) : -Mathf.Sin(_breathTime + 0.8f) * 2.5f;
                float reachR = _state == StalkerState.Chase ? -32f : -10f;
                armRightPivot.localRotation = _armRBaseLocalRot * Quaternion.Euler(swingR + reachR, 0f, 4f);
            }

            // Organic bipedal stride on rigged leg bones (safe no-op when unassigned)
            if (thighLeftPivot != null && thighRightPivot != null)
            {
                float stride = speed > 0.2f ? Mathf.Sin(_gaitTime * 0.5f) * (22f * speedNorm) : 0f;
                thighLeftPivot.localRotation = _thighLBaseLocalRot * Quaternion.Euler(stride, 0f, 0f);
                thighRightPivot.localRotation = _thighRBaseLocalRot * Quaternion.Euler(-stride, 0f, 0f);
                if (shinLeftPivot != null)
                {
                    float kneeL = speed > 0.2f ? Mathf.Max(0f, -Mathf.Cos(_gaitTime * 0.5f)) * (26f * speedNorm) : 0f;
                    shinLeftPivot.localRotation = _shinLBaseLocalRot * Quaternion.Euler(kneeL, 0f, 0f);
                }
                if (shinRightPivot != null)
                {
                    float kneeR = speed > 0.2f ? Mathf.Max(0f, Mathf.Cos(_gaitTime * 0.5f)) * (26f * speedNorm) : 0f;
                    shinRightPivot.localRotation = _shinRBaseLocalRot * Quaternion.Euler(kneeR, 0f, 0f);
                }
            }

            // Faint pulsing chest core ember (subtle when patrolling, hotter during Chase)
            if (chestEmberRenderer != null)
            {
                if (_emberMpb == null) _emberMpb = new MaterialPropertyBlock();
                float emberWave = 0.65f + 0.35f * Mathf.Sin(_breathTime * 1.4f);
                float baseGlow = _state == StalkerState.Chase ? 3.2f : (_state == StalkerState.Investigate || _state == StalkerState.Search ? 1.5f : 0.75f);
                Color col = new Color(1.0f, 0.20f, 0.08f, 1f) * (baseGlow * emberWave);
                chestEmberRenderer.GetPropertyBlock(_emberMpb);
                _emberMpb.SetColor(EmberEmissionProp, col);
                chestEmberRenderer.SetPropertyBlock(_emberMpb);
            }
        }

        private IEnumerator CaughtSequence()
        {
            if (_isCatching || _playerCaughtEmitted)
            {
                yield break;
            }

            _isCatching = true;
            _isWaitingAtPoint = true;
            if (_agent != null && _agent.isOnNavMesh)
            {
                _agent.isStopped = true;
                _agent.velocity = Vector3.zero;
            }

            TransitionToState(StalkerState.Caught);

            PlayerStealthState stealth = _vision.PlayerStealth;
            FirstPersonController fpc = stealth != null ? stealth.FirstPerson : null;
            Transform camT = fpc != null ? fpc.PlayerCameraTransform : null;

            if (stealth != null)
            {
                stealth.SetInputLocked(true);
            }
            if (fpc != null)
            {
                fpc.SuppressCameraRotation = true;
            }

            // Brief eerie silence beat before firing the jumpscare sting.
            if (AudioManager.Instance != null)
            {
                AudioManager.Instance.TriggerAmbienceDuck(0.12f, 0.05f);
            }
            yield return new WaitForSecondsRealtime(0.10f);

            if (AudioManager.Instance != null)
            {
                AudioManager.Instance.PlayJumpscareSting(1.0f);
            }
            PlayAlertCue();
            if (subjectAnimator != null)
            {
                subjectAnimator.SetTrigger(AnimCaughtHash);
            }
            FlashlightController fl = fpc != null ? fpc.GetComponentInChildren<FlashlightController>() : null;

            Quaternion startCamRot = camT != null ? camT.rotation : Quaternion.identity;
            float elapsed = 0f;
            float duration = Mathf.Max(1.6f, caughtSequenceDuration);

            while (elapsed < duration)
            {
                elapsed += Time.unscaledDeltaTime;
                float t = Mathf.Clamp01(elapsed / duration);

                if (fl != null)
                {
                    float strobe = Mathf.Sin(elapsed * 42f) > 0.1f ? 1.0f : 0.08f;
                    fl.SetExternalFlicker("caught_strobe", strobe);
                }

                // Face directly into Stalker's eyes.
                if (camT != null)
                {
                    Vector3 toEyes = _vision.EyeOrigin.position - camT.position;
                    if (toEyes.sqrMagnitude > 0.001f)
                    {
                        Quaternion targetRot = Quaternion.LookRotation(toEyes.normalized, Vector3.up);
                        camT.rotation = Quaternion.Slerp(startCamRot, targetRot, Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(t * 2.2f)));
                    }
                }

                // FOV punch (60 -> 75 -> 58 -> 60) + decaying camera shake.
                if (fpc != null)
                {
                    float fovOffset;
                    if (t < 0.25f)
                    {
                        fovOffset = Mathf.Lerp(0f, caughtPeakFov - 60f, t / 0.25f);
                    }
                    else
                    {
                        fovOffset = Mathf.Lerp(caughtPeakFov - 60f, -2f, (t - 0.25f) / 0.75f);
                    }

                    float shakeDecay = (1f - t) * caughtShakeAmplitude;
                    Vector3 shake = new Vector3(
                        Random.Range(-shakeDecay, shakeDecay),
                        Random.Range(-shakeDecay, shakeDecay),
                        0f);
                    fpc.SetExternalCameraModifiers(fovOffset, shake);
                }

                yield return null;
            }

            // Restore camera modifiers cleanly before ending sequence.
            if (fl != null)
            {
                fl.ClearExternalFlicker("caught_strobe");
            }
            if (fpc != null)
            {
                fpc.SetExternalCameraModifiers(0f, Vector3.zero);
            }

            if (!_playerCaughtEmitted)
            {
                _playerCaughtEmitted = true;
                GameEvents.EmitPlayerCaught();
            }
        }

        private void PlaySpatialFootstep(float volume)
        {
            if (spatialAudio == null || AudioManager.Instance == null)
            {
                return;
            }

            AudioClip clip = AudioManager.Instance.StalkerFootstepClip;
            if (clip == null)
            {
                return;
            }

            spatialAudio.pitch = Random.Range(0.88f, 1.02f);
            spatialAudio.PlayOneShot(clip, Mathf.Clamp01(volume));
        }

        private void PlayAlertCue()
        {
            if (spatialAudio == null || AudioManager.Instance == null)
            {
                return;
            }

            AudioClip clip = AudioManager.Instance.StalkerAlertClip;
            if (clip == null)
            {
                return;
            }

            spatialAudio.pitch = Random.Range(0.92f, 1.05f);
            spatialAudio.PlayOneShot(clip, 0.75f);
        }

        private void OnDrawGizmosSelected()
        {
            if (!drawGizmos)
            {
                return;
            }

            Transform eye = _vision != null ? _vision.EyeOrigin : transform;
            float range = _vision != null ? _vision.MaxVisionDistance : 13f;
            float fov = _vision != null ? _vision.HorizontalFovDegrees : 75f;

            // Standing cone
            Color coneColor = _state == StalkerState.Chase ? new Color(1f, 0.2f, 0.2f, 0.85f) : new Color(0.2f, 0.9f, 1f, 0.75f);
            DrawVisionArc(eye.position, eye.forward, range, fov, coneColor);

            // Crouched inner cone
            float crouchRange = _vision != null ? range * _vision.CrouchVisibilityMultiplier : 8.45f;
            DrawVisionArc(eye.position, eye.forward, crouchRange, fov, new Color(1f, 0.75f, 0.2f, 0.55f));

            // 3 LOS rays
            if (_vision != null)
            {
                for (int i = 0; i < _vision.LastRayCount; i++)
                {
                    var r = _vision.GetRayDebug(i);
                    Gizmos.color = r.Clear ? Color.green : Color.red;
                    Gizmos.DrawLine(r.Start, r.End);
                }
            }

            // Active NavMeshAgent path polyline
            if (_agent != null && _agent.hasPath)
            {
                Gizmos.color = Color.yellow;
                Vector3[] corners = _agent.path.corners;
                for (int i = 0; i < corners.Length - 1; i++)
                {
                    Gizmos.DrawLine(corners[i] + Vector3.up * 0.15f, corners[i + 1] + Vector3.up * 0.15f);
                }
            }

            // Patrol waypoints
            Gizmos.color = new Color(0f, 0.9f, 1f, 0.45f);
            for (int i = 0; i < activeWaypoints.Count; i++)
            {
                if (activeWaypoints[i] != null)
                {
                    Gizmos.DrawSphere(activeWaypoints[i].position + Vector3.up * 0.25f, 0.25f);
                }
            }

            Gizmos.color = _eastLabUnlocked ? new Color(0f, 1f, 0.4f, 0.45f) : new Color(1f, 0.45f, 0.1f, 0.45f);
            for (int i = 0; i < eastLabWaypoints.Count; i++)
            {
                if (eastLabWaypoints[i] != null)
                {
                    Gizmos.DrawSphere(eastLabWaypoints[i].position + Vector3.up * 0.25f, 0.22f);
                }
            }

#if UNITY_EDITOR
            UnityEditor.Handles.Label(
                transform.position + Vector3.up * 2.35f,
                $"Stalker [{_state}] Cells:{_installedCells} WPs:{activeWaypoints.Count}");
#endif
        }

        private static void DrawVisionArc(Vector3 origin, Vector3 forward, float radius, float fovDeg, Color color)
        {
            Gizmos.color = color;
            Vector3 flatFwd = new Vector3(forward.x, 0f, forward.z).normalized;
            if (flatFwd.sqrMagnitude < 0.001f)
            {
                flatFwd = Vector3.forward;
            }

            float half = fovDeg * 0.5f;
            const int segments = 20;
            Vector3 prev = origin + Quaternion.Euler(0f, -half, 0f) * flatFwd * radius;
            Gizmos.DrawLine(origin, prev);

            for (int i = 1; i <= segments; i++)
            {
                float angle = Mathf.Lerp(-half, half, (float)i / segments);
                Vector3 next = origin + Quaternion.Euler(0f, angle, 0f) * flatFwd * radius;
                Gizmos.DrawLine(prev, next);
                prev = next;
            }

            Gizmos.DrawLine(origin, prev);
        }
    }
}
