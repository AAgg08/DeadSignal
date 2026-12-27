using UnityEngine;
using DeadSignal.Audio;
using DeadSignal.Core;

namespace DeadSignal.Gameplay
{
    /// <summary>
    /// Collectible key item (Keycard or Crowbar) granting progression access.
    /// </summary>
    public class KeyItemPickup : MonoBehaviour, IInteractable
    {
        [SerializeField, Tooltip("Key item type added to PlayerInventory on pickup.")]
        private KeyItemType itemType = KeyItemType.Keycard;

        [SerializeField, Tooltip("Display name shown in the interaction prompt.")]
        private string displayName = "East Lab Keycard";

        private bool _collected;

        public KeyItemType ItemType => itemType;
        public bool IsCollected => _collected;

        public string GetPrompt()
        {
            return _collected ? string.Empty : $"[E] Pick up {displayName}";
        }

        public void Interact(GameObject interactor)
        {
            if (_collected || interactor == null)
            {
                return;
            }

            PlayerInventory inv = interactor.GetComponent<PlayerInventory>();
            if (inv == null)
            {
                return;
            }

            _collected = true;
            inv.AddKeyItem(itemType);
            AudioManager.Instance?.PlayPowerCellChime(0.65f);
            GameEvents.EmitToast(itemType == KeyItemType.Keycard ? "KEYCARD ACQUIRED" : "CROWBAR ACQUIRED");
            if (itemType == KeyItemType.Crowbar) AdaptiveAudioMixer.Instance?.TriggerBark("crowbar");
            gameObject.SetActive(false);
        }
    }
}
