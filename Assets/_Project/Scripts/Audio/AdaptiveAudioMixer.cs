using System;
using UnityEngine;
using DeadSignal.Core;
using DeadSignal.Horror;

namespace DeadSignal.Audio
{
    /// <summary>
    /// 5-Stem Adaptive Horror Mixer + PA Intercom + Mara Barks + PlayerPrefs volume sliders + Subtitle events.
    /// </summary>
    public class AdaptiveAudioMixer : MonoBehaviour
    {
        public static AdaptiveAudioMixer Instance { get; private set; }
        public static event Action<string, float> OnSubtitleRequested;

        [Header("5 Adaptive Seamless Stems")]
        [SerializeField] private AudioClip stemSubDrone;
        [SerializeField] private AudioClip stemMetallicBed;
        [SerializeField] private AudioClip stemTensionStrings;
        [SerializeField] private AudioClip stemChasePulse;
        [SerializeField] private AudioClip stemAirlockHum;

        [Header("PA Intercom Announcements")]
        [SerializeField] private AudioClip paCell1;
        [SerializeField] private AudioClip paCell2;
        [SerializeField] private AudioClip paCell3;
        [SerializeField] private AudioClip paEpilogue;

        [Header("Mara Reactive Barks")]
        [SerializeField] private AudioClip barkFirstSight;
        [SerializeField] private AudioClip barkCrowbar;
        [SerializeField] private AudioClip barkLockerNear;
        [SerializeField] private AudioClip barkCellFull;

        private AudioSource _srcSub, _srcBed, _srcStrings, _srcChase, _srcAirlock, _srcPA;
        private StalkerState _stalkerState = StalkerState.Patrol;
        private int _installedCells;
        private bool _barkSightDone, _barkCrowbarDone, _barkLockerDone, _barkFullDone;

        public float MasterVol { get; private set; } = 1.0f;
        public float AmbienceVol { get; private set; } = 0.85f;
        public float VoiceVol { get; private set; } = 1.0f;
        public float SfxVol { get; private set; } = 0.90f;

        private void Awake()
        {
            if (Instance != null && Instance != this) { Destroy(gameObject); return; }
            Instance = this;
            LoadVolumes();

            _srcSub = MakeSrc("Stem_SubDrone", stemSubDrone, true, 0f);
            _srcBed = MakeSrc("Stem_MetallicBed", stemMetallicBed, true, 0f);
            _srcStrings = MakeSrc("Stem_TensionStrings", stemTensionStrings, true, 0f);
            _srcChase = MakeSrc("Stem_ChasePulse", stemChasePulse, true, 0f);
            _srcAirlock = MakeSrc("Stem_AirlockHum", stemAirlockHum, true, 0.85f);
            if (_srcAirlock != null)
            {
                _srcAirlock.transform.position = new Vector3(0f, 1.5f, -6.5f);
                _srcAirlock.minDistance = 2.0f;
                _srcAirlock.maxDistance = 18.0f;
            }
            _srcPA = MakeSrc("Audio_PA_Intercom", null, false, 0f);
        }

        private void OnEnable()
        {
            GameEvents.OnPowerCellInstalled += HandleCellInstalled;
            GameEvents.OnStalkerStateChanged += HandleStalkerState;
            GameEvents.OnGameRestarted += ResetRun;
        }

        private void OnDisable()
        {
            GameEvents.OnPowerCellInstalled -= HandleCellInstalled;
            GameEvents.OnStalkerStateChanged -= HandleStalkerState;
            GameEvents.OnGameRestarted -= ResetRun;
        }

        private void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }

        public void LoadVolumes()
        {
            MasterVol = PlayerPrefs.GetFloat("DS_VolMaster", 1.0f);
            AmbienceVol = PlayerPrefs.GetFloat("DS_VolAmbience", 0.85f);
            VoiceVol = PlayerPrefs.GetFloat("DS_VolVoice", 1.0f);
            SfxVol = PlayerPrefs.GetFloat("DS_VolSFX", 0.90f);
            AudioListener.volume = MasterVol;
        }

        public void SetVolumes(float master, float ambience, float voice, float sfx)
        {
            MasterVol = Mathf.Clamp01(master);
            AmbienceVol = Mathf.Clamp01(ambience);
            VoiceVol = Mathf.Clamp01(voice);
            SfxVol = Mathf.Clamp01(sfx);
            PlayerPrefs.SetFloat("DS_VolMaster", MasterVol);
            PlayerPrefs.SetFloat("DS_VolAmbience", AmbienceVol);
            PlayerPrefs.SetFloat("DS_VolVoice", VoiceVol);
            PlayerPrefs.SetFloat("DS_VolSFX", SfxVol);
            AudioListener.volume = MasterVol;
        }

        private void Update()
        {
            bool playing = GameStateManager.Instance == null || GameStateManager.Instance.IsPlaying;
            float tension = ScareDirector.Instance != null ? ScareDirector.Instance.CurrentTension : 0f;
            float deadAir = AudioManager.Instance != null ? AudioManager.Instance.CurrentDeadAirMultiplier : 1f;
            float amb = AmbienceVol * deadAir * (playing ? 1f : 0.45f);

            LerpVol(_srcSub, 0.16f * amb);
            LerpVol(_srcBed, Mathf.Lerp(0.08f, 0.20f, tension) * amb);
            LerpVol(_srcStrings, Mathf.InverseLerp(0.35f, 1.0f, tension) * 0.26f * amb);
            LerpVol(_srcChase, (_stalkerState == StalkerState.Chase ? 0.42f : 0f) * AmbienceVol * (playing ? 1f : 0f), 4.0f);
            LerpVol(_srcAirlock, (_installedCells >= 3 ? 0.36f : 0f) * AmbienceVol);
        }

        public void PlayPA(int nodeIndex)
        {
            AudioClip c = nodeIndex switch { 1 => paCell1, 2 => paCell2, 3 => paCell3, _ => null };
            string sub = nodeIndex switch
            {
                1 => "[PA] Auxiliary power node one restored. Containment integrity remains compromised.",
                2 => "[PA] Warning: Acoustic overload in Sector Four. Signature approaching Central Hub.",
                3 => "[PA] Alert: Main airlock unsealed. Freight elevator active. Evacuate immediately.",
                _ => ""
            };
            PlayClipAndSubtitle(c, sub, 0.86f);
        }

        public void PlayEpiloguePA()
        {
            PlayClipAndSubtitle(paEpilogue, "Wait... Mara, stop the elevator. It wasn't trapped in the dark... it was waiting for the power.", 0.92f);
        }

        public void TriggerBark(string id)
        {
            AudioClip c = null; string sub = "";
            switch (id)
            {
                case "first_sight":
                    if (_barkSightDone) return; _barkSightDone = true;
                    c = barkFirstSight; sub = "MARA: \"Oh god... what is that thing?\""; break;
                case "crowbar":
                    if (_barkCrowbarDone) return; _barkCrowbarDone = true;
                    c = barkCrowbar; sub = "MARA: \"Okay... vent access.\""; break;
                case "locker_near":
                    if (_barkLockerDone) return; _barkLockerDone = true;
                    c = barkLockerNear; sub = "MARA: \"Please... just keep walking.\""; break;
                case "cell_full":
                    if (_barkFullDone) return; _barkFullDone = true;
                    c = barkCellFull; sub = "MARA: \"Three of three. Go, go, go.\""; break;
            }
            PlayClipAndSubtitle(c, sub, 0.82f);
        }

        private void PlayClipAndSubtitle(AudioClip c, string subtitle, float vol)
        {
            if (c != null && _srcPA != null)
            {
                _srcPA.PlayOneShot(c, vol * VoiceVol);
                OnSubtitleRequested?.Invoke(subtitle, Mathf.Max(2.8f, c.length + 0.5f));
            }
            else if (!string.IsNullOrEmpty(subtitle))
            {
                OnSubtitleRequested?.Invoke(subtitle, 3.2f);
            }
        }

        private void HandleCellInstalled(int count)
        {
            _installedCells = count;
            if (count >= 1 && count <= 3) PlayPA(count);
            if (count >= 3) StartCoroutine(DelayedBark("cell_full", 5.2f));
        }

        private System.Collections.IEnumerator DelayedBark(string id, float delay)
        {
            yield return new WaitForSeconds(delay);
            TriggerBark(id);
        }

        private void HandleStalkerState(StalkerState s)
        {
            _stalkerState = s;
            if (s == StalkerState.Chase) TriggerBark("first_sight");
        }

        private void ResetRun()
        {
            StopAllCoroutines();
            _installedCells = 0;
            _stalkerState = StalkerState.Patrol;
            _barkSightDone = _barkCrowbarDone = _barkLockerDone = _barkFullDone = false;
        }

        private AudioSource MakeSrc(string childName, AudioClip clip, bool loop, float spatial)
        {
            Transform t = transform.Find(childName);
            GameObject go = t != null ? t.gameObject : new GameObject(childName);
            if (t == null) go.transform.SetParent(transform, false);
            AudioSource s = go.GetComponent<AudioSource>();
            if (s == null) s = go.AddComponent<AudioSource>();
            s.clip = clip;
            s.loop = loop;
            s.playOnAwake = false;
            s.spatialBlend = spatial;
            s.volume = 0f;
            if (loop && clip != null) s.Play();
            return s;
        }

        private static void LerpVol(AudioSource s, float target, float speed = 1.6f)
        {
            if (s != null) s.volume = Mathf.MoveTowards(s.volume, Mathf.Clamp01(target), Time.unscaledDeltaTime * speed);
        }
    }
}
