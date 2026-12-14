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

        public enum Temperament { Nervous, Joker, Sleepy }
        public Temperament Personality { get; set; }
        enum Gesture { None, Flinch, Fan, Point, Doze, Cough, Fidget }
        Gesture gesture;
        float gestureStart, gestureEnd, nextIdle;
        float side = 1f;
        Vector3 reactionPoint;
        bool pendingReaction;

        public static void NoteFart(Vector3 position, StudentIdentity source = null)
        {
            var gm = GameManager.Instance;
            if (gm != null && gm.Result == MatchResult.None) gm.Class?.React(position, source);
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
        float committedUntil;
        float panicAt, panic, cower;

        void Awake()
        {
            Identity = GetComponent<StudentIdentity>();
            Identity.OutChanged += OnOutChanged;
            if (body == null) body = transform.Find("Model");
            seatPosition = transform.position;
            seatRotation = transform.rotation;
            if (headBone == null) headBone = FindDeep(transform, "Head");
            if (Identity.head == null && headBone != null) Identity.head = headBone;
        }

        void OnEnable()
        {
            FuryMode.Changed += OnFuryChanged;
            if (FuryMode.Active) OnFuryChanged(true);
        }

        void OnDisable() => FuryMode.Changed -= OnFuryChanged;

        void OnFuryChanged(bool active)
        {
            if (!active) return;
            committedUntil = 0f;
            pendingReaction = false;
            CancelInvoke(nameof(Cough));
            CancelClassCough();
            panicAt = Time.time + Random.Range(0f, 0.6f);
            if (Random.value < 0.6f) Invoke(nameof(Scream), panicAt - Time.time);
            gestureEnd = Mathf.Min(gestureEnd, panicAt + 0.25f);
        }

        void Scream()
        {
            if (FuryMode.Active && !Identity.IsOut) Sfx.PlayAt(Sfx.Scream, Identity.HeadPosition, 0.7f, 0.2f);
        }

        void CancelClassCough()
        {
            var reactions = GameManager.Instance?.Class;
            // The exit hook clears the cough owner. WatchExit ignores fury.
            if (reactions != null && reactions.IsCoughing(this)) reactions.ReactToExit(this);
        }

        void Start()
        {
            buildUpRate = 1f / Random.Range(buildUpSeconds.x, buildUpSeconds.y);
            pressure = Random.Range(0.1f, 0.7f);
            if (body != null) bodyRestPosition = body.localPosition;
            if (headBone != null) headRest = headBone.localRotation;
            bobOffset = Random.value * 10f;
            nextIdle = Time.time + Random.Range(2f, 11f);
            lookPoint = transform.position + transform.forward * 5f + Vector3.up * 0.6f;
        }

        void OnOutChanged(bool isOut)
        {
            CancelGesture();
            nextLookChange = 0f;
            CancelInvoke(nameof(Cough));
            var gm = GameManager.Instance;
            if (isOut && gm != null && gm.hallwaySpot != null)
            {
                gm.Class?.ReactToExit(this);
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

        void UpdatePanic(float t)
        {
            bool reacting = FuryMode.Active && t >= panicAt;
            panic = Mathf.MoveTowards(panic, reacting ? 1f : 0f, Time.deltaTime * (reacting ? 6f : 2f));
            if (!reacting) return;

            if (TeacherView(out var eyes, out _, out _, out _))
            {
                LookAt(eyes, 0f);
                Vector3 delta = eyes - transform.position;
                delta.y = 0f;
                cower = Mathf.MoveTowards(cower, delta.sqrMagnitude < 9f ? 1f : 0f, 6f * Time.deltaTime);
            }
        }

        void Update()
        {
            var gm = GameManager.Instance;
            if (gm == null || gm.Result != MatchResult.None || Identity.IsOut ||
                (Identity.KnockedOut && (FuryMode.Active || panic > 0f)))
            {
                CancelGesture();
                return;
            }

            float t = Time.time;
            if (FuryMode.Active || panic > 0f) UpdatePanic(t);
            if (pendingReaction && t >= gestureStart)
            {
                pendingReaction = false;
                LookAt(reactionPoint, gestureEnd - t);
            }
            if (!FuryMode.Active && t >= nextIdle && t >= gestureEnd)
            {
                nextIdle = t + Random.Range(9f, 18f);
                if (Personality == Temperament.Sleepy && Danger() < 0.75f)
                    Pose(Gesture.Doze, 3.2f);
                else if (Personality == Temperament.Joker)
                {
                    var n = StudentIdentity.Nearest(Identity.HeadPosition, 5f, Identity);
                    if (n != null)
                    {
                        LookAt(n.HeadPosition, 1.8f);
                        Pose(Gesture.Fidget, 1.8f);
                    }
                }
                else Pose(Gesture.Fidget, 1.25f);
            }

            if (body != null)
            {
                float sway = Mathf.Sin((t + bobOffset) * 1.7f) * 0.012f;
                float weight = PoseWeight;
                float lean = gesture == Gesture.Flinch ? -0.07f : gesture == Gesture.Doze ? 0.06f : 0f;
                if (gesture == Gesture.Cough || gesture == Gesture.Point)
                    sway += weight * Mathf.Sin((t - gestureStart) * 18f) * 0.022f;
                if (panic > 0f)
                {
                    float bob = Mathf.Sin((t + bobOffset) * 10f) * 0.018f;
                    sway = Mathf.Lerp(sway, bob - 0.11f * cower, panic);
                    lean *= 1f - panic;
                }
                body.localPosition = bodyRestPosition + new Vector3(0, sway, lean * weight);
            }

            if (FuryMode.Active) return;
            pressure += buildUpRate * Time.deltaTime;
            if (gm.Class.IsCoughing(this)) return;
            if (t - gm.Class.LastFart < gapAfterAnyFart)
            {
                committedUntil = 0f;
                return;
            }
            bool cover = gm.Class.CanHide(Identity.HeadPosition);
            float threshold = cover ? 0.82f : 1f;
            if (pressure < threshold) { committedUntil = 0f; return; }
            float danger = Danger();
            float risk = Mathf.InverseLerp(threshold, accidentPressure, pressure) * 0.8f;
            risk += Personality == Temperament.Nervous ? 0.14f : Personality == Temperament.Joker ? 0.44f : 0.28f;
            bool accident = pressure >= accidentPressure;
            if (!accident && !cover && danger > risk)
            {
                committedUntil = 0f;
                return;
            }
            // Even a bot about to slip up usually gives itself away. A teacher turning can scare it off.
            if (committedUntil == 0f)
            {
                float delay = accident ? 0.45f : cover ? 0.7f : Random.Range(1.1f, 1.8f);
                committedUntil = t + delay;
                Pose(Gesture.Fidget, delay);
                if (TeacherView(out var eyes, out _, out _, out _)) LookAt(eyes, delay);
                return;
            }
            if (t < committedUntil) return;
            committedUntil = 0f;
            Fart(gm, danger, accident, cover);
        }

        void Fart(GameManager gm, float danger, bool accident, bool cover)
        {
            pressure = 0f;
            buildUpRate = 1f / Random.Range(buildUpSeconds.x, buildUpSeconds.y);
            Vector3 seat = transform.position + Vector3.up * 0.3f;
            NoteFart(seat, Identity);
            Identity.RegisterFart();
            gm.AddMethane(methanePerFart + (cover ? ClassroomReactions.Bonus : 0f));
            if (gasCloudPrefab != null) Instantiate(gasCloudPrefab, seat, Quaternion.identity);
            // During a coughing fit, point the teacher at the area between the two desks.
            Vector3? clue = cover ? Vector3.Lerp(Identity.HeadPosition, gm.Class.Origin, 0.5f) : null;
            Sfx.PlayAt(Sfx.Fart, seat, cover ? 0.45f : accident ? 1f : 0.85f, 0.03f, cover ? 9f : 20f, clue);

            bool cough = !cover && !accident && Random.value < Mathf.Lerp(0.25f, 0.9f, danger + 0.3f);
            if (cough)
            {
                Invoke(nameof(Cough), 0.15f);
                Pose(Gesture.Cough, 1.45f);
            }
            var neighbour = StudentIdentity.Nearest(Identity.HeadPosition, 4f, Identity);
            if (neighbour != null)
            {
                LookAt(neighbour.HeadPosition, 3.5f);
                if (!cough && Personality == Temperament.Joker) PointAt(neighbour.HeadPosition);
            }
            if (TeacherAI.Instance != null)
                TeacherAI.Instance.HearNoise(seat, cover ? 3f : cough ? suspicionIfCoughed : suspicionIfHeard * (accident ? 1.3f : 1f), Identity);
        }

        void Cough()
        {
            if (!FuryMode.Active && !Identity.IsOut &&
                GameManager.Instance != null && GameManager.Instance.Result == MatchResult.None)
                Sfx.PlayAt(Sfx.Cough, Identity.HeadPosition, 0.8f);
        }

        void CancelGesture()
        {
            panic = cower = 0f;
            gesture = Gesture.None;
            pendingReaction = false;
            gestureEnd = committedUntil = 0f;
            if (body != null) body.localPosition = bodyRestPosition;
        }

        void Pose(Gesture next, float duration, float delay = 0f)
        {
            gesture = next;
            gestureStart = Time.time + delay;
            gestureEnd = gestureStart + duration;
            pendingReaction = false;
        }

        public void PrepareCough(float duration)
        {
            if (FuryMode.Active)
            {
                CancelClassCough();
                return;
            }
            committedUntil = 0f;
            Pose(Gesture.Cough, duration);
        }

        void PointAt(Vector3 point)
        {
            side = Mathf.Sign(transform.InverseTransformPoint(point).x);
            Pose(Gesture.Point, 1.8f);
        }

        public void WatchExit(Vector3 seat)
        {
            if (FuryMode.Active || committedUntil > 0f) return;
            reactionPoint = seat;
            side = Mathf.Sign(transform.InverseTransformPoint(seat).x);
            var reaction = Personality == Temperament.Joker ? Gesture.Point : Gesture.Flinch;
            Pose(reaction, 1.6f, Random.Range(0.1f, 0.6f));
            pendingReaction = true;
        }

        public void ReactToSmell(Vector3 point, float distance)
        {
            if (FuryMode.Active || Time.time - Identity.LastFartTime < 1.5f) return;
            reactionPoint = point + Vector3.up * 0.65f;
            side = Mathf.Sign(transform.InverseTransformPoint(point).x);
            var reaction = Personality == Temperament.Joker ? Gesture.Point :
                           Personality == Temperament.Nervous ? Gesture.Flinch : Gesture.Fan;
            Pose(reaction, Random.Range(1.9f, 3.2f), distance * 0.19f + Random.Range(0.08f, 0.48f));
            pendingReaction = true;
        }

        float PoseWeight => Mathf.SmoothStep(0f, 1f, Mathf.Min(Time.time - gestureStart, gestureEnd - Time.time) * 3.5f);

        // Model-space wrist targets for the existing IK rig. Leave locomotion and the player's rig alone.
        public void AnimateHands(ref Vector3 left, ref Vector3 right)
        {
            if (FuryMode.Active && (Identity.IsOut || Identity.KnockedOut)) return;
            AnimateGesture(ref left, ref right);
            if (panic <= 0f) return;

            float phase = (Time.time + bobOffset) * 34f;
            float spread = Mathf.Lerp(0.43f, 0.15f, cower);
            float height = Mathf.Lerp(0.48f, 0.73f, cower);
            float shake = Mathf.Lerp(0.055f, 0.012f, cower);
            float x = Mathf.Cos(phase) * shake;
            float y = Mathf.Sin(phase) * shake;
            left = Vector3.Lerp(left, new Vector3(-spread + x, height + y, 0.22f), panic);
            right = Vector3.Lerp(right, new Vector3(spread + x, height - y, 0.22f), panic);
        }

        void AnimateGesture(ref Vector3 left, ref Vector3 right)
        {
            float k = PoseWeight;
            if (k <= 0f) return;
            float age = Time.time - gestureStart;
            float wave = Mathf.Sin(age * 11f);
            switch (gesture)
            {
                case Gesture.Cough:
                case Gesture.Flinch:
                    right = Vector3.Lerp(right, new Vector3(0.10f, 0.32f + wave * 0.025f, 0.54f), k);
                    break;
                case Gesture.Fan:
                    left = Vector3.Lerp(left, new Vector3(-0.2f + wave * 0.15f, 0.28f, 0.6f), k);
                    break;
                case Gesture.Point:
                    var target = new Vector3(side * 0.55f, 0.21f + wave * 0.045f, 0.38f);
                    if (side > 0) right = Vector3.Lerp(right, target, k);
                    else left = Vector3.Lerp(left, target, k);
                    break;
                case Gesture.Doze:
                    left = Vector3.Lerp(left, new Vector3(-0.19f, 0.18f, 0.47f), k);
                    break;
                case Gesture.Fidget:
                    left += new Vector3(0.055f, 0.07f + 0.06f * wave, 0f) * k;
                    right += new Vector3(-0.055f, 0.07f - 0.06f * wave, 0f) * k;
                    break;
            }
        }

        void LookAt(Vector3 point, float seconds)
        {
            lookPoint = point;
            nextLookChange = Time.time + seconds;
        }

        void LateUpdate()
        {
            if (headBone == null || (FuryMode.Active && Identity.KnockedOut)) return;

            if (Identity.IsOut || GameManager.Instance == null || GameManager.Instance.Result != MatchResult.None)
            {
                headBone.localRotation = headRest;
                lookPitch = lookYaw = 0f;
                return;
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
            float yawLimit = 45f + 35f * panic;
            float targetYaw = Mathf.Clamp(Mathf.Atan2(local.x, local.z) * Mathf.Rad2Deg, -yawLimit, yawLimit);
            float targetPitch = Mathf.Clamp(-Mathf.Atan2(local.y, new Vector2(local.x, local.z).magnitude) * Mathf.Rad2Deg, -25f, 25f);
            if (gesture == Gesture.Doze) targetPitch = Mathf.Lerp(targetPitch, 31f, PoseWeight);
            if (gesture == Gesture.Cough) targetPitch += 10f * PoseWeight;
            float k = 1f - Mathf.Exp(-(6f + 6f * panic) * Time.deltaTime);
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
