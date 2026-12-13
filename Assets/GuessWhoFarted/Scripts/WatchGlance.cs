using UnityEngine;

namespace GuessWhoFarted
{
    /// <summary>
    /// The wrist watch's screen only lights up when you lift your wrist and look at it (close to
    /// your eyes and turned towards them), like a smartwatch.
    /// </summary>
    public class WatchGlance : MonoBehaviour
    {
        [Tooltip("The lit screen with the stats (hidden when you are not looking).")]
        public GameObject screen;
        public float maxDistance = 0.6f;
        [Tooltip("How far the watch face may be turned away from your eyes, in degrees.")]
        public float maxAngle = 50f;

        void LateUpdate()
        {
            if (screen == null) return;
            var p = GorillaLocomotion.Player.Instance;
            Transform eyes = p != null && p.headCollider != null ? p.headCollider.transform : (Camera.main != null ? Camera.main.transform : null);
            if (eyes == null) return;
            Vector3 toEyes = eyes.position - transform.position;
            float scale = Mathf.Max(0.0001f, transform.lossyScale.y / Mathf.Max(0.0001f, transform.localScale.y));
            // The face looks out along -forward (the side you read).
            bool looking = toEyes.magnitude < maxDistance * scale && Vector3.Angle(-transform.forward, toEyes) < maxAngle;
            if (screen.activeSelf != looking) screen.SetActive(looking);
        }
    }
}
