using System.Collections;
using UnityEngine;
using UnityEngine.AI;
using DeadSignal.Audio;
using DeadSignal.Core;

namespace DeadSignal.Gameplay
{
    /// <summary>
    /// Exit Airlock blast door unlocked automatically when PowerPanel reaches 3/3.
    /// </summary>
    public class ExitDoor : MonoBehaviour
    {
        [SerializeField, Tooltip("Win trigger inside Exit Airlock enabled once unlocked.")]
        private ExitWinTrigger winTrigger;

        [SerializeField, Tooltip("Local offset applied when sliding open.")]
        private Vector3 openOffset = new Vector3(0f, 2.55f, 0f);

        [SerializeField, Tooltip("Slide duration in seconds.")]
        private float openDuration = 1.1f;

        [SerializeField, Tooltip("Material swapped onto the door when unlocked.")]
        private Material unlockedMaterial;

        [SerializeField, Tooltip("Optional indicator lens renderers updated when unlocked.")]
        private Renderer[] statusIndicatorRenderers;

        private NavMeshObstacle _obstacle;
        private Collider _blockingCollider;
        private Vector3 _closedLocalPos;
        private bool _isUnlocked;

        public bool IsUnlocked => _isUnlocked;

        private void Awake()
        {
            _obstacle = GetComponent<NavMeshObstacle>();
            _blockingCollider = GetComponent<Collider>();
            _closedLocalPos = transform.localPosition;
        }

        public void Unlock()
        {
            if (_isUnlocked)
            {
                return;
            }

            _isUnlocked = true;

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
            if (winTrigger != null)
            {
                winTrigger.SetUnlocked(true);
            }

            AudioManager.Instance?.PlayDoorClank(1.0f);
            GameEvents.EmitDoorUnlocked("ExitDoor_Airlock");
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
        }
    }
}
