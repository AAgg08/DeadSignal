using System.Collections;
using UnityEngine;
using DeadSignal.Audio;
using DeadSignal.Core;

namespace DeadSignal.Gameplay
{
    /// <summary>
    /// Jammed West Medbay cabinet opened with the Crowbar to reveal Power Cell 2.
    /// </summary>
    public class CrowbarCabinet : MonoBehaviour, IInteractable
    {
        [SerializeField, Tooltip("Hinged door pivot swung open when pried.")]
        private Transform doorPivot;

        [SerializeField, Tooltip("PowerCellPickup contained inside, enabled after opening.")]
        private PowerCellPickup containedCell;

        [SerializeField, Tooltip("Target Y rotation angle (degrees) when swung open.")]
        private float openAngleY = -105f;

        [SerializeField, Tooltip("Swing duration in seconds.")]
        private float openDuration = 0.65f;

        [SerializeField, Tooltip("Noise radius emitted when prying open the cabinet.")]
        private float pryNoiseRadius = 10.0f;

        private bool _isOpened;
        private Collider _cabinetCollider;
        private GameObject _player;

        public bool IsOpened => _isOpened;

        private void Awake()
        {
            _cabinetCollider = GetComponent<Collider>();
            if (containedCell != null)
            {
                Collider cellCol = containedCell.GetComponent<Collider>();
                if (cellCol != null)
                {
                    cellCol.enabled = false;
                }
            }
        }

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
                ? "[E] Pry Open Cabinet (Crowbar)"
                : "[E] Jammed Cabinet \u2014 Requires Crowbar";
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
            if (_cabinetCollider != null)
            {
                _cabinetCollider.enabled = false;
            }

            if (containedCell != null)
            {
                containedCell.gameObject.SetActive(true);
                Collider cellCol = containedCell.GetComponent<Collider>();
                if (cellCol != null)
                {
                    cellCol.enabled = true;
                }
            }

            AudioManager.Instance?.PlayVentGratePop(0.85f);
            GameEvents.EmitNoise(transform.position, pryNoiseRadius, NoiseType.Door);
            GameEvents.EmitCameraImpulse(0.040f, 0.22f);
            GameEvents.EmitToast("CABINET PRIED OPEN");

            if (doorPivot != null)
            {
                StartCoroutine(SwingDoorRoutine());
            }
        }

        private IEnumerator SwingDoorRoutine()
        {
            Quaternion startRot = doorPivot.localRotation;
            Quaternion targetRot = startRot * Quaternion.Euler(0f, openAngleY, 0f);
            float elapsed = 0f;
            float dur = Mathf.Max(0.1f, openDuration);

            while (elapsed < dur)
            {
                elapsed += Time.deltaTime;
                float t = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(elapsed / dur));
                doorPivot.localRotation = Quaternion.Slerp(startRot, targetRot, t);
                yield return null;
            }

            doorPivot.localRotation = targetRot;
        }
    }
}
