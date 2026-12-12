using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;

namespace GuessWhoFarted
{
    /// <summary>
    /// Student player: right trigger farts (+3% gas, 12 s cooldown).
    /// Covering the mouth with either hand within 1.5 s turns it into a cough the teacher barely notices.
    /// Active only when the player's role is Student, and not while sent out of class.
    /// </summary>
    public class StudentFartController : MonoBehaviour
    {
        public InputActionProperty fartAction;
        public GasCloud gasCloudPrefab;
        public Transform head;
        public Transform leftHand;
        public Transform rightHand;
        public StudentIdentity identity;

        [Header("Balance")]
        public float methanePerFart = 4f;
        public float cooldown = 12f;
        public float coughWindow = 1.5f;
        public float mouthRadius = 0.15f;
        public float suspicionIfHeard = 30f;
        public float suspicionIfCoughed = 6f;

        float lastFartTime = -999f;

        public float CooldownLeft => Mathf.Max(0f, lastFartTime + cooldown - Time.time);
        public bool Ready => CooldownLeft <= 0f;

        void OnEnable() => fartAction.action?.Enable();
        void OnDisable() => fartAction.action?.Disable();

        void Update()
        {
            var gm = GameManager.Instance;
            if (gm == null || gm.Result != MatchResult.None) return;
            if (identity != null && identity.IsOut) return;
            if (fartAction.action != null && fartAction.action.WasPressedThisFrame() && Ready) StartCoroutine(Fart(gm));
        }

        IEnumerator Fart(GameManager gm)
        {
            lastFartTime = Time.time;
            if (identity != null) identity.RegisterFart();
            gm.AddMethane(methanePerFart);

            Vector3 seat = head.position + Vector3.down * 0.9f;
            if (gasCloudPrefab != null) Instantiate(gasCloudPrefab, seat, Quaternion.identity);
            Sfx.PlayAt(Sfx.Fart, seat, 1f, 0.12f, 20f);
            BotStudent.NoteFart(seat);

            bool masked = false;
            float end = Time.time + coughWindow;
            while (Time.time < end && !masked)
            {
                masked = HandAtMouth(leftHand) || HandAtMouth(rightHand);
                yield return null;
            }

            if (masked) Sfx.PlayAt(Sfx.Cough, head.position);
            if (TeacherAI.Instance != null)
                TeacherAI.Instance.HearNoise(seat, masked ? suspicionIfCoughed : suspicionIfHeard, identity);
        }

        bool HandAtMouth(Transform hand)
        {
            if (hand == null) return false;
            Vector3 mouth = head.position + head.forward * 0.08f - head.up * 0.08f;
            return Vector3.Distance(hand.position, mouth) < mouthRadius;
        }
    }
}
