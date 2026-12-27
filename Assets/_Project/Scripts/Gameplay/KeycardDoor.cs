using System.Collections;
using UnityEngine;
using UnityEngine.AI;
using DeadSignal.Audio;
using DeadSignal.Core;

namespace DeadSignal.Gameplay
{
    /// <summary>
    /// East Corridor sliding security door locked by the Medbay Keycard.
    /// Disables NavMeshObstacle carving, emits 12m noise, and unlocks East Lab waypoints.
    /// </summary>
    public class KeycardDoor : MonoBehaviour, IInteractable
    {
        [SerializeField, Tooltip("Door identifier broadcast via GameEvents.OnDoorUnlocked.")]
        private string doorId = "KeycardDoor_EastLab";

        [SerializeField, Tooltip("Local offset applied when sliding open.")]
        private Vector3 openOffset = new Vector3(0f, 2.55f, 0f);

        [SerializeField, Tooltip("Slide duration in seconds.")]
        private float openDuration = 0.85f;

        [SerializeField, Tooltip("Noise radius emitted when unlocking.")]
        private float unlockNoiseRadius = 12.0f;

        [SerializeField, Tooltip("Optional indicator material swapped on unlock.")]
        private Material unlockedMaterial;

        [SerializeField, Tooltip("Optional indicator lens renderers updated when unlocked.")]
        private Renderer[] statusIndicatorRenderers;

        private NavMeshObstacle _obstacle;
        private Collider _blockingCollider;
        private Vector3 _closedLocalPos;
        private bool _isUnlocked;
        private bool _isOpening;
        private GameObject _lastInteractor;

        public bool IsUnlocked => _isUnlocked;

        private void Awake()
        {
            _obstacle = GetComponent<NavMeshObstacle>();
            _blockingCollider = GetComponent<Collider>();
            _closedLocalPos = transform.localPosition;
        }

        public string GetPrompt()
        {
            if (_isUnlocked)
            {
                return string.Empty;
            }

            if (_lastInteractor == null)
            {
                GameObject p = GameObject.FindWithTag("Player");
                if (p != null) _lastInteractor = p;
            }

            PlayerInventory inv = _lastInteractor != null ? _lastInteractor.GetComponent<PlayerInventory>() : null;
            return inv != null && inv.HasKeycard
                ? "[E] Unlock East Lab (Keycard)"
                : "[E] Locked \u2014 Requires Keycard";
        }

        public void Interact(GameObject interactor)
        {
            if (_isUnlocked || _isOpening || interactor == null)
            {
                return;
            }

            _lastInteractor = interactor;
            PlayerInventory inv = interactor.GetComponent<PlayerInventory>();
            if (inv == null || !inv.HasKeycard)
            {
                AudioManager.Instance?.PlayLockerLatch(0.45f);
                return;
            }

            UnlockDoor();
        }

        private void UnlockDoor()
        {
            _isUnlocked = true;
            _isOpening = true;

            if (_obstacle != null)
            {
                _obstacle.carving = false;
                _obstacle.enabled = false;
            }
            if (_blockingCollider != null)
            {
                _blockingCollider.enabled = false;
            }
            if (unlockedMaterial != null)
            {
                MeshRenderer mr = GetComponent<MeshRenderer>();
                if (mr != null && mr.enabled) mr.sharedMaterial = unlockedMaterial;
                if (statusIndicatorRenderers != null)
                {
                    for (int i = 0; i < statusIndicatorRenderers.Length; i++)
                    {
                        if (statusIndicatorRenderers[i] != null) statusIndicatorRenderers[i].sharedMaterial = unlockedMaterial;
                    }
                }
            }

            AudioManager.Instance?.PlayDoorClank(0.85f);
            GameEvents.EmitNoise(transform.position, unlockNoiseRadius, NoiseType.Door);
            GameEvents.EmitDoorUnlocked(doorId);
            GameEvents.EmitCameraImpulse(0.028f, 0.16f);
            GameEvents.EmitToast("EAST LAB UNLOCKED");

            StartCoroutine(SlideOpenRoutine());
        }

        private IEnumerator SlideOpenRoutine()
        {
            Vector3 targetPos = _closedLocalPos + openOffset;
            float elapsed = 0f;
            float dur = Mathf.Max(0.1f, openDuration);

            while (elapsed < dur)
            {
                elapsed += Time.deltaTime;
                float t = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(elapsed / dur));
                transform.localPosition = Vector3.Lerp(_closedLocalPos, targetPos, t);
                yield return null;
            }

            transform.localPosition = targetPos;
            _isOpening = false;
        }
    }
}
