using System;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.Video;
using DeadSignal.Core;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

namespace DeadSignal.UI
{
    /// <summary>
    /// Full-screen VideoPlayer cutscene overlay hook for optional intro_cutscene.mp4
    /// and ending_cutscene.mp4 drops. Gracefully skips when clips are unassigned.
    /// </summary>
    public class CutscenePlayer : MonoBehaviour
    {
        [Header("Cutscene Clips (Optional)")]
        [SerializeField, Tooltip("Played before Title Menu if assigned.")]
        private VideoClip introCutscene;

        [SerializeField, Tooltip("Played when player wins before showing ESCAPED screen if assigned.")]
        private VideoClip endingCutscene;

        [Header("UI & Player References")]
        [SerializeField] private VideoPlayer videoPlayer;
        [SerializeField] private GameObject overlayRoot;
        [SerializeField] private RawImage targetImage;

        private bool _isPlayingCutscene;
        private Action _onComplete;
        private RenderTexture _renderTex;

        public bool IsPlayingCutscene => _isPlayingCutscene;
        public bool HasIntroClip => introCutscene != null;
        public bool HasEndingClip => endingCutscene != null;

        private void Awake()
        {
            if (overlayRoot != null)
            {
                overlayRoot.SetActive(false);
            }
            if (videoPlayer != null)
            {
                videoPlayer.playOnAwake = false;
                videoPlayer.loopPointReached += HandleVideoFinished;
            }
        }

        private void OnEnable()
        {
            GameEvents.OnPlayerWon += HandlePlayerWon;
        }

        private void OnDisable()
        {
            GameEvents.OnPlayerWon -= HandlePlayerWon;
        }

        private void OnDestroy()
        {
            if (videoPlayer != null)
            {
                videoPlayer.loopPointReached -= HandleVideoFinished;
            }
            if (_renderTex != null)
            {
                _renderTex.Release();
                Destroy(_renderTex);
                _renderTex = null;
            }
        }

        private void Start()
        {
            if (introCutscene != null)
            {
                PlayClip(introCutscene, null);
            }
        }

        private void Update()
        {
            if (!_isPlayingCutscene)
            {
                return;
            }

            if (IsSkipPressed())
            {
                FinishCutscene();
            }
        }

        public bool PlayClip(VideoClip clip, Action onComplete)
        {
            if (clip == null || videoPlayer == null)
            {
                onComplete?.Invoke();
                return false;
            }

            if (_renderTex == null)
            {
                _renderTex = new RenderTexture(1920, 1080, 0);
                _renderTex.Create();
            }

            videoPlayer.targetTexture = _renderTex;
            if (targetImage != null)
            {
                targetImage.texture = _renderTex;
            }

            _onComplete = onComplete;
            _isPlayingCutscene = true;

            if (overlayRoot != null)
            {
                overlayRoot.SetActive(true);
            }

            videoPlayer.clip = clip;
            videoPlayer.Play();
            return true;
        }

        public void SkipCutscene()
        {
            if (_isPlayingCutscene)
            {
                FinishCutscene();
            }
        }

        private void HandlePlayerWon()
        {
            if (endingCutscene != null)
            {
                PlayClip(endingCutscene, null);
            }
        }

        private void HandleVideoFinished(VideoPlayer vp)
        {
            FinishCutscene();
        }

        private void FinishCutscene()
        {
            if (!_isPlayingCutscene)
            {
                return;
            }

            _isPlayingCutscene = false;
            if (videoPlayer != null && videoPlayer.isPlaying)
            {
                videoPlayer.Stop();
            }
            if (overlayRoot != null)
            {
                overlayRoot.SetActive(false);
            }

            Action cb = _onComplete;
            _onComplete = null;
            cb?.Invoke();
        }

        private static bool IsSkipPressed()
        {
#if ENABLE_INPUT_SYSTEM
            Keyboard kb = Keyboard.current;
            if (kb != null)
            {
                return kb.spaceKey.wasPressedThisFrame || kb.escapeKey.wasPressedThisFrame;
            }
#endif
#if ENABLE_LEGACY_INPUT_MANAGER
            return Input.GetKeyDown(KeyCode.Space) || Input.GetKeyDown(KeyCode.Escape);
#else
            return false;
#endif
        }
    }
}
