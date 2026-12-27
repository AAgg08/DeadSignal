using UnityEngine;
using DeadSignal.Audio;
using DeadSignal.Core;

namespace DeadSignal.Gameplay
{
    /// <summary>
    /// Removable grate blocking the Main Hub entrance to the crouch-only Crowbar Vent.
    /// </summary>
    public class CrowbarVent : MonoBehaviour, IInteractable
    {
        [SerializeField, Tooltip("Noise radius emitted when prying open the vent grate.")]
        private float pryNoiseRadius = 14.0f;

        private bool _isOpened;
        private GameObject _player;

        public bool IsOpened => _isOpened;

        public string GetPrompt()
        {
            if (_isOpened)
            {
                return string.Empty;
            }

            if (_player == null)
            {
                _player = GameObject.FindWithTag("Player");
            }

            PlayerInventory inv = _player != null ? _player.GetComponent<PlayerInventory>() : null;
            return inv != null && inv.HasCrowbar
                ? "[E] Pry Open Vent (Crowbar)"
                : "[E] Sealed Vent \u2014 Requires Crowbar";
        }

        public void Interact(GameObject interactor)
        {
            if (_isOpened || interactor == null)
            {
                return;
            }

            _player = interactor;
            PlayerInventory inv = interactor.GetComponent<PlayerInventory>();
            if (inv == null || !inv.HasCrowbar)
            {
                AudioManager.Instance?.PlayLockerLatch(0.45f);
                return;
            }

            _isOpened = true;
            AudioManager.Instance?.PlayVentGratePop(0.9f);
            GameEvents.EmitNoise(transform.position, pryNoiseRadius, NoiseType.Vent);
            GameEvents.EmitCameraImpulse(0.042f, 0.22f);
            GameEvents.EmitToast("MAINTENANCE VENT OPENED");
            gameObject.SetActive(false);
        }
    }
}
