using System.Collections.Generic;
using UnityEngine;
using PCLockdown.Core;

namespace PCLockdown.PCBuilding
{
    /// <summary>
    /// Workshop assembly table. Installs parts in exact slot order and lets a saboteur pull out the last part.
    /// When all slots are filled, spawns a CompletedPC item ready to be carried to the Server Room.
    /// </summary>
    public class PCWorkbench : MonoBehaviour, IInteractable
    {
        [Header("Ordered Assembly Slots")]
        [SerializeField] private List<AssemblySlot> orderedSlots = new List<AssemblySlot>();

        [Header("Output Completed PC")]
        [SerializeField] private GameObject completedPCPrefab;
        [SerializeField] private Transform outputSpawnPoint;

        [Header("Optional Visuals")]
        [SerializeField] private GameObject completionLight;

        private bool isCompleted = false;

        public AssemblySlot GetNextEmptySlot()
        {
            foreach (var slot in orderedSlots)
            {
                if (!slot.IsFilled) return slot;
            }
            return null;
        }

        public AssemblySlot GetLastFilledSlot()
        {
            for (int i = orderedSlots.Count - 1; i >= 0; i--)
            {
                if (orderedSlots[i].IsFilled) return orderedSlots[i];
            }
            return null;
        }

        public string GetPrompt()
        {
            if (isCompleted) return "PC Build Complete — Deliver to Server Room";
            AssemblySlot next = GetNextEmptySlot();
            return next != null ? $"[E] Install {next.RequiredType}" : "Ready";
        }

        public bool CanInteract(PlayerInteractor interactor)
        {
            if (isCompleted) return false;

            // Technician installing the next required part
            if (interactor.IsHoldingItem)
            {
                AssemblySlot next = GetNextEmptySlot();
                return next != null && interactor.HeldItem.PartType == next.RequiredType;
            }

            // Saboteur removing the last installed part
            if (interactor.IsSaboteur && GetLastFilledSlot() != null)
            {
                return true;
            }

            return false;
        }

        public void Interact(PlayerInteractor interactor)
        {
            if (interactor.IsHoldingItem)
            {
                AssemblySlot next = GetNextEmptySlot();
                if (next != null && interactor.HeldItem.PartType == next.RequiredType)
                {
                    PCPartItem part = interactor.ReleaseHeldItem();
                    next.TryInstall(part);
                    CheckCompletion();
                }
            }
            else if (interactor.IsSaboteur)
            {
                AssemblySlot last = GetLastFilledSlot();
                if (last != null)
                {
                    PCPartItem removed = last.RemovePart();
                    removed.OnDropped(transform.position + transform.forward * 1.2f + Vector3.up * 1f);
                    Debug.Log($"[PCWorkbench] Saboteur removed {removed.PartType}!");
                }
            }
        }

        private void CheckCompletion()
        {
            if (GetNextEmptySlot() != null) return;

            isCompleted = true;
            bool hasFaultyPart = false;
            foreach (var slot in orderedSlots)
            {
                if (slot.IsFaulty) hasFaultyPart = true;
            }

            if (completionLight != null) completionLight.SetActive(true);

            if (completedPCPrefab != null && outputSpawnPoint != null)
            {
                GameObject pcObj = Instantiate(completedPCPrefab, outputSpawnPoint.position, outputSpawnPoint.rotation);
                PCPartItem pcItem = pcObj.GetComponent<PCPartItem>();
                if (pcItem != null) pcItem.SetFaulty(hasFaultyPart);
            }

            Debug.Log($"[PCWorkbench] Build complete! Faulty part inside: {hasFaultyPart}");
        }
    }
}
