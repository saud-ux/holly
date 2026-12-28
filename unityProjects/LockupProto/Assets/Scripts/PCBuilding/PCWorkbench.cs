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

        [Tooltip("Where the finished PC appears when no output spawn point is assigned (local to the bench).")]
        [SerializeField] private Vector3 defaultOutputOffset = new Vector3(0f, 0.92f, 0f);

        private bool isCompleted = false;

        public IReadOnlyList<AssemblySlot> Slots => orderedSlots;
        /// <summary>The finished PC from this bench until it is delivered.</summary>
        public PCPartItem CompletedPC { get; private set; }

        private void Awake()
        {
            GameManager.OnMatchReset += ClearBench;
        }

        private void OnDestroy()
        {
            GameManager.OnMatchReset -= ClearBench;
        }

        /// <summary>Empties the slots so the bench can be used again.</summary>
        private void ClearBench()
        {
            foreach (var slot in orderedSlots) slot.RemovePart();
            isCompleted = false;
            CompletedPC = null;
            if (completionLight != null) completionLight.SetActive(false);
        }

        /// <summary>A faulty PC was rejected: its parts go back, repaired, and must be assembled again.</summary>
        public void RestartBuild()
        {
            foreach (var slot in orderedSlots)
            {
                if (slot.IsFilled) slot.InstalledPart.ResetToStart();
            }
            ClearBench();
        }

        public int SlotOf(PCPartItem part)
        {
            return orderedSlots.FindIndex(slot => slot.InstalledPart == part);
        }

        /// <summary>Frees the slot a part is in, if it is in one of these.</summary>
        public void TakeOut(PCPartItem part)
        {
            int slot = SlotOf(part);
            if (slot >= 0) orderedSlots[slot].RemovePart();
        }

        public void RemoveCompletedPC()
        {
            if (CompletedPC != null) Destroy(CompletedPC.gameObject);
            CompletedPC = null;
        }

        /// <summary>Brings the bench in line with slots filled by the host. Returns true when a finished PC appeared.</summary>
        public bool RefreshFromSlots()
        {
            bool isFull = GetNextEmptySlot() == null;
            if (isFull == isCompleted) return false;
            isCompleted = isFull;
            if (completionLight != null) completionLight.SetActive(isFull);
            if (isFull) SpawnCompletedPC(false);
            return isFull;
        }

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

            SpawnCompletedPC(hasFaultyPart);

            Debug.Log($"[PCWorkbench] Build complete! Faulty part inside: {hasFaultyPart}");
        }

        private void SpawnCompletedPC(bool faulty)
        {
            Vector3 pos = outputSpawnPoint != null ? outputSpawnPoint.position : transform.TransformPoint(defaultOutputOffset);
            Quaternion rot = outputSpawnPoint != null ? outputSpawnPoint.rotation : transform.rotation;

            // Without a dedicated prefab, the installed case stands in for the finished PC.
            GameObject source = completedPCPrefab;
            Vector3 scale = source != null ? source.transform.localScale : Vector3.one;
            if (source == null)
            {
                AssemblySlot caseSlot = orderedSlots.Find(s => s.RequiredType == PCPartType.Case) ?? orderedSlots[0];
                source = caseSlot.InstalledPart.gameObject;
                scale = source.transform.lossyScale;
            }

            GameObject pcObj = Instantiate(source, pos, rot);
            pcObj.name = "CompletedPC";
            pcObj.transform.localScale = scale;
            PCPartItem pcItem = pcObj.GetComponent<PCPartItem>();
            if (pcItem == null) pcItem = pcObj.AddComponent<PCPartItem>();
            pcItem.MakeCompletedPC(this, faulty);
            CompletedPC = pcItem;

            // The loose parts are now inside the finished PC
            foreach (var slot in orderedSlots) slot.InstalledPart.gameObject.SetActive(false);
        }
    }
}
