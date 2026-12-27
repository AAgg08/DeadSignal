using UnityEngine;
using DeadSignal.AI;
using DeadSignal.Audio;
using DeadSignal.Core;
using DeadSignal.Player;

namespace DeadSignal.Gameplay
{
    /// <summary>
    /// Hiding locker with safe CharacterController teleport, narrow slit-view peek clamp,
    /// and Betrayal Rule (WatchedEnteringHiding = true if Stalker is chasing with active LOS).
    /// </summary>
    public class HidingSpot : MonoBehaviour, IInteractable
    {
        [Header("Anchors & Door")]
        [SerializeField, Tooltip("World anchor inside the locker where the player stands when hiding.")]
        private Transform insideAnchor;

        [SerializeField, Tooltip("World anchor outside the locker where the player exits safely.")]
        private Transform outsideAnchor;

        [SerializeField, Tooltip("Door mesh group hidden briefly if caught inside so camera doesn't clip.")]
        private GameObject doorVisual;

        [Header("Peek Clamp (degrees)")]
        [SerializeField, Tooltip("Maximum horizontal peek yaw offset inside the locker.")]
        private float maxPeekYaw = 35f;

        [SerializeField, Tooltip("Maximum vertical peek pitch offset inside the locker.")]
        private float maxPeekPitch = 20f;

        private bool _isOccupied;
        private FirstPersonController _occupant;
        private PlayerStealthState _occupantStealth;
        private FlashlightController _occupantFlashlight;
        private bool _savedFlashlightOn;
        private float _baseYaw;
        private float _peekYawOffset;
        private float _peekPitchOffset;
        private StalkerAI _stalkerAI;

        public bool IsOccupied => _isOccupied;
        public Transform InsideAnchor => insideAnchor;
        public Transform OutsideAnchor => outsideAnchor;

        private void Awake()
        {
            if (insideAnchor == null)
            {
                insideAnchor = transform.Find("InsideAnchor");
            }
            if (outsideAnchor == null)
            {
                outsideAnchor = transform.Find("OutsideAnchor");
            }
            if (doorVisual == null)
            {
                Transform d = transform.Find("Locker_DoorSlit");
                if (d != null) doorVisual = d.gameObject;
            }
        }

        private void OnEnable()
        {
            GameEvents.OnStalkerStateChanged += HandleStalkerStateChanged;
        }

        private void OnDisable()
        {
            GameEvents.OnStalkerStateChanged -= HandleStalkerStateChanged;
        }

        private void Start()
        {
            _stalkerAI = FindFirstObjectByType<StalkerAI>();
        }

        private void Update()
        {
            if (!_isOccupied || _occupant == null)
            {
                return;
            }

            if (GameStateManager.Instance != null && !GameStateManager.Instance.IsPlaying)
            {
                return;
            }

            GameInput input = GameInput.Instance;
            if (input == null)
            {
                return;
            }

            // Narrow clamped peek rotation while hidden
            Vector2 look = input.Look;
            _peekYawOffset = Mathf.Clamp(_peekYawOffset + look.x, -maxPeekYaw, maxPeekYaw);
            _peekPitchOffset = Mathf.Clamp(_peekPitchOffset - look.y, -maxPeekPitch, maxPeekPitch);

            _occupant.transform.rotation = Quaternion.Euler(0f, _baseYaw + _peekYawOffset, 0f);
            if (_occupant.PlayerCameraTransform != null)
            {
                _occupant.PlayerCameraTransform.localRotation = Quaternion.Euler(_peekPitchOffset, 0f, 0f);
            }

            // Allow exiting with E even if looking slightly off-center
            if (input.InteractPressed)
            {
                ExitLocker();
            }
        }

        public string GetPrompt()
        {
            return _isOccupied ? "[E] Exit Locker" : "[E] Hide in Locker";
        }

        public void Interact(GameObject interactor)
        {
            if (interactor == null)
            {
                return;
            }

            if (_isOccupied)
            {
                ExitLocker();
                return;
            }

            EnterLocker(interactor);
        }

        public void EnterLocker(GameObject player)
        {
            if (_isOccupied || player == null)
            {
                return;
            }

            FirstPersonController fpc = player.GetComponent<FirstPersonController>();
            PlayerStealthState stealth = player.GetComponent<PlayerStealthState>();
            FlashlightController flash = player.GetComponentInChildren<FlashlightController>();
            CharacterController cc = player.GetComponent<CharacterController>();

            if (fpc == null || stealth == null)
            {
                return;
            }

            if (_stalkerAI == null)
            {
                _stalkerAI = FindFirstObjectByType<StalkerAI>();
            }

            // BETRAYAL RULE: Check BEFORE hiding!
            bool watched = _stalkerAI != null
                && _stalkerAI.CurrentState == StalkerState.Chase
                && _stalkerAI.Vision != null
                && _stalkerAI.Vision.CanSeePlayer;

            stealth.WatchedEnteringHiding = watched;
            stealth.IsHidden = true;
            stealth.HidingSpotReference = transform;

            _occupant = fpc;
            _occupantStealth = stealth;
            _occupantFlashlight = flash;
            _isOccupied = true;

            if (flash != null)
            {
                _savedFlashlightOn = flash.IsOn;
                flash.SetFlashlightOn(false, false);
            }

            // Safe CharacterController disable + teleport + SyncTransforms
            Vector3 targetPos = insideAnchor != null ? insideAnchor.position : transform.position;
            Quaternion targetRot = insideAnchor != null ? insideAnchor.rotation : transform.rotation;

            if (cc != null)
            {
                cc.enabled = false;
            }
            player.transform.SetPositionAndRotation(targetPos, targetRot);
            Physics.SyncTransforms();

            _baseYaw = targetRot.eulerAngles.y;
            _peekYawOffset = 0f;
            _peekPitchOffset = 0f;

            fpc.MovementLocked = true;
            fpc.SuppressCameraRotation = true;
            RunStatsTracker.Instance?.RecordLockerUsed();

            AudioManager.Instance?.PlayLockerLatch(0.7f);
            GameEvents.EmitNoise(transform.position, 4.0f, NoiseType.Locker);
        }

        public void ExitLocker()
        {
            if (!_isOccupied)
            {
                return;
            }

            FirstPersonController fpc = _occupant;
            PlayerStealthState stealth = _occupantStealth;
            FlashlightController flash = _occupantFlashlight;

            _isOccupied = false;
            _occupant = null;
            _occupantStealth = null;
            _occupantFlashlight = null;

            if (stealth != null)
            {
                stealth.IsHidden = false;
                stealth.WatchedEnteringHiding = false;
                stealth.HidingSpotReference = null;
            }

            if (fpc != null)
            {
                Vector3 exitPos = outsideAnchor != null
                    ? outsideAnchor.position
                    : transform.position + transform.forward * 1.4f;
                Quaternion exitRot = outsideAnchor != null ? outsideAnchor.rotation : transform.rotation;

                fpc.SuppressCameraRotation = false;
                fpc.MovementLocked = false;
                fpc.SetLookAngles(exitRot.eulerAngles.y, 0f);

                CharacterController cc = fpc.GetComponent<CharacterController>();
                if (cc != null)
                {
                    cc.enabled = false;
                    fpc.transform.SetPositionAndRotation(exitPos, exitRot);
                    Physics.SyncTransforms();
                    cc.enabled = true;
                }
                else
                {
                    fpc.transform.SetPositionAndRotation(exitPos, exitRot);
                    Physics.SyncTransforms();
                }
            }

            if (flash != null && _savedFlashlightOn)
            {
                flash.SetFlashlightOn(true, false);
            }

            if (doorVisual != null)
            {
                doorVisual.SetActive(true);
            }

            AudioManager.Instance?.PlayLockerLatch(0.7f);
            GameEvents.EmitNoise(transform.position, 4.0f, NoiseType.Locker);
        }

        private void HandleStalkerStateChanged(StalkerState state)
        {
            if (!_isOccupied)
            {
                return;
            }

            // If caught inside locker via Betrayal Rule, eject door visual cleanly so camera snaps without clipping
            if (state == StalkerState.Caught || state == StalkerState.Catching)
            {
                if (doorVisual != null)
                {
                    doorVisual.SetActive(false);
                }
                _isOccupied = false;
                if (_occupantStealth != null)
                {
                    _occupantStealth.IsHidden = false;
                    _occupantStealth.WatchedEnteringHiding = false;
                    _occupantStealth.HidingSpotReference = null;
                }
            }
        }
    }
}
