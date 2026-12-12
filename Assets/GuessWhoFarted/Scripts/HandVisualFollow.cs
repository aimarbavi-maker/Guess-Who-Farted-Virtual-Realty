using UnityEngine;

namespace GuessWhoFarted
{
    /// <summary>
    /// GorillaLocomotion only moves the hand followers (position). This turns the visible hand
    /// with the real controller so it points where the player's hand points.
    /// </summary>
    public class HandVisualFollow : MonoBehaviour
    {
        public Transform controller;
        public Vector3 rotationOffset;

        void LateUpdate()
        {
            if (controller != null) transform.rotation = controller.rotation * Quaternion.Euler(rotationOffset);
        }
    }
}
