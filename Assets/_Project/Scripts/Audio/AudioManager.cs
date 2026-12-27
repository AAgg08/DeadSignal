using System.Collections;
using UnityEngine;

namespace DeadSignal.Audio
{
    /// <summary>
    /// Centralized audio manager backed by runtime-synthesized procedural clips.
    /// Provides ambience ducking, tension drone, heartbeat, radio static, and randomized-pitch SFX.
    /// </summary>
    public class AudioManager : MonoBehaviour
    {
        public static AudioManager Instance { get; private set; }

        [Header("Pitch Randomization")]
        [SerializeField, Tooltip("Minimum random pitch multiplier for one-shot SFX.")]
        private float minPitch = 0.94f;

        [SerializeField, Tooltip("Maximum random pitch multiplier for one-shot SFX.")]
        private float maxPitch = 1.06f;

        [Header("Base Mix Levels")]
        [SerializeField, Range(0f, 1f), Tooltip("Baseline volume of the sub-bass tension drone.")]
        private float droneBaseVolume = 0.22f;

        [SerializeField, Range(0f, 1f), Tooltip("Maximum volume of the radio static proximity loop.")]
        private float staticMaxVolume = 0.35f;

        [SerializeField, Range(0f, 1f), Tooltip("Master multiplier for one-shot sound effects.")]
        private float sfxMasterVolume = 0.85f;

        [Header("Audio Sources (Auto-created if unassigned)")]
        [SerializeField, Tooltip("Looping source for the sub-bass tension drone.")]
        private AudioSource droneSource;

        [SerializeField, Tooltip("Looping source for proximity radio static crackle.")]
        private AudioSource staticSource;

        [SerializeField, Tooltip("One-shot source for player/UI/mechanical SFX.")]
        private AudioSource sfxSource;

        [SerializeField, Tooltip("Dedicated source for heartbeat pulses.")]
        private AudioSource heartbeatSource;

        [SerializeField, Tooltip("Dedicated source for jumpscare stings.")]
        private AudioSource stingSource;

        [SerializeField, Tooltip("Dedicated source for voiced audio logs.")]
        private AudioSource voiceLogSource;

        [Header("Phase 10 Mastered Horror Clips (Optional)")]
        [SerializeField, Tooltip("Layered bunker atmospheric wind/metallic loop.")]
        private AudioClip bunkerAmbienceLoop;

        [SerializeField, Tooltip("Distant metallic hull/pipe groan SFX.")]
        private AudioClip bunkerMetalGroanClip;

        [SerializeField, Tooltip("Subject-04 wet rasping breath SFX for locker check and close proximity.")]
        private AudioClip stalkerRaspBreathClip;

        [SerializeField, Tooltip("One-shot intro radio cue played when entering gameplay.")]
        private AudioClip introRadioClip;

        [SerializeField, Tooltip("Looping soft breath clip modulated by exertion/fear.")]
        private AudioClip playerBreathLoop;

        [SerializeField, Tooltip("Looping source for layered bunker ambience WAV.")]
        private AudioSource bunkerAmbienceSource;

        [SerializeField, Tooltip("Looping source for dynamic player breathing.")]
        private AudioSource playerBreathSource;

        private AudioClip _footstepClip;
        private AudioClip _droneClip;
        private AudioClip _heartbeatClip;
        private AudioClip _stingClip;
        private AudioClip _staticClip;
        private AudioClip _doorClankClip;
        private AudioClip _lockerLatchClip;
        private AudioClip _ventGratePopClip;
        private AudioClip _powerCellChimeClip;
        private AudioClip _flashlightClickClip;
        private AudioClip _stalkerFootstepClip;
        private AudioClip _stalkerAlertClip;
        private AudioClip _metalBangClip;
        private AudioClip _ventRattleClip;
        private AudioClip _lockerBangClip;
        private AudioClip _distantFootstepClip;

        public AudioClip StalkerFootstepClip => _stalkerFootstepClip;
        public AudioClip StalkerAlertClip => _stalkerAlertClip;
        public float CurrentDroneTargetVolume => _targetDroneVolume;
        public float CurrentStaticTargetVolume => _targetStaticVolume;
        public float CurrentDuckMultiplier => _duckMultiplier;
        public float LastHeartbeatVolume { get; private set; }
        public float LastHeartbeatPitch { get; private set; } = 1f;

        private AudioLowPassFilter _heartbeatLowPass;
        private AudioLowPassFilter _breathLowPass;
        private float _targetDroneVolume;
        private float _targetStaticVolume;
        private float _duckMultiplier = 1f;
        private float _deadAirMultiplier = 1f;
        private float _targetPlayerBreathIntensity;
        private float _footstepSuppressRemaining;
        private Coroutine _duckRoutine;
        private SurfaceFootstepSystem _surfaceSteps;
        private Transform _playerTransform;
        private AudioSource[] _spatialPool;
        private int _spatialPoolIndex;
        private const int SpatialPoolSize = 8;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }

            Instance = this;
            InitializeClips();
            EnsureSources();
            ConfigureLoops();
        }

        private void OnDestroy()
        {
            if (Instance == this)
            {
                Instance = null;
            }

            ReleaseClip(ref _footstepClip);
            ReleaseClip(ref _droneClip);
            ReleaseClip(ref _heartbeatClip);
            ReleaseClip(ref _stingClip);
            ReleaseClip(ref _staticClip);
            ReleaseClip(ref _doorClankClip);
            ReleaseClip(ref _lockerLatchClip);
            ReleaseClip(ref _ventGratePopClip);
            ReleaseClip(ref _powerCellChimeClip);
            ReleaseClip(ref _flashlightClickClip);
            ReleaseClip(ref _stalkerFootstepClip);
            ReleaseClip(ref _stalkerAlertClip);
            ReleaseClip(ref _metalBangClip);
            ReleaseClip(ref _ventRattleClip);
            ReleaseClip(ref _lockerBangClip);
            ReleaseClip(ref _distantFootstepClip);
        }

        private void Update()
        {
            float envMult = _duckMultiplier * _deadAirMultiplier;
            if (droneSource != null)
            {
                droneSource.volume = _targetDroneVolume * envMult;
            }

            if (staticSource != null)
            {
                staticSource.volume = _targetStaticVolume * _duckMultiplier;
            }

            if (bunkerAmbienceSource != null)
            {
                bunkerAmbienceSource.volume = 0.24f * envMult;
            }

            if (_footstepSuppressRemaining > 0f)
            {
                _footstepSuppressRemaining = Mathf.Max(0f, _footstepSuppressRemaining - Time.deltaTime);
            }

            if (playerBreathSource != null)
            {
                float wantVol = _targetPlayerBreathIntensity * 0.34f;
                playerBreathSource.volume = Mathf.MoveTowards(playerBreathSource.volume, wantVol, Time.deltaTime * 1.4f);
                playerBreathSource.pitch = Mathf.Lerp(0.84f, 1.38f, _targetPlayerBreathIntensity);
                if (_breathLowPass != null)
                {
                    _breathLowPass.cutoffFrequency = Mathf.Lerp(560f, 1850f, _targetPlayerBreathIntensity);
                }
            }
        }

        private void InitializeClips()
        {
            _footstepClip = ProceduralAudioGenerator.CreateFootstepClip();
            _droneClip = ProceduralAudioGenerator.CreateTensionDroneClip();
            _heartbeatClip = ProceduralAudioGenerator.CreateHeartbeatClip();
            _stingClip = ProceduralAudioGenerator.CreateJumpscareStingClip();
            _staticClip = ProceduralAudioGenerator.CreateRadioStaticClip();
            _doorClankClip = ProceduralAudioGenerator.CreateDoorClankClip();
            _lockerLatchClip = ProceduralAudioGenerator.CreateLockerLatchClip();
            _ventGratePopClip = ProceduralAudioGenerator.CreateVentGratePopClip();
            _powerCellChimeClip = ProceduralAudioGenerator.CreatePowerCellChimeClip();
            _flashlightClickClip = ProceduralAudioGenerator.CreateFlashlightClickClip();
            _stalkerFootstepClip = ProceduralAudioGenerator.CreateStalkerFootstepClip();
            _stalkerAlertClip = ProceduralAudioGenerator.CreateStalkerAlertClip();
            _metalBangClip = ProceduralAudioGenerator.CreateMetalBangClip();
            _ventRattleClip = ProceduralAudioGenerator.CreateVentRattleClip();
            _lockerBangClip = ProceduralAudioGenerator.CreateLockerBangClip();
            _distantFootstepClip = ProceduralAudioGenerator.CreateDistantFootstepClip();
        }

        private void EnsureSources()
        {
            droneSource = GetOrCreateSource(droneSource, "Audio_Drone", true);
            staticSource = GetOrCreateSource(staticSource, "Audio_Static", true);
            sfxSource = GetOrCreateSource(sfxSource, "Audio_SFX", false);
            heartbeatSource = GetOrCreateSource(heartbeatSource, "Audio_Heartbeat", false);
            if (heartbeatSource != null)
            {
                _heartbeatLowPass = heartbeatSource.GetComponent<AudioLowPassFilter>();
                if (_heartbeatLowPass == null)
                {
                    _heartbeatLowPass = heartbeatSource.gameObject.AddComponent<AudioLowPassFilter>();
                }
                _heartbeatLowPass.cutoffFrequency = 260f;
            }
            stingSource = GetOrCreateSource(stingSource, "Audio_Sting", false);
            voiceLogSource = GetOrCreateSource(voiceLogSource, "Audio_VoiceLog", false);
            bunkerAmbienceSource = GetOrCreateSource(bunkerAmbienceSource, "Audio_BunkerAmbience", true);
            playerBreathSource = GetOrCreateSource(playerBreathSource, "Audio_PlayerBreath", true);
            if (playerBreathSource != null)
            {
                _breathLowPass = playerBreathSource.GetComponent<AudioLowPassFilter>();
                if (_breathLowPass == null) _breathLowPass = playerBreathSource.gameObject.AddComponent<AudioLowPassFilter>();
                _breathLowPass.cutoffFrequency = 680f;
            }
        }

        private AudioSource GetOrCreateSource(AudioSource existing, string childName, bool loop)
        {
            if (existing != null)
            {
                existing.loop = loop;
                existing.playOnAwake = false;
                existing.spatialBlend = 0f;
                return existing;
            }

            Transform child = transform.Find(childName);
            GameObject go = child != null ? child.gameObject : new GameObject(childName);
            if (child == null)
            {
                go.transform.SetParent(transform, false);
            }

            AudioSource src = go.GetComponent<AudioSource>();
            if (src == null)
            {
                src = go.AddComponent<AudioSource>();
            }

            src.loop = loop;
            src.playOnAwake = false;
            src.spatialBlend = 0f;
            return src;
        }

        private void ConfigureLoops()
        {
            _targetDroneVolume = droneBaseVolume;
            _targetStaticVolume = 0f;

            if (droneSource != null && _droneClip != null)
            {
                droneSource.clip = _droneClip;
                droneSource.volume = _targetDroneVolume;
                droneSource.Play();
            }

            if (staticSource != null && _staticClip != null)
            {
                staticSource.clip = _staticClip;
                staticSource.volume = 0f;
                staticSource.Play();
            }

            if (bunkerAmbienceSource != null && bunkerAmbienceLoop != null)
            {
                bunkerAmbienceSource.clip = bunkerAmbienceLoop;
                bunkerAmbienceSource.volume = 0.24f;
                bunkerAmbienceSource.Play();
            }

            if (playerBreathSource != null && playerBreathLoop != null)
            {
                playerBreathSource.clip = playerBreathLoop;
                playerBreathSource.volume = 0f;
                playerBreathSource.Play();
            }
        }

        public void SetDroneTension(float normalizedTension)
        {
            float t = Mathf.Clamp01(normalizedTension);
            _targetDroneVolume = Mathf.Lerp(droneBaseVolume * 0.55f, Mathf.Min(0.85f, droneBaseVolume * 2.6f), t);
            if (droneSource != null)
            {
                droneSource.pitch = Mathf.Lerp(0.95f, 1.12f, t);
            }
        }

        public void SetDroneVolume(float volume, float pitch = 1.0f)
        {
            _targetDroneVolume = Mathf.Clamp01(volume);
            if (droneSource != null)
            {
                droneSource.pitch = Mathf.Clamp(pitch, 0.7f, 1.35f);
            }
        }

        public void SetRadioStaticLevel(float normalizedLevel)
        {
            _targetStaticVolume = Mathf.Clamp01(normalizedLevel) * staticMaxVolume;
        }

        public void SetStaticVolume(float rawVolume)
        {
            _targetStaticVolume = Mathf.Clamp01(rawVolume);
        }

        public void SetHeartbeatFilterCutoff(float cutoffHz)
        {
            if (_heartbeatLowPass != null)
            {
                _heartbeatLowPass.cutoffFrequency = Mathf.Clamp(cutoffHz, 140f, 3200f);
            }
        }

        public void PlayHeartbeatPulse(float volume = 0.7f, float pitch = 1f)
        {
            if (heartbeatSource == null || _heartbeatClip == null)
            {
                return;
            }

            float clampedVol = Mathf.Clamp01(volume);
            float clampedPitch = Mathf.Clamp(pitch, 0.7f, 1.5f);
            LastHeartbeatVolume = clampedVol;
            LastHeartbeatPitch = clampedPitch;
            heartbeatSource.pitch = clampedPitch;
            heartbeatSource.PlayOneShot(_heartbeatClip, clampedVol);
        }

        public float CurrentDeadAirMultiplier => _deadAirMultiplier;

        public void SetDeadAirMultiplier(float mult)
        {
            _deadAirMultiplier = Mathf.Clamp01(mult);
        }

        public void SetPlayerBreathState(float normalizedIntensity)
        {
            _targetPlayerBreathIntensity = Mathf.Clamp01(normalizedIntensity);
        }

        public void SuppressPlayerFootsteps(float seconds)
        {
            _footstepSuppressRemaining = Mathf.Max(_footstepSuppressRemaining, seconds);
        }

        public void PlayFootstep(float volume = 0.5f)
        {
            float scale = _footstepSuppressRemaining > 0f ? 0.30f : 1.0f;
            if (_surfaceSteps == null) _surfaceSteps = GetComponent<SurfaceFootstepSystem>();
            if (_playerTransform == null)
            {
                GameObject p = GameObject.FindWithTag("Player");
                if (p != null) _playerTransform = p.transform;
            }
            if (_surfaceSteps != null && _playerTransform != null)
            {
                AudioClip sc = _surfaceSteps.GetRandomClip(_surfaceSteps.DetectSurface(_playerTransform.position));
                if (sc != null)
                {
                    PlayOneShotRandomized(sc, volume * scale);
                    return;
                }
            }
            PlayOneShotRandomized(_footstepClip, volume * scale);
        }

        public void PlayDoorClank(float volume = 0.75f)
        {
            PlayOneShotRandomized(_doorClankClip, volume);
        }

        public void PlayLockerLatch(float volume = 0.65f)
        {
            PlayOneShotRandomized(_lockerLatchClip, volume);
        }

        public void PlayVentGratePop(float volume = 0.8f)
        {
            PlayOneShotRandomized(_ventGratePopClip, volume);
        }

        public void PlayPowerCellChime(float volume = 0.7f)
        {
            PlayOneShotRandomized(_powerCellChimeClip, volume, false);
        }

        public void PlayFlashlightClick(float volume = 0.45f)
        {
            PlayOneShotRandomized(_flashlightClickClip, volume);
        }

        public void PlayJumpscareSting(float volume = 0.9f)
        {
            if (stingSource == null || _stingClip == null)
            {
                return;
            }

            stingSource.pitch = Random.Range(0.97f, 1.03f);
            stingSource.PlayOneShot(_stingClip, Mathf.Clamp01(volume));
        }

        public void PlayVoiceLog(AudioClip clip, float volume = 0.95f)
        {
            if (voiceLogSource == null || clip == null)
            {
                return;
            }

            voiceLogSource.Stop();
            voiceLogSource.clip = clip;
            voiceLogSource.volume = Mathf.Clamp01(volume);
            voiceLogSource.pitch = 1f;
            voiceLogSource.Play();
        }

        public void StopVoiceLog()
        {
            if (voiceLogSource != null && voiceLogSource.isPlaying)
            {
                voiceLogSource.Stop();
            }
        }

        public void PlayClipAtPoint(AudioClip clip, Vector3 position, float volume = 0.7f, float maxDistance = 24f)
        {
            if (clip == null)
            {
                return;
            }

            if (_spatialPool == null)
            {
                _spatialPool = new AudioSource[SpatialPoolSize];
                for (int i = 0; i < SpatialPoolSize; i++)
                {
                    GameObject slot = new GameObject($"AudioPool_3D_{i}");
                    slot.transform.SetParent(transform, false);
                    AudioSource s = slot.AddComponent<AudioSource>();
                    s.playOnAwake = false;
                    s.spatialBlend = 1f;
                    s.rolloffMode = AudioRolloffMode.Linear;
                    _spatialPool[i] = s;
                }
            }

            AudioSource src = _spatialPool[_spatialPoolIndex];
            _spatialPoolIndex = (_spatialPoolIndex + 1) % SpatialPoolSize;
            src.transform.position = position;
            src.minDistance = 1.5f;
            src.maxDistance = Mathf.Max(2f, maxDistance);
            src.pitch = Random.Range(minPitch, maxPitch);
            float sfxSetting = AdaptiveAudioMixer.Instance != null ? AdaptiveAudioMixer.Instance.SfxVol : 1f;
            src.volume = Mathf.Clamp01(volume) * sfxMasterVolume * sfxSetting;
            src.PlayOneShot(clip, 1f);
        }

        public void PlayDoorClankAtPoint(Vector3 position, float volume = 0.8f, float maxDistance = 22f)
        {
            PlayClipAtPoint(_doorClankClip, position, volume, maxDistance);
        }

        public void PlayVentGratePopAtPoint(Vector3 position, float volume = 0.85f, float maxDistance = 22f)
        {
            PlayClipAtPoint(_ventGratePopClip, position, volume, maxDistance);
        }

        public void PlayMetalBangAtPoint(Vector3 position, float volume = 0.7f, float maxDistance = 24f)
        {
            PlayClipAtPoint(_metalBangClip, position, volume, maxDistance);
        }

        public void PlayVentRattleAtPoint(Vector3 position, float volume = 0.65f, float maxDistance = 22f)
        {
            PlayClipAtPoint(_ventRattleClip, position, volume, maxDistance);
        }

        public void PlayLockerBangAtPoint(Vector3 position, float volume = 0.72f, float maxDistance = 22f)
        {
            PlayClipAtPoint(_lockerBangClip, position, volume, maxDistance);
        }

        public void PlayDistantFootstepAtPoint(Vector3 position, float volume = 0.62f, float maxDistance = 22f)
        {
            PlayClipAtPoint(_distantFootstepClip, position, volume, maxDistance);
        }

        public void PlayBunkerMetalGroanAtPoint(Vector3 position, float volume = 0.72f, float maxDistance = 28f)
        {
            if (bunkerMetalGroanClip != null)
            {
                PlayClipAtPoint(bunkerMetalGroanClip, position, volume, maxDistance);
            }
            else
            {
                PlayMetalBangAtPoint(position, volume * 0.8f, maxDistance);
            }
        }

        public void PlayStalkerRaspBreathAtPoint(Vector3 position, float volume = 0.80f, float maxDistance = 14f)
        {
            if (stalkerRaspBreathClip != null)
            {
                PlayClipAtPoint(stalkerRaspBreathClip, position, volume, maxDistance);
            }
        }

        public void PlayIntroRadio(float volume = 0.72f)
        {
            if (introRadioClip != null)
            {
                PlayVoiceLog(introRadioClip, volume);
            }
        }

        public bool IsVoiceLogPlaying => voiceLogSource != null && voiceLogSource.isPlaying;

        public Coroutine TriggerAmbienceDuck(float duration, float duckLevel = 0.08f)
        {
            if (_duckRoutine != null)
            {
                StopCoroutine(_duckRoutine);
            }

            _duckRoutine = StartCoroutine(DuckAmbience(duration, duckLevel));
            return _duckRoutine;
        }

        /// <summary>
        /// Ducks ambient loops (drone and radio static) to duckLevel for duration seconds,
        /// then smoothly restores them. Use before jumpscare stings.
        /// </summary>
        public IEnumerator DuckAmbience(float duration, float duckLevel = 0.08f)
        {
            float clampedLevel = Mathf.Clamp01(duckLevel);
            float clampedDuration = Mathf.Max(0.05f, duration);

            _duckMultiplier = clampedLevel;
            yield return new WaitForSecondsRealtime(clampedDuration);

            const float restoreDuration = 0.55f;
            float elapsed = 0f;
            while (elapsed < restoreDuration)
            {
                elapsed += Time.unscaledDeltaTime;
                _duckMultiplier = Mathf.Lerp(clampedLevel, 1f, Mathf.Clamp01(elapsed / restoreDuration));
                yield return null;
            }

            _duckMultiplier = 1f;
            _duckRoutine = null;
        }

        private void PlayOneShotRandomized(AudioClip clip, float volume, bool randomizePitch = true)
        {
            if (sfxSource == null || clip == null)
            {
                return;
            }

            float sfxSetting = AdaptiveAudioMixer.Instance != null ? AdaptiveAudioMixer.Instance.SfxVol : 1f;
            sfxSource.pitch = randomizePitch ? Random.Range(minPitch, maxPitch) : 1f;
            sfxSource.PlayOneShot(clip, Mathf.Clamp01(volume) * sfxMasterVolume * sfxSetting);
        }

        private static void ReleaseClip(ref AudioClip clip)
        {
            if (clip != null)
            {
                Destroy(clip);
                clip = null;
            }
        }
    }
}
