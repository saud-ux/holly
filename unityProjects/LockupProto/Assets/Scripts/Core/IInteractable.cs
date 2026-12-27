using UnityEngine;

namespace PCLockdown.Core
{
    /// <summary>
    /// Interface implemented by any object a player can interact with (parts, workbenches, doors, breakers, alarm).
    /// </summary>
    public interface IInteractable
    {
        string GetPrompt();
        bool CanInteract(PlayerInteractor interactor);
        void Interact(PlayerInteractor interactor);
    }
}
