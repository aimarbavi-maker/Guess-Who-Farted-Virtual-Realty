using UnityEngine;
using UnityEngine.InputSystem;

namespace GuessWhoFarted
{
    /// <summary>
    /// The player's gorilla arms and fingers.
    /// - Each frame the IK targets (Animation Rigging Two Bone IK, set up by the demo builder) are moved to the hands,
    ///   so the arms reach for the controllers.
    /// - The model has no wrist bone: every finger starts at the wrist, so turning the first bone of each finger
    ///   by the same amount turns the whole hand to match the controller.
    /// - Fingers curl with the controller: trigger = index finger, grip = the other fingers and the thumb.
    /// </summary>
    [DefaultExecutionOrder(-50)]
    public class GorillaHands : MonoBehaviour
    {
        [System.Serializable]
        public class Hand
        {
            public bool isLeft;
            [Tooltip("The hand pose to follow (the hand follower of the rig).")]
            public Transform follow;
            [Tooltip("Two Bone IK target, inside the avatar.")]
            public Transform ikTarget;
            [Tooltip("Scaled for long arms (the whole arm below it grows).")]
            public Transform upperArm;
            [Tooltip("Models with a wrist bone and one bone per finger (esti's gorilla): the wrist turns the hand, index/pinky/thumb curl.")]
            public Transform wrist;
            public Transform index1, index2, index3;
            public Transform middle1, middle2, middle3;
            public Transform pinky1, pinky2, pinky3;
            public Transform thumb1, thumb2;
            public InputActionProperty trigger;
            public InputActionProperty grip;

            [System.NonSerialized] public Transform[] roots;
            [System.NonSerialized] public Quaternion[] rootOffsets;
            [System.NonSerialized] public Transform[] curlBones;
            [System.NonSerialized] public Quaternion[] curlRest;
            [System.NonSerialized] public Vector3[] curlAxes;
            [System.NonSerialized] public int[] curlGroup; // 0 index (trigger), 1 other fingers (grip), 2 thumb (grip)
            [System.NonSerialized] public float triggerValue, gripValue;
            [System.NonSerialized] public float reachScale = 1f;
            [Tooltip("The IK elbow hint (moved every frame so the elbow points down and out).")]
            public Transform ikHint;
        }

        public Hand left = new Hand { isLeft = true };
        public Hand right = new Hand();
        [Tooltip("Where the wrist sits, in the hand pose's local space (metres).")]
        public Vector3 wristOffset = new Vector3(0f, -0.01f, -0.06f);
        [Tooltip("Extra turn of the hand compared with the controller (degrees).")]
        public Vector3 handTilt = new Vector3(15f, 0f, 0f);
        [Tooltip("How far each finger joint bends when fully pressed (degrees).")]
        public float fingerCurl = 65f;
        public float thumbCurl = 40f;
        [Tooltip("Fingers stay a little bent even when nothing is pressed.")]
        public float restCurl = 0.15f;
        public float fingerSpeed = 18f;
        [Tooltip("Open the sloth's hooked claws at rest and close all three digits on grip.")]
        public bool slothGrip;
        [Tooltip("Hand size compared with the original model (smaller hands cover less of the view).")]
        public float handScale = 0.7f;

        void Awake()
        {
            Prepare(left);
            Prepare(right);
        }

        void OnEnable() { Enable(left, true); Enable(right, true); }
        void OnDisable() { Enable(left, false); Enable(right, false); }

        static void Enable(Hand h, bool on)
        {
            foreach (var a in new[] { h.trigger.action, h.grip.action })
            {
                if (a == null) continue;
                if (on) a.Enable(); else a.Disable();
            }
        }

        // The hand's frame in the bind pose: forward = along the fingers, up = back of the hand.
        static Quaternion HandFrame(Hand h)
        {
            Vector3 forward = (h.middle2.position - h.middle1.position).normalized;
            Vector3 thumbSide = (h.index2.position - h.pinky2.position).normalized;
            Vector3 back = h.isLeft ? Vector3.Cross(forward, thumbSide) : Vector3.Cross(thumbSide, forward);
            return Quaternion.LookRotation(forward, back);
        }

        static void Prepare(Hand h)
        {
            if (h.wrist != null) { PrepareWrist(h); return; }
            if (h.middle1 == null) return;
            var frame = HandFrame(h);
            Vector3 back = frame * Vector3.up, forward = frame * Vector3.forward;
            h.roots = new[] { h.index1, h.middle1, h.pinky1, h.thumb1 };
            h.rootOffsets = new Quaternion[h.roots.Length];
            for (int i = 0; i < h.roots.Length; i++) h.rootOffsets[i] = Quaternion.Inverse(frame) * h.roots[i].rotation;

            h.curlBones = new[] { h.index1, h.index2, h.index3, h.middle1, h.middle2, h.middle3, h.pinky1, h.pinky2, h.pinky3, h.thumb1, h.thumb2 };
            h.curlGroup = new[] { 0, 0, 0, 1, 1, 1, 1, 1, 1, 2, 2 };
            h.curlRest = new Quaternion[h.curlBones.Length];
            h.curlAxes = new Vector3[h.curlBones.Length];
            // Turning about (back x forward) folds a finger towards the palm.
            Vector3 fingerAxis = Vector3.Cross(back, forward);
            for (int i = 0; i < h.curlBones.Length; i++)
            {
                var b = h.curlBones[i];
                Vector3 axis = fingerAxis;
                if (h.curlGroup[i] == 2)
                {
                    // The thumb folds across the palm: about the back of the hand, towards the little finger.
                    Vector3 towardsPinky = (h.pinky2.position - h.index2.position).normalized;
                    Vector3 thumbDir = (h.thumb2.position - h.thumb1.position).normalized;
                    axis = Vector3.Cross(thumbDir, towardsPinky).sqrMagnitude > 1e-4f ? Vector3.Cross(thumbDir, towardsPinky).normalized : back;
                    axis = -axis;
                }
                h.curlAxes[i] = Quaternion.Inverse(b.rotation) * axis;
                h.curlRest[i] = b.localRotation;
            }
        }

        // One bone per finger: the wrist carries the whole hand.
        static void PrepareWrist(Hand h)
        {
            Vector3 forward = ((h.index1.position + h.pinky1.position) * 0.5f - h.wrist.position).normalized;
            Vector3 thumbSide = (h.index1.position - h.pinky1.position).normalized;
            Vector3 back = h.isLeft ? Vector3.Cross(forward, thumbSide) : Vector3.Cross(thumbSide, forward);
            back = Quaternion.LookRotation(forward, back) * Vector3.up;
            // Holding the controller straight, the hand is turned about 65 degrees from palm down
            // towards thumb up (esti: between version 9 and 10, closer to thumb up).
            const float turn = 65f * Mathf.Deg2Rad;
            var frame = Quaternion.LookRotation(forward, Vector3.ProjectOnPlane(back.normalized * Mathf.Cos(turn) + thumbSide.normalized * Mathf.Sin(turn), forward));
            h.roots = new[] { h.wrist };
            h.rootOffsets = new[] { Quaternion.Inverse(frame) * h.wrist.rotation };
            // Every joint of every finger bends a little, so the finger rolls up instead of turning like a stick.
            var bones = new System.Collections.Generic.List<Transform>();
            var groups = new System.Collections.Generic.List<int>();
            void Add(Transform t, int g) { if (t != null) { bones.Add(t); groups.Add(g); } }
            Add(h.index1, 0); Add(h.index2, 0); Add(h.index3, 0);
            Add(h.pinky1, 1); Add(h.pinky2, 1); Add(h.pinky3, 1);
            Add(h.thumb1, 2); Add(h.thumb2, 2);
            h.curlBones = bones.ToArray();
            h.curlGroup = groups.ToArray();
            h.curlRest = new Quaternion[bones.Count];
            h.curlAxes = new Vector3[bones.Count];
            Vector3 fingerAxis = Vector3.Cross(back, forward);
            // Mirrored hands need opposite rotation signs to fold both thumbs into the palm.
            Vector3 thumbAxis = h.isLeft ? -back : back;
            for (int i = 0; i < bones.Count; i++)
            {
                var b = bones[i];
                Vector3 axis = groups[i] == 2 ? thumbAxis : fingerAxis; // the thumb folds across the palm
                h.curlAxes[i] = Quaternion.Inverse(b.rotation) * axis;
                h.curlRest[i] = b.localRotation;
            }
        }

        void Update()
        {
            // Move the IK targets before the Animator and the rig run this frame.
            Place(left);
            Place(right);
        }

        const float LongArmScale = 1.5f;

        void Place(Hand h)
        {
            if (h.follow == null || h.ikTarget == null) return;
            Vector3 wrist = h.follow.TransformPoint(wristOffset);
            h.reachScale = Session.LongArms ? LongArmScale : 1f;
            if (h.upperArm != null)
            {
                Vector3 reach = wrist - h.upperArm.position;
                // Compensate for the smaller avatar only at full extension.
                if (h.wrist != null)
                {
                    float length = (h.wrist.localPosition.magnitude + h.wrist.parent.localPosition.magnitude)
                        * h.upperArm.parent.lossyScale.y;
                    if (length > 0.001f)
                        h.reachScale = Mathf.Max(h.reachScale, Mathf.Min(LongArmScale, reach.magnitude / length));
                }
                wrist = h.upperArm.position + reach / h.reachScale;
            }
            h.ikTarget.SetPositionAndRotation(wrist, h.follow.rotation * Quaternion.Euler(handTilt));
            if (h.ikHint != null && h.upperArm != null)
            {
                // Elbow: always down and a little out and back from halfway along the arm, so it bends like
                // a real elbow wherever the hand goes (looking at the watch, waving in the mirror).
                Vector3 shoulder = h.upperArm.position;
                Vector3 side = transform.right * (h.isLeft ? -1f : 1f);
                float s = transform.lossyScale.y;
                h.ikHint.position = Vector3.Lerp(shoulder, wrist, 0.5f) + (Vector3.down * 0.35f + side * 0.22f - transform.forward * 0.12f) * s;
            }
            float dt = Time.deltaTime * fingerSpeed;
            h.triggerValue = Mathf.Lerp(h.triggerValue, Read(h.trigger), Mathf.Clamp01(dt));
            h.gripValue = Mathf.Lerp(h.gripValue, Read(h.grip), Mathf.Clamp01(dt));
        }

        static float Read(InputActionProperty p)
        {
            var a = p.action;
            return a != null && a.enabled ? Mathf.Clamp01(a.ReadValue<float>()) : 0f;
        }

        void LateUpdate()
        {
            Pose(left);
            Pose(right);
        }

        void Pose(Hand h)
        {
            if (h.roots == null || h.ikTarget == null) return;
            if (h.upperArm != null) h.upperArm.localScale = Vector3.one * h.reachScale;
            // Turn the hand to match the controller (all fingers share the wrist).
            var frame = h.ikTarget.rotation;
            for (int i = 0; i < h.roots.Length; i++)
            {
                h.roots[i].rotation = frame * h.rootOffsets[i];
                h.roots[i].localScale = Vector3.one * (handScale / h.reachScale); // long arms keep the same hand size; all fingers start at the wrist, so this shrinks the hand around it
            }

            for (int i = 0; i < h.curlBones.Length; i++)
            {
                var b = h.curlBones[i];
                float amount = h.curlGroup[i] == 0 ? h.triggerValue : h.gripValue;
                amount = Mathf.Lerp(restCurl, 1f, amount);
                float angle = (h.curlGroup[i] == 2 ? thumbCurl : fingerCurl) * amount;
                if (h.wrist != null) angle *= h.curlGroup[i] == 2 ? 0.8f : 0.6f; // the bend is shared by 2-3 joints
                if (slothGrip && h.curlGroup[i] != 2)
                {
                    // The bind pose already hooks the claws. Unroll each joint at rest.
                    float openAngle = (b == h.index1 || b == h.pinky1) ? -17f : -39f;
                    float squeeze = h.curlGroup[i] == 0 ? Mathf.Max(h.triggerValue, h.gripValue) : h.gripValue;
                    angle = Mathf.Lerp(openAngle, fingerCurl * 0.6f, squeeze);
                }
                bool isRoot = System.Array.IndexOf(h.roots, b) >= 0;
                var baseRot = isRoot ? b.localRotation : h.curlRest[i];
                // The first bone of each finger runs inside the palm: bend it less.
                if (isRoot) angle *= 0.35f;
                b.localRotation = baseRot * Quaternion.AngleAxis(angle, h.curlAxes[i]);
            }
        }
    }
}
