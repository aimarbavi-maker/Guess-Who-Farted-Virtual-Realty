using UnityEngine;

namespace GuessWhoFarted
{
    /// <summary>
    /// Keeps a hand-held panel turned toward the player's eyes so it is always readable.
    /// With an anchor (the gorilla hand), it also floats straight above that hand, whatever way the
    /// controller is turned.
    /// </summary>
    public class FaceHead : MonoBehaviour
    {
        public Transform anchor;
        [Tooltip("How far above the anchor, in metres (scaled with the player).")]
        public float above = 0.3f;
        [Tooltip("How far towards the eyes from the anchor, in metres (scaled with the player).")]
        public float towardsHead = 0f;

        static Transform Eyes()
        {
            var p = GorillaLocomotion.Player.Instance;
            if (p != null && p.headCollider != null) return p.headCollider.transform; // also in third person
            return Camera.main != null ? Camera.main.transform : null;
        }

        void LateUpdate()
        {
            var eyes = Eyes();
            if (eyes == null) return;
            if (anchor != null)
            {
                float s = anchor.lossyScale.y;
                Vector3 toHead = Vector3.ProjectOnPlane(eyes.position - anchor.position, Vector3.up);
                transform.position = anchor.position + Vector3.up * above * s + (toHead.sqrMagnitude > 0.0001f ? toHead.normalized * towardsHead * s : Vector3.zero);
            }
            Vector3 away = transform.position - eyes.position;
            if (away.sqrMagnitude > 0.0001f)
                transform.rotation = Quaternion.LookRotation(away, Vector3.up);
        }
    }
}
