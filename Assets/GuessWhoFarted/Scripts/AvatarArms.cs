using UnityEngine;

namespace GuessWhoFarted
{
    /// <summary>
    /// Gorilla Tag style arms for the player's own body: each arm bone points from the shoulder to the hand
    /// and stretches so the character's hand ends where the controller is.
    /// Kenney Mini Characters have one rigid bone per arm that runs along its local X axis (left arm: -X).
    /// </summary>
    public class AvatarArms : MonoBehaviour
    {
        public Transform leftArm, rightArm;
        public Transform leftTarget, rightTarget;
        [Tooltip("Arm length (shoulder to the middle of the hand) in the bone's own units.")]
        public float armLength = 0.24f;
        [Tooltip("Where the character's hand goes, relative to the hand target.")]
        public Vector3 targetOffset = new Vector3(0f, -0.01f, 0.03f);
        public Vector2 stretchLimits = new Vector2(0.6f, 3.5f);
        [Tooltip("Arm thickness compared with the original model.")]
        public float thinness = 0.75f;

        Quaternion leftRest, rightRest;

        void Awake()
        {
            if (leftArm != null) leftRest = leftArm.localRotation;
            if (rightArm != null) rightRest = rightArm.localRotation;
        }

        void LateUpdate()
        {
            Aim(leftArm, leftRest, leftTarget, Vector3.left);
            Aim(rightArm, rightRest, rightTarget, Vector3.right);
        }

        void Aim(Transform bone, Quaternion rest, Transform target, Vector3 axis)
        {
            if (bone == null || target == null) return;
            bone.localRotation = rest;
            bone.localScale = Vector3.one;
            Vector3 to = target.TransformPoint(targetOffset) - bone.position;
            if (to.sqrMagnitude < 1e-6f) return;
            Vector3 current = bone.TransformDirection(axis);
            bone.rotation = Quaternion.FromToRotation(current, to) * bone.rotation;
            float restWorld = armLength * bone.lossyScale.x;
            float stretch = Mathf.Clamp(to.magnitude / Mathf.Max(restWorld, 1e-4f), stretchLimits.x, stretchLimits.y);
            // Long arms get thinner, like stretchy Gorilla Tag arms, so they don't fill your view.
            float thickness = Mathf.Clamp(1f / Mathf.Sqrt(stretch), 0.5f, 1f) * thinness;
            bone.localScale = new Vector3(stretch, thickness, thickness);
        }
    }
}
