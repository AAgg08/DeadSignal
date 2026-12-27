using UnityEngine;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

namespace DeadSignal.Core
{
    /// <summary>
    /// Thin input abstraction wrapper that works with both the new Input System
    /// and the Legacy Input Manager depending on project player settings.
    /// </summary>
    public class GameInput : MonoBehaviour
    {
        public static GameInput Instance { get; private set; }

        [Header("Mouse Look Tuning")]
        [SerializeField, Tooltip("Mouse look sensitivity multiplier.")]
        private float mouseSensitivity = 0.14f;

        [SerializeField, Tooltip("Invert vertical mouse look axis.")]
        private bool invertY = false;

#if !ENABLE_INPUT_SYSTEM && ENABLE_LEGACY_INPUT_MANAGER
        [Header("Legacy Input Look Scaling")]
        [SerializeField, Tooltip("Sensitivity multiplier applied when using Legacy Input Manager mouse axes.")]
        private float legacyAxisMultiplier = 18f;
#endif

        public Vector2 Move { get; private set; }
        public Vector2 Look { get; private set; }
        public bool SprintHeld { get; private set; }
        public bool CrouchHeld { get; private set; }
        public bool CrouchPressed { get; private set; }
        public bool InteractPressed { get; private set; }
        public bool FlashlightPressed { get; private set; }
        public bool PausePressed { get; private set; }
        public bool DebugTogglePressed { get; private set; }

        public float MouseSensitivity
        {
            get => mouseSensitivity;
            set => mouseSensitivity = Mathf.Max(0.01f, value);
        }

        public bool InvertY
        {
            get => invertY;
            set => invertY = value;
        }

        private bool _inputLocked;

        public bool InputLocked
        {
            get => _inputLocked;
            set
            {
                _inputLocked = value;
                if (_inputLocked)
                {
                    ClearFrameInputs();
                }
            }
        }

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }

            Instance = this;
        }

        private void OnDestroy()
        {
            if (Instance == this)
            {
                Instance = null;
            }
        }

        private void Update()
        {
            ReadPauseAndDebug();

            if (_inputLocked)
            {
                ClearGameplayInputs();
                return;
            }

            ReadGameplayInputs();
        }

        private void ReadPauseAndDebug()
        {
#if ENABLE_INPUT_SYSTEM
            Keyboard kb = Keyboard.current;
            if (kb != null)
            {
                PausePressed = kb.escapeKey.wasPressedThisFrame;
                DebugTogglePressed = kb.f3Key.wasPressedThisFrame;
                return;
            }
#endif
#if ENABLE_LEGACY_INPUT_MANAGER
            PausePressed = Input.GetKeyDown(KeyCode.Escape);
            DebugTogglePressed = Input.GetKeyDown(KeyCode.F3);
#else
            PausePressed = false;
            DebugTogglePressed = false;
#endif
        }

        private void ReadGameplayInputs()
        {
#if ENABLE_INPUT_SYSTEM
            Keyboard kb = Keyboard.current;
            Mouse mouse = Mouse.current;

            if (kb != null)
            {
                float x = 0f;
                float y = 0f;
                if (kb.dKey.isPressed || kb.rightArrowKey.isPressed) x += 1f;
                if (kb.aKey.isPressed || kb.leftArrowKey.isPressed) x -= 1f;
                if (kb.wKey.isPressed || kb.upArrowKey.isPressed) y += 1f;
                if (kb.sKey.isPressed || kb.downArrowKey.isPressed) y -= 1f;

                Vector2 move = new Vector2(x, y);
                Move = move.sqrMagnitude > 1f ? move.normalized : move;

                SprintHeld = kb.leftShiftKey.isPressed || kb.rightShiftKey.isPressed;
                CrouchHeld = kb.leftCtrlKey.isPressed || kb.cKey.isPressed;
                CrouchPressed = kb.leftCtrlKey.wasPressedThisFrame || kb.cKey.wasPressedThisFrame;
                InteractPressed = kb.eKey.wasPressedThisFrame;
                FlashlightPressed = kb.fKey.wasPressedThisFrame;
            }
            else
            {
                Move = Vector2.zero;
                SprintHeld = false;
                CrouchHeld = false;
                CrouchPressed = false;
                InteractPressed = false;
                FlashlightPressed = false;
            }

            if (mouse != null)
            {
                Vector2 rawDelta = mouse.delta.ReadValue();
                float ySign = invertY ? -1f : 1f;
                Look = new Vector2(rawDelta.x * mouseSensitivity, rawDelta.y * mouseSensitivity * ySign);
            }
            else
            {
                Look = Vector2.zero;
            }
#elif ENABLE_LEGACY_INPUT_MANAGER
            float x = Input.GetAxisRaw("Horizontal");
            float y = Input.GetAxisRaw("Vertical");
            Vector2 move = new Vector2(x, y);
            Move = move.sqrMagnitude > 1f ? move.normalized : move;

            float mouseX = Input.GetAxisRaw("Mouse X");
            float mouseY = Input.GetAxisRaw("Mouse Y");
            float ySign = invertY ? -1f : 1f;
            float scale = mouseSensitivity * legacyAxisMultiplier;
            Look = new Vector2(mouseX * scale, mouseY * scale * ySign);

            SprintHeld = Input.GetKey(KeyCode.LeftShift) || Input.GetKey(KeyCode.RightShift);
            CrouchHeld = Input.GetKey(KeyCode.LeftControl) || Input.GetKey(KeyCode.C);
            CrouchPressed = Input.GetKeyDown(KeyCode.LeftControl) || Input.GetKeyDown(KeyCode.C);
            InteractPressed = Input.GetKeyDown(KeyCode.E);
            FlashlightPressed = Input.GetKeyDown(KeyCode.F);
#else
            ClearGameplayInputs();
#endif
        }

        private void ClearGameplayInputs()
        {
            Move = Vector2.zero;
            Look = Vector2.zero;
            SprintHeld = false;
            CrouchHeld = false;
            CrouchPressed = false;
            InteractPressed = false;
            FlashlightPressed = false;
        }

        private void ClearFrameInputs()
        {
            ClearGameplayInputs();
            PausePressed = false;
            DebugTogglePressed = false;
        }
    }
}
