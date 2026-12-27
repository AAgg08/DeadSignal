using System;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace DeadSignal.Core
{
    /// <summary>
    /// Owns the top-level game state, timeScale, cursor lock state, and clean scene restarts.
    /// </summary>
    public class GameStateManager : MonoBehaviour
    {
        public static GameStateManager Instance { get; private set; }

        [Header("Startup")]
        [SerializeField, Tooltip("When true, starts immediately in Playing state with cursor locked (useful before Title UI is wired).")]
        private bool startInPlayingState = true;

        [SerializeField, Tooltip("Initial state when startInPlayingState is false.")]
        private GameState initialState = GameState.MainMenu;

        [SerializeField, Tooltip("If true, Escape toggles Pause while playing.")]
        private bool allowEscapePause = true;

        [SerializeField, Tooltip("If true, reading a lore note freezes timeScale to 0.")]
        private bool pauseTimeWhenReadingNote = true;

        [Header("Optional References")]
        [SerializeField, Tooltip("Optional GameInput reference. Falls back to GameInput.Instance if unassigned.")]
        private GameInput gameInput;

        public GameState CurrentState { get; private set; }
        public bool IsPlaying => CurrentState == GameState.Playing;
        public bool IsPaused => CurrentState == GameState.Paused;

        public event Action<GameState> OnStateChanged;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }

            Instance = this;
            Time.timeScale = 1f;

            if (gameInput == null)
            {
                gameInput = GetComponent<GameInput>();
            }
        }

        private void OnEnable()
        {
            GameEvents.OnPlayerCaught += HandlePlayerCaught;
            GameEvents.OnPlayerWon += HandlePlayerWon;
        }

        private void OnDisable()
        {
            GameEvents.OnPlayerCaught -= HandlePlayerCaught;
            GameEvents.OnPlayerWon -= HandlePlayerWon;
        }

        private void Start()
        {
            if (gameInput == null)
            {
                gameInput = GameInput.Instance;
            }

            SetState(startInPlayingState ? GameState.Playing : initialState);
        }

        private void Update()
        {
            if (!allowEscapePause)
            {
                return;
            }

            GameInput input = gameInput != null ? gameInput : GameInput.Instance;
            if (input == null)
            {
                return;
            }

            if (input.PausePressed)
            {
                if (DeadSignal.UI.SettingsMenuUI.Instance != null && DeadSignal.UI.SettingsMenuUI.Instance.IsOpen)
                {
                    DeadSignal.UI.SettingsMenuUI.Instance.CloseSettings();
                    return;
                }
                if (DeadSignal.UI.SettingsMenuUI.Instance != null && DeadSignal.UI.SettingsMenuUI.Instance.IsCreditsOpen)
                {
                    DeadSignal.UI.SettingsMenuUI.Instance.CloseCredits();
                    return;
                }
                if (DeadSignal.UI.BlueprintMapUI.Instance != null && DeadSignal.UI.BlueprintMapUI.Instance.IsOpen)
                {
                    DeadSignal.UI.BlueprintMapUI.Instance.SetOpen(false);
                    return;
                }
                if (DeadSignal.UI.IntroCutsceneDirector.Instance != null && DeadSignal.UI.IntroCutsceneDirector.Instance.IsPlaying)
                {
                    return;
                }
                if (DeadSignal.UI.EndingCutsceneDirector.Instance != null && DeadSignal.UI.EndingCutsceneDirector.Instance.IsPlaying)
                {
                    return;
                }
                if (CurrentState == GameState.Playing)
                {
                    TogglePause();
                }
                else if (CurrentState == GameState.Paused)
                {
                    TogglePause();
                }
            }
        }

        private void OnDestroy()
        {
            if (Instance == this)
            {
                Instance = null;
            }
        }

        public void SetState(GameState newState)
        {
            CurrentState = newState;

            bool lockCursor = newState == GameState.Playing;
            Cursor.lockState = lockCursor ? CursorLockMode.Locked : CursorLockMode.None;
            Cursor.visible = !lockCursor;

            switch (newState)
            {
                case GameState.MainMenu:
                    Time.timeScale = 1f;
                    SetInputLocked(true);
                    break;

                case GameState.Playing:
                    Time.timeScale = 1f;
                    SetInputLocked(false);
                    break;

                case GameState.Paused:
                    Time.timeScale = 0f;
                    SetInputLocked(true);
                    break;

                case GameState.ReadingNote:
                    Time.timeScale = pauseTimeWhenReadingNote ? 0f : 1f;
                    SetInputLocked(true);
                    break;

                case GameState.Caught:
                case GameState.Won:
                    Time.timeScale = 1f;
                    SetInputLocked(true);
                    break;
            }

            OnStateChanged?.Invoke(newState);
        }

        public void StartGame()
        {
            if (CurrentState == GameState.Paused)
            {
                GameEvents.EmitPauseToggled(false);
            }

            SetState(GameState.Playing);
        }

        public void TogglePause()
        {
            if (CurrentState == GameState.Playing)
            {
                SetState(GameState.Paused);
                GameEvents.EmitPauseToggled(true);
            }
            else if (CurrentState == GameState.Paused)
            {
                SetState(GameState.Playing);
                GameEvents.EmitPauseToggled(false);
            }
        }

        public void SetReadingNote(bool isReading)
        {
            if (isReading && CurrentState == GameState.Playing)
            {
                SetState(GameState.ReadingNote);
            }
            else if (!isReading && CurrentState == GameState.ReadingNote)
            {
                SetState(GameState.Playing);
            }
        }

        public void RestartScene()
        {
            Time.timeScale = 1f;
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
            GameEvents.EmitGameRestarted();

            Scene activeScene = SceneManager.GetActiveScene();
            SceneManager.LoadScene(activeScene.buildIndex);
        }

        public void QuitGame()
        {
            Time.timeScale = 1f;
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;

#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }

        private void HandlePlayerCaught()
        {
            SetState(GameState.Caught);
        }

        private void HandlePlayerWon()
        {
            SetState(GameState.Won);
        }

        private void SetInputLocked(bool locked)
        {
            GameInput input = gameInput != null ? gameInput : GameInput.Instance;
            if (input != null)
            {
                input.InputLocked = locked;
            }
        }
    }
}
