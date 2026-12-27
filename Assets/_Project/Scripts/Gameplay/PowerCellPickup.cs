using UnityEngine;
using DeadSignal.Audio;
using DeadSignal.Core;

namespace DeadSignal.Gameplay
{
    /// <summary>
    /// Collectible Auxiliary Power Cell. Subtle bob/rotation keeps it readable in dark rooms.
    /// </summary>
    public class PowerCellPickup : MonoBehaviour, IInteractable
    {
        [SerializeField, Tooltip("Optional label for debugging.")]
        private string cellId = "PowerCell";

        [SerializeField, Tooltip("Enable subtle vertical hover animation.")]
        private bool enableBob = true;

        [SerializeField, Tooltip("Hover amplitude in meters.")]
        private float bobAmplitude = 0.045f;

        [SerializeField, Tooltip("Hover speed in radians per second.")]
        private float bobSpeed = 2.1f;

        [SerializeField, Tooltip("Slow spin speed in degrees per second.")]
        private float spinSpeed = 32f;

        private bool _collected;
        private Vector3 _startLocalPos;

        public string CellId => cellId;
        public bool IsCollected => _collected;

        private void Awake()
        {
            _startLocalPos = transform.localPosition;
        }

        private void Update()
        {
            if (_collected || !enableBob)
            {
                return;
            }

            float yOff = Mathf.Sin(Time.time * bobSpeed) * bobAmplitude;
            transform.localPosition = _startLocalPos + Vector3.up * yOff;
            transform.Rotate(Vector3.up, spinSpeed * Time.deltaTime, Space.Self);
        }

        public string GetPrompt()
        {
            return _collected ? string.Empty : "[E] Pick up Power Cell";
        }

        public void Interact(GameObject interactor)
        {
            if (_collected || interactor == null)
            {
                return;
            }

            PlayerInventory inv = interactor.GetComponent<PlayerInventory>();
            if (inv == null)
            {
                return;
            }

            _collected = true;
            inv.AddPowerCell();
            AudioManager.Instance?.PlayPowerCellChime(0.75f);
            GameEvents.EmitToast($"POWER CELL ACQUIRED  (HELD: {inv.PowerCellsHeld})");
            gameObject.SetActive(false);
        }
    }
}
