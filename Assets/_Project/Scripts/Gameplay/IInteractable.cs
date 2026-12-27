using UnityEngine;

namespace DeadSignal.Gameplay
{
    /// <summary>
    /// Contract for world objects that the player can target and interact with using E.
    /// </summary>
    public interface IInteractable
    {
        string GetPrompt();
        void Interact(GameObject interactor);
    }
}
