using UnityEngine;
using DeadSignal.Core;

namespace DeadSignal.Gameplay
{
    /// <summary>
    /// Airlock trigger volume that emits GameEvents.OnPlayerWon once when crossed after unlock.
    /// </summary>
    public class ExitWinTrigger : MonoBehaviour
    {
        private bool _exitUnlocked;
        private bool _hasWon;
        private Collider _triggerCol;

        public bool ExitUnlocked => _exitUnlocked;
        public bool HasWon => _hasWon;

        private void Awake()
        {
            _triggerCol = GetComponent<Collider>();
            if (_triggerCol != null)
            {
                _triggerCol.isTrigger = true;
                _triggerCol.enabled = false;
            }
        }

        public void SetUnlocked(bool unlocked)
        {
            _exitUnlocked = unlocked;
            if (_triggerCol != null)
            {
                _triggerCol.enabled = unlocked;
            }
        }

        private void OnTriggerEnter(Collider other)
        {
            if (!_exitUnlocked || _hasWon || other == null)
            {
                return;
            }

            if (GameStateManager.Instance != null && !GameStateManager.Instance.IsPlaying)
            {
                return;
            }

            if (other.CompareTag("Player"))
            {
                _hasWon = true;
                GameEvents.EmitPlayerWon();
            }
        }
    }
}
