using UnityEngine;

namespace GuessWhoFarted
{
    /// <summary>
    /// Trampoline / bouncy castle: when the player lands on it (body or hands), they are thrown up.
    /// The hands count too, because a legless player touches the surface with their hands while the
    /// body stays high above it.
    /// </summary>
    [RequireComponent(typeof(BoxCollider))]
    public class Bouncer : MonoBehaviour
    {
        public float bounceSpeed = 9f;
        float nextBounce;
        BoxCollider zone;

        void Awake() => zone = GetComponent<BoxCollider>();

        void OnTriggerEnter(Collider other) => Bounce(other.attachedRigidbody);
        void OnTriggerStay(Collider other) => Bounce(other.attachedRigidbody);

        void Update()
        {
            var player = GorillaLocomotion.Player.Instance;
            if (player == null || zone == null) return;
            var bounds = zone.bounds;
            bounds.Expand(0.15f);
            bool hand = (player.wasLeftHandTouching && player.leftHandFollower != null && bounds.Contains(player.leftHandFollower.position))
                     || (player.wasRightHandTouching && player.rightHandFollower != null && bounds.Contains(player.rightHandFollower.position));
            if (hand) Bounce(player.GetComponent<Rigidbody>());
        }

        void Bounce(Rigidbody body)
        {
            if (body == null || Time.time < nextBounce) return;
            var player = GorillaLocomotion.Player.Instance;
            if (player == null || body.gameObject != player.gameObject) return;
            var v = body.linearVelocity;
            if (v.y > 1f) return; // already going up
            nextBounce = Time.time + 0.3f;
            body.linearVelocity = new Vector3(v.x, bounceSpeed * player.transform.lossyScale.y, v.z);
            Sfx.PlayAt(Sfx.Click, body.position, 0.4f);
        }
    }
}
