using UnityEngine;
using DeadSignal.Audio;
using DeadSignal.Core;

namespace DeadSignal.Player
{
    /// <summary>
    /// First-person CharacterController locomotion with smooth crouch + overhead Environment SphereCast,
    /// stamina/exhaustion sprint system, mouse look, head-bob, strafe roll, and footstep noise hooks.
    /// </summary>
    [RequireComponent(typeof(CharacterController))]
    public class FirstPersonController : MonoBehaviour
    {
        [Header("Difficulty Override (Optional)")]
        [SerializeField, Tooltip("Optional difficulty ScriptableObject; falls back to Inspector values if null.")]
        private GameDifficultyConfig difficultyConfig;

        [Header("References")]
        [SerializeField, Tooltip("Child camera transform driven for pitch, eye height, head-bob, and roll.")]
        private Transform playerCameraTransform;

        [SerializeField, Tooltip("Optional NoiseEmitter reference. Auto-cached if left empty.")]
        private NoiseEmitter noiseEmitter;

        [SerializeField, Tooltip("Optional GameInput reference. Falls back to GameInput.Instance.")]
        private GameInput gameInput;

        [Header("Capsule Dimensions (meters)")]
        [SerializeField, Tooltip("Standing CharacterController height.")]
        private float standHeight = 1.8f;

        [SerializeField, Tooltip("Crouching CharacterController height.")]
        private float crouchHeight = 1.0f;

        [SerializeField, Tooltip("Standing local camera Y height.")]
        private float standEyeHeight = 1.6f;

        [SerializeField, Tooltip("Crouching local camera Y height.")]
        private float crouchEyeHeight = 0.85f;

        [SerializeField, Tooltip("Capsule radius.")]
        private float capsuleRadius = 0.4f;

        [SerializeField, Tooltip("Speed at which capsule and camera height interpolate when crouching/standing.")]
        private float crouchLerpSpeed = 10f;

        [SerializeField, Tooltip("Layers considered solid ceilings when checking if the player can uncrouch.")]
        private LayerMask environmentMask;

        [Header("Movement Speeds (m/s)")]
        [SerializeField, Tooltip("Base walking speed.")]
        private float walkSpeed = 3.5f;

        [SerializeField, Tooltip("Sprinting speed while stamina is available.")]
        private float sprintSpeed = 6.2f;

        [SerializeField, Tooltip("Crouching stealth speed.")]
        private float crouchSpeed = 1.8f;

        [SerializeField, Tooltip("Downward gravity acceleration (negative value).")]
        private float gravity = -18.0f;

        [Header("Stamina")]
        [SerializeField, Tooltip("Maximum stamina pool.")]
        private float maxStamina = 100f;

        [SerializeField, Tooltip("Stamina drained per second while sprinting.")]
        private float staminaDrainRate = 28f;

        [SerializeField, Tooltip("Stamina regenerated per second when not sprinting.")]
        private float staminaRegenRate = 18f;

        [SerializeField, Tooltip("Cooldown (seconds) after hitting 0 stamina before regeneration starts.")]
        private float exhaustionDelay = 1.5f;

        [Header("Mouse Look")]
        [SerializeField, Tooltip("Additional look multiplier on top of GameInput.Look.")]
        private float lookMultiplier = 1.0f;

        [SerializeField, Tooltip("Minimum vertical camera pitch (degrees).")]
        private float minPitch = -80f;

        [SerializeField, Tooltip("Maximum vertical camera pitch (degrees).")]
        private float maxPitch = 80f;

        [Header("Head-Bob & Camera Feel")]
        [SerializeField, Tooltip("Head-bob vertical amplitude while walking.")]
        private float walkBobAmplitude = 0.032f;

        [SerializeField, Tooltip("Head-bob cycle frequency while walking.")]
        private float walkBobFrequency = 8.2f;

        [SerializeField, Tooltip("Head-bob vertical amplitude while sprinting.")]
        private float sprintBobAmplitude = 0.058f;

        [SerializeField, Tooltip("Head-bob cycle frequency while sprinting.")]
        private float sprintBobFrequency = 12.6f;

        [SerializeField, Tooltip("Head-bob vertical amplitude while crouching.")]
        private float crouchBobAmplitude = 0.018f;

        [SerializeField, Tooltip("Head-bob cycle frequency while crouching.")]
        private float crouchBobFrequency = 5.4f;

        [SerializeField, Tooltip("Maximum camera Z-roll angle (degrees) when strafing.")]
        private float strafeRollAngle = 1.4f;

        [SerializeField, Tooltip("Smoothing speed for strafe camera roll.")]
        private float strafeRollSpeed = 9f;

        [Header("Footsteps")]
        [SerializeField, Tooltip("Stride distance (meters) between footsteps when walking.")]
        private float walkStepDistance = 1.75f;

        [SerializeField, Tooltip("Stride distance (meters) between footsteps when sprinting.")]
        private float sprintStepDistance = 2.25f;

        [SerializeField, Tooltip("Stride distance (meters) between footsteps when crouching.")]
        private float crouchStepDistance = 1.35f;

        [SerializeField, Range(0f, 1f), Tooltip("Footstep volume while crouching.")]
        private float crouchStepVolume = 0.16f;

        [SerializeField, Range(0f, 1f), Tooltip("Footstep volume while walking.")]
        private float walkStepVolume = 0.42f;

        [SerializeField, Range(0f, 1f), Tooltip("Footstep volume while sprinting.")]
        private float sprintStepVolume = 0.78f;

        private CharacterController _controller;
        private Camera _playerCamera;
        private float _pitch;
        private float _verticalVelocity;
        private float _currentHeight;
        private float _currentEyeY;
        private float _currentStamina;
        private float _exhaustTimer;
        private float _bobTimer;
        private float _currentRoll;
        private float _stepAccumulator;
        private float _baseFov = 60f;
        private float _fovOffset;
        private Vector3 _shakeOffset;
        private float _impulseTimer;
        private float _impulseDuration = 0.2f;
        private float _impulseAmplitude;
        private Vector3 _impulseDir = Vector3.down;
        private bool _isExhausted;
        private bool _isCrouching;
        private bool _isSprinting;
        private bool _isHidden;
        private bool _movementLocked;
        private bool _suppressCameraRotation;
        private bool _headBobEnabled = true;

        public bool HeadBobEnabled { get => _headBobEnabled; set => _headBobEnabled = value; }

        public float CurrentStamina => _currentStamina;
        public float MaxStamina => maxStamina;
        public float NormalizedStamina => maxStamina > 0f ? _currentStamina / maxStamina : 0f;
        public bool IsExhausted => _isExhausted;
        public float StaminaDrainRate => staminaDrainRate;
        public float StaminaRegenRate => staminaRegenRate;

        public void ApplyDifficulty(GameDifficultyConfig config)
        {
            if (config == null) return;
            difficultyConfig = config;
            staminaDrainRate = config.StaminaDrainRate;
            staminaRegenRate = config.StaminaRegenRate;
            FlashlightController fl = GetComponentInChildren<FlashlightController>();
            if (fl != null) fl.SetUseBattery(config.UseFlashlightBattery);
        }

        public bool IsCrouching => _isCrouching;
        public bool IsSprinting => _isSprinting;
        public bool IsHidden { get => _isHidden; set => _isHidden = value; }
        public bool MovementLocked { get => _movementLocked; set => _movementLocked = value; }
        public bool SuppressCameraRotation { get => _suppressCameraRotation; set => _suppressCameraRotation = value; }
        public float CurrentHeight => _currentHeight;
        public Transform PlayerCameraTransform => playerCameraTransform;
        public Camera PlayerCamera => _playerCamera;
        public float BaseFov => _baseFov;
        public float Pitch => _pitch;

        private void Awake()
        {
            _controller = GetComponent<CharacterController>();
            if (noiseEmitter == null)
            {
                noiseEmitter = GetComponent<NoiseEmitter>();
            }
            if (gameInput == null)
            {
                gameInput = FindFirstObjectByType<GameInput>();
            }

            if (playerCameraTransform == null)
            {
                Camera childCam = GetComponentInChildren<Camera>();
                if (childCam != null)
                {
                    playerCameraTransform = childCam.transform;
                }
            }

            if (playerCameraTransform != null)
            {
                _playerCamera = playerCameraTransform.GetComponent<Camera>();
                if (_playerCamera != null)
                {
                    _baseFov = _playerCamera.fieldOfView;
                }
            }

            if (environmentMask.value == 0)
            {
                int envLayer = LayerMask.NameToLayer("Environment");
                if (envLayer >= 0)
                {
                    environmentMask = 1 << envLayer;
                }
            }
            if (difficultyConfig != null) ApplyDifficulty(difficultyConfig);
            else if (GameDifficultyConfig.ActiveConfig != null) ApplyDifficulty(GameDifficultyConfig.ActiveConfig);

            _currentStamina = maxStamina;
            _currentHeight = standHeight;
            _currentEyeY = standEyeHeight;

            _controller.radius = capsuleRadius;
            _controller.height = _currentHeight;
            _controller.center = new Vector3(0f, _currentHeight * 0.5f, 0f);
            _controller.skinWidth = 0.05f;
        }

        private void OnEnable()
        {
            GameEvents.OnCameraImpulse += HandleCameraImpulse;
        }

        private void OnDisable()
        {
            GameEvents.OnCameraImpulse -= HandleCameraImpulse;
        }

        private void HandleCameraImpulse(float amplitude, float duration)
        {
            _impulseAmplitude = Mathf.Max(_impulseAmplitude * 0.5f, amplitude);
            _impulseDuration = Mathf.Max(0.06f, duration);
            _impulseTimer = _impulseDuration;
            _impulseDir = new Vector3(Random.Range(-0.55f, 0.55f), -0.85f, Random.Range(-0.45f, 0.35f)).normalized;
        }

        private void Start()
        {
            if (gameInput == null)
            {
                gameInput = GameInput.Instance;
            }
        }

        private void Update()
        {
            GameInput input = gameInput != null ? gameInput : GameInput.Instance;
            bool playing = GameStateManager.Instance == null || GameStateManager.Instance.IsPlaying;

            if (!playing || _movementLocked || input == null)
            {
                _isSprinting = false;
                UpdateCameraEffects(Vector2.zero, 0f);
                return;
            }

            HandleLook(input.Look);
            HandleCrouch(input.CrouchHeld);
            Vector2 moveInput = input.Move;
            HandleMovementAndStamina(moveInput, input.SprintHeld);
            UpdateCameraEffects(moveInput, _controller.velocity.magnitude);
        }

        public void SetExternalCameraModifiers(float fovOffset, Vector3 localShakeOffset)
        {
            _fovOffset = fovOffset;
            _shakeOffset = localShakeOffset;
            if (_playerCamera != null)
            {
                _playerCamera.fieldOfView = Mathf.Clamp(_baseFov + _fovOffset, 30f, 110f);
            }
        }

        public void Teleport(Vector3 position, Quaternion rotation)
        {
            bool wasEnabled = _controller.enabled;
            _controller.enabled = false;
            transform.SetPositionAndRotation(position, rotation);
            _verticalVelocity = 0f;
            Physics.SyncTransforms();
            _controller.enabled = wasEnabled;
        }

        public void SetLookAngles(float yaw, float pitch)
        {
            Vector3 euler = transform.eulerAngles;
            transform.rotation = Quaternion.Euler(euler.x, yaw, euler.z);
            _pitch = Mathf.Clamp(pitch, minPitch, maxPitch);
            if (playerCameraTransform != null)
            {
                playerCameraTransform.localRotation = Quaternion.Euler(_pitch, 0f, _currentRoll);
            }
        }

        public bool CanStandUp()
        {
            float castDistance = (standHeight - crouchHeight) + 0.05f;
            if (castDistance <= 0f)
            {
                return true;
            }

            float probeRadius = Mathf.Max(0.15f, capsuleRadius * 0.88f);
            Vector3 origin = transform.position + Vector3.up * Mathf.Max(probeRadius, crouchHeight - probeRadius);
            bool blocked = Physics.SphereCast(
                origin,
                probeRadius,
                Vector3.up,
                out _,
                castDistance,
                environmentMask,
                QueryTriggerInteraction.Ignore);

            return !blocked;
        }

        private void HandleLook(Vector2 lookDelta)
        {
            // GameInput.Look is per-frame pointer delta; do NOT multiply by Time.deltaTime.
            float yawDelta = lookDelta.x * lookMultiplier;
            float pitchDelta = lookDelta.y * lookMultiplier;

            transform.Rotate(Vector3.up, yawDelta, Space.World);
            _pitch = Mathf.Clamp(_pitch - pitchDelta, minPitch, maxPitch);
        }

        private void HandleCrouch(bool crouchHeld)
        {
            if (crouchHeld)
            {
                _isCrouching = true;
            }
            else if (_isCrouching && CanStandUp())
            {
                _isCrouching = false;
            }

            float targetHeight = _isCrouching ? crouchHeight : standHeight;
            float targetEyeY = _isCrouching ? crouchEyeHeight : standEyeHeight;

            _currentHeight = Mathf.Lerp(_currentHeight, targetHeight, Time.deltaTime * crouchLerpSpeed);
            _currentEyeY = Mathf.Lerp(_currentEyeY, targetEyeY, Time.deltaTime * crouchLerpSpeed);

            _controller.height = _currentHeight;
            _controller.center = new Vector3(0f, _currentHeight * 0.5f, 0f);
        }

        private void HandleMovementAndStamina(Vector2 moveInput, bool sprintHeld)
        {
            bool wantsMove = moveInput.sqrMagnitude > 0.01f;
            bool canSprint = sprintHeld && wantsMove && !_isCrouching && !_isExhausted && _currentStamina > 0f;

            _isSprinting = canSprint;

            if (_isSprinting)
            {
                _currentStamina = Mathf.Max(0f, _currentStamina - staminaDrainRate * Time.deltaTime);
                if (_currentStamina <= 0f)
                {
                    _isExhausted = true;
                    _exhaustTimer = exhaustionDelay;
                    _isSprinting = false;
                }
            }
            else
            {
                if (_isExhausted)
                {
                    _exhaustTimer -= Time.deltaTime;
                    if (_exhaustTimer <= 0f)
                    {
                        _isExhausted = false;
                    }
                }
                else if (_currentStamina < maxStamina)
                {
                    _currentStamina = Mathf.Min(maxStamina, _currentStamina + staminaRegenRate * Time.deltaTime);
                }
            }

            float targetSpeed = _isCrouching ? crouchSpeed : (_isSprinting ? sprintSpeed : walkSpeed);
            Vector3 horizontalMove = (transform.right * moveInput.x + transform.forward * moveInput.y) * targetSpeed;

            if (_controller.isGrounded && _verticalVelocity < 0f)
            {
                _verticalVelocity = -2f;
            }

            _verticalVelocity += gravity * Time.deltaTime;
            Vector3 motion = horizontalMove + Vector3.up * _verticalVelocity;
            CollisionFlags flags = _controller.Move(motion * Time.deltaTime);

            if ((flags & CollisionFlags.Above) != 0 && _verticalVelocity > 0f)
            {
                _verticalVelocity = 0f;
            }

            UpdateFootsteps(wantsMove, targetSpeed);
        }

        private void UpdateFootsteps(bool isMoving, float activeSpeed)
        {
            if (!_controller.isGrounded || !isMoving)
            {
                _stepAccumulator = 0f;
                return;
            }

            Vector3 horizVel = new Vector3(_controller.velocity.x, 0f, _controller.velocity.z);
            float actualSpeed = Mathf.Max(0f, horizVel.magnitude);
            if (actualSpeed < 0.2f)
            {
                return;
            }

            _stepAccumulator += Mathf.Min(actualSpeed, activeSpeed) * Time.deltaTime;
            float stride = _isSprinting ? sprintStepDistance : (_isCrouching ? crouchStepDistance : walkStepDistance);

            if (_stepAccumulator >= stride)
            {
                _stepAccumulator -= stride;
                float vol = _isSprinting ? sprintStepVolume : (_isCrouching ? crouchStepVolume : walkStepVolume);
                AudioManager.Instance?.PlayFootstep(vol);
                noiseEmitter?.EmitFootstep(_isCrouching, _isSprinting);
            }
        }

        private void UpdateCameraEffects(Vector2 moveInput, float speed)
        {
            if (playerCameraTransform == null)
            {
                return;
            }

            bool moving = _headBobEnabled && _controller.isGrounded && speed > 0.25f && moveInput.sqrMagnitude > 0.01f;
            float bobOffsetY = 0f;
            if (moving)
            {
                float freq = _isSprinting ? sprintBobFrequency : (_isCrouching ? crouchBobFrequency : walkBobFrequency);
                float amp = _isSprinting ? sprintBobAmplitude : (_isCrouching ? crouchBobAmplitude : walkBobAmplitude);
                _bobTimer += Time.deltaTime * freq;
                bobOffsetY = Mathf.Sin(_bobTimer) * amp;
            }
            else
            {
                _bobTimer = 0f;
            }

            float idleBreathY = (speed < 0.15f && !_suppressCameraRotation)
                ? Mathf.Sin(Time.time * 1.45f) * 0.009f
                : 0f;
            float idleBreathRoll = (speed < 0.15f && !_suppressCameraRotation)
                ? Mathf.Sin(Time.time * 0.72f) * 0.25f
                : 0f;
            float targetRoll = -moveInput.x * strafeRollAngle + idleBreathRoll;
            _currentRoll = Mathf.Lerp(_currentRoll, targetRoll, Time.deltaTime * strafeRollSpeed);

            Vector3 impOffset = Vector3.zero;
            if (_impulseTimer > 0f)
            {
                _impulseTimer = Mathf.Max(0f, _impulseTimer - Time.deltaTime);
                float k = _impulseTimer / Mathf.Max(0.01f, _impulseDuration);
                impOffset = _impulseDir * (_impulseAmplitude * k * k * Mathf.Sin((1f - k) * Mathf.PI * 3.5f));
            }

            playerCameraTransform.localPosition = new Vector3(0f, _currentEyeY + bobOffsetY + idleBreathY, 0f) + _shakeOffset + impOffset;
            if (!_suppressCameraRotation)
            {
                playerCameraTransform.localRotation = Quaternion.Euler(_pitch, 0f, _currentRoll);
            }

            if (_playerCamera != null)
            {
                _playerCamera.fieldOfView = Mathf.Clamp(_baseFov + _fovOffset, 30f, 110f);
            }
        }
    }
}
