using System.Collections;
using UnityEngine;
using DeadSignal.AI;
using DeadSignal.Audio;
using DeadSignal.Core;
using DeadSignal.Gameplay;

namespace DeadSignal.Horror
{
    /// <summary>
    /// Phase 12 Dynamic "Wrongness" escalation controller driven by installed Power Cells (0 -> 3),
    /// plus the once-per-run Behind-You paranoia audio cue.
    /// Touches ZERO colliders and ZERO NavMesh state; 100% resettable on Restart.
    /// </summary>
    public class FacilityShiftController : MonoBehaviour
    {
        [Header("Shift Stage 1 (1/3 Cells)")]
        [SerializeField, Tooltip("Non-colliding Hub prop slightly rotated/tilted at 1/3 cells.")]
        private Transform shiftPropSign;

        [SerializeField, Tooltip("Second non-colliding Hub prop subtly displaced at 1/3 cells.")]
        private Transform shiftPropBarrel;

        [SerializeField, Tooltip("Corridor lamp pulsed uneasily starting at 1/3 cells.")]
        private LightFlicker stage1Lamp;

        [Header("Shift Stage 2 (2/3 Cells)")]
        [SerializeField, Tooltip("Blackout ripple lights ordered North -> Hub.")]
        private LightFlicker[] stage2RippleLights;

        [SerializeField, Tooltip("Small non-colliding debris object revealed behind player doorway at 2/3 cells.")]
        private GameObject stage2DebrisProp;

        [SerializeField, Tooltip("PowerPanel amber light shifted toward warning-red at 2/3 cells.")]
        private LightFlicker powerPanelAmberLight;

        [Header("Shift Stage 3 (3/3 Cells — Alarm)")]
        [SerializeField, Tooltip("Hub & Corridor lights pulsing crimson alarm at 3/3 cells.")]
        private LightFlicker[] stage3AlarmLights;

        [SerializeField, Tooltip("Steam ParticleSystems intensified during 3/3 alarm.")]
        private ParticleSystem[] steamSystems;

        [SerializeField, Tooltip("Green ExitDoor beacon light kept bright piercing crimson haze.")]
        private Light exitGreenBeacon;

        [Header("Behind-You Paranoia Hook")]
        [SerializeField] private Transform powerPanelTransform;
        [SerializeField] private Transform keycardDoorTransform;

        private Vector3 _signBasePos;
        private Quaternion _signBaseRot;
        private Vector3 _barrelBasePos;
        private Quaternion _barrelBaseRot;
        private float[] _steamBaseRates;
        private float _alarmSlamTimer;
        private int _currentStage;

        private bool _behindYouArmed;
        private bool _behindYouFired;
        private Transform _inspectedTarget;
        private Transform _player;
        private StalkerAI _stalker;

        public int CurrentStage => _currentStage;
        public bool BehindYouFired => _behindYouFired;

        private void Awake()
        {
            AutoResolve();
            CacheBaselines();
            if (stage2DebrisProp != null) stage2DebrisProp.SetActive(false);
        }

        private void OnEnable()
        {
            GameEvents.OnPowerCellInstalled += HandleCellInstalled;
            GameEvents.OnGameRestarted += ResetShift;
        }

        private void OnDisable()
        {
            GameEvents.OnPowerCellInstalled -= HandleCellInstalled;
            GameEvents.OnGameRestarted -= ResetShift;
        }

        private void Start()
        {
            _stalker = FindFirstObjectByType<StalkerAI>();
        }

        private void Update()
        {
            if (GameStateManager.Instance != null && !GameStateManager.Instance.IsPlaying)
            {
                return;
            }

            if (_currentStage >= 3)
            {
                _alarmSlamTimer -= Time.deltaTime;
                if (_alarmSlamTimer <= 0f)
                {
                    _alarmSlamTimer = Random.Range(6.5f, 11.5f);
                    Vector3 slamPos = new Vector3(Random.Range(-8f, 8f), 1.4f, Random.Range(8f, 16f));
                    AudioManager.Instance?.PlayMetalBangAtPoint(slamPos, 0.42f, 30f);
                }
            }

            TickBehindYouParanoia();
        }

        public void ApplyStageForTest(int stage)
        {
            HandleCellInstalled(Mathf.Clamp(stage, 0, 3));
        }

        public void ResetShift()
        {
            _currentStage = 0;
            _behindYouArmed = false;
            _behindYouFired = false;
            _inspectedTarget = null;
            _alarmSlamTimer = 5f;

            if (shiftPropSign != null) shiftPropSign.SetPositionAndRotation(_signBasePos, _signBaseRot);
            if (shiftPropBarrel != null) shiftPropBarrel.SetPositionAndRotation(_barrelBasePos, _barrelBaseRot);
            if (stage2DebrisProp != null) stage2DebrisProp.SetActive(false);

            if (stage1Lamp != null) stage1Lamp.ClearOverride();
            if (powerPanelAmberLight != null) powerPanelAmberLight.ClearOverride();
            if (stage3AlarmLights != null)
            {
                for (int i = 0; i < stage3AlarmLights.Length; i++)
                {
                    if (stage3AlarmLights[i] != null) stage3AlarmLights[i].ClearOverride();
                }
            }

            if (steamSystems != null && _steamBaseRates != null)
            {
                for (int i = 0; i < steamSystems.Length && i < _steamBaseRates.Length; i++)
                {
                    if (steamSystems[i] != null)
                    {
                        var em = steamSystems[i].emission;
                        em.rateOverTime = _steamBaseRates[i];
                    }
                }
            }
        }

        private void HandleCellInstalled(int count)
        {
            if (count <= 0)
            {
                ResetShift();
                return;
            }
            if (count <= _currentStage) return;

            if (count >= 1 && _currentStage < 1)
            {
                if (shiftPropSign != null)
                {
                    shiftPropSign.rotation = _signBaseRot * Quaternion.Euler(0f, 16f, 4f);
                }
                if (shiftPropBarrel != null)
                {
                    shiftPropBarrel.position = _barrelBasePos + new Vector3(-0.14f, 0f, 0.12f);
                }
                if (stage1Lamp != null)
                {
                    stage1Lamp.SetPulseRateScale(2.1f);
                }
                GameEvents.EmitToast("STATION SHIFT — NODE 1 ONLINE");
            }

            if (count >= 2 && _currentStage < 2)
            {
                if (stage2DebrisProp != null) stage2DebrisProp.SetActive(true);
                if (powerPanelAmberLight != null)
                {
                    powerPanelAmberLight.SetOverrideColorAndPulse(new Color(1.0f, 0.24f, 0.12f), 2.4f, 0.45f);
                }
                if (stage2RippleLights != null && stage2RippleLights.Length > 0)
                {
                    StartCoroutine(RollingBlackoutRoutine());
                }
                AudioManager.Instance?.PlayBunkerMetalGroanAtPoint(new Vector3(0f, 2.4f, 9f), 0.72f, 28f);
            }

            if (count >= 3 && _currentStage < 3)
            {
                if (stage3AlarmLights != null)
                {
                    for (int i = 0; i < stage3AlarmLights.Length; i++)
                    {
                        if (stage3AlarmLights[i] != null)
                        {
                            stage3AlarmLights[i].SetOverrideColorAndPulse(new Color(1.0f, 0.12f, 0.08f), 4.6f, 0.22f);
                        }
                    }
                }
                if (steamSystems != null && _steamBaseRates != null)
                {
                    for (int i = 0; i < steamSystems.Length && i < _steamBaseRates.Length; i++)
                    {
                        if (steamSystems[i] != null)
                        {
                            var em = steamSystems[i].emission;
                            em.rateOverTime = _steamBaseRates[i] * 2.8f;
                        }
                    }
                }
                if (exitGreenBeacon != null)
                {
                    exitGreenBeacon.intensity = 18.0f;
                    exitGreenBeacon.range = 14.0f;
                }
                _alarmSlamTimer = 2.5f;
            }

            _currentStage = count;
        }

        private IEnumerator RollingBlackoutRoutine()
        {
            for (int i = 0; i < stage2RippleLights.Length; i++)
            {
                if (stage2RippleLights[i] != null)
                {
                    stage2RippleLights[i].TriggerBlackout(0.55f);
                }
                yield return new WaitForSeconds(0.32f);
            }
        }

        private void TickBehindYouParanoia()
        {
            if (_behindYouFired) return;
            if (_stalker != null && _stalker.CurrentState == StalkerState.Chase) return;

            if (_player == null)
            {
                GameObject p = GameObject.FindWithTag("Player");
                if (p != null) _player = p.transform;
                else return;
            }

            if (!_behindYouArmed)
            {
                if (powerPanelTransform != null && Vector3.Distance(_player.position, powerPanelTransform.position) < 3.4f)
                {
                    _behindYouArmed = true;
                    _inspectedTarget = powerPanelTransform;
                }
                else if (keycardDoorTransform != null && Vector3.Distance(_player.position, keycardDoorTransform.position) < 3.4f)
                {
                    _behindYouArmed = true;
                    _inspectedTarget = keycardDoorTransform;
                }
                return;
            }

            if (_inspectedTarget == null) return;
            Vector3 toTarget = _inspectedTarget.position - _player.position;
            toTarget.y = 0f;
            Vector3 fwd = _player.forward;
            fwd.y = 0f;
            if (toTarget.sqrMagnitude < 0.01f || fwd.sqrMagnitude < 0.01f) return;

            float angle = Vector3.Angle(fwd.normalized, toTarget.normalized);
            if (angle > 120f)
            {
                _behindYouFired = true;
                Vector3 cuePos = _player.position - fwd.normalized * 3.8f + Vector3.up * 0.8f;
                AudioManager.Instance?.PlayDistantFootstepAtPoint(cuePos, 0.56f, 16f);
                AudioManager.Instance?.SuppressPlayerFootsteps(2.5f);
            }
        }

        private void AutoResolve()
        {
            if (shiftPropSign == null) shiftPropSign = GameObject.Find("Hub_WetFloorSign")?.transform;
            if (shiftPropBarrel == null) shiftPropBarrel = GameObject.Find("Hub_Barrel_SE2")?.transform;
            if (stage1Lamp == null) stage1Lamp = GameObject.Find("Light_WestCorridor_Door")?.GetComponent<LightFlicker>();
            if (powerPanelAmberLight == null) powerPanelAmberLight = GameObject.Find("Light_PowerPanel_Amber")?.GetComponent<LightFlicker>();
            if (exitGreenBeacon == null) exitGreenBeacon = GameObject.Find("Light_ExitAirlock_Green")?.GetComponent<Light>();
            if (powerPanelTransform == null) powerPanelTransform = GameObject.Find("PowerPanel")?.transform;
            if (keycardDoorTransform == null) keycardDoorTransform = GameObject.Find("KeycardDoor")?.transform;
        }

        private void CacheBaselines()
        {
            if (shiftPropSign != null) { _signBasePos = shiftPropSign.position; _signBaseRot = shiftPropSign.rotation; }
            if (shiftPropBarrel != null) { _barrelBasePos = shiftPropBarrel.position; _barrelBaseRot = shiftPropBarrel.rotation; }
            if (steamSystems != null)
            {
                _steamBaseRates = new float[steamSystems.Length];
                for (int i = 0; i < steamSystems.Length; i++)
                {
                    _steamBaseRates[i] = steamSystems[i] != null ? steamSystems[i].emission.rateOverTime.constant : 0f;
                }
            }
        }
    }
}
