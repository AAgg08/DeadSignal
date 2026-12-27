using UnityEngine;
using DeadSignal.Core;
using DeadSignal.Gameplay;

namespace DeadSignal.Player
{
    /// <summary>
    /// Procedural first-person tactical flashlight + gloved forearm viewmodel controller.
    /// Drives breathing bob, walk/sprint figure-8 sway, mouse inertia lag, thumb-click dip on F,
    /// interact/pry impulse on E or OnCameraImpulse, crouch tuck, and clean visibility hiding.
    /// </summary>
    public class ViewmodelController : MonoBehaviour
    {
        [Header("References")]
        [SerializeField] private FirstPersonController playerController;
        [SerializeField] private FlashlightController flashlight;
        [SerializeField] private PlayerStealthState stealthState;
        [SerializeField] private Renderer lensRenderer;

        [Header("Pose Offsets (Camera Local Space)")]
        [SerializeField] private Vector3 baseLocalPos = new Vector3(0.24f, -0.22f, 0.36f);
        [SerializeField] private Vector3 baseLocalEuler = new Vector3(2f, -6f, 0f);
        [SerializeField] private Vector3 crouchOffset = new Vector3(-0.04f, -0.05f, -0.03f);

        [Header("Sway & Inertia")]
        [SerializeField] private float swayAmount = 0.016f;
        [SerializeField] private float maxSway = 0.045f;
        [SerializeField] private float swaySmooth = 9.0f;

        private float _bobTime;
        private float _clickDipTimer;
        private float _interactDipTimer;
        private bool _lastFlashOn;
        private Vector3 _swayPos;
        private Quaternion _swayRot = Quaternion.identity;
        private MaterialPropertyBlock _lensMpb;
        private static readonly int EmissionProp = Shader.PropertyToID("_EmissionColor");
        private bool _externalHide;

        public void SetExternalHidden(bool hidden)
        {
            _externalHide = hidden;
        }

        private void Awake()
        {
            if (playerController == null) playerController = GetComponentInParent<FirstPersonController>();
            if (stealthState == null) stealthState = GetComponentInParent<PlayerStealthState>();
            if (flashlight == null && playerController != null) flashlight = playerController.GetComponentInChildren<FlashlightController>();
            if (flashlight != null) _lastFlashOn = flashlight.IsOn;
            transform.localPosition = baseLocalPos;
            transform.localRotation = Quaternion.Euler(baseLocalEuler);
        }

        private void OnEnable()
        {
            GameEvents.OnCameraImpulse += HandleImpulse;
        }

        private void OnDisable()
        {
            GameEvents.OnCameraImpulse -= HandleImpulse;
        }

        private void HandleImpulse(float amp, float dur)
        {
            _interactDipTimer = 0.28f;
        }

        private void Update()
        {
            bool playing = GameStateManager.Instance == null || GameStateManager.Instance.IsPlaying;
            bool hiddenInLocker = stealthState != null && stealthState.IsHidden;
            bool show = playing && !hiddenInLocker && !_externalHide;

            for (int i = 0; i < transform.childCount; i++)
            {
                var c = transform.GetChild(i).gameObject;
                if (c.activeSelf != show) c.SetActive(show);
            }
            if (!show) return;

            GameInput input = GameInput.Instance;
            float dt = Time.deltaTime;

            // Detect flashlight toggle dip
            if (flashlight != null)
            {
                if (flashlight.IsOn != _lastFlashOn)
                {
                    _lastFlashOn = flashlight.IsOn;
                    _clickDipTimer = 0.20f;
                }
                UpdateLensGlow(flashlight.IsOn);
            }

            if (input != null && input.InteractPressed)
            {
                _interactDipTimer = 0.22f;
            }

            // Mouse inertia lag
            Vector2 look = input != null ? input.Look : Vector2.zero;
            Vector3 targetSway = new Vector3(
                Mathf.Clamp(-look.x * swayAmount * 0.08f, -maxSway, maxSway),
                Mathf.Clamp(-look.y * swayAmount * 0.08f, -maxSway, maxSway),
                0f);
            _swayPos = Vector3.Lerp(_swayPos, targetSway, dt * swaySmooth);
            Quaternion targetRot = Quaternion.Euler(
                Mathf.Clamp(look.y * 0.22f, -6f, 6f),
                Mathf.Clamp(-look.x * 0.25f, -7f, 7f),
                Mathf.Clamp(-look.x * 0.14f, -4f, 4f));
            _swayRot = Quaternion.Slerp(_swayRot, targetRot, dt * swaySmooth);

            // Breathing & weighted figure-8 walk/sprint bob
            float speed = playerController != null && playerController.GetComponent<CharacterController>() != null
                ? playerController.GetComponent<CharacterController>().velocity.magnitude : 0f;
            bool crouch = playerController != null && playerController.IsCrouching;
            bool sprint = playerController != null && playerController.IsSprinting;

            if (speed > 0.2f)
                _bobTime += dt * (sprint ? 11.2f : (crouch ? 5.6f : 8.0f));
            else
                _bobTime += dt * 1.45f;

            float ampX = speed > 0.2f ? (sprint ? 0.022f : 0.011f) : 0.002f;
            float ampY = speed > 0.2f ? (sprint ? 0.018f : 0.009f) : 0.004f;
            Vector3 bob = new Vector3(Mathf.Sin(_bobTime * 0.5f) * ampX, Mathf.Sin(_bobTime) * ampY, 0f);

            // Click & interact dips
            float dipY = 0f; float dipPitch = 0f; float pushZ = 0f;
            if (_clickDipTimer > 0f)
            {
                _clickDipTimer = Mathf.Max(0f, _clickDipTimer - dt);
                float p = Mathf.Sin((_clickDipTimer / 0.20f) * Mathf.PI);
                dipY -= p * 0.032f;
                dipPitch += p * 12f;
            }
            if (_interactDipTimer > 0f)
            {
                _interactDipTimer = Mathf.Max(0f, _interactDipTimer - dt);
                float p = Mathf.Sin((_interactDipTimer / 0.28f) * Mathf.PI);
                pushZ += p * 0.055f;
                dipPitch -= p * 8f;
            }

            Vector3 targetPos = baseLocalPos + (crouch ? crouchOffset : Vector3.zero) + _swayPos + bob + new Vector3(0f, dipY, pushZ);
            transform.localPosition = Vector3.Lerp(transform.localPosition, targetPos, dt * 14f);
            Quaternion sprintAngle = sprint ? Quaternion.Euler(-10f, -14f, 8f) : Quaternion.identity;
            transform.localRotation = Quaternion.Slerp(
                transform.localRotation,
                Quaternion.Euler(baseLocalEuler) * _swayRot * sprintAngle * Quaternion.Euler(dipPitch, 0f, 0f),
                dt * 12f);
        }

        private void UpdateLensGlow(bool isOn)
        {
            if (lensRenderer == null) return;
            if (_lensMpb == null) _lensMpb = new MaterialPropertyBlock();
            Color col = isOn ? new Color(1.0f, 0.92f, 0.74f) * 3.8f : Color.black;
            lensRenderer.GetPropertyBlock(_lensMpb);
            _lensMpb.SetColor(EmissionProp, col);
            lensRenderer.SetPropertyBlock(_lensMpb);
        }
    }
}
