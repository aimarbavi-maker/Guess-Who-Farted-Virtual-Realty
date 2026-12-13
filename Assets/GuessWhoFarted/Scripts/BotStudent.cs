using UnityEngine;

namespace GuessWhoFarted
{
    /// <summary>
    /// A seated student bot that tries not to get caught.
    /// - Gas builds up slowly (each bot at its own rate). When it needs to go, it waits until the teacher
    ///   is far away, busy or looking elsewhere, and not right after another fart. If it holds on too long it slips out.
    /// - When the teacher might hear it, it fakes a cough. Afterwards it looks at a neighbour, as if blaming them.
    /// - Its head looks around: at the board, at the teacher, at whoever just farted nearby.
    /// When the teacher catches it, it waits in the hallway for a minute and then returns to its seat.
    /// </summary>
    [RequireComponent(typeof(StudentIdentity))]
    public class BotStudent : MonoBehaviour
    {
        public GasCloud gasCloudPrefab;
        public float methanePerFart = 4f;
        [Tooltip("Seconds for the gas to build up to 'needs to go' (random per bot).")]
        public Vector2 buildUpSeconds = new Vector2(40f, 75f);
        [Tooltip("At this much pressure it can't hold it any more.")]
        public float accidentPressure = 1.7f;
        public float suspicionIfHeard = 30f;
        public float suspicionIfCoughed = 6f;
        [Tooltip("No fart this soon after anyone else's.")]
        public float gapAfterAnyFart = 5f;
        public Transform body;
        public Transform headBone;

        public StudentIdentity Identity { get; private set; }
        public float Pressure => pressure;

        static float lastAnyFartTime = -999f;
        static Vector3 lastAnyFartPosition;

        /// <summary>Called by the player's fart too, so bots react to it and wait their turn.</summary>
        public static void NoteFart(Vector3 position)
        {
            lastAnyFartTime = Time.time;
            lastAnyFartPosition = position;
        }

        float pressure;
        float buildUpRate;
        Vector3 bodyRestPosition;
        float bobOffset;
        Vector3 seatPosition;
        Quaternion seatRotation;

        Vector3 lookPoint;
        float nextLookChange;
        float lookYaw, lookPitch;
        Quaternion headRest;
        float fartReactUntil;

        void Awake()
        {
            Identity = GetComponent<StudentIdentity>();
            Identity.OutChanged += OnOutChanged;
            seatPosition = transform.position;
            seatRotation = transform.rotation;
            if (headBone == null) headBone = FindDeep(transform, "head");
        }

        void Start()
        {
            buildUpRate = 1f / Random.Range(buildUpSeconds.x, buildUpSeconds.y);
            pressure = Random.Range(0.1f, 0.7f);
            if (body != null) bodyRestPosition = body.localPosition;
            if (headBone != null) headRest = headBone.localRotation;
            bobOffset = Random.value * 10f;
            lookPoint = transform.position + transform.forward * 5f + Vector3.up * 0.6f;
        }

        void OnOutChanged(bool isOut)
        {
            var gm = GameManager.Instance;
            if (isOut && gm != null && gm.hallwaySpot != null)
            {
                Vector3 offset = gm.hallwaySpot.right * Random.Range(-1.5f, 1.5f);
                transform.SetPositionAndRotation(gm.hallwaySpot.position + offset, gm.hallwaySpot.rotation);
            }
            else
            {
                transform.SetPositionAndRotation(seatPosition, seatRotation);
                pressure = 0f;
            }
        }

        /// <summary>Where the teacher's eyes are and where they look: the bot teacher, or the player when they are the teacher.</summary>
        static bool TeacherView(out Vector3 eyes, out Vector3 forward, out bool busy, out bool hunting)
        {
            var ai = TeacherAI.Instance;
            if (ai != null)
            {
                eyes = ai.transform.position + Vector3.up * 1.6f;
                forward = ai.transform.forward;
                busy = ai.IsBusy;
                hunting = ai.IsHunting;
                return true;
            }
            var cam = Camera.main;
            if (Session.Role == PlayerRole.Teacher && cam != null)
            {
                eyes = cam.transform.position;
                forward = cam.transform.forward;
                busy = false;
                hunting = false;
                return true;
            }
            eyes = forward = Vector3.zero;
            busy = hunting = false;
            return false;
        }

        /// <summary>0 = totally safe, 1 = the teacher is right here looking at me.</summary>
        public float Danger()
        {
            if (!TeacherView(out var eyes, out var forward, out bool busy, out bool hunting)) return 0f;
            Vector3 to = Identity.HeadPosition - eyes; to.y = 0f;
            float dist = to.magnitude;
            Vector3 flatForward = new Vector3(forward.x, 0f, forward.z);
            bool looking = dist > 0.01f && Vector3.Angle(flatForward, to) < 55f;
            float danger = Mathf.InverseLerp(9f, 2.5f, dist);  // close = dangerous
            if (looking) danger += 0.5f;
            if (hunting) danger += 0.4f;
            if (busy && !looking) danger -= 0.3f;             // back turned at the board or computer
            return Mathf.Clamp01(danger);
        }

        void Update()
        {
            if (body != null)
                body.localPosition = bodyRestPosition + Vector3.up * (Mathf.Sin((Time.time + bobOffset) * 1.7f) * 0.015f);

            var gm = GameManager.Instance;
            if (gm == null || gm.Result != MatchResult.None || Identity.IsOut) return;

            pressure += buildUpRate * Time.deltaTime;
            if (pressure < 1f) return;
            if (Time.time - lastAnyFartTime < gapAfterAnyFart) return;

            float danger = Danger();
            // The longer it holds on, the more risk it accepts.
            float riskAccepted = Mathf.InverseLerp(1f, accidentPressure, pressure) * 0.8f + 0.25f;
            bool accident = pressure >= accidentPressure;
            if (danger > riskAccepted && !accident) return;

            Fart(gm, danger, accident);
        }

        void Fart(GameManager gm, float danger, bool accident)
        {
            pressure = 0f;
            buildUpRate = 1f / Random.Range(buildUpSeconds.x, buildUpSeconds.y);
            Vector3 seat = transform.position + Vector3.up * 0.3f;
            NoteFart(seat);

            Identity.RegisterFart();
            gm.AddMethane(methanePerFart);
            if (gasCloudPrefab != null) Instantiate(gasCloudPrefab, seat, Quaternion.identity);
            Sfx.PlayAt(Sfx.Fart, seat, accident ? 1f : 0.85f, 0.03f, 20f);

            // Cover it with a cough when the teacher might hear (an accident catches it off guard).
            bool cough = !accident && Random.value < Mathf.Lerp(0.25f, 0.9f, danger + 0.3f);
            if (cough) Invoke(nameof(Cough), 0.15f);

            // Act innocent: look at a neighbour for a few seconds.
            var neighbour = StudentIdentity.Nearest(Identity.HeadPosition, 4f, Identity);
            if (neighbour != null) LookAt(neighbour.HeadPosition, 3.5f);
            fartReactUntil = Time.time + 3.5f;

            if (TeacherAI.Instance != null)
                TeacherAI.Instance.HearNoise(seat, cough ? suspicionIfCoughed : suspicionIfHeard * (accident ? 1.3f : 1f), Identity);
        }

        void Cough() => Sfx.PlayAt(Sfx.Cough, Identity.HeadPosition, 0.8f);

        void LookAt(Vector3 point, float seconds)
        {
            lookPoint = point;
            nextLookChange = Time.time + seconds;
        }

        void LateUpdate()
        {
            if (headBone == null) return;

            // React to someone else's fart nearby: turn to look.
            if (Time.time - lastAnyFartTime < 0.25f && fartReactUntil < Time.time)
            {
                float d = Vector3.Distance(lastAnyFartPosition, transform.position);
                if (d > 0.5f && d < 5f)
                {
                    fartReactUntil = Time.time + 2.5f;
                    LookAt(lastAnyFartPosition + Vector3.up * 0.6f, 2.5f);
                }
            }

            if (Time.time > nextLookChange)
            {
                float r = Random.value;
                if (r < 0.45f && TeacherView(out var eyes, out _, out _, out _)) LookAt(eyes, Random.Range(2f, 5f)); // keep an eye on the teacher
                else if (r < 0.75f) LookAt(transform.position + transform.forward * 6f + Vector3.up * 0.8f, Random.Range(2f, 6f)); // the board
                else
                {
                    var n = StudentIdentity.Nearest(Identity.HeadPosition, 5f, Identity);
                    LookAt(n != null ? n.HeadPosition : transform.position + transform.right * Random.Range(-3f, 3f), Random.Range(1.5f, 3f));
                }
            }

            // Turn the head toward the look point (yaw and a little pitch), smoothly and within limits.
            headBone.localRotation = headRest;
            Vector3 local = transform.InverseTransformDirection(lookPoint - headBone.position);
            float targetYaw = Mathf.Clamp(Mathf.Atan2(local.x, local.z) * Mathf.Rad2Deg, -70f, 70f);
            float targetPitch = Mathf.Clamp(-Mathf.Atan2(local.y, new Vector2(local.x, local.z).magnitude) * Mathf.Rad2Deg, -25f, 25f);
            float k = 1f - Mathf.Exp(-6f * Time.deltaTime);
            lookYaw = Mathf.Lerp(lookYaw, targetYaw, k);
            lookPitch = Mathf.Lerp(lookPitch, targetPitch, k);
            Quaternion turn = transform.rotation * Quaternion.Euler(lookPitch, lookYaw, 0f) * Quaternion.Inverse(transform.rotation);
            headBone.rotation = turn * headBone.rotation;
        }

        static Transform FindDeep(Transform root, string name)
        {
            if (root.name == name) return root;
            foreach (Transform child in root)
            {
                var found = FindDeep(child, name);
                if (found != null) return found;
            }
            return null;
        }
    }
}
