using UnityEngine;
using DeadSignal.AI;
using DeadSignal.Gameplay;
using DeadSignal.Horror;
using DeadSignal.Player;
using DeadSignal.UI;

namespace DeadSignal.Core
{
    /// <summary>
    /// Lightweight F3-toggled developer telemetry overlay and fading Scene View noise ring gizmo.
    /// Hidden by default with zero rendering cost when off.
    /// </summary>
    public class DebugOverlay : MonoBehaviour
    {
        [Header("Toggle")]
        [SerializeField, Tooltip("Whether the overlay starts visible (keep false for player builds).")]
        private bool isVisible = false;

        [SerializeField, Tooltip("Draw fading noise radius ring around Player_Rig in Scene View.")]
        private bool drawGizmos = true;

        [SerializeField, Tooltip("Duration (seconds) the last noise ring stays visible in Scene View.")]
        private float noiseRingDuration = 1.5f;

        [Header("Optional References (Auto-resolved if unassigned)")]
        [SerializeField] private GameInput gameInput;
        [SerializeField] private GameStateManager stateManager;
        [SerializeField] private MenuController menuController;
        [SerializeField] private ScareDirector scareDirector;
        [SerializeField] private StalkerAI stalkerAI;
        [SerializeField] private FirstPersonController playerController;
        [SerializeField] private PlayerStealthState playerStealth;
        [SerializeField] private PlayerInventory playerInventory;
        [SerializeField] private NoiseEmitter noiseEmitter;

        private GUIStyle _boxStyle;
        private GUIStyle _textStyle;
        private Texture2D _bgTex;
        private float _fpsSmoothed = 60f;
        private Vector3 _lastNoisePos;
        private float _lastNoiseRadius;
        private float _lastNoiseTime = -10f;

        public bool IsVisible => isVisible;

        private void Awake()
        {
            ResolveReferences();
        }

        private void OnEnable()
        {
            GameEvents.OnNoiseEmitted += HandleNoiseEmitted;
        }

        private void OnDisable()
        {
            GameEvents.OnNoiseEmitted -= HandleNoiseEmitted;
        }

        private void OnDestroy()
        {
            if (_bgTex != null)
            {
                Destroy(_bgTex);
                _bgTex = null;
            }
        }

        private void Start()
        {
            ResolveReferences();
        }

        private void Update()
        {
            float dt = Time.unscaledDeltaTime;
            if (dt > 0.0001f)
            {
                float instantFps = 1f / dt;
                _fpsSmoothed = Mathf.Lerp(_fpsSmoothed, instantFps, 0.08f);
            }

            GameInput input = gameInput != null ? gameInput : GameInput.Instance;
            if (input != null && input.DebugTogglePressed)
            {
                ToggleVisible();
            }
        }

        public void ToggleVisible()
        {
            isVisible = !isVisible;
        }

        public void SetVisible(bool visible)
        {
            isVisible = visible;
        }

        private void HandleNoiseEmitted(NoiseEvent noise)
        {
            _lastNoisePos = noise.Position;
            _lastNoiseRadius = noise.Radius;
            _lastNoiseTime = Time.time;
        }

        private void ResolveReferences()
        {
            if (gameInput == null) gameInput = GameInput.Instance != null ? GameInput.Instance : FindFirstObjectByType<GameInput>();
            if (stateManager == null) stateManager = GameStateManager.Instance != null ? GameStateManager.Instance : FindFirstObjectByType<GameStateManager>();
            if (menuController == null) menuController = FindFirstObjectByType<MenuController>();
            if (scareDirector == null) scareDirector = ScareDirector.Instance != null ? ScareDirector.Instance : FindFirstObjectByType<ScareDirector>();
            if (stalkerAI == null) stalkerAI = FindFirstObjectByType<StalkerAI>();
            if (playerController == null) playerController = FindFirstObjectByType<FirstPersonController>();
            if (playerStealth == null) playerStealth = FindFirstObjectByType<PlayerStealthState>();
            if (playerInventory == null) playerInventory = FindFirstObjectByType<PlayerInventory>();
            if (noiseEmitter == null) noiseEmitter = FindFirstObjectByType<NoiseEmitter>();
        }

        private void EnsureStyles()
        {
            if (_boxStyle != null && _textStyle != null)
            {
                return;
            }

            _bgTex = new Texture2D(1, 1);
            _bgTex.SetPixel(0, 0, new Color(0.04f, 0.05f, 0.07f, 0.84f));
            _bgTex.Apply();

            _boxStyle = new GUIStyle(GUI.skin.box)
            {
                normal = { background = _bgTex },
                padding = new RectOffset(10, 10, 8, 8)
            };

            _textStyle = new GUIStyle(GUI.skin.label)
            {
                fontSize = 13,
                richText = true,
                normal = { textColor = new Color(0.88f, 0.93f, 0.94f, 1f) }
            };
        }

        private void OnGUI()
        {
            if (!isVisible)
            {
                return;
            }

            ResolveReferences();
            EnsureStyles();

            float runSec = menuController != null ? menuController.RunElapsedSeconds : 0f;
            int mins = Mathf.FloorToInt(runSec / 60f);
            int secs = Mathf.FloorToInt(runSec % 60f);

            string gState = stateManager != null ? stateManager.CurrentState.ToString() : "N/A";
            string sState = stalkerAI != null ? stalkerAI.CurrentState.ToString() : "N/A";
            float sSpeed = stalkerAI != null && stalkerAI.Agent != null ? stalkerAI.Agent.speed : 0f;
            float sDist = stalkerAI != null ? stalkerAI.DistanceToPlayer : 999f;
            int wps = stalkerAI != null ? stalkerAI.ActiveWaypointCount : 0;
            bool canSee = stalkerAI != null && stalkerAI.Vision != null && stalkerAI.Vision.CanSeePlayer;
            float lastSeen = stalkerAI != null && stalkerAI.Vision != null ? stalkerAI.Vision.TimeSinceLastSeen : 999f;

            float tension = scareDirector != null ? scareDirector.CurrentTension : 0f;
            float floor = scareDirector != null ? scareDirector.BaseTensionFloor : 0f;
            float cd = scareDirector != null ? scareDirector.CooldownRemaining : 0f;

            Vector3 pPos = playerController != null ? playerController.transform.position : Vector3.zero;
            float stam = playerController != null ? playerController.CurrentStamina : 0f;
            bool crouch = playerStealth != null && playerStealth.IsCrouching;
            bool hidden = playerStealth != null && playerStealth.IsHidden;
            bool watched = playerStealth != null && playerStealth.WatchedEnteringHiding;
            float noiseR = noiseEmitter != null ? noiseEmitter.LastEmittedRadius : 0f;

            int held = playerInventory != null ? playerInventory.PowerCellsHeld : 0;
            int inst = playerInventory != null ? playerInventory.PowerCellsInstalled : 0;
            bool key = playerInventory != null && playerInventory.HasKeycard;
            bool crow = playerInventory != null && playerInventory.HasCrowbar;

            string text =
                $"<b>DEAD SIGNAL DEBUG [F3]</b>\n" +
                $"State: {gState}  |  Time: {mins:00}:{secs:00}  |  FPS: {_fpsSmoothed:F0}\n" +
                $"Stalker: {sState}  |  Speed: {sSpeed:F2} m/s  |  Dist: {sDist:F1} m\n" +
                $"WPs: {wps}  |  CanSee: {canSee}  |  LastSeen: {(lastSeen > 99f ? "--" : lastSeen.ToString("F1") + "s")}\n" +
                $"Tension: {tension:F2}  |  Floor: {floor:F2}  |  ScareCD: {cd:F1}s\n" +
                $"Player: ({pPos.x:F1}, {pPos.y:F1}, {pPos.z:F1})  |  Stam: {stam:F0}\n" +
                $"Crouch: {crouch}  |  Hidden: {hidden}  |  Watched: {watched}  |  NoiseR: {noiseR:F1}m\n" +
                $"Cells: {inst}/3 (Held:{held})  |  Key: {key}  |  Crowbar: {crow}";

            const float width = 380f;
            const float height = 152f;
            Rect rect = new Rect(Screen.width - width - 16f, 16f, width, height);
            GUILayout.BeginArea(rect, _boxStyle);
            GUILayout.Label(text, _textStyle);
            GUILayout.EndArea();
        }

        private void OnDrawGizmos()
        {
            if (!drawGizmos || !Application.isPlaying)
            {
                return;
            }

            float age = Time.time - _lastNoiseTime;
            if (age < 0f || age > noiseRingDuration || _lastNoiseRadius <= 0.1f)
            {
                return;
            }

            float alpha = Mathf.Clamp01(1f - (age / noiseRingDuration));
            Gizmos.color = new Color(0.25f, 0.90f, 0.85f, alpha * 0.75f);

            const int segments = 32;
            Vector3 center = new Vector3(_lastNoisePos.x, 0.12f, _lastNoisePos.z);
            Vector3 prev = center + new Vector3(_lastNoiseRadius, 0f, 0f);
            for (int i = 1; i <= segments; i++)
            {
                float a = (i / (float)segments) * Mathf.PI * 2f;
                Vector3 next = center + new Vector3(Mathf.Cos(a) * _lastNoiseRadius, 0f, Mathf.Sin(a) * _lastNoiseRadius);
                Gizmos.DrawLine(prev, next);
                prev = next;
            }
        }
    }
}
