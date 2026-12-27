using System.Collections;
using UnityEngine;
using DeadSignal.Audio;
using DeadSignal.Core;

namespace DeadSignal.Horror
{
    /// <summary>
    /// Spawns sparse harmless peripheral false positives (metal bangs, vent rattles,
    /// locker thuds, brief shadow cross) gated by tension ceiling and ScareDirector cooldown.
    /// </summary>
    public class AmbientScareSpawner : MonoBehaviour
    {
        [Header("Pacing")]
        [SerializeField, Tooltip("Minimum interval (seconds) between ambient false positives.")]
        private float minInterval = 22.0f;

        [SerializeField, Tooltip("Maximum interval (seconds) between ambient false positives.")]
        private float maxInterval = 45.0f;

        [SerializeField, Range(0f, 1f), Tooltip("Suppress false positives when tension reaches or exceeds this value.")]
        private float maxAllowedTension = 0.70f;

        [SerializeField, Tooltip("Short cooldown registered on ScareDirector after a false positive.")]
        private float falsePositiveCooldown = 14.0f;

        [Header("Spatial Placement")]
        [SerializeField, Tooltip("Minimum spawn distance (meters) from player.")]
        private float spawnMinDistance = 7.0f;

        [SerializeField, Tooltip("Maximum spawn distance (meters) from player.")]
        private float spawnMaxDistance = 14.0f;

        [SerializeField, Tooltip("Minimum peripheral angle offset (degrees) from player forward.")]
        private float peripheralMinAngle = 45.0f;

        [SerializeField, Tooltip("Maximum peripheral angle offset (degrees) from player forward.")]
        private float peripheralMaxAngle = 140.0f;

        [SerializeField, Tooltip("Duration (seconds) of the brief peripheral shadow cross.")]
        private float shadowCrossDuration = 0.25f;

        private Transform _playerTransform;
        private Material _shadowMat;
        private float _timer;
        private int _spawnedCount;

        public float TimeUntilNextScare => _timer;
        public int SpawnedCount => _spawnedCount;
        public float MaxAllowedTension => maxAllowedTension;

        public void ApplyDifficulty(GameDifficultyConfig config)
        {
            if (config == null) return;
            minInterval = config.AmbientScareMinInterval;
            maxInterval = config.AmbientScareMaxInterval;
            if (_timer > maxInterval) _timer = maxInterval;
        }

        private void Awake()
        {
            ResetTimer();
        }

        private void OnEnable()
        {
            GameEvents.OnGameRestarted += HandleGameRestarted;
        }

        private void OnDisable()
        {
            GameEvents.OnGameRestarted -= HandleGameRestarted;
        }

        private void Start()
        {
            ResolvePlayer();
            _shadowMat = new Material(Shader.Find("Universal Render Pipeline/Lit"));
            _shadowMat.SetColor("_BaseColor", new Color(0.03f, 0.03f, 0.04f, 1f));
        }

        private void OnDestroy()
        {
            if (_shadowMat != null)
            {
                Destroy(_shadowMat);
                _shadowMat = null;
            }
        }

        private void Update()
        {
            bool playing = GameStateManager.Instance == null || GameStateManager.Instance.IsPlaying;
            if (!playing)
            {
                return;
            }

            _timer -= Time.deltaTime;
            if (_timer <= 0f)
            {
                TriggerRandomFalsePositive();
                ResetTimer();
            }
        }

        public bool TriggerRandomFalsePositive()
        {
            if (GameStateManager.Instance != null && !GameStateManager.Instance.IsPlaying)
            {
                return false;
            }

            ScareDirector director = ScareDirector.Instance;
            if (director != null)
            {
                if (!director.CanTriggerScare())
                {
                    return false;
                }
                if (director.CurrentTension >= maxAllowedTension || director.CurrentStalkerState == StalkerState.Chase)
                {
                    return false;
                }
            }

            if (_playerTransform == null)
            {
                ResolvePlayer();
                if (_playerTransform == null)
                {
                    return false;
                }
            }

            Vector3 spawnPos = ComputePeripheralPosition();
            int choice = Random.Range(0, 5);

            if (AudioManager.Instance != null)
            {
                switch (choice)
                {
                    case 0:
                        AudioManager.Instance.PlayMetalBangAtPoint(spawnPos, 0.65f, 24f);
                        break;
                    case 1:
                        AudioManager.Instance.PlayVentRattleAtPoint(spawnPos + Vector3.up * 1.4f, 0.62f, 22f);
                        break;
                    case 2:
                        AudioManager.Instance.PlayLockerBangAtPoint(spawnPos, 0.68f, 22f);
                        break;
                    case 3:
                        AudioManager.Instance.PlayDistantFootstepAtPoint(spawnPos, 0.60f, 22f);
                        StartCoroutine(SpawnBriefShadowCross(spawnPos));
                        break;
                    case 4:
                        AudioManager.Instance.PlayBunkerMetalGroanAtPoint(spawnPos + Vector3.up * 2.2f, 0.72f, 28f);
                        break;
                }
            }

            _spawnedCount++;
            if (director != null)
            {
                director.RegisterScareTriggered(falsePositiveCooldown);
            }
            return true;
        }

        private IEnumerator SpawnBriefShadowCross(Vector3 pos)
        {
            GameObject shadow = GameObject.CreatePrimitive(PrimitiveType.Capsule);
            shadow.name = "Ambient_ShadowCross";
            shadow.layer = 0; // Off Environment layer
            Collider col = shadow.GetComponent<Collider>();
            if (col != null)
            {
                Destroy(col);
            }
            shadow.transform.position = new Vector3(pos.x, 1.0f, pos.z);
            shadow.transform.localScale = new Vector3(0.42f, 0.95f, 0.25f);
            if (_shadowMat != null)
            {
                shadow.GetComponent<MeshRenderer>().sharedMaterial = _shadowMat;
            }

            Vector3 drift = _playerTransform != null
                ? Vector3.Cross(Vector3.up, (pos - _playerTransform.position).normalized) * 2.4f
                : Vector3.right * 2.4f;

            float elapsed = 0f;
            while (elapsed < shadowCrossDuration)
            {
                elapsed += Time.deltaTime;
                if (shadow != null)
                {
                    shadow.transform.position += drift * Time.deltaTime;
                }
                yield return null;
            }

            if (shadow != null)
            {
                Destroy(shadow);
            }
        }

        private Vector3 ComputePeripheralPosition()
        {
            float dist = Random.Range(spawnMinDistance, spawnMaxDistance);
            float side = Random.value > 0.5f ? 1f : -1f;
            float angle = side * Random.Range(peripheralMinAngle, peripheralMaxAngle);
            Vector3 fwd = _playerTransform.forward;
            Vector3 flatFwd = new Vector3(fwd.x, 0f, fwd.z).normalized;
            if (flatFwd.sqrMagnitude < 0.001f)
            {
                flatFwd = Vector3.forward;
            }
            Vector3 dir = Quaternion.Euler(0f, angle, 0f) * flatFwd;
            Vector3 p = _playerTransform.position + dir * dist;
            p.y = 0.8f;
            return p;
        }

        private void ResetTimer()
        {
            _timer = Random.Range(minInterval, maxInterval);
        }

        private void ResolvePlayer()
        {
            GameObject p = GameObject.FindWithTag("Player");
            if (p != null)
            {
                _playerTransform = p.transform;
            }
        }

        private void HandleGameRestarted()
        {
            _spawnedCount = 0;
            ResetTimer();
        }
    }
}
