using System;
using UnityEngine;
using DeadSignal.Core;
using DeadSignal.Gameplay;

namespace DeadSignal.Player
{
    /// <summary>
    /// Casts a center-screen interaction ray onto the Interactable layer,
    /// publishes prompt text updates, and invokes IInteractable.Interact on E pressed.
    /// </summary>
    public class PlayerInteractor : MonoBehaviour
    {
        [Header("Raycast Settings")]
        [SerializeField, Tooltip("Camera used as ray origin and direction.")]
        private Camera playerCamera;

        [SerializeField, Tooltip("Maximum interaction reach in meters.")]
        private float reachDistance = 2.6f;

        [SerializeField, Tooltip("LayerMask for interactable objects (defaults to Interactable layer).")]
        private LayerMask interactableMask;

        [SerializeField, Tooltip("LayerMask for solid walls that block interaction through surfaces (defaults to Environment).")]
        private LayerMask occlusionMask;

        [SerializeField, Tooltip("Optional GameInput reference. Falls back to GameInput.Instance.")]
        private GameInput gameInput;

        private IInteractable _currentTarget;
        private string _currentPrompt = string.Empty;

        public bool HasTarget => _currentTarget != null;
        public string CurrentPrompt => _currentPrompt;
        public IInteractable CurrentTarget => _currentTarget;

        public event Action<string> OnPromptChanged;

        private void Awake()
        {
            if (playerCamera == null)
            {
                playerCamera = GetComponentInChildren<Camera>();
            }

            if (interactableMask.value == 0)
            {
                int layer = LayerMask.NameToLayer("Interactable");
                if (layer >= 0)
                {
                    interactableMask = 1 << layer;
                }
            }

            if (occlusionMask.value == 0)
            {
                int envLayer = LayerMask.NameToLayer("Environment");
                if (envLayer >= 0)
                {
                    occlusionMask = 1 << envLayer;
                }
            }
        }

        private void Start()
        {
            if (gameInput == null)
            {
                gameInput = GameInput.Instance;
            }
        }

        private void Update()
        {
            bool playing = GameStateManager.Instance == null || GameStateManager.Instance.IsPlaying;
            if (!playing || playerCamera == null)
            {
                SetTarget(null, string.Empty);
                return;
            }

            Ray ray = playerCamera.ViewportPointToRay(new Vector3(0.5f, 0.5f, 0f));
            int queryMask = interactableMask | occlusionMask;
            if (Physics.Raycast(ray, out RaycastHit hit, reachDistance, queryMask, QueryTriggerInteraction.Collide))
            {
                if (((1 << hit.collider.gameObject.layer) & interactableMask.value) != 0)
                {
                    IInteractable interactable = hit.collider.GetComponentInParent<IInteractable>();
                    if (interactable != null)
                    {
                        string prompt = interactable.GetPrompt() ?? string.Empty;
                        SetTarget(interactable, prompt);

                        GameInput input = gameInput != null ? gameInput : GameInput.Instance;
                        if (input != null && input.InteractPressed)
                        {
                            interactable.Interact(gameObject);
                        }
                        return;
                    }
                }
            }

            SetTarget(null, string.Empty);
        }

        private void SetTarget(IInteractable target, string prompt)
        {
            if (ReferenceEquals(_currentTarget, target) && _currentPrompt == prompt)
            {
                return;
            }

            _currentTarget = target;
            _currentPrompt = prompt;
            OnPromptChanged?.Invoke(_currentPrompt);
        }
    }
}
