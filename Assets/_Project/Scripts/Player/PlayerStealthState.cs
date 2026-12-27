using UnityEngine;
using DeadSignal.Core;

namespace DeadSignal.Player
{
    /// <summary>
    /// Lightweight stealth/hiding state facade on Player_Rig so Stalker AI (Phase 3)
    /// and HidingSpot lockers (Phase 5) communicate without tight coupling.
    /// </summary>
    public class PlayerStealthState : MonoBehaviour
    {
        [Header("Optional References (Auto-cached if unassigned)")]
        [SerializeField, Tooltip("FirstPersonController on Player_Rig.")]
        private FirstPersonController controller;

        [SerializeField, Tooltip("FlashlightController on Player_Rig.")]
        private FlashlightController flashlight;

        [SerializeField, Tooltip("CharacterController on Player_Rig.")]
        private CharacterController characterController;

        private bool _isHidden;
        private bool _watchedEnteringHiding;
        private Transform _hidingSpotReference;

        public bool IsCrouching => controller != null && controller.IsCrouching;
        public bool IsSprinting => controller != null && controller.IsSprinting;
        public bool IsFlashlightOn => flashlight != null && flashlight.IsOn;
        public CharacterController Controller => characterController;
        public FirstPersonController FirstPerson => controller;

        public bool IsHidden
        {
            get => _isHidden;
            set
            {
                _isHidden = value;
                if (controller != null)
                {
                    controller.IsHidden = value;
                }
            }
        }

        public bool WatchedEnteringHiding
        {
            get => _watchedEnteringHiding;
            set => _watchedEnteringHiding = value;
        }

        public Transform HidingSpotReference
        {
            get => _hidingSpotReference;
            set => _hidingSpotReference = value;
        }

        private void Awake()
        {
            if (controller == null)
            {
                controller = GetComponent<FirstPersonController>();
            }
            if (flashlight == null)
            {
                flashlight = GetComponentInChildren<FlashlightController>();
            }
            if (characterController == null)
            {
                characterController = GetComponent<CharacterController>();
            }
        }

        /// <summary>
        /// Freezes or restores WASD, mouse look, flashlight, and interaction input
        /// without disabling Camera or AudioListener.
        /// </summary>
        public void SetInputLocked(bool locked)
        {
            if (controller != null)
            {
                controller.MovementLocked = locked;
            }
            if (GameInput.Instance != null)
            {
                GameInput.Instance.InputLocked = locked;
            }
        }
    }
}
