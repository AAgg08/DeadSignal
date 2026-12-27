using System;
using UnityEngine;
using DeadSignal.Core;

namespace DeadSignal.Gameplay
{
    public enum KeyItemType
    {
        Keycard = 0,
        Crowbar = 1
    }

    /// <summary>
    /// Tracks player escape progression inventory on Player_Rig.
    /// </summary>
    public class PlayerInventory : MonoBehaviour
    {
        public int PowerCellsHeld { get; private set; }
        public int PowerCellsInstalled { get; private set; }
        public bool HasKeycard { get; private set; }
        public bool HasCrowbar { get; private set; }

        public event Action OnInventoryChanged;

        private void OnEnable()
        {
            GameEvents.OnGameRestarted += ResetInventory;
        }

        private void OnDisable()
        {
            GameEvents.OnGameRestarted -= ResetInventory;
        }

        public void AddPowerCell()
        {
            PowerCellsHeld++;
            OnInventoryChanged?.Invoke();
            GameEvents.EmitPowerCellCollected(PowerCellsHeld + PowerCellsInstalled);
        }

        public bool TryConsumePowerCellForInstall()
        {
            if (PowerCellsHeld <= 0)
            {
                return false;
            }

            PowerCellsHeld--;
            PowerCellsInstalled++;
            OnInventoryChanged?.Invoke();
            return true;
        }

        public void AddKeyItem(KeyItemType itemType)
        {
            if (itemType == KeyItemType.Keycard)
            {
                HasKeycard = true;
            }
            else if (itemType == KeyItemType.Crowbar)
            {
                HasCrowbar = true;
            }
            OnInventoryChanged?.Invoke();
        }

        public bool HasKeyItem(KeyItemType itemType)
        {
            return itemType == KeyItemType.Keycard ? HasKeycard : HasCrowbar;
        }

        public void ResetInventory()
        {
            PowerCellsHeld = 0;
            PowerCellsInstalled = 0;
            HasKeycard = false;
            HasCrowbar = false;
            OnInventoryChanged?.Invoke();
        }
    }
}
