using UnityEngine;
using DeadSignal.Core;

namespace DeadSignal.Player
{
    /// <summary>
    /// Emits player noise events onto the global event bus with cadence throttling
    /// so footsteps trigger clean discrete pulses rather than spamming every frame.
    /// </summary>
    public class NoiseEmitter : MonoBehaviour
    {
        [Header("Footstep Noise Radii (meters)")]
        [SerializeField, Tooltip("Hearing radius emitted on crouched footsteps.")]
        private float crouchNoiseRadius = 1.5f;

        [SerializeField, Tooltip("Hearing radius emitted on walking footsteps.")]
        private float walkNoiseRadius = 5.0f;

        [SerializeField, Tooltip("Hearing radius emitted on sprinting footsteps.")]
        private float sprintNoiseRadius = 15.0f;

        [Header("Throttling")]
        [SerializeField, Tooltip("Minimum cooldown (seconds) between consecutive footstep noise emissions.")]
        private float minFootstepInterval = 0.2f;

        private float _lastFootstepTime = -10f;

        public float CrouchNoiseRadius => crouchNoiseRadius;
        public float WalkNoiseRadius => walkNoiseRadius;
        public float SprintNoiseRadius => sprintNoiseRadius;
        public float LastEmittedRadius { get; private set; }
        public float LastEmittedTime { get; private set; } = -10f;
        public NoiseType LastEmittedType { get; private set; }
        public int EmitCount { get; private set; }

        public void EmitFootstep(bool isCrouching, bool isSprinting)
        {
            if (Time.time - _lastFootstepTime < minFootstepInterval)
            {
                return;
            }

            _lastFootstepTime = Time.time;

            if (isSprinting)
            {
                EmitNoise(sprintNoiseRadius, NoiseType.FootstepSprint);
            }
            else if (isCrouching)
            {
                EmitNoise(crouchNoiseRadius, NoiseType.FootstepCrouch);
            }
            else
            {
                EmitNoise(walkNoiseRadius, NoiseType.FootstepWalk);
            }
        }

        public void EmitNoise(float radius, NoiseType type)
        {
            float clampedRadius = Mathf.Max(0f, radius);
            LastEmittedRadius = clampedRadius;
            LastEmittedTime = Time.time;
            LastEmittedType = type;
            EmitCount++;

            GameEvents.EmitNoise(transform.position, clampedRadius, type);
        }
    }
}
