using UnityEngine;

namespace GuessWhoFarted
{
    /// <summary>
    /// A stink bomb kept in the classroom wardrobe. Grab it and throw it: when it smashes it lets out
    /// a fart sound and a smell, and the teacher blames the student sitting nearest to where it burst,
    /// not you. After a while a new one is back in the wardrobe.
    /// </summary>
    [RequireComponent(typeof(Grabbable))]
    public class StinkBomb : MonoBehaviour
    {
        public GasCloud gasCloudPrefab;
        [Tooltip("How hard it must hit something to burst (m/s).")]
        public float burstSpeed = 2.2f;
        public float suspicion = 14f;
        [Tooltip("Seconds until a new bomb is back in the wardrobe.")]
        public float respawnTime = 25f;

        Grabbable grabbable;
        Renderer[] renderers;
        Collider[] colliders;
        bool thrown;
        float respawnAt = -1f;

        void Awake()
        {
            grabbable = GetComponent<Grabbable>();
            renderers = GetComponentsInChildren<Renderer>(true);
            colliders = GetComponentsInChildren<Collider>(true);
            grabbable.Released += _ => thrown = true;
            grabbable.Grabbed += _ => thrown = false;
        }

        void OnCollisionEnter(Collision collision)
        {
            if (!thrown || respawnAt > 0f) return;
            if (collision.relativeVelocity.magnitude < burstSpeed) return;
            Burst(collision.GetContact(0).point);
        }

        void Burst(Vector3 point)
        {
            thrown = false;
            Sfx.PlayAt(Sfx.Fart, point, 1f, 0.03f, 25f);
            if (gasCloudPrefab != null) Instantiate(gasCloudPrefab, point + Vector3.up * 0.3f, Quaternion.identity);
            BotStudent.NoteFart(point);

            // The teacher smells it and blames whoever sits nearest to it (never the thrower on purpose).
            var player = PlayerStudent();
            var blamed = StudentIdentity.Nearest(point, 4f, player) ?? StudentIdentity.Nearest(point, 4f);
            if (TeacherAI.Instance != null) TeacherAI.Instance.HearNoise(point, suspicion, blamed);

            Show(false);
            respawnAt = Time.time + respawnTime;
        }

        static StudentIdentity PlayerStudent()
        {
            var p = GorillaLocomotion.Player.Instance;
            return p != null ? p.GetComponent<StudentIdentity>() : null;
        }

        void Show(bool on)
        {
            foreach (var r in renderers) r.enabled = on;
            foreach (var c in colliders) c.enabled = on;
        }

        void Update()
        {
            if (respawnAt > 0f && Time.time >= respawnAt)
            {
                respawnAt = -1f;
                grabbable.ResetTo();
                Show(true);
            }
        }
    }
}
