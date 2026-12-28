using System.Collections.Generic;
using UnityEngine;

namespace PCLockdown.Environment
{
    /// <summary>
    /// Automatic sliding door triggered by any object tagged 'Player'.
    /// Put this on the door parent with a BoxCollider set to Is Trigger.
    /// </summary>
    public class SlidingDoor : MonoBehaviour
    {
        [SerializeField] private Transform leftLeaf;
        [SerializeField] private Transform rightLeaf;
        [SerializeField] private float openDistance = 1.4f;
        [SerializeField] private float slideSpeed = 4f;
        [SerializeField] private string triggerTag = "Player";

        private Vector3 leftClosedPos;
        private Vector3 rightClosedPos;
        private readonly HashSet<Collider> occupants = new HashSet<Collider>();
        private Collider sensor;

        private void Start()
        {
            sensor = GetComponent<Collider>();
            if (leftLeaf != null) leftClosedPos = leftLeaf.localPosition;
            if (rightLeaf != null) rightClosedPos = rightLeaf.localPosition;
        }

        private void Update()
        {
            // Players who are teleported away or leave the game never trigger an exit
            occupants.RemoveWhere(c => c == null || !c.enabled || !c.gameObject.activeInHierarchy || !c.bounds.Intersects(sensor.bounds));
            bool shouldOpen = occupants.Count > 0;
            if (leftLeaf != null)
            {
                Vector3 target = shouldOpen ? leftClosedPos + Vector3.left * openDistance : leftClosedPos;
                leftLeaf.localPosition = Vector3.Lerp(leftLeaf.localPosition, target, Time.deltaTime * slideSpeed);
            }
            if (rightLeaf != null)
            {
                Vector3 target = shouldOpen ? rightClosedPos + Vector3.right * openDistance : rightClosedPos;
                rightLeaf.localPosition = Vector3.Lerp(rightLeaf.localPosition, target, Time.deltaTime * slideSpeed);
            }
        }

        private void OnTriggerEnter(Collider other)
        {
            if (other.CompareTag(triggerTag)) occupants.Add(other);
        }

        private void OnTriggerExit(Collider other)
        {
            occupants.Remove(other);
        }
    }
}
