using UnityEngine;

namespace DeadSignal.Core
{
    /// <summary>
    /// Data-driven difficulty & balance tuning preset for Dead Signal.
    /// Assigned optionally on StalkerAI, ScareDirector, FirstPersonController, or via Title Screen selector.
    /// </summary>
    [CreateAssetMenu(fileName = "Difficulty_Preset", menuName = "DeadSignal/Difficulty Config", order = 10)]
    public class GameDifficultyConfig : ScriptableObject
    {
        [Header("Identity")]
        [SerializeField, Tooltip("Short UI display label (e.g., STORY, STANDARD, NIGHTMARE).")]
        private string displayName = "STANDARD";

        [Header("Stalker Speeds (m/s)")]
        [SerializeField, Tooltip("Base patrol speed.")]
        private float stalkerPatrolSpeed = 2.2f;

        [SerializeField, Tooltip("Base investigate/search speed.")]
        private float stalkerInvestigateSpeed = 3.8f;

        [SerializeField, Tooltip("Base chase speed.")]
        private float stalkerChaseSpeed = 5.1f;

        [SerializeField, Tooltip("Speed bonus added per installed Power Cell.")]
        private float speedEscalationPerCell = 0.35f;

        [Header("Stalker Senses")]
        [SerializeField, Tooltip("Maximum sight distance (meters) for standing player.")]
        private float visionMaxDistance = 13.0f;

        [SerializeField, Tooltip("Total horizontal FOV cone (degrees).")]
        private float visionHorizontalFov = 75.0f;

        [SerializeField, Range(0.2f, 1f), Tooltip("Visibility distance multiplier while crouched.")]
        private float crouchVisibilityMultiplier = 0.65f;

        [SerializeField, Tooltip("Multiplier applied to incoming noise radii.")]
        private float hearingSensitivity = 1.0f;

        [Header("Horror Tension & Scares")]
        [SerializeField, Tooltip("Tension floor added per installed Power Cell.")]
        private float tensionFloorPerCell = 0.22f;

        [SerializeField, Tooltip("Speed/sec tension rises toward target.")]
        private float tensionRiseSpeed = 0.55f;

        [SerializeField, Tooltip("Speed/sec tension decays when safe.")]
        private float tensionDecaySpeed = 0.14f;

        [SerializeField, Tooltip("Minimum cooldown (seconds) between scares.")]
        private float scareCooldownSeconds = 28.0f;

        [SerializeField, Tooltip("Minimum interval (seconds) between ambient false-positive scares.")]
        private float ambientScareMinInterval = 18.0f;

        [SerializeField, Tooltip("Maximum interval (seconds) between ambient false-positive scares.")]
        private float ambientScareMaxInterval = 34.0f;

        [Header("Player Survival")]
        [SerializeField, Tooltip("Stamina drained per second while sprinting.")]
        private float staminaDrainRate = 28.0f;

        [SerializeField, Tooltip("Stamina regenerated per second when resting.")]
        private float staminaRegenRate = 18.0f;

        [SerializeField, Tooltip("Enable optional flashlight battery drain on this difficulty.")]
        private bool useFlashlightBattery = false;

        public string DisplayName => displayName;
        public float StalkerPatrolSpeed => stalkerPatrolSpeed;
        public float StalkerInvestigateSpeed => stalkerInvestigateSpeed;
        public float StalkerChaseSpeed => stalkerChaseSpeed;
        public float SpeedEscalationPerCell => speedEscalationPerCell;
        public float VisionMaxDistance => visionMaxDistance;
        public float VisionHorizontalFov => visionHorizontalFov;
        public float CrouchVisibilityMultiplier => crouchVisibilityMultiplier;
        public float HearingSensitivity => hearingSensitivity;
        public float TensionFloorPerCell => tensionFloorPerCell;
        public float TensionRiseSpeed => tensionRiseSpeed;
        public float TensionDecaySpeed => tensionDecaySpeed;
        public float ScareCooldownSeconds => scareCooldownSeconds;
        public float AmbientScareMinInterval => ambientScareMinInterval;
        public float AmbientScareMaxInterval => ambientScareMaxInterval;
        public float StaminaDrainRate => staminaDrainRate;
        public float StaminaRegenRate => staminaRegenRate;
        public bool UseFlashlightBattery => useFlashlightBattery;

        public static GameDifficultyConfig ActiveConfig { get; private set; }

        public static void SetActiveConfig(GameDifficultyConfig config)
        {
            ActiveConfig = config;
        }
    }
}
