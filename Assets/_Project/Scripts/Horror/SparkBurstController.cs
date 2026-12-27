using UnityEngine;

namespace DeadSignal.Horror
{
    /// <summary>
    /// Fires sparse electrical spark bursts from damaged ceiling fixtures,
    /// loosely synced with LightFlicker dips and blackouts.
    /// </summary>
    [RequireComponent(typeof(ParticleSystem))]
    public class SparkBurstController : MonoBehaviour
    {
        [SerializeField, Tooltip("Optional LightFlicker monitored for alert dips.")]
        private LightFlicker linkedLight;

        [SerializeField, Tooltip("Minimum seconds between calm idle spark bursts.")]
        private float minIdleInterval = 4.5f;

        [SerializeField, Tooltip("Maximum seconds between calm idle spark bursts.")]
        private float maxIdleInterval = 11.0f;

        [SerializeField, Tooltip("Minimum particles emitted per burst.")]
        private int minBurstCount = 8;

        [SerializeField, Tooltip("Maximum particles emitted per burst.")]
        private int maxBurstCount = 18;

        private ParticleSystem _ps;
        private float _timer;
        private bool _wasBlackedOut;

        private void Awake()
        {
            _ps = GetComponent<ParticleSystem>();
            _timer = Random.Range(minIdleInterval, maxIdleInterval);
        }

        public void TriggerBurst(int bonus = 6)
        {
            if (_ps == null)
            {
                _ps = GetComponent<ParticleSystem>();
            }
            if (_ps != null)
            {
                _ps.Emit(Random.Range(minBurstCount, maxBurstCount + bonus));
                _timer = Random.Range(minIdleInterval, maxIdleInterval);
            }
        }

        private void Update()
        {
            if (_ps == null)
            {
                return;
            }

            if (linkedLight != null)
            {
                bool blacked = linkedLight.IsBlackedOut;
                if (blacked && !_wasBlackedOut)
                {
                    _ps.Emit(Random.Range(minBurstCount, maxBurstCount + 4));
                    _timer = Random.Range(minIdleInterval, maxIdleInterval);
                }
                _wasBlackedOut = blacked;
            }

            _timer -= Time.deltaTime;
            if (_timer <= 0f)
            {
                float scale = (linkedLight != null && linkedLight.IsAlertMode) ? 0.45f : 1f;
                _ps.Emit(Random.Range(minBurstCount, maxBurstCount));
                _timer = Random.Range(minIdleInterval, maxIdleInterval) * scale;
            }
        }
    }
}
