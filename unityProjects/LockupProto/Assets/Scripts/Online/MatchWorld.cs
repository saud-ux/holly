using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using PCLockdown.Core;
using PCLockdown.PCBuilding;

namespace PCLockdown.Online
{
    /// <summary>
    /// Every object a match can change, numbered the same way on every device. The scene is searched, so a new
    /// station or part placed in it takes part without being registered anywhere.
    /// </summary>
    public class MatchWorld
    {
        private readonly List<IInteractable> interactables = new List<IInteractable>();
        private readonly List<PCPartItem> parts;
        private readonly List<PCWorkbench> benches;

        public List<ServerRackDelivery> Racks { get; }
        /// <summary>Loose parts, followed by the finished PC of each bench.</summary>
        public int PartCount => parts.Count + benches.Count;
        public int LoosePartCount => parts.Count;
        public IReadOnlyList<PCWorkbench> Benches => benches;
        /// <summary>Differs between devices that run another version of the game or have another scene.</summary>
        public int Fingerprint { get; } = 17;

        public MatchWorld()
        {
            foreach (char c in PCPanicConfig.Version) Fingerprint = unchecked(Fingerprint * 31 + c);
            var found = UnityEngine.Object.FindObjectsByType<MonoBehaviour>(FindObjectsInactive.Include)
                .Where(b => b is IInteractable)
                .Select(b => (key: $"{ScenePath(b.transform)}:{b.GetType().Name}", item: b))
                .OrderBy(entry => entry.key, StringComparer.Ordinal);
            foreach (var entry in found)
            {
                interactables.Add((IInteractable)entry.item);
                foreach (char c in entry.key) Fingerprint = unchecked(Fingerprint * 31 + c);
            }
            parts = interactables.OfType<PCPartItem>().ToList();
            benches = interactables.OfType<PCWorkbench>().ToList();
            Racks = interactables.OfType<ServerRackDelivery>().ToList();
        }

        private static string ScenePath(Transform t)
        {
            return t.parent == null ? t.name : $"{ScenePath(t.parent)}/{t.GetSiblingIndex():000}{t.name}";
        }

        public PCPartItem PartAt(int index)
        {
            return index < parts.Count ? parts[index] : benches[index - parts.Count].CompletedPC;
        }

        public int IndexOf(IInteractable target)
        {
            int index = interactables.IndexOf(target);
            if (index >= 0) return index;
            int bench = benches.FindIndex(b => b.CompletedPC != null && ReferenceEquals(b.CompletedPC, target));
            return bench >= 0 ? interactables.Count + bench : -1;
        }

        public IInteractable InteractableAt(int index)
        {
            if (index < interactables.Count) return interactables[index];
            int bench = index - interactables.Count;
            return bench < benches.Count && benches[bench].CompletedPC != null ? benches[bench].CompletedPC : null;
        }

        /// <summary>Reads where a part is on the host.</summary>
        public PartState Capture(int index, Func<PCPartItem, int> holderOf)
        {
            PCPartItem part = PartAt(index);
            if (part == null) return default;
            if (part.IsHeld) return new PartState { place = PartPlace.Held, owner = (byte)holderOf(part) };
            if (part.IsInstalled)
            {
                for (int b = 0; b < benches.Count; b++)
                {
                    int slot = benches[b].SlotOf(part);
                    if (slot >= 0) return new PartState { place = PartPlace.Installed, owner = (byte)b, benchSlot = (byte)slot };
                }
            }
            return new PartState { place = PartPlace.World, position = part.transform.position, rotation = part.transform.rotation };
        }

        /// <summary>Puts a part where the host says it is. Returns false when its holder has not appeared here yet.</summary>
        public bool Show(int index, PartState state, PlayerInteractor localPlayer, int localSlot, Func<int, Transform> handOf)
        {
            PCPartItem part = PartAt(index);
            if (part == null) return true;

            Transform hand = null;
            bool isMine = state.owner == localSlot;
            if (state.place == PartPlace.Held)
            {
                hand = isMine ? localPlayer.HandAttachPoint : handOf(state.owner);
                if (hand == null) return false;
            }

            foreach (PCWorkbench bench in benches) bench.TakeOut(part);
            if (localPlayer.HeldItem == part) localPlayer.ReleaseHeldItem();

            switch (state.place)
            {
                case PartPlace.None:
                    if (index >= parts.Count) benches[index - parts.Count].RemoveCompletedPC();
                    break;
                case PartPlace.World:
                    part.ShowAt(state.position, state.rotation);
                    break;
                case PartPlace.Held:
                    part.OnPickedUp(hand);
                    if (isMine) localPlayer.ShowHeldItem(part);
                    break;
                case PartPlace.Installed:
                    benches[state.owner].Slots[state.benchSlot].TryInstall(part);
                    break;
            }
            return true;
        }
    }
}
