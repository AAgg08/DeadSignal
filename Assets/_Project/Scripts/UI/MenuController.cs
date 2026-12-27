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

        private float _runElapsedSeconds;
        private bool _runActive;

        public GameObject TitlePanel => titlePanel;
        public GameObject PausePanel => pausePanel;
        public GameObject CaughtPanel => caughtPanel;
        public GameObject WinPanel => winPanel;
        public float RunElapsedSeconds => _runElapsedSeconds;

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
        }

        private void Update()
        {
            if (_runActive && GameStateManager.Instance != null && GameStateManager.Instance.IsPlaying)
            {
                _runElapsedSeconds += Time.deltaTime;
            }
        }

        public void OnPlayClicked()
        {
            _runElapsedSeconds = 0f;
            _runActive = true;
            GameStateManager.Instance?.StartGame();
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
