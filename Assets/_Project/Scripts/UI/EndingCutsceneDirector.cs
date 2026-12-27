using System;
using System.Collections;
using UnityEngine;
using UnityEngine.UI;
using DeadSignal.Audio;
using DeadSignal.Core;
using DeadSignal.Player;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

namespace DeadSignal.UI
{
    /// <summary>
    /// 8.5-second widescreen ending cutscene inside the Exit Airlock freight shaft:
    /// elevator ascent, epilogue PA twist line, sharp metallic roof bang, blackout -> Win/Rank screen.
    /// </summary>
    public class EndingCutsceneDirector : MonoBehaviour
    {
        public static EndingCutsceneDirector Instance { get; private set; }

        [SerializeField] private FirstPersonController playerController;
        [SerializeField] private GameObject letterboxRoot;
        [SerializeField] private Text captionText;
        [SerializeField] private CanvasGroup blackoutOverlay;
        [SerializeField] private float duration = 8.4f;

        private bool _playing;
        private Action _onComplete;
        private Coroutine _routine;
        private Transform _camT;
        private Vector3 _savedLocalPos;
        private Quaternion _savedLocalRot;

        public bool IsPlaying => _playing;

        private void Awake()
        {
            if (Instance != null && Instance != this) { Destroy(gameObject); return; }
            Instance = this;
        }

        private void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }

        private void Update()
        {
            if (!_playing) return;
#if ENABLE_INPUT_SYSTEM
            Keyboard kb = Keyboard.current;
            if (kb != null && (kb.spaceKey.wasPressedThisFrame || kb.escapeKey.wasPressedThisFrame))
            {
                SkipCutscene();
            }
#endif
        }

        public void PlayEnding(Action onComplete)
        {
            if (_playing) return;
            if (playerController == null) playerController = FindFirstObjectByType<FirstPersonController>();
            _onComplete = onComplete;
            if (playerController == null || playerController.PlayerCameraTransform == null)
            {
                onComplete?.Invoke();
                return;
            }
            _routine = StartCoroutine(EndingRoutine());
        }

        public void SkipCutscene()
        {
            if (!_playing) return;
            if (_routine != null) StopCoroutine(_routine);
            FinishEnding();
        }

        private GameObject _viewmodelRoot;
        private DeadSignal.Player.FlashlightController _flashCtrl;

        private IEnumerator EndingRoutine()
        {
            _playing = true;
            _camT = playerController.PlayerCameraTransform;
            _savedLocalPos = _camT.localPosition;
            _savedLocalRot = _camT.localRotation;
            playerController.SuppressCameraRotation = true;
            playerController.MovementLocked = true;
            if (_camT != null)
            {
                Transform vm = _camT.Find("FP_FlashlightViewmodel");
                if (vm != null) { _viewmodelRoot = vm.gameObject; _viewmodelRoot.SetActive(false); }
                _flashCtrl = playerController.GetComponentInChildren<DeadSignal.Player.FlashlightController>(true);
                if (_flashCtrl != null) _flashCtrl.SetFlashlightOn(false, false);
            }

            if (letterboxRoot != null) letterboxRoot.SetActive(true);
            if (captionText != null) captionText.text = "FREIGHT ELEVATOR ENGAGED  —  ASCENDING";
            if (blackoutOverlay != null) { blackoutOverlay.gameObject.SetActive(true); blackoutOverlay.alpha = 0f; }

            bool epiloguePlayed = false;
            bool bangPlayed = false;
            Vector3 startPos = new Vector3(0f, 1.55f, -9.8f);
            Vector3 lookTarget = new Vector3(0f, 1.35f, -2.0f);

            float elapsed = 0f;
            while (elapsed < duration)
            {
                elapsed += Time.unscaledDeltaTime;
                float u = Mathf.Clamp01(elapsed / duration);
                float riseY = u * 1.45f;
                float rumble = Mathf.Sin(elapsed * 26f) * 0.012f;
                float bangShake = bangPlayed ? Mathf.Exp(-(elapsed - 6.6f) * 6f) * Mathf.Sin(elapsed * 65f) * 0.11f : 0f;

                _camT.position = startPos + new Vector3(bangShake * 0.45f, riseY + rumble + bangShake, 0f);
                _camT.rotation = Quaternion.LookRotation((lookTarget - _camT.position).normalized, Vector3.up);

                if (!epiloguePlayed && elapsed >= 1.0f)
                {
                    epiloguePlayed = true;
                    AdaptiveAudioMixer.Instance?.PlayEpiloguePA();
                    if (captionText != null) captionText.text = "[SPACE] SKIP";
                }
                if (!bangPlayed && elapsed >= 6.6f)
                {
                    bangPlayed = true;
                    AudioManager.Instance?.PlayMetalBangAtPoint(_camT.position + Vector3.up * 2.2f, 1.0f, 20f);
                    AudioManager.Instance?.PlayJumpscareSting(0.85f);
                }
                if (blackoutOverlay != null && elapsed >= 7.1f)
                {
                    blackoutOverlay.alpha = Mathf.Clamp01((elapsed - 7.1f) / 0.35f);
                }
                yield return null;
            }

            FinishEnding();
        }

        private void FinishEnding()
        {
            _playing = false;
            _routine = null;
            if (_viewmodelRoot != null) _viewmodelRoot.SetActive(true);
            if (letterboxRoot != null) letterboxRoot.SetActive(false);
            if (blackoutOverlay != null) { blackoutOverlay.alpha = 0f; blackoutOverlay.gameObject.SetActive(false); }
            if (_camT != null)
            {
                _camT.localPosition = _savedLocalPos;
                _camT.localRotation = _savedLocalRot;
            }
            if (playerController != null)
            {
                playerController.SuppressCameraRotation = false;
                playerController.MovementLocked = false;
            }
            Action cb = _onComplete;
            _onComplete = null;
            cb?.Invoke();
        }
    }
}
