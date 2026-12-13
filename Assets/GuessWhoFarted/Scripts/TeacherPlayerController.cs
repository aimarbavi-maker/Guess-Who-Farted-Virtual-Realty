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

        void OnEnable()
        {
            hasLastTip = false;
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
                    Sfx.PlayAt(Sfx.Ruler, tip, 1f);
                    NetPlayer.Share(SharedSound.Ruler, tip);
                    other.HitRpc();
                    continue;
                }
                var student = hits[i].GetComponentInParent<StudentIdentity>();
                if (student == null || student.isPlayer || student.IsOut) continue;
                if (nextHitTime.TryGetValue(student, out float t) && Time.time < t) continue;
                nextHitTime[student] = Time.time + hitCooldownPerStudent;
                gm.TeacherHit(student);
                NetPlayer.Share(SharedSound.Ruler, student.HeadPosition);
            }
        }
    }
}
