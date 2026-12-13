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
        [Tooltip("Turn with the hand (fixed to it, straight and facing you when the controller is held straight) instead of always turning to the eyes.")]
        public bool turnWithHand;
        [Tooltip("With turnWithHand: offset from the hand in the hand's own space (x right, y up, z forward), in metres.")]
        public Vector3 handOffset = new Vector3(0f, 0.12f, 0.08f);
        [Tooltip("With turnWithHand: how the panel leans compared with the controller. A relaxed grip points the controller up a bit, so this tips the panel forward the same amount to look straight.")]
        public Vector3 handTilt = new Vector3(40f, 0f, 0f);

        static Transform Eyes()
        {
            var p = GorillaLocomotion.Player.Instance;
            if (p != null && p.headCollider != null) return p.headCollider.transform; // also in third person
            return Camera.main != null ? Camera.main.transform : null;
        }

        void LateUpdate()
        {
            if (turnWithHand && anchor != null)
            {
                // Rigidly on the hand: moves and turns with it, like holding a card.
                float hs = anchor.lossyScale.y;
                var frame = anchor.rotation * Quaternion.Euler(handTilt);
                transform.rotation = frame;
                transform.position = anchor.position + frame * handOffset * hs;
                return;
            }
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
