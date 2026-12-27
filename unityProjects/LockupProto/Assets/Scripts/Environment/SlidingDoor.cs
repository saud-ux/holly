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
        private int occupants = 0;

        private void Start()
        {
            if (leftLeaf != null) leftClosedPos = leftLeaf.localPosition;
            if (rightLeaf != null) rightClosedPos = rightLeaf.localPosition;
        }

        private void Update()
        {
            bool shouldOpen = occupants > 0;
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
            if (other.CompareTag(triggerTag)) occupants++;
        }

        private void OnTriggerExit(Collider other)
        {
            if (other.CompareTag(triggerTag)) occupants = Mathf.Max(0, occupants - 1);
        }
    }
}
