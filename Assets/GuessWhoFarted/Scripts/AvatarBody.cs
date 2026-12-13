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
        [Tooltip("The model's head bone: turned by the neck to where you look.")]
        public Transform headBone;
        [Tooltip("How far you can turn your head (degrees) before the body turns with it.")]
        public float neckYawLimit = 50f;
        public float neckPitchLimit = 45f;

        float yaw;
        Quaternion headRest; // the head bone's rotation relative to the body when looking straight ahead
        bool hasRest;

        void OnEnable()
        {
            if (head != null) yaw = FlatYaw(head.forward, yaw);
        }

        static float FlatYaw(Vector3 forward, float fallback)
        {
            Vector3 flat = Vector3.ProjectOnPlane(forward, Vector3.up);
            return flat.sqrMagnitude > 0.001f ? Quaternion.LookRotation(flat).eulerAngles.y : fallback;
        }

        void LateUpdate()
        {
            if (head == null) return;
            if (headBone != null && !hasRest) { headRest = Quaternion.Inverse(transform.rotation) * headBone.rotation; hasRest = true; }

            // Neck: the head turns on its own; the body only turns when the head goes past the limit
            // (then it keeps the head at the limit), and slowly lines up again while you move.
            float lookYaw = FlatYaw(head.forward, yaw);
            float delta = Mathf.DeltaAngle(yaw, lookYaw);
            float target = yaw;
            if (Mathf.Abs(delta) > neckYawLimit) target = lookYaw - Mathf.Sign(delta) * neckYawLimit;
            yaw = Mathf.LerpAngle(yaw, target, 1f - Mathf.Exp(-turnSpeed * 2f * Time.deltaTime));
            var rotation = Quaternion.Euler(0f, yaw, 0f);
            float scale = transform.lossyScale.y; // the player's Size (test menu) scales the whole rig
            transform.SetPositionAndRotation(head.position - Vector3.up * eyeHeight * scale - rotation * Vector3.forward * backOffset * scale, rotation);

            if (headBone != null)
            {
                float neckYaw = Mathf.Clamp(Mathf.DeltaAngle(yaw, lookYaw), -neckYawLimit - 10f, neckYawLimit + 10f);
                float pitch = Mathf.Clamp(Mathf.DeltaAngle(0f, head.eulerAngles.x), -neckPitchLimit, neckPitchLimit);
                headBone.rotation = rotation * Quaternion.Euler(0f, neckYaw, 0f) * Quaternion.Euler(pitch, 0f, 0f) * headRest;
            }
        }
    }
}
