using UnityEngine;

namespace GuessWhoFarted
{
    /// <summary>A trigger across a lane: tells its <see cref="CourseTimer"/> when the player goes through.</summary>
    public class CourseGate : MonoBehaviour
    {
        public CourseTimer timer;
        public bool finish;

        void OnTriggerEnter(Collider other)
        {
            var rb = other.attachedRigidbody;
            if (timer == null || rb == null || rb.GetComponent<GorillaLocomotion.Player>() == null) return;
            if (other != rb.GetComponent<GorillaLocomotion.Player>().bodyCollider) return; // count the body once, not every hand
            timer.Gate(finish);
        }
    }
}
