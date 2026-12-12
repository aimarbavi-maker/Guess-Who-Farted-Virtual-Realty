using UnityEngine;

namespace GuessWhoFarted
{
    /// <summary>
    /// The player's own legless body (Gorilla Tag style): the torso hangs under the head
    /// and turns with where the player looks. The hands are the separate hand models.
    /// </summary>
    public class AvatarBody : MonoBehaviour
    {
        public Transform head;
        [Tooltip("Height from the body's root to the eyes, in metres.")]
        public float eyeHeight = 1.3f;
        [Tooltip("How far the torso sits behind the eyes.")]
        public float backOffset = 0.08f;
        public float turnSpeed = 6f;

        float yaw;

        void OnEnable()
        {
            if (head != null) yaw = head.eulerAngles.y;
        }

        void LateUpdate()
        {
            if (head == null) return;
            Vector3 flatForward = Vector3.ProjectOnPlane(head.forward, Vector3.up);
            if (flatForward.sqrMagnitude > 0.001f)
                yaw = Mathf.LerpAngle(yaw, Quaternion.LookRotation(flatForward).eulerAngles.y, 1f - Mathf.Exp(-turnSpeed * Time.deltaTime));
            var rotation = Quaternion.Euler(0f, yaw, 0f);
            float scale = transform.lossyScale.y; // the player's Size (test menu) scales the whole rig
            transform.SetPositionAndRotation(head.position - Vector3.up * eyeHeight * scale - rotation * Vector3.forward * backOffset * scale, rotation);
        }
    }
}
