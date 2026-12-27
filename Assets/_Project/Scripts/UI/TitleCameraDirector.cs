using UnityEngine;
using DeadSignal.Core;
using DeadSignal.Player;

namespace DeadSignal.UI
{
    /// <summary>
    /// Subtle Resident Evil-style live drifting camera inside Main Hub during MainMenu.
    /// Reuses PlayerCamera directly (zero duplicate Cameras or AudioListeners) and restores
    /// exact player spawn transform the moment gameplay begins.
    /// </summary>
    public class TitleCameraDirector : MonoBehaviour
    {
        [SerializeField, Tooltip("Player FirstPersonController whose camera is framed on MainMenu.")]
        private FirstPersonController playerController;

        [SerializeField, Tooltip("Cinematic hub anchor position on MainMenu.")]
        private Vector3 titlePosition = new Vector3(-1.35f, 1.38f, -4.45f);

        [SerializeField, Tooltip("Look-at target framing wet puddles, Power Panel, and North Corridor.")]
        private Vector3 titleLookTarget = new Vector3(0.45f, 1.28f, 6.20f);

        [SerializeField, Tooltip("Gentle horizontal drift amplitude (meters).")]
        private float driftX = 0.28f;

        [SerializeField, Tooltip("Gentle vertical breathing amplitude (meters).")]
        private float driftY = 0.04f;

        [SerializeField, Tooltip("Drift cycle speed (rad/sec).")]
        private float driftSpeed = 0.22f;

        private bool _activeOnMenu;
        private Vector3 _savedPlayerPos;
        private Quaternion _savedPlayerRot;
        private Transform _camTransform;
        private Vector3 _savedCamLocalPos;
        private Quaternion _savedCamLocalRot;

        private void Start()
        {
            if (playerController == null)
            {
                playerController = FindFirstObjectByType<FirstPersonController>();
            }
            if (GameStateManager.Instance != null)
            {
                GameStateManager.Instance.OnStateChanged += HandleStateChanged;
                HandleStateChanged(GameStateManager.Instance.CurrentState);
            }
        }

        private void OnDestroy()
        {
            if (GameStateManager.Instance != null)
            {
                GameStateManager.Instance.OnStateChanged -= HandleStateChanged;
            }
        }

        private void LateUpdate()
        {
            if (!_activeOnMenu || _camTransform == null)
            {
                return;
            }
            if (IntroCutsceneDirector.Instance != null && IntroCutsceneDirector.Instance.IsPlaying)
            {
                return;
            }

            float t = Time.unscaledTime * driftSpeed;
            Vector3 pos = titlePosition + new Vector3(Mathf.Sin(t) * driftX, Mathf.Sin(t * 1.9f) * driftY, Mathf.Cos(t * 0.7f) * 0.08f);
            Vector3 look = titleLookTarget + new Vector3(Mathf.Sin(t * 0.6f) * 0.16f, Mathf.Cos(t * 1.1f) * 0.05f, 0f);
            _camTransform.position = pos;
            _camTransform.rotation = Quaternion.LookRotation((look - pos).normalized, Vector3.up);
        }

        private void HandleStateChanged(GameState state)
        {
            if (playerController == null)
            {
                playerController = FindFirstObjectByType<FirstPersonController>();
                if (playerController == null) return;
            }

            if (state == GameState.MainMenu)
            {
                if (!_activeOnMenu)
                {
                    _camTransform = playerController.PlayerCameraTransform;
                    _savedPlayerPos = playerController.transform.position;
                    _savedPlayerRot = playerController.transform.rotation;
                    if (_camTransform != null)
                    {
                        _savedCamLocalPos = _camTransform.localPosition;
                        _savedCamLocalRot = _camTransform.localRotation;
                    }
                    playerController.SuppressCameraRotation = true;
                    _activeOnMenu = true;
                }
            }
            else if (_activeOnMenu)
            {
                _activeOnMenu = false;
                if (_camTransform != null)
                {
                    _camTransform.localPosition = _savedCamLocalPos;
                    _camTransform.localRotation = _savedCamLocalRot;
                }
                playerController.transform.SetPositionAndRotation(_savedPlayerPos, _savedPlayerRot);
                playerController.SuppressCameraRotation = false;
                Physics.SyncTransforms();
            }
        }
    }
}
