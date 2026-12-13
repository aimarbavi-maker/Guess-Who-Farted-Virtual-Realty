using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

namespace GuessWhoFarted
{
    /// <summary>
    /// Teacher player. The ruler hangs on the right of the belt: grab it with the grip and swing it at a student to hit them
    /// (guilty = out of class for a minute, innocent = one step closer to getting fired).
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
