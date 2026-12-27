using System;
using System.Collections.Generic;
using UnityEngine;
using DeadSignal.Core;

namespace DeadSignal.AI
{
    /// <summary>
    /// Subscribes to global GameEvents.OnNoiseEmitted, attenuates sound through
    /// Environment walls, and notifies StalkerAI of audible disturbances.
    /// </summary>
    public class StalkerHearing : MonoBehaviour
    {
        [Header("Hearing Tuning")]
        [SerializeField, Tooltip("Origin used for hearing distance and wall raycasts (defaults to transform + chest height).")]
        private Transform hearingOrigin;

        [SerializeField, Tooltip("Multiplier applied to incoming noise radii.")]
        private float hearingSensitivity = 1.0f;

        [SerializeField, Range(0.1f, 1f), Tooltip("Attenuation factor applied per blocking Environment wall (capped at 2 walls).")]
        private float wallAttenuationFactor = 0.70f;

        [SerializeField, Range(0.1f, 1f), Tooltip("Minimum multiplier floor so huge events remain audible through thick walls.")]
        private float minWallMultiplier = 0.40f;

        [SerializeField, Tooltip("Minimum cooldown (seconds) between normal retarget notifications.")]
        private float minRetargetCooldown = 0.35f;

        [SerializeField, Tooltip("Noise radius threshold considered high priority (bypasses cooldown).")]
        private float highPriorityRadiusThreshold = 18.0f;

        [SerializeField, Tooltip("LayerMask for walls that muffle sound (Environment layer).")]
        private LayerMask environmentMask;

        public event Action<Vector3, float, float, NoiseType> OnNoiseHeard;

        private float _lastRetargetTime = -10f;
        private readonly HashSet<int> _hitColliderIds = new HashSet<int>();

        public Vector3 HearingPosition =>
            hearingOrigin != null ? hearingOrigin.position : transform.position + Vector3.up * 1.4f;

        public float LastWallMultiplier { get; private set; } = 1f;
        public float LastEffectiveRadius { get; private set; }
        public float LastHeardDistance { get; private set; }

        public void ApplyDifficulty(GameDifficultyConfig config)
        {
            if (config == null) return;
            hearingSensitivity = config.HearingSensitivity;
        }

        private void Awake()
        {
            if (environmentMask.value == 0)
            {
                int envLayer = LayerMask.NameToLayer("Environment");
                if (envLayer >= 0)
                {
                    environmentMask = 1 << envLayer;
                }
            }
        }

        private void OnEnable()
        {
            GameEvents.OnNoiseEmitted += HandleNoiseEmitted;
        }

        private void OnDisable()
        {
            GameEvents.OnNoiseEmitted -= HandleNoiseEmitted;
        }

        private void HandleNoiseEmitted(NoiseEvent noise)
        {
            if (GameStateManager.Instance != null && !GameStateManager.Instance.IsPlaying)
            {
                return;
            }

            Vector3 origin = HearingPosition;
            float distance = Vector3.Distance(origin, noise.Position);
            if (noise.Radius <= 0f)
            {
                return;
            }

            bool isHighPriority = noise.Radius >= highPriorityRadiusThreshold;
            if (!isHighPriority && Time.time - _lastRetargetTime < minRetargetCooldown)
            {
                return;
            }

            int wallHits = CountDistinctWalls(origin, noise.Position);
            float wallMult = wallHits > 0
                ? Mathf.Max(minWallMultiplier, Mathf.Pow(wallAttenuationFactor, Mathf.Min(wallHits, 2)))
                : 1f;

            float effectiveRadius = noise.Radius * hearingSensitivity * wallMult;
            LastWallMultiplier = wallMult;
            LastEffectiveRadius = effectiveRadius;
            LastHeardDistance = distance;

            if (distance <= effectiveRadius)
            {
                _lastRetargetTime = Time.time;
                float perceivedLoudness = effectiveRadius - distance;
                OnNoiseHeard?.Invoke(noise.Position, effectiveRadius, perceivedLoudness, noise.Type);
            }
        }

        private int CountDistinctWalls(Vector3 from, Vector3 to)
        {
            Vector3 delta = to - from;
            float dist = delta.magnitude;
            if (dist < 0.05f || environmentMask.value == 0)
            {
                return 0;
            }

            RaycastHit[] hits = Physics.RaycastAll(
                from,
                delta / dist,
                dist,
                environmentMask,
                QueryTriggerInteraction.Ignore);

            if (hits == null || hits.Length == 0)
            {
                return 0;
            }

            _hitColliderIds.Clear();
            for (int i = 0; i < hits.Length; i++)
            {
                Collider col = hits[i].collider;
                if (col != null)
                {
                    _hitColliderIds.Add(col.GetInstanceID());
                }
            }

            return _hitColliderIds.Count;
        }
    }
}
