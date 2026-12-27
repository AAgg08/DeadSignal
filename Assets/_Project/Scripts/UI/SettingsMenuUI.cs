using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.UI;
using DeadSignal.Audio;
using DeadSignal.Core;
using DeadSignal.Player;

namespace DeadSignal.UI
{
    /// <summary>
    /// PlayerPrefs-persisted settings menu shared by Title and Pause screens.
    /// Includes Sensitivity, Invert Y, Head-Bob, Subtitles, 4 Volume Sliders, Exposure, Quality, and Reset Defaults.
    /// </summary>
    public class SettingsMenuUI : MonoBehaviour
    {
        public static SettingsMenuUI Instance { get; private set; }

        [SerializeField] private GameObject settingsPanel;
        [SerializeField] private GameObject creditsPanel;
        [SerializeField] private Slider sensitivitySlider;
        [SerializeField] private Text sensitivityValueText;
        [SerializeField] private Toggle invertYToggle;
        [SerializeField] private Toggle headBobToggle;
        [SerializeField] private Toggle subtitlesToggle;
        [SerializeField] private Slider masterVolSlider;
        [SerializeField] private Slider ambienceVolSlider;
        [SerializeField] private Slider voiceVolSlider;
        [SerializeField] private Slider sfxVolSlider;
        [SerializeField] private Slider exposureSlider;
        [SerializeField] private Text exposureValueText;
        [SerializeField] private Button[] qualityButtons;

        private ColorAdjustments _colorAdj;
        private int _qualityPreset = 2; // 0=Low, 1=Balanced, 2=High
        private bool _initializing;

        public bool IsOpen => settingsPanel != null && settingsPanel.activeSelf;
        public bool IsCreditsOpen => creditsPanel != null && creditsPanel.activeSelf;

        private void Awake()
        {
            if (Instance != null && Instance != this) { Destroy(gameObject); return; }
            Instance = this;
            if (settingsPanel != null) settingsPanel.SetActive(false);
            if (creditsPanel != null) creditsPanel.SetActive(false);
            CacheVolume();
        }

        private void Start()
        {
            LoadAndApply();
            BindUI();
        }

        private void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }

        public void OpenSettings()
        {
            if (creditsPanel != null) creditsPanel.SetActive(false);
            LoadAndApply();
            if (settingsPanel != null)
            {
                settingsPanel.transform.SetAsLastSibling();
                Image bg = settingsPanel.GetComponent<Image>();
                if (bg != null) bg.color = new Color(0.01f, 0.014f, 0.022f, 0.97f);
                Transform card = settingsPanel.transform.Find("Settings_Card");
                if (card != null)
                {
                    Image ci = card.GetComponent<Image>();
                    if (ci != null) ci.color = new Color(0.036f, 0.050f, 0.068f, 1.0f);
                }
                settingsPanel.SetActive(true);
            }
        }

        public void CloseSettings()
        {
            PlayerPrefs.Save();
            if (settingsPanel != null) settingsPanel.SetActive(false);
        }

        public void OpenCredits()
        {
            if (settingsPanel != null) settingsPanel.SetActive(false);
            if (creditsPanel != null) creditsPanel.SetActive(true);
        }

        public void CloseCredits()
        {
            if (creditsPanel != null) creditsPanel.SetActive(false);
        }

        public void ResetDefaults()
        {
            PlayerPrefs.SetFloat("DS_Sens", 0.14f);
            PlayerPrefs.SetInt("DS_InvertY", 0);
            PlayerPrefs.SetInt("DS_HeadBob", 1);
            PlayerPrefs.SetInt("DS_Subtitles", 1);
            PlayerPrefs.SetFloat("DS_VolMaster", 1.0f);
            PlayerPrefs.SetFloat("DS_VolAmbience", 0.85f);
            PlayerPrefs.SetFloat("DS_VolVoice", 1.0f);
            PlayerPrefs.SetFloat("DS_VolSFX", 0.90f);
            PlayerPrefs.SetFloat("DS_Exposure", 0.0f);
            PlayerPrefs.SetInt("DS_Quality", 2);
            PlayerPrefs.Save();
            LoadAndApply();
        }

        public void SetQualityPreset(int idx)
        {
            _qualityPreset = Mathf.Clamp(idx, 0, 2);
            PlayerPrefs.SetInt("DS_Quality", _qualityPreset);
            ApplyQuality(_qualityPreset);
            RefreshQualityButtons();
        }

        private void LoadAndApply()
        {
            _initializing = true;
            float sens = PlayerPrefs.GetFloat("DS_Sens", 0.14f);
            bool invY = PlayerPrefs.GetInt("DS_InvertY", 0) == 1;
            bool bob = PlayerPrefs.GetInt("DS_HeadBob", 1) == 1;
            bool subs = PlayerPrefs.GetInt("DS_Subtitles", 1) == 1;
            float vm = PlayerPrefs.GetFloat("DS_VolMaster", 1.0f);
            float va = PlayerPrefs.GetFloat("DS_VolAmbience", 0.85f);
            float vv = PlayerPrefs.GetFloat("DS_VolVoice", 1.0f);
            float vs = PlayerPrefs.GetFloat("DS_VolSFX", 0.90f);
            float exp = PlayerPrefs.GetFloat("DS_Exposure", 0.0f);
            _qualityPreset = PlayerPrefs.GetInt("DS_Quality", 2);

            if (sensitivitySlider != null) sensitivitySlider.value = sens;
            if (sensitivityValueText != null) sensitivityValueText.text = sens.ToString("F2");
            if (invertYToggle != null) invertYToggle.isOn = invY;
            if (headBobToggle != null) headBobToggle.isOn = bob;
            if (subtitlesToggle != null) subtitlesToggle.isOn = subs;
            if (masterVolSlider != null) masterVolSlider.value = vm;
            if (ambienceVolSlider != null) ambienceVolSlider.value = va;
            if (voiceVolSlider != null) voiceVolSlider.value = vv;
            if (sfxVolSlider != null) sfxVolSlider.value = vs;
            if (exposureSlider != null) exposureSlider.value = exp;
            if (exposureValueText != null) exposureValueText.text = $"{exp:+0.00;-0.00;0.00} EV";

            ApplyGameplay(sens, invY, bob);
            AdaptiveAudioMixer.Instance?.SetVolumes(vm, va, vv, vs);
            ApplyExposure(exp);
            ApplyQuality(_qualityPreset);
            RefreshQualityButtons();
            _initializing = false;
        }

        private void BindUI()
        {
            if (sensitivitySlider != null) sensitivitySlider.onValueChanged.AddListener(v => { if (_initializing) return; PlayerPrefs.SetFloat("DS_Sens", v); if (sensitivityValueText != null) sensitivityValueText.text = v.ToString("F2"); ApplyGameplay(v, invertYToggle != null && invertYToggle.isOn, headBobToggle == null || headBobToggle.isOn); });
            if (invertYToggle != null) invertYToggle.onValueChanged.AddListener(v => { if (_initializing) return; PlayerPrefs.SetInt("DS_InvertY", v ? 1 : 0); ApplyGameplay(sensitivitySlider != null ? sensitivitySlider.value : 0.14f, v, headBobToggle == null || headBobToggle.isOn); });
            if (headBobToggle != null) headBobToggle.onValueChanged.AddListener(v => { if (_initializing) return; PlayerPrefs.SetInt("DS_HeadBob", v ? 1 : 0); ApplyGameplay(sensitivitySlider != null ? sensitivitySlider.value : 0.14f, invertYToggle != null && invertYToggle.isOn, v); });
            if (subtitlesToggle != null) subtitlesToggle.onValueChanged.AddListener(v => { if (_initializing) return; PlayerPrefs.SetInt("DS_Subtitles", v ? 1 : 0); });
            if (masterVolSlider != null) masterVolSlider.onValueChanged.AddListener(_ => PushVolumes());
            if (ambienceVolSlider != null) ambienceVolSlider.onValueChanged.AddListener(_ => PushVolumes());
            if (voiceVolSlider != null) voiceVolSlider.onValueChanged.AddListener(_ => PushVolumes());
            if (sfxVolSlider != null) sfxVolSlider.onValueChanged.AddListener(_ => PushVolumes());
            if (exposureSlider != null) exposureSlider.onValueChanged.AddListener(v => { if (_initializing) return; PlayerPrefs.SetFloat("DS_Exposure", v); if (exposureValueText != null) exposureValueText.text = $"{v:+0.00;-0.00;0.00} EV"; ApplyExposure(v); });
        }

        private void PushVolumes()
        {
            if (_initializing) return;
            float vm = masterVolSlider != null ? masterVolSlider.value : 1f;
            float va = ambienceVolSlider != null ? ambienceVolSlider.value : 0.85f;
            float vv = voiceVolSlider != null ? voiceVolSlider.value : 1f;
            float vs = sfxVolSlider != null ? sfxVolSlider.value : 0.9f;
            AdaptiveAudioMixer.Instance?.SetVolumes(vm, va, vv, vs);
        }

        private static void ApplyGameplay(float sens, bool invY, bool bob)
        {
            if (GameInput.Instance != null)
            {
                GameInput.Instance.MouseSensitivity = sens;
                GameInput.Instance.InvertY = invY;
            }
            FirstPersonController fpc = FindFirstObjectByType<FirstPersonController>();
            if (fpc != null) fpc.HeadBobEnabled = bob;
        }

        private void CacheVolume()
        {
            Volume vol = FindFirstObjectByType<Volume>();
            if (vol != null && vol.profile != null)
            {
                vol.profile.TryGet(out _colorAdj);
            }
        }

        private void ApplyExposure(float ev)
        {
            if (_colorAdj == null) CacheVolume();
            if (_colorAdj != null)
            {
                _colorAdj.postExposure.overrideState = true;
                _colorAdj.postExposure.value = Mathf.Clamp(ev, -0.8f, 0.8f);
            }
        }

        private static void ApplyQuality(int preset)
        {
            var urp = GraphicsSettings.currentRenderPipeline as UniversalRenderPipelineAsset;
            if (urp != null)
            {
                if (preset == 0) { urp.renderScale = 0.78f; urp.shadowDistance = 12f; }
                else if (preset == 1) { urp.renderScale = 0.92f; urp.shadowDistance = 18f; }
                else { urp.renderScale = 1.0f; urp.shadowDistance = 24f; }
            }
        }

        private void RefreshQualityButtons()
        {
            if (qualityButtons == null) return;
            for (int i = 0; i < qualityButtons.Length; i++)
            {
                if (qualityButtons[i] == null) continue;
                Image img = qualityButtons[i].GetComponent<Image>();
                if (img != null)
                {
                    img.color = (i == _qualityPreset)
                        ? new Color(0.14f, 0.34f, 0.38f, 0.95f)
                        : new Color(0.06f, 0.08f, 0.11f, 0.76f);
                }
            }
        }
    }
}
