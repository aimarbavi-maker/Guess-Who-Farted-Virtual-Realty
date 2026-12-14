using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

namespace GuessWhoFarted
{
    /// <summary>
    /// Teacher player. The ruler hangs on the right of the belt: grab it with the grip and swing it at a student to hit them
    /// (guilty = out of class for a minute, innocent = one step closer to getting fired).
    /// With the grip near a student's arm or head you grab it, and pulling it away rips it off (green goo, see <see cref="Dismember"/>).
    /// Active only when the player's role is Teacher.
    /// </summary>
    public class TeacherPlayerController : MonoBehaviour
    {
        public Transform ruler;
        [Tooltip("Ruler length along its local +Z, from the grip.")]
        public float rulerLength = 0.45f;
        public float rulerRadius = 0.05f;
        public LayerMask npcLayers;

        public float minSwingSpeed = 1.2f;
        public float hitCooldownPerStudent = 1.5f;

        readonly Collider[] hits = new Collider[8];
        readonly Dictionary<StudentIdentity, float> nextHitTime = new Dictionary<StudentIdentity, float>();
        readonly Dictionary<NetPlayer, float> nextNetHit = new Dictionary<NetPlayer, float>();
        Vector3 lastTip;
        bool hasLastTip;

        StudentIdentity inspecting;
        float focus, nextCheck;
        public float SniffProgress => focus / 1.6f;

        [Header("Grab and rip")]
        public float grabRadiusHead = 0.22f, grabRadiusArm = 0.13f;
        [Tooltip("How far the hand must pull from where it grabbed to rip the part off.")]
        public float ripDistance = 0.3f;

        class HandGrab
        {
            public StudentIdentity student;
            public Dismember.Part part;
            public Vector3 start, last, velocity;
            public Transform piece;
            public StudentIdentity owner;
            public bool down;
        }
        readonly HandGrab leftGrab = new HandGrab(), rightGrab = new HandGrab();
        GorillaHands hands;

        void OnEnable()
        {
            hasLastTip = false;
            inspecting = null;
            nextCheck = focus = 0f;
            if (ruler != null) ruler.gameObject.SetActive(true);
        }

        void OnDisable()
        {
            if (ruler != null) ruler.gameObject.SetActive(false);
        }

        void Update()
        {
            var gm = GameManager.Instance;
            if (gm == null || gm.Result != MatchResult.None) return;

            CheckRuler(gm);
            if (hands == null) hands = GetComponentInChildren<GorillaHands>();
            if (hands != null && !DesktopPlayer.Active)
            {
                var holster = ruler != null ? ruler.GetComponent<Holster>() : null;
                GrabHand(gm, hands.left, leftGrab, false);
                GrabHand(gm, hands.right, rightGrab, holster != null && holster.Held); // the ruler hand is busy
            }
            if (gm.Result == MatchResult.None && Time.time >= nextCheck && Camera.main != null)
                InspectDesk(gm, Camera.main.transform);
        }

        // Hold a close look on a single desk. Smell is local evidence, not proof of guilt.
        void InspectDesk(GameManager gm, Transform eyes)
        {
            StudentIdentity target = null;
            float best = 0.94f;
            foreach (var s in StudentIdentity.All)
            {
                if (s == null || s.IsOut || s.isPlayer) continue;
                var delta = s.HeadPosition - eyes.position;
                if (delta.sqrMagnitude > 2.4f * 2.4f) continue;
                float alignment = Vector3.Dot(delta.normalized, eyes.forward);
                if (alignment > best) { target = s; best = alignment; }
            }
            if (target != inspecting) { inspecting = target; focus = 0f; }
            if (target == null) return;
            focus += Time.deltaTime;
            if (SniffProgress < 1f) return;
            focus = 0f;
            nextCheck = Time.time + 5f;
            bool smells = false;
            foreach (var s in StudentIdentity.All)
            {
                if (s == null || s.IsOut || !s.FartedWithin(gm.guiltySeconds)) continue;
                if ((s.HeadPosition - target.HeadPosition).sqrMagnitude <= 2.6f * 2.6f) { smells = true; break; }
            }
            Popup.Show(smells ? "Gas nearby!" : "Air clear", target.HeadPosition + Vector3.up * 0.3f,
                smells ? BoardDisplay.Mid : Color.cyan, gm.popupFont, 1.2f);
        }

        void GrabHand(GameManager gm, GorillaHands.Hand hand, HandGrab g, bool busy)
        {
            if (hand.wrist == null) return;
            Vector3 p = hand.wrist.position;
            g.velocity = Vector3.Lerp(g.velocity, (p - g.last) / Mathf.Max(Time.deltaTime, 0.0001f), 0.5f);
            g.last = p;
            bool down = !busy && hand.gripValue > 0.6f;
            bool pressed = down && !g.down;
            g.down = down;

            if (g.piece != null)
            {
                if (down) return; // the ripped part stays in the claw (parented)
                g.piece.SetParent(null, true);
                var body = g.piece.GetComponent<Rigidbody>();
                if (body != null) { body.isKinematic = false; body.linearVelocity = g.velocity; } // thrown
                g.piece.gameObject.AddComponent<ThrownLimb>().owner = g.owner;
                g.piece = null;
                return;
            }
            if (!down) { g.student = null; return; }
            if (pressed) Grab(g, p, !hand.isLeft);
            if (g.student == null) return;

            var dismember = Dismember.For(g.student);
            if (g.student.IsOut || !dismember.Has(g.part)) { g.student = null; return; }
            float pull = Vector3.Distance(p, g.start) / ripDistance;
            if (pull < 1f)
            {
                Haptics.Pulse(!hand.isLeft, Mathf.Lerp(0.05f, 0.6f, pull), 0.02f);
                return;
            }

            var student = g.student;
            g.student = null;
            var piece = dismember.Rip(g.part);
            if (piece == null) return;
            Haptics.Pulse(!hand.isLeft, 1f, 0.25f);
            var pieceBody = piece.GetComponent<Rigidbody>();
            pieceBody.isKinematic = true;
            piece.transform.SetParent(hand.wrist, true);
            g.piece = piece.transform;
            g.owner = student;
            // Outside the fury it counts like a ruler hit (guilty or innocent); a head off knocks them out.
            if (!FuryMode.Active) gm.TeacherHit(student);
            if (g.part == Dismember.Part.Head) student.KnockOut(p);
        }

        void Grab(HandGrab g, Vector3 p, bool isRight)
        {
            float best = float.MaxValue;
            foreach (var s in StudentIdentity.All)
            {
                if (s == null || s.isPlayer || s.IsOut || (s.HeadPosition - p).sqrMagnitude > 2f) continue;
                var d = Dismember.For(s);
                foreach (Dismember.Part part in System.Enum.GetValues(typeof(Dismember.Part)))
                {
                    if (!d.Has(part)) continue;
                    var bone = d.Bone(part);
                    if (bone == null) continue;
                    float distance, radius;
                    if (part == Dismember.Part.Head) { distance = Vector3.Distance(p, bone.position); radius = grabRadiusHead; }
                    else
                    {
                        var wrist = bone.childCount > 0 && bone.GetChild(0).childCount > 0 ? bone.GetChild(0).GetChild(0) : bone;
                        distance = DistanceToSegment(p, bone.position, wrist.position);
                        radius = grabRadiusArm;
                    }
                    if (distance < radius && distance < best) { best = distance; g.student = s; g.part = part; }
                }
            }
            if (g.student != null) { g.start = p; Haptics.Pulse(isRight, 0.4f, 0.05f); }
        }

        static float DistanceToSegment(Vector3 p, Vector3 a, Vector3 b)
        {
            Vector3 ab = b - a;
            float t = Mathf.Clamp01(Vector3.Dot(p - a, ab) / Mathf.Max(ab.sqrMagnitude, 0.0001f));
            return Vector3.Distance(p, a + ab * t);
        }

        void CheckRuler(GameManager gm)
        {
            if (ruler == null) return;
            var holster = ruler.GetComponent<Holster>();
            if (holster != null && !holster.Held && !DesktopPlayer.Active) { hasLastTip = false; return; } // only hits while held
            Vector3 grip = ruler.position;
            Vector3 tip = ruler.position + ruler.forward * rulerLength;
            float speed = hasLastTip ? (tip - lastTip).magnitude / Mathf.Max(Time.deltaTime, 0.0001f) : 0f;
            lastTip = tip;
            hasLastTip = true;
            if (speed < minSwingSpeed) return;

            int count = Physics.OverlapCapsuleNonAlloc(grip, tip, rulerRadius, hits, npcLayers, QueryTriggerInteraction.Collide);
            for (int i = 0; i < count; i++)
            {
                // The other online player: their own game decides if they were guilty.
                var other = hits[i].GetComponentInParent<NetPlayer>();
                if (other != null)
                {
                    if (other.IsOwner || (nextNetHit.TryGetValue(other, out float n) && Time.time < n)) continue;
                    nextNetHit[other] = Time.time + hitCooldownPerStudent;
                    Haptics.Pulse(true, 0.9f, 0.12f);
                    Sfx.PlayAt(Sfx.Ruler, tip, 1f);
                    NetPlayer.Share(SharedSound.Ruler, tip);
                    other.HitRpc();
                    continue;
                }
                var student = hits[i].GetComponentInParent<StudentIdentity>();
                if (student == null || student.isPlayer || student.IsOut) continue;
                if (nextHitTime.TryGetValue(student, out float t) && Time.time < t) continue;
                nextHitTime[student] = Time.time + hitCooldownPerStudent;
                Haptics.Pulse(true, 0.9f, 0.12f);
                gm.TeacherHit(student);
                NetPlayer.Share(SharedSound.Ruler, student.HeadPosition);
            }
        }
    }
}
