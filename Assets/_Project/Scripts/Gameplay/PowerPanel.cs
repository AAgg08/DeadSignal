using UnityEngine;
using DeadSignal.Audio;
using DeadSignal.Core;
using DeadSignal.Horror;

namespace DeadSignal.Gameplay
{
    /// <summary>
    /// Main Hub Auxiliary Power Panel. Installs held Power Cells (0/3 -> 3/3),
    /// flips indicator bulbs, emits 24m PowerCell noise, triggers surge flicker, and unlocks ExitDoor.
    /// </summary>
    public class PowerPanel : MonoBehaviour, IInteractable
    {
        [Header("References")]
        [SerializeField, Tooltip("ExitDoor unlocked when 3/3 cells are installed.")]
        private ExitDoor exitDoor;

        [SerializeField, Tooltip("3 indicator bulb MeshRenderers (Crimson -> Cyan/Green).")]
        private MeshRenderer[] indicatorBulbs;

        [SerializeField, Tooltip("Material used for empty power cell slots.")]
        private Material emptyBulbMaterial;

        [SerializeField, Tooltip("Material used for installed power cell slots.")]
        private Material installedBulbMaterial;

        [SerializeField, Tooltip("Optional lights surged/flickered when restoring full power.")]
        private LightFlicker[] surgeLights;

        [Header("Settings")]
        [SerializeField, Tooltip("Total Power Cells required to unlock the Exit Airlock.")]
        private int requiredCells = 3;

        [SerializeField, Tooltip("Noise radius emitted each time a cell is installed.")]
        private float installNoiseRadius = 24.0f;

        private int _installedCount;
        private GameObject _player;

        public int InstalledCount => _installedCount;
        public int RequiredCells => requiredCells;
        public bool IsRestored => _installedCount >= requiredCells;

        private void Awake()
        {
            RefreshBulbs();
        }

        public string GetPrompt()
        {
            if (IsRestored)
            {
                return "[Power Restored \u2014 Exit Unlocked]";
            }

            if (_player == null)
            {
                _player = GameObject.FindWithTag("Player");
            }

            PlayerInventory inv = _player != null ? _player.GetComponent<PlayerInventory>() : null;
            int held = inv != null ? inv.PowerCellsHeld : 0;

            return held > 0
                ? $"[E] Install Power Cell ({_installedCount}/{requiredCells})"
                : $"[E] Power Panel ({_installedCount}/{requiredCells}) \u2014 Need Power Cell";
        }

        public void Interact(GameObject interactor)
        {
            if (IsRestored || interactor == null)
            {
                return;
            }

            _player = interactor;
            PlayerInventory inv = interactor.GetComponent<PlayerInventory>();
            if (inv == null || !inv.TryConsumePowerCellForInstall())
            {
                AudioManager.Instance?.PlayLockerLatch(0.45f);
                return;
            }

            _installedCount++;
            RefreshBulbs();

            AudioManager.Instance?.PlayPowerCellChime(0.9f);
            GameEvents.EmitNoise(transform.position, installNoiseRadius, NoiseType.PowerCell);
            GameEvents.EmitPowerCellInstalled(_installedCount);
            GameEvents.EmitCameraImpulse(0.032f, 0.20f);
            GameEvents.EmitToast(IsRestored ? "AIRLOCK UNSEALED \u2014 ESCAPE" : $"POWER CELL INSTALLED ({_installedCount}/{requiredCells})");

            // Subtle 0.15s power-surge dip + spark burst on EVERY cell install
            if (surgeLights != null)
            {
                float dipDur = IsRestored ? 0.55f : 0.15f;
                for (int i = 0; i < surgeLights.Length; i++)
                {
                    if (surgeLights[i] != null)
                    {
                        surgeLights[i].TriggerBlackout(dipDur);
                    }
                }
            }
            SparkBurstController[] sparks = FindObjectsByType<SparkBurstController>(FindObjectsSortMode.None);
            for (int i = 0; i < sparks.Length; i++)
            {
                if (sparks[i] != null && Vector3.Distance(sparks[i].transform.position, transform.position) < 12f)
                {
                    sparks[i].TriggerBurst();
                }
            }

            if (IsRestored && exitDoor != null)
            {
                exitDoor.Unlock();
            }
        }

        private void RefreshBulbs()
        {
            if (indicatorBulbs == null)
            {
                return;
            }

            for (int i = 0; i < indicatorBulbs.Length; i++)
            {
                if (indicatorBulbs[i] == null)
                {
                    continue;
                }

                bool lit = i < _installedCount;
                Material target = lit ? installedBulbMaterial : emptyBulbMaterial;
                if (target != null)
                {
                    indicatorBulbs[i].sharedMaterial = target;
                }
            }
        }
    }
}
