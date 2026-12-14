using System.Collections.Generic;
using Unity.AI.Navigation;
using UnityEngine;
using UnityEngine.AI;

namespace GuessWhoFarted
{
    public enum TeacherTaskKind { ClassTask, OpenWindow, Patrol }

    [System.Serializable]
    public class TeacherTaskPoint
    {
        public string label;
        public Transform spot;          // where the teacher stands
        public Transform lookAt;        // what the teacher faces while working
        public TeacherTaskKind kind;
        public ClassroomWindow window;  // for OpenWindow
        public GradeComputer computer;  // optional: shows the teacher's progress on the screen
        public float workSeconds = 3f;
    }

    /// <summary>
    /// Bot teacher (used when the player is a student). Walks the classroom with a NavMeshAgent and
    /// does the same class tasks as a teacher player (board, typing marks, windows).
    /// A noise makes it walk over and sniff the air where the gas is. The same rules apply to every
    /// student, bot or player: whoever farted most recently near the stink is the likely culprit,
    /// but covering it with a cough (or the teacher not seeing it) makes the teacher guess, and it
    /// can blame a neighbour. When it is sure enough it hits that student with its ruler and the
    /// GameManager decides if they were guilty.
    /// </summary>
    [RequireComponent(typeof(NavMeshAgent))]
    public class TeacherAI : MonoBehaviour
    {
        public static TeacherAI Instance { get; private set; }

        public NavMeshSurface navMeshSurface;
        public Animator animator;
        [Tooltip("The visible model (kept on the floor); the animator's object when empty.")]
        public Transform model;
        [Tooltip("Moves the sloth teacher's arms (walking, working, ruler swing).")]
        public SlothPuppet puppet;
        public List<TeacherTaskPoint> route = new List<TeacherTaskPoint>();

        [Header("Hearing")]
        public float hearingRadius = 10f;
        public float seeingAngle = 80f;
        [Tooltip("When it doesn't see the noise, it blames whoever is nearest to a point this far off.")]
        public float guessError = 1.6f;
        public float investigateSeconds = 2.5f;

        [Header("Suspicion (per student, 0-100)")]
        public float chaseAtSuspicion = 50f;
        public float suspicionDecayPerSecond = 0.6f;

        [Header("Ruler")]
        public float hitReach = 1.4f;
        public float hitConfirmReach = 1.9f;
        public float swingDelay = 0.35f;
        public float chaseGiveUpSeconds = 12f;
        public float chaseSpeed = 2.2f;

        [Header("Sniffing (same rules for bots and the player)")]
        public float sniffSeconds = 2f;
        public float sniffRadius = 2.2f;
        [Tooltip("Only farts this recent still smell.")]
        public float smellMemory = 15f;
        public float sniffSuspicion = 40f;
        public float investigateCooldown = 6f;

        [Header("Shows what the teacher is doing (optional)")]
        public TMPro.TextMeshPro statusText;

        enum State { Walking, Working, Investigating, Sniffing, Chasing, Swinging, Fury }

        static readonly int SpeedParam = Animator.StringToHash("Speed");
        static readonly int WorkingParam = Animator.StringToHash("Working");
        static readonly int HitParam = Animator.StringToHash("Hit");

        readonly Dictionary<StudentIdentity, float> suspicion = new Dictionary<StudentIdentity, float>();

        NavMeshAgent agent;
        State state;
        int routeIndex = -1;
        float stateEndTime;
        float walkSpeed;
        float nextFuryHit;
        float nextInvestigateTime;
        float noiseConfidence;
        float workRemaining = -1f;
        readonly List<StudentIdentity> suspects = new List<StudentIdentity>();
        StudentIdentity chaseTarget;
        Vector3 lookTarget;

        void Awake()
        {
            agent = GetComponent<NavMeshAgent>();
            walkSpeed = agent.speed;
        }

        void OnEnable() => Instance = this;

        void OnDisable()
        {
            if (Instance == this) Instance = null;
        }

        void Start()
        {
            if (navMeshSurface != null && navMeshSurface.navMeshData == null) navMeshSurface.BuildNavMesh();
            agent.enabled = true;
            if (NavMesh.SamplePosition(transform.position, out var hit, 2f, NavMesh.AllAreas)) agent.Warp(hit.position);
            NextRoutePoint();
        }

        TeacherTaskPoint Current => routeIndex >= 0 && routeIndex < route.Count ? route[routeIndex] : null;

        /// <summary>How suspicious the teacher is of a student (0-100).</summary>
        public float SuspicionOf(StudentIdentity student) =>
            student != null && suspicion.TryGetValue(student, out var v) ? v : 0f;

        /// <summary>True while the teacher is hunting someone down (walking to a noise, chasing or swinging).</summary>
        public bool IsHunting => state == State.Investigating || state == State.Chasing || state == State.Swinging || state == State.Fury;

        /// <summary>True while the teacher is busy at a task (board, computer, window).</summary>
        public bool IsBusy => state == State.Working;

        public bool IsChasing(StudentIdentity student) =>
            (state == State.Chasing || state == State.Swinging || state == State.Fury) && chaseTarget == student;

        void Update()
        {
            if (FuryMode.Active && state != State.Fury)
            {
                PauseWork();
                state = State.Fury;
                agent.speed = 3f;
            }
            else if (!FuryMode.Active && state == State.Fury)
            {
                chaseTarget = null;
                agent.speed = walkSpeed;
                state = State.Walking;
                ResumeRoute();
            }

            if (puppet != null) puppet.working = state == State.Working && Current != null && Current.kind != TeacherTaskKind.Patrol;
            if (animator != null)
            {
                animator.SetFloat(SpeedParam, agent.velocity.magnitude);
                animator.SetBool(WorkingParam, state == State.Working && Current != null && Current.kind != TeacherTaskKind.Patrol);
            }

            var gm = GameManager.Instance;
            if (gm == null || gm.Result != MatchResult.None)
            {
                if (agent.isOnNavMesh) agent.isStopped = true;
                return;
            }

            DecaySuspicion();
            if (state == State.Fury)
            {
                ChaseNearestStudent();
                ShowStatus();
                return;
            }
            if (state != State.Chasing && state != State.Swinging) TryStartChase();
            ShowStatus();

            switch (state)
            {
                case State.Walking:
                    if (Arrived())
                    {
                        state = State.Working;
                        stateEndTime = Time.time + (workRemaining >= 0f ? workRemaining : Current != null ? Current.workSeconds : 1f);
                        workRemaining = -1f;
                        if (Current != null && Current.lookAt != null) lookTarget = Current.lookAt.position;
                    }
                    break;

                case State.Working:
                    FaceTowards(lookTarget);
                    if (Current != null && Current.computer != null)
                        Current.computer.ShowBotProgress(1f - (stateEndTime - Time.time) / Mathf.Max(0.1f, Current.workSeconds));
                    if (Time.time >= stateEndTime)
                    {
                        FinishTask(gm);
                        NextRoutePoint();
                    }
                    break;

                case State.Investigating:
                    if (Arrived() || Time.time >= stateEndTime)
                    {
                        state = State.Sniffing;
                        stateEndTime = Time.time + sniffSeconds;
                        if (agent.isOnNavMesh) agent.isStopped = true;
                    }
                    break;

                case State.Sniffing:
                    FaceTowards(lookTarget);
                    if (Time.time >= stateEndTime)
                    {
                        Sniff();
                        if (agent.isOnNavMesh) agent.isStopped = false;
                        if (state == State.Sniffing) ResumeRoute();
                    }
                    break;

                case State.Chasing:
                    if (chaseTarget == null || chaseTarget.IsOut || Time.time >= stateEndTime) { EndChase(); break; }
                    Vector3 targetPos = chaseTarget.HeadPosition;
                    if (FlatDistance(targetPos) <= hitReach)
                    {
                        state = State.Swinging;
                        stateEndTime = Time.time + swingDelay;
                        if (agent.isOnNavMesh) agent.isStopped = true;
                        if (animator != null) animator.SetTrigger(HitParam);
                        if (puppet != null) puppet.Hit();
                    }
                    else if (agent.isOnNavMesh)
                    {
                        agent.isStopped = false;
                        agent.SetDestination(SampleNear(targetPos));
                    }
                    break;

                case State.Swinging:
                    if (chaseTarget != null) FaceTowards(chaseTarget.HeadPosition);
                    if (Time.time >= stateEndTime)
                    {
                        // The swing lands only if the student didn't get away.
                        if (chaseTarget != null && FlatDistance(chaseTarget.HeadPosition) <= hitConfirmReach)
                            gm.TeacherHit(chaseTarget);
                        else
                            Sfx.PlayAt(Sfx.Slap, transform.position + transform.forward + Vector3.up, 0.4f);
                        EndChase();
                    }
                    break;
            }
        }

        // The NavMesh surface can sit a few centimetres above the real floor; keep the visible model on it.
        void LateUpdate()
        {
            var model = this.model != null ? this.model : animator != null ? animator.transform : null;
            if (model == null) return;
            Vector3 origin = transform.position + Vector3.up * 1f;
            if (Physics.Raycast(origin, Vector3.down, out var hit, 2.5f, 1 << 0, QueryTriggerInteraction.Ignore))
                model.position = new Vector3(model.position.x, hit.point.y, model.position.z);
        }

        void ChaseNearestStudent()
        {
            // Knocked-out students stay in the room briefly before IsOut changes.
            chaseTarget = null;
            float nearest = float.PositiveInfinity;
            foreach (var student in StudentIdentity.All)
            {
                if (student == null || student.IsOut || student.KnockedOut) continue;
                if (student.HeadPosition.y - transform.position.y > 1.9f) continue; // up on the balcony: out of reach
                float distance = FlatDistance(student.HeadPosition);
                if (distance >= nearest) continue;
                nearest = distance;
                chaseTarget = student;
            }
            bool inReach = nearest <= hitReach + 0.2f; // seated students are behind their desk and chair
            if (agent.isOnNavMesh)
            {
                agent.isStopped = chaseTarget == null || inReach;
                if (!agent.isStopped) agent.SetDestination(SampleNear(chaseTarget.HeadPosition));
            }
            if (!inReach) return;
            FaceTowards(chaseTarget.HeadPosition);
            if (Time.time < nextFuryHit) return;
            nextFuryHit = Time.time + 6f; // a few knockouts per fury, not the whole class
            if (puppet != null) puppet.Hit();
            chaseTarget.KnockOut(chaseTarget.HeadPosition);
        }

        void DecaySuspicion()
        {
            if (suspicion.Count == 0) return;
            suspects.Clear();
            foreach (var student in suspicion.Keys) suspects.Add(student);
            foreach (var k in suspects)
                suspicion[k] = Mathf.Max(0f, suspicion[k] - suspicionDecayPerSecond * Time.deltaTime);
        }

        void TryStartChase()
        {
            StudentIdentity best = null;
            float bestValue = chaseAtSuspicion;
            foreach (var pair in suspicion)
                if (pair.Key != null && !pair.Key.IsOut && pair.Value >= bestValue) { best = pair.Key; bestValue = pair.Value; }
            if (best == null) return;

            PauseWork();
            chaseTarget = best;
            state = State.Chasing;
            stateEndTime = Time.time + chaseGiveUpSeconds;
            agent.speed = chaseSpeed;
        }

        void PauseWork()
        {
            if (state != State.Working || Current == null) return;
            workRemaining = Mathf.Max(0f, stateEndTime - Time.time);
            if (Current.computer != null) Current.computer.ShowBotProgress(-1f);
        }

        void EndChase()
        {
            if (chaseTarget != null) suspicion[chaseTarget] = 0f;
            chaseTarget = null;
            agent.speed = walkSpeed;
            ResumeRoute();
        }

        void FinishTask(GameManager gm)
        {
            var task = Current;
            if (task == null) return;
            if (task.kind == TeacherTaskKind.ClassTask) gm.CompleteTask();
            else if (task.kind == TeacherTaskKind.OpenWindow && task.window != null) task.window.SetOpen(true);
            if (task.computer != null) task.computer.ShowBotProgress(-1f);
        }

        void NextRoutePoint()
        {
            if (route.Count == 0) return;
            routeIndex = (routeIndex + 1) % route.Count;
            GoTo(Current.spot.position, State.Walking);
        }

        void ResumeRoute()
        {
            if (Current == null) { NextRoutePoint(); return; }
            GoTo(Current.spot.position, State.Walking);
        }

        /// <summary>
        /// At the noise: who smells? Students near the gas who farted recently are the candidates.
        /// With a clear noise the teacher picks the real one; after a cough it may pick a neighbour.
        /// </summary>
        void Sniff()
        {
            var near = new List<StudentIdentity>();
            StudentIdentity culprit = null;
            float newest = float.MinValue;
            foreach (var s in StudentIdentity.All)
            {
                if (s == null || s.IsOut) continue;
                if (Flat(s.HeadPosition - lookTarget).magnitude > sniffRadius) continue;
                near.Add(s);
                if (s.FartedWithin(smellMemory) && s.LastFartTime > newest) { newest = s.LastFartTime; culprit = s; }
            }
            if (near.Count == 0) return;
            StudentIdentity blamed = culprit;
            if (blamed == null || Random.value > noiseConfidence) blamed = near[Random.Range(0, near.Count)];
            suspicion.TryGetValue(blamed, out float current);
            suspicion[blamed] = Mathf.Min(100f, current + sniffSuspicion * (culprit != null ? 1f : 0.4f));
            lookTarget = blamed.HeadPosition;
        }

        void ShowStatus()
        {
            if (statusText == null) return;
            string text;
            switch (state)
            {
                case State.Working:
                    var t = Current;
                    int pct = t != null ? Mathf.Clamp(Mathf.RoundToInt(100f * (1f - (stateEndTime - Time.time) / Mathf.Max(0.1f, t.workSeconds))), 0, 100) : 0;
                    text = t != null ? t.label + " " + pct + "%" : "";
                    break;
                case State.Walking: text = Current != null ? "Going: " + Current.label : ""; break;
                case State.Investigating: text = "What was that?!"; break;
                case State.Sniffing: text = "*sniff sniff*"; break;
                case State.Chasing:
                case State.Fury:
                case State.Swinging: text = chaseTarget != null ? "You, " + chaseTarget.displayName + "!" : "Who was it?!"; break;
                default: text = ""; break;
            }
            if (statusText.text != text) statusText.text = text;
            var cam = Camera.main;
            if (cam != null) statusText.transform.rotation = Quaternion.LookRotation(statusText.transform.position - cam.transform.position);
        }

        /// <summary>
        /// Called when a student makes a noise (fart, cough, hand slap). If the teacher sees where it came
        /// from it blames the right student; otherwise it blames whoever sits nearest to where it thinks it was.
        /// </summary>
        public void HearNoise(Vector3 position, float amount, StudentIdentity source)
        {
            var gm = GameManager.Instance;
            if (gm == null || gm.Result != MatchResult.None) return;

            float distance = Vector3.Distance(transform.position, position);
            if (distance > hearingRadius) return;

            float falloff = 1f - 0.5f * (distance / hearingRadius);
            Vector3 toNoise = Flat(position - transform.position);
            bool seen = toNoise.sqrMagnitude > 0.01f && Vector3.Angle(transform.forward, toNoise) < seeingAngle * 0.5f;

            StudentIdentity blamed = source;
            if (!seen)
            {
                Vector2 r = Random.insideUnitCircle * guessError;
                var guess = StudentIdentity.Nearest(position + new Vector3(r.x, 0f, r.y), 4f);
                if (guess != null) blamed = guess;
            }
            if (blamed != null)
            {
                suspicion.TryGetValue(blamed, out float current);
                suspicion[blamed] = Mathf.Min(100f, current + amount * falloff * (seen ? 1.5f : 1f));
            }

            // How sure the teacher can be when sniffing: seen > heard clearly > covered by a cough.
            if ((state == State.Walking || state == State.Working) && amount >= 5f && Time.time >= nextInvestigateTime)
            {
                PauseWork();
                noiseConfidence = seen ? 0.95f : (amount >= 10f ? 0.8f : 0.45f);
                nextInvestigateTime = Time.time + investigateCooldown;
                lookTarget = position;
                Vector3 toward = Vector3.MoveTowards(transform.position, position, Mathf.Max(0f, distance - 1.5f));
                GoTo(toward, State.Investigating);
                stateEndTime = Time.time + 2f + distance / Mathf.Max(0.1f, agent.speed);
            }
        }

        void GoTo(Vector3 destination, State newState)
        {
            state = newState;
            if (!agent.isOnNavMesh) return;
            agent.isStopped = false;
            agent.SetDestination(SampleNear(destination));
        }

        static Vector3 SampleNear(Vector3 p) =>
            NavMesh.SamplePosition(new Vector3(p.x, 0f, p.z), out var hit, 2f, NavMesh.AllAreas) ? hit.position : p;

        bool Arrived()
        {
            if (!agent.isOnNavMesh) return true;
            return !agent.pathPending && agent.remainingDistance <= agent.stoppingDistance + 0.15f;
        }

        void FaceTowards(Vector3 point)
        {
            Vector3 dir = Flat(point - transform.position);
            if (dir.sqrMagnitude < 0.01f) return;
            transform.rotation = Quaternion.RotateTowards(transform.rotation, Quaternion.LookRotation(dir), 240f * Time.deltaTime);
        }

        float FlatDistance(Vector3 p) => Flat(p - transform.position).magnitude;

        static Vector3 Flat(Vector3 v) => new Vector3(v.x, 0f, v.z);
    }
}
