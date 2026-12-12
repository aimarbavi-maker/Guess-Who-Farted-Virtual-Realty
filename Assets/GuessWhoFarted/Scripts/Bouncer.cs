using UnityEngine;

namespace GuessWhoFarted
{
    /// <summary>Trampoline / bouncy castle: when the player's body drops onto it, they are thrown up.</summary>
    [RequireComponent(typeof(BoxCollider))]
    public class Bouncer : MonoBehaviour
    {
        public float bounceSpeed = 9f;
        float nextBounce;

        void OnTriggerEnter(Collider other) => Bounce(other);
        void OnTriggerStay(Collider other) => Bounce(other);

        void Bounce(Collider other)
        {
            var body = other.attachedRigidbody;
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
