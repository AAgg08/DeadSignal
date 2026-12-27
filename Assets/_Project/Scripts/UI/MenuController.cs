using UnityEngine;
using UnityEngine.UI;
using DeadSignal.Core;

namespace DeadSignal.UI
{
    /// <summary>
    /// Minimalist dark menu controller handling Title, Pause, Caught, and Win overlays
    /// plus completion timer stats and clean restarts.
    /// </summary>
    public class MenuController : MonoBehaviour
    {
        [Header("Panels")]
        [SerializeField] private GameObject titlePanel;
        [SerializeField] private GameObject pausePanel;
        [SerializeField] private GameObject caughtPanel;
        [SerializeField] private GameObject winPanel;

        [Header("Dynamic Text")]
        [SerializeField, Tooltip("Optional completion time stats text on Win screen.")]
        private Text winStatsText;

        [Header("Difficulty Selector (Optional)")]
        [SerializeField, Tooltip("Presets ordered Story (0), Standard (1), Nightmare (2).")]
        private GameDifficultyConfig[] difficultyPresets;

        [SerializeField, Tooltip("Buttons corresponding to difficultyPresets.")]
        private Image[] difficultyButtonImages;

        [SerializeField, Tooltip("Highlight border/text color for selected difficulty.")]
        private Color selectedDifficultyColor = new Color(0.14f, 0.30f, 0.34f, 0.94f);

        [SerializeField, Tooltip("Normal color for unselected difficulty buttons.")]
        private Color unselectedDifficultyColor = new Color(0.06f, 0.08f, 0.11f, 0.72f);

        private int _selectedDifficultyIndex = 1; // Default: Standard
        private float _runElapsedSeconds;
        private bool _runActive;

        public GameObject TitlePanel => titlePanel;
        public GameObject PausePanel => pausePanel;
        public GameObject CaughtPanel => caughtPanel;
        public GameObject WinPanel => winPanel;
        public float RunElapsedSeconds => _runElapsedSeconds;
        public int SelectedDifficultyIndex => _selectedDifficultyIndex;
        public GameDifficultyConfig SelectedDifficulty =>
            (difficultyPresets != null && _selectedDifficultyIndex >= 0 && _selectedDifficultyIndex < difficultyPresets.Length)
                ? difficultyPresets[_selectedDifficultyIndex]
                : null;

        private void OnEnable()
        {
            if (GameStateManager.Instance != null)
            {
                GameStateManager.Instance.OnStateChanged += HandleStateChanged;
            }
        }

        private void OnDisable()
        {
            if (GameStateManager.Instance != null)
            {
                GameStateManager.Instance.OnStateChanged -= HandleStateChanged;
            }
        }

        private void Start()
        {
            if (GameStateManager.Instance != null)
            {
                GameStateManager.Instance.OnStateChanged -= HandleStateChanged;
                GameStateManager.Instance.OnStateChanged += HandleStateChanged;
                HandleStateChanged(GameStateManager.Instance.CurrentState);
            }
            if (difficultyPresets != null && difficultyPresets.Length > 1)
            {
                SelectDifficulty(_selectedDifficultyIndex);
            }
        }

        public void SelectDifficulty(int index)
        {
            if (difficultyPresets == null || difficultyPresets.Length == 0) return;
            _selectedDifficultyIndex = Mathf.Clamp(index, 0, difficultyPresets.Length - 1);
            GameDifficultyConfig cfg = difficultyPresets[_selectedDifficultyIndex];
            if (cfg != null)
            {
                ApplyDifficultyToScene(cfg);
            }
            if (difficultyButtonImages != null)
            {
                for (int i = 0; i < difficultyButtonImages.Length; i++)
                {
                    if (difficultyButtonImages[i] != null)
                    {
                        difficultyButtonImages[i].color = (i == _selectedDifficultyIndex) ? selectedDifficultyColor : unselectedDifficultyColor;
                    }
                }
            }
        }

        public void OnDifficultyStoryClicked() => SelectDifficulty(0);
        public void OnDifficultyStandardClicked() => SelectDifficulty(1);
        public void OnDifficultyNightmareClicked() => SelectDifficulty(2);

        private static void ApplyDifficultyToScene(GameDifficultyConfig cfg)
        {
            GameDifficultyConfig.SetActiveConfig(cfg);
            DeadSignal.AI.StalkerAI ai = FindFirstObjectByType<DeadSignal.AI.StalkerAI>();
            if (ai != null) ai.ApplyDifficulty(cfg);
            DeadSignal.Horror.ScareDirector sd = FindFirstObjectByType<DeadSignal.Horror.ScareDirector>();
            if (sd != null) sd.ApplyDifficulty(cfg);
            DeadSignal.Player.FirstPersonController fpc = FindFirstObjectByType<DeadSignal.Player.FirstPersonController>();
            if (fpc != null) fpc.ApplyDifficulty(cfg);
        }

        private void Update()
        {
            if (_runActive && GameStateManager.Instance != null && GameStateManager.Instance.IsPlaying)
            {
                _runElapsedSeconds += Time.deltaTime;
            }

            // Quick [R] restart shortcut on Caught or Won screens
            if (GameStateManager.Instance != null &&
                (GameStateManager.Instance.CurrentState == GameState.Caught || GameStateManager.Instance.CurrentState == GameState.Won))
            {
#if ENABLE_INPUT_SYSTEM
                if (UnityEngine.InputSystem.Keyboard.current != null && UnityEngine.InputSystem.Keyboard.current.rKey.wasPressedThisFrame)
                {
                    OnRestartClicked();
                }
#endif
            }
        }

        public void OnPlayClicked()
        {
            if (SelectedDifficulty != null)
            {
                ApplyDifficultyToScene(SelectedDifficulty);
            }
            _runElapsedSeconds = 0f;
            _runActive = true;
            GameStateManager.Instance?.StartGame();
            DeadSignal.Audio.AudioManager.Instance?.PlayIntroRadio(0.75f);
            DeadSignal.Audio.AudioManager.Instance?.PlayBunkerMetalGroanAtPoint(new Vector3(0f, 2.8f, 11.5f), 0.55f, 26f);
        }

        public void OnResumeClicked()
        {
            GameStateManager.Instance?.TogglePause();
        }

        public void OnRestartClicked()
        {
            _runElapsedSeconds = 0f;
            _runActive = false;
            GameStateManager.Instance?.RestartScene();
        }

        public void OnQuitClicked()
        {
            GameStateManager.Instance?.QuitGame();
        }

        private void HandleStateChanged(GameState state)
        {
            if (titlePanel != null) titlePanel.SetActive(state == GameState.MainMenu);
            if (pausePanel != null) pausePanel.SetActive(state == GameState.Paused);
            if (caughtPanel != null) caughtPanel.SetActive(state == GameState.Caught);
            if (winPanel != null) winPanel.SetActive(state == GameState.Won);

            if (state == GameState.Playing)
            {
                _runActive = true;
            }
            else if (state == GameState.Caught || state == GameState.Won)
            {
                _runActive = false;
                if (state == GameState.Won && winStatsText != null)
                {
                    int mins = Mathf.FloorToInt(_runElapsedSeconds / 60f);
                    int secs = Mathf.FloorToInt(_runElapsedSeconds % 60f);
                    winStatsText.text = $"AUXILIARY POWER RESTORED\nTIME: {mins:00}:{secs:00}";
                }
            }
        }
    }
}
