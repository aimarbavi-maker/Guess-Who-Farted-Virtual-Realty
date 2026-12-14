using System.Collections.Generic;
using UnityEngine;

namespace GuessWhoFarted
{
    /// <summary>
    /// A student the teacher can hit with the ruler: a bot or the player.
    /// Remembers when it last farted (guilty) and handles being sent out of class.
    /// </summary>
    public class StudentIdentity : MonoBehaviour
    {
        public static readonly List<StudentIdentity> All = new List<StudentIdentity>();

        public string displayName = "Student";
        public bool isPlayer;
        [Tooltip("Where the head is (used for distances). Defaults to this transform.")]
        public Transform head;

        public float LastFartTime { get; private set; } = -999f;
        public float OutUntil { get; private set; } = -1f;
        public bool IsOut => Time.time < OutUntil;
        public float OutSecondsLeft => Mathf.Max(0f, OutUntil - Time.time);
        public Vector3 HeadPosition => head != null ? head.position : transform.position + Vector3.up;

        /// <summary>Raised when the student leaves (true) or comes back to (false) the classroom.</summary>
        public event System.Action<bool> OutChanged;

        bool wasOut;

        void OnEnable() { if (!All.Contains(this)) All.Add(this); }
        void OnDisable() => All.Remove(this);

        public void RegisterFart() => LastFartTime = Time.time;

        public bool FartedWithin(float seconds) => Time.time - LastFartTime <= seconds;

        public void SendOut(float seconds)
        {
            OutUntil = Time.time + seconds;
            LastFartTime = -999f;
            wasOut = true;
            OutChanged?.Invoke(true);
        }

        /// <summary>
        /// Knocked out for the rest of the class (the furious teacher's punch, or the head ripped off):
        /// green goo, then a bot leaves the class and the player goes back to the lobby.
        /// </summary>
        public void KnockOut(Vector3 hitPoint)
        {
            if (knockedOut) return;
            knockedOut = true;
            PlayerStats.KnockOut(isPlayer);
            var gm = GameManager.Instance;
            Popup.Show("KNOCKED OUT!", HeadPosition + Vector3.up * 0.35f, new Color(0.75f, 0.35f, 1f), gm != null ? gm.popupFont : null);
            if (isPlayer)
            {
                Goo.Burst(hitPoint, Vector3.up, 40);
                Session.LastResult = "KNOCKED OUT!\nThe teacher sent you back to the lobby";
                Invoke(nameof(BackToLobby), 2f);
                return;
            }
            var dismember = Dismember.For(this);
            var head = dismember.Rip(Dismember.Part.Head);
            if (head != null)
            {
                var body = head.GetComponent<Rigidbody>();
                body.linearVelocity = (HeadPosition - hitPoint).normalized * 3f + Vector3.up * 2.5f;
                body.angularVelocity = Random.insideUnitSphere * 8f;
            }
            Invoke(nameof(Leave), 1.5f);
        }

        bool knockedOut;
        public bool KnockedOut => knockedOut;

        void Leave()
        {
            SendOut(100000f);
            gameObject.SetActive(false);
        }

        void BackToLobby() => Session.LoadScene(Session.LobbyScene);

        void Update()
        {
            if (wasOut && !IsOut)
            {
                wasOut = false;
                OutChanged?.Invoke(false);
            }
        }

        /// <summary>The nearest student still in class to a point, or null.</summary>
        public static StudentIdentity Nearest(Vector3 position, float maxDistance, StudentIdentity exclude = null)
        {
            StudentIdentity best = null;
            float bestDistance = maxDistance;
            foreach (var s in All)
            {
                if (s == exclude || s.IsOut) continue;
                Vector3 d = s.HeadPosition - position;
                d.y = 0f;
                float distance = d.magnitude;
                if (distance < bestDistance) { bestDistance = distance; best = s; }
            }
            return best;
        }
    }
}
