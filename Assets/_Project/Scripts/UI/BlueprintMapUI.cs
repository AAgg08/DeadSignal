using UnityEngine;
using UnityEngine.UI;
using DeadSignal.Core;
using DeadSignal.Gameplay;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

namespace DeadSignal.UI
{
    /// <summary>
    /// Fog-of-War exact-scale Station Kestrel Blueprint Map toggled with Tab or M.
    /// Tracks 7 discovered sectors dynamically and draws live player position & facing arrow.
    /// </summary>
    public class BlueprintMapUI : MonoBehaviour
    {
        public static BlueprintMapUI Instance { get; private set; }

        [SerializeField] private GameObject mapPanel;
        [SerializeField] private RectTransform mapImageRect;
        [SerializeField] private RectTransform playerMarker;
        [SerializeField] private RectTransform exitBeacon;
        [SerializeField] private Text sectorsText;
        [SerializeField] private GameObject[] sectorFogOverlays; // 7 overlays matching order below

        private const float XMin = -22f, XMax = 22f, ZMin = -13f, ZMax = 22f;
        private readonly bool[] _discovered = new bool[7];
        private bool _isOpen;
        private Transform _playerT;
        private PlayerInventory _inventory;

        public bool IsOpen => _isOpen;
        public int DiscoveredCount
        {
            get { int c = 0; for (int i = 0; i < _discovered.Length; i++) if (_discovered[i]) c++; return c; }
        }

        private void Awake()
        {
            if (Instance != null && Instance != this) { Destroy(gameObject); return; }
            Instance = this;
            _discovered[0] = true; // Main Hub revealed at spawn
            if (mapPanel != null) mapPanel.SetActive(false);
        }

        private void OnEnable()
        {
            GameEvents.OnGameRestarted += ResetDiscovery;
        }

        private void OnDisable()
        {
            GameEvents.OnGameRestarted -= ResetDiscovery;
        }

        private void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }

        private void Start()
        {
            GameObject p = GameObject.FindWithTag("Player");
            if (p != null) { _playerT = p.transform; _inventory = p.GetComponent<PlayerInventory>(); }
            RefreshFog();
        }

        private void Update()
        {
            if (GameStateManager.Instance != null && !GameStateManager.Instance.IsPlaying)
            {
                if (_isOpen) SetOpen(false);
                return;
            }
            if (IntroCutsceneDirector.Instance != null && IntroCutsceneDirector.Instance.IsPlaying) return;

            if (_playerT != null)
            {
                int sec = GetSector(_playerT.position);
                if (sec >= 0 && !_discovered[sec])
                {
                    _discovered[sec] = true;
                    RefreshFog();
                }
            }

#if ENABLE_INPUT_SYSTEM
            Keyboard kb = Keyboard.current;
            if (kb != null)
            {
                if (kb.tabKey.wasPressedThisFrame || kb.mKey.wasPressedThisFrame)
                {
                    SetOpen(!_isOpen);
                }
                else if (_isOpen && kb.escapeKey.wasPressedThisFrame)
                {
                    SetOpen(false);
                }
            }
#endif

            if (_isOpen && _playerT != null && playerMarker != null && mapImageRect != null)
            {
                playerMarker.anchoredPosition = WorldToMapLocal(_playerT.position);
                playerMarker.localEulerAngles = new Vector3(0f, 0f, -_playerT.eulerAngles.y);
                if (exitBeacon != null)
                {
                    bool ready = _inventory != null && _inventory.PowerCellsInstalled >= 3;
                    exitBeacon.gameObject.SetActive(ready);
                    if (ready)
                    {
                        float s = 1f + 0.25f * Mathf.Sin(Time.unscaledTime * 5.2f);
                        exitBeacon.localScale = Vector3.one * s;
                    }
                }
            }
        }

        public void SetOpen(bool open)
        {
            _isOpen = open;
            if (mapPanel != null) mapPanel.SetActive(open);
            RefreshFog();
        }

        public void ResetDiscovery()
        {
            for (int i = 0; i < _discovered.Length; i++) _discovered[i] = (i == 0);
            SetOpen(false);
            RefreshFog();
        }

        private int _lastDiscoveredCount = -1;

        private void RefreshFog()
        {
            if (sectorFogOverlays != null)
            {
                for (int i = 0; i < sectorFogOverlays.Length && i < _discovered.Length; i++)
                {
                    if (sectorFogOverlays[i] != null) sectorFogOverlays[i].SetActive(!_discovered[i]);
                }
            }
            int dc = DiscoveredCount;
            if (sectorsText != null && dc != _lastDiscoveredCount)
            {
                _lastDiscoveredCount = dc;
                sectorsText.text = $"SECTORS MAPPED: {dc}/7   [TAB / M] CLOSE";
            }
        }

        private Vector2 WorldToMapLocal(Vector3 w)
        {
            float u = Mathf.InverseLerp(XMin, XMax, w.x);
            float v = Mathf.InverseLerp(ZMin, ZMax, w.z);
            Rect r = mapImageRect.rect;
            return new Vector2((u - 0.5f) * r.width, (v - 0.5f) * r.height);
        }

        // 0: Hub, 1: West/Medbay, 2: NW Loop, 3: North/Storage, 4: Crowbar Vent, 5: East/Lab, 6: NE Loop/Airlock
        public static int GetSector(Vector3 p)
        {
            if (p.z < -6.2f) return 6;
            if (p.x >= -5.6f && p.x <= -3.4f && p.z >= 5.6f && p.z <= 10.4f) return 4;
            if (p.x <= -6.0f && p.z <= 5.5f) return 1;
            if (p.x <= -6.0f && p.z > 5.5f) return 2;
            if (p.x >= 6.0f && p.z <= 5.5f) return 5;
            if (p.x >= 6.0f && p.z > 5.5f) return 6;
            if (p.z >= 6.0f) return 3;
            return 0;
        }
    }
}
