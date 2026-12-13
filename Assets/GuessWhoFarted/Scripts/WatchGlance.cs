using UnityEngine;

namespace GuessWhoFarted
{
    // Position after hand tracking and IK so the band follows the visible wrist.
    [DefaultExecutionOrder(100)]
    public class WatchGlance : MonoBehaviour
    {
        public GameObject screen;
        public float maxDistance = 0.6f;
        public float maxAngle = 50f;

        // Local +X follows the fingers. Local -Z points out of the glass.
        static readonly Quaternion Mount = Quaternion.Euler(65f, 90f, 180f);
        Transform studentWrist, teacherWrist;

        void Awake()
        {
            var rig = GetComponentInParent<PlayerRig>();
            studentWrist = rig.studentBody.GetComponent<GorillaHands>().left.wrist;
            teacherWrist = rig.teacherBody.GetComponent<GorillaHands>().left.wrist;
            screen.SetActive(false);
        }

        void LateUpdate()
        {
            var wrist = studentWrist.gameObject.activeInHierarchy ? studentWrist : teacherWrist;
            // The local X axis of the strap runs along the forearm. Keep the
            // hand's twist but remove wrist flexion so the band cannot lift off.
            var forearm = wrist.parent;
            var axis = (wrist.position - forearm.position).normalized;
            var handFrame = transform.parent.rotation * Mount;
            var rotation = Quaternion.FromToRotation(handFrame * Vector3.right, axis) * handFrame;

            // The band is centred 96 mm behind the face in the watch mesh.
            // Fit to the tapered section just above the wrist in the sloth rig.
            const float bandDepth = 0.096f;
            const float wristInset = 0.124f;
            float scale = transform.parent.lossyScale.y;
            float armScale = forearm.lossyScale.y;
            float watchScale = 0.94f * armScale;
            var center = wrist.position - axis * (wristInset * armScale);
            transform.localScale = Vector3.one * (watchScale / scale);
            transform.SetPositionAndRotation(center - rotation * Vector3.forward * (bandDepth * watchScale), rotation);

            var player = GorillaLocomotion.Player.Instance;
            if (player == null || player.headCollider == null) return;
            var eyes = player.headCollider.transform;
            var toEyes = eyes.position - transform.position;
            bool looking = toEyes.magnitude < maxDistance * scale
                && Vector3.Angle(-transform.forward, toEyes) < maxAngle
                && Vector3.Angle(eyes.forward, -toEyes) < 48f;
            if (screen.activeSelf != looking) screen.SetActive(looking);
        }
    }
}
