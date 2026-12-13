using UnityEngine;
using UnityEngine.AI;
using UnityEngine.Animations.Rigging;

namespace GuessWhoFarted
{
    /// <summary>
    /// Moves a bot sloth's arms (through its two-bone IK targets): breathing, little idle gestures,
    /// arms swinging while walking, a writing hand at the board and a ruler swing when it hits.
    /// Positions are in the model's own (unscaled) space, so the same numbers work for any size.
    /// </summary>
    public class SlothPuppet : MonoBehaviour
    {
        public Transform model;
        public Transform leftTarget, rightTarget;
        [Tooltip("Where the hands rest (model space): on the desk for students, hanging for the teacher.")]
        public Vector3 leftRest = new Vector3(-0.3f, -0.35f, 0.3f);
        public Vector3 rightRest = new Vector3(0.3f, -0.35f, 0.3f);
        public NavMeshAgent agent;
        [Tooltip("Set by the teacher's AI while it works (writes on the board, types, opens windows).")]
        public bool working;

        float seed, nextGesture, gestureStart = -10f, hitStart = -10f;
        int gestureHand;
        Vector3 walkPhasePos;
        float walkPhase;
        BotStudent student;
        Transform leftWrist, rightWrist;

        void Awake()
        {
            student = GetComponent<BotStudent>();
            if (student != null)
            {
                foreach (var arm in GetComponentsInChildren<TwoBoneIKConstraint>())
                {
                    if (arm.data.target == leftTarget) leftWrist = arm.data.tip;
                    if (arm.data.target == rightTarget) rightWrist = arm.data.tip;
                }
            }
            seed = Random.value * 100f;
            nextGesture = Time.time + Random.Range(2f, 6f);
            walkPhasePos = transform.position;
        }

        /// <summary>Raise the right arm and swing it down (the teacher's ruler).</summary>
        public void Hit() => hitStart = Time.time;

        void LateUpdate()
        {
            if (model == null || leftTarget == null || rightTarget == null) return;
            float t = Time.time + seed;
            Vector3 breathe = new Vector3(0f, Mathf.Sin(t * 1.6f) * 0.012f, 0f);
            Vector3 l = leftRest + breathe, r = rightRest + breathe;

            // Walking: arms swing forward and back, opposite to each other.
            float speed = agent != null && agent.enabled ? agent.velocity.magnitude : 0f;
            walkPhase += Vector3.Distance(transform.position, walkPhasePos) * 3.2f;
            walkPhasePos = transform.position;
            float walk = Mathf.Clamp01(speed / 1.2f);
            float swing = Mathf.Sin(walkPhase) * 0.22f * walk;
            l += new Vector3(0f, Mathf.Abs(swing) * 0.2f, swing);
            r += new Vector3(0f, Mathf.Abs(swing) * 0.2f, -swing);

            // Working: the right hand goes up in front and moves in little circles.
            if (working && walk < 0.2f)
                r = new Vector3(0.22f, 0.15f, 0.55f) + new Vector3(Mathf.Sin(t * 7f) * 0.06f, Mathf.Cos(t * 5f) * 0.04f, 0f);

            // Now and then one hand writes on the paper for a few seconds (small strokes on the desk).
            if (Time.time >= nextGesture && walk < 0.2f && !working)
            {
                gestureStart = Time.time;
                gestureHand = Random.value < 0.3f ? 0 : 1;
                nextGesture = Time.time + Random.Range(5f, 12f);
            }
            float g = Time.time - gestureStart;
            if (g < 3f)
            {
                float k = Mathf.Clamp01(Mathf.Min(g, 3f - g) * 3f); // ease in and out
                var stroke = new Vector3(Mathf.Sin(t * 9f) * 0.03f, Mathf.Abs(Mathf.Sin(t * 4.5f)) * 0.015f, Mathf.Sin(t * 2.3f) * 0.025f) * k;
                if (gestureHand == 0) l += stroke + new Vector3(0.06f, 0f, 0.02f) * k; else r += stroke + new Vector3(-0.06f, 0f, 0.02f) * k;
            }

            // Hit: up over the head, then down in front.
            float h = Time.time - hitStart;
            if (h < 0.7f)
            {
                var raised = new Vector3(0.25f, 0.75f, 0.05f);
                var down = new Vector3(0.2f, -0.05f, 0.65f);
                r = h < 0.3f ? Vector3.Lerp(r, raised, h / 0.3f) : Vector3.Lerp(raised, down, Mathf.Clamp01((h - 0.3f) / 0.15f));
            }

            if (student != null)
            {
                // Leave one palm thickness between the wrist joint and the desk.
                l += new Vector3(-0.035f, 0.083f, 0f);
                r += new Vector3(0.035f, 0.083f, 0f);
                student.AnimateHands(ref l, ref r);
                RestPalm(leftWrist, -1f);
                RestPalm(rightWrist, 1f);
            }
            leftTarget.position = model.TransformPoint(l);
            rightTarget.position = model.TransformPoint(r);
        }

        void RestPalm(Transform wrist, float side)
        {
            if (wrist == null) return;
            // Blend from the solved pose only near the desktop. Leave lifted gestures free.
            float lifted = Mathf.InverseLerp(0.06f, 0.22f, model.InverseTransformPoint(wrist.position).y);
            var flat = model.rotation * Quaternion.Euler(-87f, 0f, 0f) * Quaternion.Euler(0f, side * 12f, 0f);
            wrist.rotation = Quaternion.Slerp(flat, wrist.rotation, lifted);
        }
    }
}
