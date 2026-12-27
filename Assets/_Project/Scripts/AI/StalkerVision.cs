using UnityEngine;
using DeadSignal.Player;

namespace DeadSignal.AI
{
    /// <summary>
    /// Multi-point line-of-sight sensor checking range, crouch/hidden rules,
    /// optional flashlight bonus, horizontal/vertical FOV cone, and 3 rays (Head/Chest/Feet).
    /// </summary>
    public class StalkerVision : MonoBehaviour
    {
        public struct RayDebugInfo
        {
            public Vector3 Start;
            public Vector3 End;
            public bool Clear;
        }

        [Header("Eye & Range")]
        [SerializeField, Tooltip("Origin transform for vision cone and raycasts (EyeOrigin child).")]
        private Transform eyeOrigin;

        [SerializeField, Tooltip("Base maximum sight distance in meters for a standing player.")]
        private float maxVisionDistance = 13.0f;

        [SerializeField, Tooltip("Total horizontal field-of-view cone angle in degrees.")]
        private float horizontalFovDegrees = 75.0f;

        [SerializeField, Tooltip("Total vertical field-of-view cone angle in degrees.")]
        private float verticalFovDegrees = 65.0f;

        [SerializeField, Range(0.2f, 1f), Tooltip("Visibility distance multiplier when player is crouching.")]
        private float crouchVisibilityMultiplier = 0.65f;

        [SerializeField, Tooltip("Extra meters added to detection range when player's flashlight is ON.")]
        private float flashlightBonusMeters = 1.5f;

        [SerializeField, Tooltip("Optional close rear-proximity detection radius for standing unhidden players (0 disables).")]
        private float closeProximitySenseDistance = 2.0f;

        [SerializeField, Tooltip("LayerMask for vision blockers (Environment only; excludes ObstacleVisionOnly/Player/Stalker).")]
        private LayerMask environmentMask;

        private Transform _playerTransform;
        private CharacterController _playerController;
        private PlayerStealthState _playerStealth;

        private readonly RayDebugInfo[] _lastRays = new RayDebugInfo[3];
        private int _lastRayCount;

        public Transform EyeOrigin => eyeOrigin != null ? eyeOrigin : transform;
        public float MaxVisionDistance => maxVisionDistance;
        public float HorizontalFovDegrees => horizontalFovDegrees;
        public float CrouchVisibilityMultiplier => crouchVisibilityMultiplier;

        public bool CanSeePlayer { get; private set; }
        public bool HasDirectCatchLOS { get; private set; }
        public Vector3 LastSeenPosition { get; private set; }
        public float TimeSinceLastSeen { get; private set; } = 999f;
        public float DistanceToPlayer { get; private set; } = 999f;
        public float EffectiveVisionRange { get; private set; }
        public int LastRayCount => _lastRayCount;
        public RayDebugInfo GetRayDebug(int index) => _lastRays[index];

        public Transform PlayerTransform => _playerTransform;
        public PlayerStealthState PlayerStealth => _playerStealth;

        private void Awake()
        {
            if (eyeOrigin == null)
            {
                Transform child = transform.Find("Visual_Root/EyeOrigin");
                eyeOrigin = child != null ? child : transform;
            }

            if (environmentMask.value == 0)
            {
                int envLayer = LayerMask.NameToLayer("Environment");
                if (envLayer >= 0)
                {
                    environmentMask = 1 << envLayer;
                }
            }
        }

        private void Start()
        {
            ResolvePlayer();
        }

        public void TickVision(float deltaTime)
        {
            if (_playerTransform == null)
            {
                ResolvePlayer();
                if (_playerTransform == null)
                {
                    CanSeePlayer = false;
                    HasDirectCatchLOS = false;
                    TimeSinceLastSeen += deltaTime;
                    return;
                }
            }

            _lastRayCount = 0;

            Vector3 eyePos = EyeOrigin.position;
            Vector3 playerCenter = GetPlayerCenter();
            DistanceToPlayer = Vector3.Distance(eyePos, playerCenter);

            bool isHidden = _playerStealth != null && _playerStealth.IsHidden;
            bool watchedEnter = _playerStealth != null && _playerStealth.WatchedEnteringHiding;
            bool isCrouching = _playerStealth != null && _playerStealth.IsCrouching;
            bool flashlightOn = _playerStealth != null && _playerStealth.IsFlashlightOn;

            // Hidden players are invisible unless the Stalker watched them enter.
            if (isHidden && !watchedEnter)
            {
                CanSeePlayer = false;
                HasDirectCatchLOS = false;
                EffectiveVisionRange = 0f;
                TimeSinceLastSeen += deltaTime;
                return;
            }

            float allowedDistance = maxVisionDistance;
            if (isCrouching)
            {
                allowedDistance *= crouchVisibilityMultiplier;
            }
            if (flashlightOn && !isHidden)
            {
                allowedDistance += flashlightBonusMeters;
            }
            EffectiveVisionRange = allowedDistance;

            // Strict direct catch ray (Head or Chest) regardless of angle once in catch distance.
            Vector3 headPoint = GetHeadPoint(playerCenter);
            Vector3 chestPoint = playerCenter;
            Vector3 feetPoint = GetFeetPoint(playerCenter);

            bool headClear = IsRayClear(eyePos, headPoint);
            bool chestClear = IsRayClear(eyePos, chestPoint);
            HasDirectCatchLOS = headClear || chestClear;

            if (DistanceToPlayer > allowedDistance)
            {
                CanSeePlayer = false;
                TimeSinceLastSeen += deltaTime;
                return;
            }

            bool closeRearSense =
                closeProximitySenseDistance > 0f &&
                !isCrouching &&
                !isHidden &&
                DistanceToPlayer <= closeProximitySenseDistance;

            if (!closeRearSense && !IsWithinFov(eyePos, playerCenter))
            {
                CanSeePlayer = false;
                TimeSinceLastSeen += deltaTime;
                return;
            }

            // 3-ray multi-point LOS check (Head, Chest, Feet)
            bool feetClear = IsRayClear(eyePos, feetPoint);
            RecordRay(0, eyePos, headPoint, headClear);
            RecordRay(1, eyePos, chestPoint, chestClear);
            RecordRay(2, eyePos, feetPoint, feetClear);
            _lastRayCount = 3;

            bool seesAny = headClear || chestClear || feetClear;
            CanSeePlayer = seesAny;

            if (seesAny)
            {
                LastSeenPosition = _playerTransform.position;
                TimeSinceLastSeen = 0f;
            }
            else
            {
                TimeSinceLastSeen += deltaTime;
            }
        }

        public void ResetMemory()
        {
            CanSeePlayer = false;
            HasDirectCatchLOS = false;
            TimeSinceLastSeen = 999f;
            _lastRayCount = 0;
        }

        public void ApplyDifficulty(DeadSignal.Core.GameDifficultyConfig config)
        {
            if (config == null) return;
            maxVisionDistance = config.VisionMaxDistance;
            horizontalFovDegrees = config.VisionHorizontalFov;
            crouchVisibilityMultiplier = config.CrouchVisibilityMultiplier;
        }

        public void ResolvePlayer()
        {
            GameObject playerObj = GameObject.FindWithTag("Player");
            if (playerObj == null)
            {
                return;
            }

            _playerTransform = playerObj.transform;
            _playerController = playerObj.GetComponent<CharacterController>();
            _playerStealth = playerObj.GetComponent<PlayerStealthState>();
        }

        private bool IsWithinFov(Vector3 eyePos, Vector3 targetPos)
        {
            Vector3 toTarget = targetPos - eyePos;
            if (toTarget.sqrMagnitude < 0.0001f)
            {
                return true;
            }

            Vector3 fwd = EyeOrigin.forward;
            Vector3 flatFwd = new Vector3(fwd.x, 0f, fwd.z);
            Vector3 flatTo = new Vector3(toTarget.x, 0f, toTarget.z);

            if (flatFwd.sqrMagnitude > 0.0001f && flatTo.sqrMagnitude > 0.0001f)
            {
                float hAngle = Vector3.Angle(flatFwd, flatTo);
                if (hAngle > horizontalFovDegrees * 0.5f)
                {
                    return false;
                }
            }

            float horizLen = new Vector2(toTarget.x, toTarget.z).magnitude;
            float vAngle = Mathf.Abs(Mathf.Atan2(toTarget.y, Mathf.Max(0.001f, horizLen)) * Mathf.Rad2Deg);
            return vAngle <= verticalFovDegrees * 0.5f;
        }

        private bool IsRayClear(Vector3 from, Vector3 to)
        {
            Vector3 delta = to - from;
            float dist = delta.magnitude;
            if (dist < 0.02f)
            {
                return true;
            }

            return !Physics.Raycast(
                from,
                delta / dist,
                dist,
                environmentMask,
                QueryTriggerInteraction.Ignore);
        }

        private Vector3 GetPlayerCenter()
        {
            if (_playerController != null)
            {
                return _playerTransform.TransformPoint(_playerController.center);
            }
            return _playerTransform.position + Vector3.up * 0.9f;
        }

        private Vector3 GetHeadPoint(Vector3 center)
        {
            float h = _playerController != null ? _playerController.height : 1.8f;
            return center + Vector3.up * (h * 0.42f);
        }

        private Vector3 GetFeetPoint(Vector3 center)
        {
            float h = _playerController != null ? _playerController.height : 1.8f;
            return center - Vector3.up * (h * 0.30f);
        }

        private void RecordRay(int index, Vector3 start, Vector3 end, bool clear)
        {
            _lastRays[index] = new RayDebugInfo
            {
                Start = start,
                End = end,
                Clear = clear
            };
        }
    }
}
