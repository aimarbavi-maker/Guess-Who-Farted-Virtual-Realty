using UnityEngine;
using UnityEngine.Rendering;

namespace GuessWhoFarted
{
    /// <summary>
    /// Once per class, at a random moment, the teacher goes into a 30 s fury: a flickering purple aura, tense drums,
    /// the balcony force field switches off, and a fast closed-fist punch (grip + trigger) knocks a student out.
    /// The bot teacher chases the nearest student instead (see TeacherAI). Written with ChatGPT's help.
    /// </summary>
    public class FuryMode : MonoBehaviour
    {
        public float duration = 30f;
        public Vector2 startBetween = new Vector2(60f, 150f);
        public AudioClip music;
        public GameObject[] balconyBarriers;
        [Tooltip("Transparent glowing material for the aura (made by the scene builder so its shader is in the build).")]
        public Material auraMaterial;

        public static FuryMode Instance;
        public static bool Active;
        public float TimeLeft;
        public static event System.Action<bool> Changed;

        static readonly Color Purple = new Color(0.75f, 0.2f, 1f);
        readonly Collider[] hits = new Collider[32];
        float startAt;
        bool started;
        AudioSource loop;
        Transform teacher;
        GameObject shell;
        Material glow;
        Light auraLight;
        GorillaHands hands;
        Vector3? lastLeft, lastRight;
        float nextNetHit;

        void OnEnable()
        {
            Instance = this;
            SetBarriers(true);
        }

        void Start() => startAt = Random.Range(startBetween.x, startBetween.y);

        void OnDisable()
        {
            if (Instance != this) return;
            if (Active) EndFury();
            if (loop != null) Destroy(loop);
            Instance = null;
        }

        void SetBarriers(bool closed)
        {
            if (balconyBarriers == null) return;
            foreach (var barrier in balconyBarriers)
                if (barrier != null) barrier.SetActive(closed);
        }

        void LateUpdate()
        {
            var gm = GameManager.Instance;
            bool playing = gm != null && gm.Result == MatchResult.None;
            if (Active)
            {
                TimeLeft -= Time.deltaTime;
                if (!playing || TimeLeft <= 0f) EndFury();
            }
            else if (!started && playing && gm.matchDuration - gm.TimeLeft >= startAt)
            {
                StartFury(gm);
            }

            if (!Active)
            {
                if (loop != null)
                {
                    loop.volume = Mathf.MoveTowards(loop.volume, 0f, 0.6f * Time.deltaTime);
                    if (loop.volume <= 0f) Destroy(loop);
                }
                return;
            }

            if (teacher != null)
            {
                shell.transform.position = teacher.position + Vector3.up * (IsLocalTeacher ? -0.45f : 0.78f);
                float pulse = 1f + 0.22f * Mathf.Sin(Time.time * 12f) + Random.Range(-0.15f, 0.15f);
                var color = Purple;
                color.a = 0.13f * pulse;
                glow.color = color;
                auraLight.intensity = 3f * pulse;
            }
            if (hands != null)
            {
                CheckPunch(hands.left, false, ref lastLeft);
                CheckPunch(hands.right, true, ref lastRight);
            }
        }

        bool IsLocalTeacher => Session.Role == PlayerRole.Teacher;

        void StartFury(GameManager gm)
        {
            started = Active = true;
            TimeLeft = duration;
            SetBarriers(false);
            if (IsLocalTeacher)
            {
                var cam = Camera.main;
                if (cam != null) teacher = cam.transform;
                var rig = GorillaLocomotion.Player.Instance;
                if (rig != null) hands = rig.GetComponentInChildren<GorillaHands>();
            }
            else if (TeacherAI.Instance != null) teacher = TeacherAI.Instance.transform;

            if (teacher != null)
            {
                Popup.Show("TEACHER FURY!", teacher.position + Vector3.up * (IsLocalTeacher ? 0.4f : 1.8f), Purple, gm.popupFont);
                CreateAura();
            }
            Sfx.Play2D(Sfx.Bell);
            if (music == null) music = Sfx.FuryMusic;
            if (music != null)
            {
                loop = gameObject.AddComponent<AudioSource>();
                loop.clip = music;
                loop.loop = true;
                loop.spatialBlend = 0f;
                loop.volume = 0.6f;
                loop.Play();
            }
            Changed?.Invoke(true);
        }

        void EndFury()
        {
            Active = false;
            TimeLeft = 0f;
            SetBarriers(true);
            if (shell != null) Destroy(shell);
            if (glow != null) Destroy(glow);
            Changed?.Invoke(false);
        }

        void CreateAura()
        {
            shell = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            shell.name = "Teacher Fury";
            var collider = shell.GetComponent<Collider>();
            collider.enabled = false;
            Destroy(collider);
            shell.transform.localScale = IsLocalTeacher ? new Vector3(0.68f, 0.52f, 0.6f) : new Vector3(1f, 1.7f, 0.95f);
            glow = auraMaterial != null ? new Material(auraMaterial) : new Material(Shader.Find("Universal Render Pipeline/Unlit"));
            glow.SetFloat("_Surface", 1f);
            glow.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            glow.SetOverrideTag("RenderType", "Transparent");
            glow.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha);
            glow.SetFloat("_DstBlend", (float)BlendMode.One);
            glow.SetFloat("_ZWrite", 0f);
            glow.renderQueue = (int)RenderQueue.Transparent;
            var renderer = shell.GetComponent<MeshRenderer>();
            renderer.sharedMaterial = glow;
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            auraLight = shell.AddComponent<Light>();
            auraLight.type = LightType.Point;
            auraLight.color = Purple;
            auraLight.range = 2.5f;
            auraLight.shadows = LightShadows.None;
        }

        void CheckPunch(GorillaHands.Hand hand, bool isRight, ref Vector3? previous)
        {
            var wrist = hand.wrist != null ? hand.wrist : hand.follow;
            if (wrist == null) { previous = null; return; }
            Vector3 point = wrist.position;
            float distance = previous.HasValue ? Vector3.Distance(previous.Value, point) : 0f;
            previous = point;
            if (hand.gripValue <= 0.7f || hand.triggerValue <= 0.7f || Time.deltaTime <= 0f ||
                distance / Time.deltaTime <= 1.6f) return;

            int count = Physics.OverlapSphereNonAlloc(point, 0.25f, hits, ~0, QueryTriggerInteraction.Collide);
            for (int i = 0; i < count; i++)
            {
                var netPlayer = hits[i].GetComponentInParent<NetPlayer>();
                if (netPlayer != null)
                {
                    // The remote player can still overlap both fists while the RPC travels.
                    if (netPlayer.IsOwner || Time.time < nextNetHit) continue;
                    nextNetHit = Time.time + 0.3f;
                    netPlayer.KnockOutRpc();
                }
                else
                {
                    var student = hits[i].GetComponentInParent<StudentIdentity>();
                    if (student == null || student.isPlayer || student.IsOut || student.KnockedOut) continue;
                    Vector3 hitPoint = hits[i].ClosestPoint(point);
                    student.KnockOut(hitPoint);
                }
                Haptics.Pulse(isRight, 1f, 0.2f);
            }
        }
    }
}
