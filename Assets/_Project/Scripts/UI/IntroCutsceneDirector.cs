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
    /// 6.8-second widescreen 2.39:1 letterbox intro cutscene on clicking PLAY.
    /// Glides PlayerCamera through Main Hub into spawn eyes, plays radio & groan, skippable via Space/Esc.
    /// </summary>
    public class IntroCutsceneDirector : MonoBehaviour
    {
        public static IntroCutsceneDirector Instance { get; private set; }

        [SerializeField] private FirstPersonController playerController;
        [SerializeField] private GameObject letterboxRoot;
        [SerializeField] private Text captionText;
        [SerializeField] private float duration = 6.6f;

        private bool _playing;
        private Action _onComplete;
        private Coroutine _routine;
        private Vector3 _savedCamLocalPos;
        private Quaternion _savedCamLocalRot;
        private float _savedFov = 60f;
        private Transform _camT;
        private Camera _cam;

        public bool IsPlaying => _playing;

        private void Awake()
        {
            if (Instance != null && Instance != this) { Destroy(gameObject); return; }
            Instance = this;
            if (letterboxRoot != null) letterboxRoot.SetActive(false);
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

        public void PlayIntro(Action onComplete)
        {
            if (_playing) return;
            if (playerController == null) playerController = FindFirstObjectByType<FirstPersonController>();
            _onComplete = onComplete;
            if (playerController == null || playerController.PlayerCameraTransform == null)
            {
                onComplete?.Invoke();
                return;
            }
            _routine = StartCoroutine(IntroRoutine());
        }

        public void SkipCutscene()
        {
            if (!_playing) return;
            if (_routine != null) StopCoroutine(_routine);
            FinishIntro();
        }

        private GameObject _viewmodelRoot;
        private DeadSignal.Player.FlashlightController _flashCtrl;
        private bool _savedFlashOn;

        private IEnumerator IntroRoutine()
        {
            _playing = true;
            _camT = playerController.PlayerCameraTransform;
            _cam = playerController.PlayerCamera;
            _savedCamLocalPos = _camT.localPosition;
            _savedCamLocalRot = _camT.localRotation;
            if (_cam != null) _savedFov = _cam.fieldOfView;
            playerController.SuppressCameraRotation = true;
            playerController.MovementLocked = true;
            HideViewmodel(true);

            if (letterboxRoot != null) letterboxRoot.SetActive(true);
            if (captionText != null) captionText.text = "STATION KESTREL  //  SUB-LEVEL 04  //  03:17 AM";

            AudioManager.Instance?.PlayBunkerMetalGroanAtPoint(new Vector3(0f, 2.8f, 11.5f), 0.72f, 28f);
            bool radioPlayed = false;

            // Clear sightline across central Hub (avoids NW pillar at x~-4, z~3)
            Vector3 p0 = new Vector3(-1.8f, 2.45f, 4.4f);
            Vector3 p1 = new Vector3(0.45f, 1.95f, 0.2f);
            Vector3 p2 = playerController.transform.position + Vector3.up * 1.6f;

            Vector3 l0 = new Vector3(0.8f, 1.15f, -3.6f);
            Vector3 l1 = new Vector3(2.4f, 1.35f, -5.85f);
            Vector3 l2 = p2 + Vector3.forward * 8.0f;

            float elapsed = 0f;
            while (elapsed < duration)
            {
                elapsed += Time.unscaledDeltaTime;
                float u = Mathf.Clamp01(elapsed / duration);
                float e = u * u * (3f - 2f * u);
                float omt = 1f - e;
                Vector3 pos = omt * omt * p0 + 2f * omt * e * p1 + e * e * p2;
                Vector3 look = omt * omt * l0 + 2f * omt * e * l1 + e * e * l2;
                _camT.position = pos;
                _camT.rotation = Quaternion.LookRotation((look - pos).normalized, Vector3.up);
                if (_cam != null) _cam.fieldOfView = Mathf.Lerp(54f, _savedFov, e);

                if (!radioPlayed && elapsed >= 1.25f)
                {
                    radioPlayed = true;
                    AudioManager.Instance?.PlayIntroRadio(0.80f);
                }
                if (captionText != null && elapsed > 3.6f)
                {
                    captionText.text = "RESTORE 3 POWER CELLS  —  EVACUATE AIRLOCK   [SPACE] SKIP";
                }
                yield return null;
            }

            FinishIntro();
        }

        private void FinishIntro()
        {
            _playing = false;
            _routine = null;
            HideViewmodel(false);
            if (letterboxRoot != null) letterboxRoot.SetActive(false);
            if (_camT != null)
            {
                _camT.localPosition = _savedCamLocalPos;
                _camT.localRotation = _savedCamLocalRot;
            }
            if (_cam != null) _cam.fieldOfView = _savedFov;
            if (playerController != null)
            {
                playerController.SuppressCameraRotation = false;
                playerController.MovementLocked = false;
            }
            Action cb = _onComplete;
            _onComplete = null;
            cb?.Invoke();
        }

        private void HideViewmodel(bool hide)
        {
            if (_viewmodelRoot == null && playerController != null && playerController.PlayerCameraTransform != null)
            {
                Transform vm = playerController.PlayerCameraTransform.Find("FP_FlashlightViewmodel");
                if (vm != null) _viewmodelRoot = vm.gameObject;
                _flashCtrl = playerController.GetComponentInChildren<DeadSignal.Player.FlashlightController>(true);
            }
            if (_viewmodelRoot != null) _viewmodelRoot.SetActive(!hide);
            if (_flashCtrl != null)
            {
                if (hide) { _savedFlashOn = _flashCtrl.IsOn; _flashCtrl.SetFlashlightOn(false, false); }
                else if (_savedFlashOn) { _flashCtrl.SetFlashlightOn(true, false); }
            }
        }
    }
}
