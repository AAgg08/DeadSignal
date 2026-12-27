using UnityEngine;
using DeadSignal.Gameplay;
using DeadSignal.Horror;

namespace DeadSignal.Core
{
    /// <summary>
    /// Tracks run telemetry for Resident Evil-style completion Rank (S+/S/A/B/C).
    /// </summary>
    public class RunStatsTracker : MonoBehaviour
    {
        public static RunStatsTracker Instance { get; private set; }

        public int TimesDetected { get; private set; }
        public int NotesRead { get; private set; }
        public int LockersUsed { get; private set; }
        public int CellsInstalled { get; private set; }
        public float ElapsedSeconds { get; private set; }

        private StalkerState _prevStalkerState = StalkerState.Patrol;
        private bool _runTimerActive;

        private void Awake()
        {
            if (Instance != null && Instance != this) { Destroy(gameObject); return; }
            Instance = this;
        }

        private void OnEnable()
        {
            GameEvents.OnStalkerStateChanged += HandleStalkerState;
            GameEvents.OnPowerCellInstalled += HandleCellInstalled;
            GameEvents.OnGameRestarted += ResetStats;
            if (GameStateManager.Instance != null)
            {
                GameStateManager.Instance.OnStateChanged += HandleGameState;
            }
        }

        private void OnDisable()
        {
            GameEvents.OnStalkerStateChanged -= HandleStalkerState;
            GameEvents.OnPowerCellInstalled -= HandleCellInstalled;
            GameEvents.OnGameRestarted -= ResetStats;
            if (GameStateManager.Instance != null)
            {
                GameStateManager.Instance.OnStateChanged -= HandleGameState;
            }
        }

        private void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }

        private void Update()
        {
            if (_runTimerActive && GameStateManager.Instance != null && GameStateManager.Instance.IsPlaying)
            {
                ElapsedSeconds += Time.deltaTime;
            }
        }

        public void RecordNoteRead() => NotesRead++;
        public void RecordLockerUsed() => LockersUsed++;

        public void ResetStats()
        {
            TimesDetected = 0;
            NotesRead = 0;
            LockersUsed = 0;
            CellsInstalled = 0;
            ElapsedSeconds = 0f;
            _prevStalkerState = StalkerState.Patrol;
            _runTimerActive = false;
        }

        private void HandleStalkerState(StalkerState next)
        {
            if (next == StalkerState.Chase && _prevStalkerState != StalkerState.Chase)
            {
                TimesDetected++;
            }
            _prevStalkerState = next;
        }

        private void HandleCellInstalled(int count) => CellsInstalled = count;

        private void HandleGameState(GameState state)
        {
            _runTimerActive = state == GameState.Playing;
        }

        public string ComputeRank(float overrideSeconds = -1f, int difficultyIndex = 1)
        {
            float t = overrideSeconds >= 0f ? overrideSeconds : ElapsedSeconds;
            int score = 100;
            if (t > 240f) score -= 12;
            if (t > 420f) score -= 18;
            if (t > 660f) score -= 22;
            score -= TimesDetected * 12;
            score += Mathf.Min(NotesRead, 3) * 6;
            if (difficultyIndex == 2) score += 12; // Nightmare bonus
            else if (difficultyIndex == 0) score -= 12; // Story cap

            if (score >= 102 && TimesDetected == 0) return "S+";
            if (score >= 92) return "S";
            if (score >= 76) return "A";
            if (score >= 56) return "B";
            return "C";
        }

        public string FormatWinSummary(float seconds, int difficultyIndex)
        {
            int mins = Mathf.FloorToInt(seconds / 60f);
            int secs = Mathf.FloorToInt(seconds % 60f);
            string diff = difficultyIndex == 0 ? "STORY" : (difficultyIndex == 2 ? "NIGHTMARE" : "STANDARD");
            string rank = ComputeRank(seconds, difficultyIndex);
            return $"AUXILIARY POWER RESTORED  |  {diff}\n" +
                   $"TIME: {mins:00}:{secs:00}   |   DETECTED: {TimesDetected}   |   NOTES: {NotesRead}/3\n" +
                   $"LOCKERS USED: {LockersUsed}   |   CLEARANCE RANK: {rank}";
        }
    }
}
