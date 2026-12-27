using System.Collections;
using UnityEngine;
using UnityEngine.AI;
using DeadSignal.Audio;
using DeadSignal.Core;

namespace DeadSignal.Gameplay
{
    /// <summary>
    /// One-way shortcut door on the NE Loop (X=+14.5, Z=+5.0).
    /// transform.forward MUST point toward the East Lab interior (unlatchable side).
    /// </summary>
    public class OneWayLatchDoor : MonoBehaviour, IInteractable
    {
        [SerializeField, Tooltip("Door identifier broadcast via GameEvents.OnDoorUnlocked.")]
        private string doorId = "OneWayLatchDoor_EastLab";

        [SerializeField, Tooltip("Local offset applied when sliding open.")]
        private Vector3 openOffset = new Vector3(0f, 2.55f, 0f);

        [SerializeField, Tooltip("Slide duration in seconds.")]
        private float openDuration = 0.85f;

        [SerializeField, Tooltip("Noise radius emitted when unlatching.")]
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
        private Transform _playerTransform;

        public bool IsUnlocked => _isUnlocked;

        private void Awake()
        {
            _obstacle = GetComponent<NavMeshObstacle>();
            _blockingCollider = GetComponent<Collider>();
            _closedLocalPos = transform.localPosition;
        }

        public bool IsPlayerOnLatchSide(Transform player)
        {
            if (player == null)
            {
                return false;
            }

            Vector3 toPlayer = player.position - transform.position;
            toPlayer.y = 0f;
            Vector3 fwd = transform.forward;
            fwd.y = 0f;
            if (toPlayer.sqrMagnitude < 0.0001f || fwd.sqrMagnitude < 0.0001f)
            {
                return false;
            }

            return Vector3.Dot(fwd.normalized, toPlayer.normalized) > 0f;
        }

        public string GetPrompt()
        {
            if (_isUnlocked)
            {
                return string.Empty;
            }

            if (_playerTransform == null)
            {
                GameObject p = GameObject.FindWithTag("Player");
                if (p != null) _playerTransform = p.transform;
            }

            return IsPlayerOnLatchSide(_playerTransform)
                ? "[E] Unlatch Shortcut Door"
                : "[E] Latched from the other side";
        }

        public void Interact(GameObject interactor)
        {
            if (_isUnlocked || _isOpening || interactor == null)
            {
                return;
            }

            _playerTransform = interactor.transform;
            if (!IsPlayerOnLatchSide(_playerTransform))
            {
                AudioManager.Instance?.PlayLockerLatch(0.45f);
                return;
            }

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
            GameEvents.EmitToast("SHORTCUT UNLATCHED");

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
