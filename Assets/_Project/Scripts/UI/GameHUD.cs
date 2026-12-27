using UnityEngine;
using UnityEngine.UI;
using DeadSignal.Core;
using DeadSignal.Gameplay;
using DeadSignal.Player;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

namespace DeadSignal.UI
{
    /// <summary>
    /// In-game minimalist horror HUD: center dot crosshair, contextual interaction prompt,
    /// fading stamina bar, compact inventory badges, Chase crimson vignette pulse, and Lore Note reader.
    /// </summary>
    public class GameHUD : MonoBehaviour
    {
        [Header("Root Panels")]
        [SerializeField, Tooltip("CanvasGroup or GameObject for the Playing HUD elements.")]
        private GameObject hudRoot;

        [SerializeField, Tooltip("Lore note reader overlay panel.")]
        private GameObject notePanel;

        [Header("Crosshair & Prompt")]
        [SerializeField, Tooltip("Tiny center dot crosshair Image.")]
        private Image crosshairDot;

        [SerializeField, Tooltip("Interaction prompt Text shown below crosshair.")]
        private Text promptText;

        [SerializeField, Tooltip("Optional dark translucent backing pill behind prompt text.")]
        private GameObject promptBacking;

        [SerializeField, Tooltip("Idle crosshair color.")]
        private Color crosshairIdleColor = new Color(0.90f, 0.93f, 0.94f, 0.65f);

        [SerializeField, Tooltip("Highlighted crosshair color when targeting an interactable.")]
        private Color crosshairActiveColor = new Color(0.25f, 0.80f, 0.78f, 0.95f);

        [Header("Stamina Bar")]
        [SerializeField, Tooltip("CanvasGroup wrapping the bottom-center stamina bar.")]
        private CanvasGroup staminaGroup;

        [SerializeField, Tooltip("Filled stamina bar Image.")]
        private Image staminaFill;

        [SerializeField, Tooltip("Normal stamina fill color.")]
        private Color staminaNormalColor = new Color(0.90f, 0.93f, 0.94f, 0.85f);

        [SerializeField, Tooltip("Exhausted stamina fill color.")]
        private Color staminaExhaustColor = new Color(0.85f, 0.56f, 0.22f, 0.92f);

        [Header("Inventory Strip")]
        [SerializeField, Tooltip("Top-left cells readout text (Cells: X/3).")]
        private Text cellsText;

        [SerializeField, Tooltip("Badge GameObject shown when Keycard is collected.")]
        private GameObject keycardBadge;

        [SerializeField, Tooltip("Badge GameObject shown when Crowbar is collected.")]
        private GameObject crowbarBadge;

        [Header("Chase Vignette")]
        [SerializeField, Tooltip("Full-screen crimson pulse Image shown during StalkerState.Chase.")]
        private Image chaseVignette;

        [Header("Lore Note Reader")]
        [SerializeField, Tooltip("Note title Text.")]
        private Text noteTitleText;

        [SerializeField, Tooltip("Note body Text.")]
        private Text noteBodyText;

        [SerializeField, Tooltip("Optional CanvasGroup on notePanel for smooth fade-in.")]
        private CanvasGroup noteCanvasGroup;

        [SerializeField, Tooltip("Optional indicator shown while a voiced audio log is playing.")]
        private GameObject audioLogIndicator;

        [Header("Phase 11 Intro Fade & Pickup Toast")]
        [SerializeField, Tooltip("Full-screen black overlay faded out over 1.2s when entering gameplay.")]
        private CanvasGroup introFadeGroup;

        [SerializeField, Tooltip("Duration of the black fade-in when clicking Play.")]
        private float introFadeDuration = 1.2f;

        [SerializeField, Tooltip("CanvasGroup wrapping the transient pickup/objective toast banner.")]
        private CanvasGroup toastGroup;

        [SerializeField, Tooltip("Text shown inside the pickup toast banner.")]
        private Text toastText;

        [Header("Phase 15 Subtitles")]
        [SerializeField, Tooltip("CanvasGroup wrapping the subtitle banner shown for PA announcements and barks.")]
        private CanvasGroup subtitleGroup;

        [SerializeField, Tooltip("Subtitle text element inside the subtitle banner.")]
        private Text subtitleText;

        private bool _hasHeldCell;
        private float _introFadeRemaining;
        private float _toastTimer;
        private float _subtitleTimer;
        private float _cellsPunchScale = 1f;
        private GameState _prevGameState = GameState.MainMenu;

        public float ToastTimer => _toastTimer;
        public string LastToastText => toastText != null ? toastText.text : string.Empty;
        public string ActiveSubtitleText => subtitleText != null ? subtitleText.text : string.Empty;
        public float IntroFadeAlpha => introFadeGroup != null ? introFadeGroup.alpha : 0f;

        [Header("References (Auto-resolved if unassigned)")]
        [SerializeField] private FirstPersonController playerController;
        [SerializeField] private PlayerInteractor playerInteractor;
        [SerializeField] private PlayerInventory playerInventory;

        private float _fullStaminaTimer;
        private bool _isChasing;
        private bool _noteOpen;
        private string _activePrompt = string.Empty;

        public bool IsNoteOpen => _noteOpen;

        private void Awake()
        {
            if (notePanel != null)
            {
                notePanel.SetActive(false);
            }
            if (chaseVignette != null)
            {
                if (chaseVignette.sprite == null)
                {
                    chaseVignette.sprite = CreateRadialVignetteSprite();
                    chaseVignette.type = Image.Type.Simple;
                }
                SetImageAlpha(chaseVignette, 0f);
            }
        }

        private static Sprite CreateRadialVignetteSprite()
        {
            const int sz = 128;
            Texture2D tex = new Texture2D(sz, sz, TextureFormat.RGBA32, false);
            tex.wrapMode = TextureWrapMode.Clamp;
            Color[] cols = new Color[sz * sz];
            for (int y = 0; y < sz; y++)
            {
                for (int x = 0; x < sz; x++)
                {
                    float dx = (x / (sz - 1f) - 0.5f) * 2f;
                    float dy = (y / (sz - 1f) - 0.5f) * 2f;
                    float d = Mathf.Sqrt(dx * dx + dy * dy);
                    float a = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.58f, 1.28f, d));
                    cols[y * sz + x] = new Color(1f, 1f, 1f, a);
                }
            }
            tex.SetPixels(cols);
            tex.Apply();
            return Sprite.Create(tex, new Rect(0, 0, sz, sz), new Vector2(0.5f, 0.5f));
        }

        private void OnEnable()
        {
            LoreNotePickup.OnLoreNoteOpened += HandleNoteOpened;
            GameEvents.OnStalkerStateChanged += HandleStalkerStateChanged;
            GameEvents.OnToastMessage += ShowToast;
            DeadSignal.Audio.AdaptiveAudioMixer.OnSubtitleRequested += ShowSubtitle;
            if (GameStateManager.Instance != null)
            {
                GameStateManager.Instance.OnStateChanged += HandleGameStateChanged;
            }
        }

        private void OnDisable()
        {
            LoreNotePickup.OnLoreNoteOpened -= HandleNoteOpened;
            GameEvents.OnStalkerStateChanged -= HandleStalkerStateChanged;
            GameEvents.OnToastMessage -= ShowToast;
            DeadSignal.Audio.AdaptiveAudioMixer.OnSubtitleRequested -= ShowSubtitle;
            if (GameStateManager.Instance != null)
            {
                GameStateManager.Instance.OnStateChanged -= HandleGameStateChanged;
            }
            if (playerInteractor != null)
            {
                playerInteractor.OnPromptChanged -= HandlePromptChanged;
            }
            if (playerInventory != null)
            {
                playerInventory.OnInventoryChanged -= RefreshInventory;
            }
        }

        private void Start()
        {
            ResolveReferences();
            if (playerInteractor != null)
            {
                playerInteractor.OnPromptChanged += HandlePromptChanged;
            }
            if (playerInventory != null)
            {
                playerInventory.OnInventoryChanged += RefreshInventory;
            }
            if (GameStateManager.Instance != null)
            {
                GameStateManager.Instance.OnStateChanged -= HandleGameStateChanged;
                GameStateManager.Instance.OnStateChanged += HandleGameStateChanged;
                HandleGameStateChanged(GameStateManager.Instance.CurrentState);
            }

            RefreshInventory();
            HandlePromptChanged(string.Empty);
        }

        private void Update()
        {
            if (_noteOpen)
            {
                if (noteCanvasGroup != null)
                {
                    noteCanvasGroup.alpha = Mathf.MoveTowards(noteCanvasGroup.alpha, 1f, Time.unscaledDeltaTime * 4.2f);
                }
                if (audioLogIndicator != null)
                {
                    bool vPlaying = DeadSignal.Audio.AudioManager.Instance != null && DeadSignal.Audio.AudioManager.Instance.IsVoiceLogPlaying;
                    audioLogIndicator.SetActive(vPlaying);
                }
                if (IsNoteDismissPressed())
                {
                    CloseNote();
                }
                return;
            }

            if (GameStateManager.Instance != null && !GameStateManager.Instance.IsPlaying)
            {
                return;
            }

            if (_hasHeldCell && cellsText != null)
            {
                float p = 0.72f + 0.28f * (0.5f + 0.5f * Mathf.Sin(Time.time * 3.6f));
                cellsText.color = Color.Lerp(new Color(0.86f, 0.90f, 0.92f, 0.9f), new Color(0.32f, 0.92f, 0.96f, 1f), p);
            }

            if (cellsText != null && _cellsPunchScale > 1.001f)
            {
                _cellsPunchScale = Mathf.Lerp(_cellsPunchScale, 1f, Time.deltaTime * 6.5f);
                cellsText.rectTransform.localScale = Vector3.one * _cellsPunchScale;
            }

            if (_introFadeRemaining > 0f && introFadeGroup != null)
            {
                _introFadeRemaining = Mathf.Max(0f, _introFadeRemaining - Time.unscaledDeltaTime);
                float a = Mathf.Clamp01(_introFadeRemaining / Mathf.Max(0.05f, introFadeDuration));
                introFadeGroup.alpha = a;
                if (a <= 0.001f) introFadeGroup.gameObject.SetActive(false);
            }

            if (_toastTimer > 0f && toastGroup != null)
            {
                _toastTimer = Mathf.Max(0f, _toastTimer - Time.deltaTime);
                float targetAlpha = _toastTimer > 0.45f ? 1f : Mathf.Clamp01(_toastTimer / 0.45f);
                toastGroup.alpha = Mathf.MoveTowards(toastGroup.alpha, targetAlpha, Time.deltaTime * 6f);
                if (_toastTimer <= 0.001f)
                {
                    toastGroup.alpha = 0f;
                    toastGroup.gameObject.SetActive(false);
                }
            }

            if (_subtitleTimer > 0f && subtitleGroup != null)
            {
                _subtitleTimer = Mathf.Max(0f, _subtitleTimer - Time.unscaledDeltaTime);
                float targetAlpha = _subtitleTimer > 0.4f ? 1f : Mathf.Clamp01(_subtitleTimer / 0.4f);
                subtitleGroup.alpha = Mathf.MoveTowards(subtitleGroup.alpha, targetAlpha, Time.unscaledDeltaTime * 7f);
                if (_subtitleTimer <= 0.001f)
                {
                    subtitleGroup.alpha = 0f;
                    subtitleGroup.gameObject.SetActive(false);
                }
            }

            UpdateStaminaBar();
            UpdateChaseVignette();
        }

        public void ShowToast(string message)
        {
            if (string.IsNullOrEmpty(message) || toastGroup == null || toastText == null)
            {
                return;
            }

            toastText.text = message;
            toastGroup.gameObject.SetActive(true);
            toastGroup.alpha = 0.01f;
            _toastTimer = 2.1f;
        }

        public void ShowSubtitle(string message, float duration)
        {
            if (string.IsNullOrEmpty(message) || subtitleGroup == null || subtitleText == null)
            {
                return;
            }
            if (PlayerPrefs.GetInt("DS_Subtitles", 1) == 0)
            {
                return;
            }

            subtitleText.text = message;
            subtitleGroup.gameObject.SetActive(true);
            subtitleGroup.alpha = 0.01f;
            _subtitleTimer = Mathf.Max(1.8f, duration);
        }

        public void TriggerIntroFade()
        {
            if (introFadeGroup == null) return;
            introFadeGroup.gameObject.SetActive(true);
            introFadeGroup.alpha = 1f;
            _introFadeRemaining = Mathf.Max(0.1f, introFadeDuration);
        }

        public void CloseNote()
        {
            if (!_noteOpen)
            {
                return;
            }

            _noteOpen = false;
            DeadSignal.Audio.AudioManager.Instance?.StopVoiceLog();
            if (notePanel != null)
            {
                notePanel.SetActive(false);
            }
            GameStateManager.Instance?.SetReadingNote(false);
        }

        private void HandleNoteOpened(string title, string body)
        {
            _noteOpen = true;
            if (noteTitleText != null)
            {
                noteTitleText.text = title;
            }
            if (noteBodyText != null)
            {
                noteBodyText.text = body;
            }
            if (notePanel != null)
            {
                if (noteCanvasGroup != null) noteCanvasGroup.alpha = 0f;
                notePanel.SetActive(true);
            }
        }

        private void HandleGameStateChanged(GameState state)
        {
            if (state == GameState.Playing && _prevGameState == GameState.MainMenu)
            {
                TriggerIntroFade();
            }
            _prevGameState = state;
            if (hudRoot != null)
            {
                hudRoot.SetActive(state == GameState.Playing);
            }
            if (state != GameState.ReadingNote && _noteOpen)
            {
                _noteOpen = false;
                if (notePanel != null) notePanel.SetActive(false);
            }
            if ((state == GameState.Won || state == GameState.Caught || state == GameState.MainMenu) && subtitleGroup != null)
            {
                _subtitleTimer = 0f;
                subtitleGroup.alpha = 0f;
                subtitleGroup.gameObject.SetActive(false);
            }
        }

        private void HandlePromptChanged(string prompt)
        {
            _activePrompt = prompt ?? string.Empty;
            bool hasTarget = !string.IsNullOrEmpty(_activePrompt);

            if (promptText != null)
            {
                promptText.text = _activePrompt;
                promptText.enabled = hasTarget;
            }
            if (promptBacking != null)
            {
                promptBacking.SetActive(hasTarget);
            }

            if (crosshairDot != null)
            {
                crosshairDot.color = hasTarget ? crosshairActiveColor : crosshairIdleColor;
                crosshairDot.rectTransform.localScale = hasTarget ? Vector3.one * 1.55f : Vector3.one;
            }
        }

        private void RefreshInventory()
        {
            if (playerInventory == null)
            {
                return;
            }

            if (cellsText != null)
            {
                cellsText.text = $"CELLS: {playerInventory.PowerCellsInstalled}/3  (HELD: {playerInventory.PowerCellsHeld})";
                _cellsPunchScale = 1.24f;
                _hasHeldCell = playerInventory.PowerCellsHeld > 0;
                if (!_hasHeldCell)
                {
                    cellsText.color = new Color(0.86f, 0.90f, 0.92f, 0.88f);
                }
            }
            if (keycardBadge != null)
            {
                keycardBadge.SetActive(playerInventory.HasKeycard);
            }
            if (crowbarBadge != null)
            {
                crowbarBadge.SetActive(playerInventory.HasCrowbar);
            }
        }

        private void UpdateStaminaBar()
        {
            if (playerController == null || staminaFill == null || staminaGroup == null)
            {
                return;
            }

            float norm = playerController.NormalizedStamina;
            staminaFill.fillAmount = norm;
            staminaFill.color = playerController.IsExhausted ? staminaExhaustColor : staminaNormalColor;

            if (norm >= 0.995f && !playerController.IsExhausted)
            {
                _fullStaminaTimer += Time.deltaTime;
                float targetAlpha = _fullStaminaTimer >= 1.2f ? 0f : 1f;
                staminaGroup.alpha = Mathf.MoveTowards(staminaGroup.alpha, targetAlpha, Time.deltaTime * 2.5f);
            }
            else
            {
                _fullStaminaTimer = 0f;
                staminaGroup.alpha = Mathf.MoveTowards(staminaGroup.alpha, 1f, Time.deltaTime * 6f);
            }
        }

        private void UpdateChaseVignette()
        {
            if (chaseVignette == null)
            {
                return;
            }

            float targetAlpha = _isChasing ? (0.14f + 0.10f * (0.5f + 0.5f * Mathf.Sin(Time.time * 5.2f))) : 0f;
            float next = Mathf.MoveTowards(chaseVignette.color.a, targetAlpha, Time.deltaTime * 1.8f);
            SetImageAlpha(chaseVignette, next);
        }

        private void HandleStalkerStateChanged(StalkerState state)
        {
            _isChasing = state == StalkerState.Chase;
        }

        private void ResolveReferences()
        {
            if (playerController == null) playerController = FindFirstObjectByType<FirstPersonController>();
            if (playerInteractor == null) playerInteractor = FindFirstObjectByType<PlayerInteractor>();
            if (playerInventory == null) playerInventory = FindFirstObjectByType<PlayerInventory>();
        }

        private static bool IsNoteDismissPressed()
        {
#if ENABLE_INPUT_SYSTEM
            Keyboard kb = Keyboard.current;
            if (kb != null)
            {
                return kb.eKey.wasPressedThisFrame || kb.escapeKey.wasPressedThisFrame;
            }
#endif
#if ENABLE_LEGACY_INPUT_MANAGER
            return Input.GetKeyDown(KeyCode.E) || Input.GetKeyDown(KeyCode.Escape);
#else
            return false;
#endif
        }

        private static void SetImageAlpha(Image img, float a)
        {
            Color c = img.color;
            c.a = a;
            img.color = c;
        }
    }
}
