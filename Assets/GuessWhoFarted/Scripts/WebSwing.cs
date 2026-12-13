using UnityEngine;
using UnityEngine.InputSystem;

namespace GuessWhoFarted
{
    /// <summary>
    /// Test menu option "Web swing": aim a hand at a wall or the ceiling (a ring shows where the web
    /// will stick, with aim assist), pull its trigger to shoot a web, and swing while you hold it.
    /// The web flies out with a little sag, pulls you in slowly, lets you build speed by swinging, and
    /// flings you forward and up when you let go. Both hands work at once.
    /// </summary>
    public class WebSwing : MonoBehaviour
    {
        public InputActionProperty rightAction;
        public InputActionProperty leftAction;
        public Material lineMaterial;
        public Material reticleMaterial;
        public float maxDistance = 40f;
        [Tooltip("Aim assist: how far off the pointing line (degrees) a surface can still be picked.")]
        public float assistAngle = 14f;
        [Tooltip("Metres per second the web shortens while held.")]
        public float reelSpeed = 1.6f;
        public float minLength = 1.2f;
        [Tooltip("Extra push along the swing, so swings build speed (m/s²).")]
        public float swingBoost = 3f;
        [Tooltip("Speed bonus when you let go (fraction of your speed) plus a little lift (m/s).")]
        public float releaseBoost = 0.25f;
        public float releaseLift = 2f;
        public float webTravelSpeed = 90f;
        public LayerMask hitLayers = 1; // Default: walls, ceiling, furniture

        const int Points = 14;

        class Web
        {
            public bool isRight;
            public bool attached;     // web stuck and holding you
            public bool shooting;     // web still flying out
            public Vector3 anchor;
            public float length;
            public float travel;      // 0..1 how far the web has flown
            public LineRenderer line;
            public Transform reticle;
        }

        readonly Web right = new Web { isRight = true }, left = new Web();
        Rigidbody body;
        GorillaLocomotion.Player player;
        readonly Vector3[] pts = new Vector3[Points];

        void Awake()
        {
            body = GetComponent<Rigidbody>();
            player = GetComponent<GorillaLocomotion.Player>();
            foreach (var w in new[] { right, left })
            {
                w.line = MakeLine(w.isRight ? "Web R" : "Web L");
                w.reticle = MakeReticle(w.isRight ? "Web Aim R" : "Web Aim L");
            }
        }

        void OnEnable()
        {
            rightAction.action?.Enable();
            leftAction.action?.Enable();
        }

        LineRenderer MakeLine(string n)
        {
            var go = new GameObject(n);
            go.transform.SetParent(transform, false);
            var line = go.AddComponent<LineRenderer>();
            line.positionCount = Points;
            line.widthCurve = new AnimationCurve(new Keyframe(0f, 0.012f), new Keyframe(1f, 0.02f));
            line.useWorldSpace = true;
            line.numCapVertices = 2;
            line.sharedMaterial = lineMaterial;
            line.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            line.enabled = false;
            return line;
        }

        Transform MakeReticle(string n)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            go.name = n;
            Destroy(go.GetComponent<Collider>());
            go.transform.localScale = Vector3.one * 0.12f;
            var r = go.GetComponent<Renderer>();
            r.sharedMaterial = reticleMaterial != null ? reticleMaterial : lineMaterial;
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            go.SetActive(false);
            return go.transform;
        }

        static bool Held(InputActionProperty p)
        {
            var a = p.action;
            return a != null && a.enabled && a.ReadValue<float>() > 0.5f;
        }

        Transform Hand(bool isRight) => player == null ? null : (isRight ? player.rightHandFollower : player.leftHandFollower);

        void Update()
        {
            Handle(right, Held(rightAction), Hand(true));
            Handle(left, Held(leftAction), Hand(false));
        }

        /// <summary>Where a web from this hand would stick: straight ahead, or the best spot near the line (aim assist).</summary>
        bool FindTarget(Transform hand, out Vector3 point)
        {
            Vector3 origin = hand.position, dir = hand.forward;
            if (Physics.Raycast(origin, dir, out var hit, maxDistance, hitLayers, QueryTriggerInteraction.Ignore)) { point = hit.point; return true; }
            if (Physics.SphereCast(origin, 0.5f, dir, out hit, maxDistance, hitLayers, QueryTriggerInteraction.Ignore)) { point = hit.point; return true; }
            // Rings of rays around the pointing line; prefer spots that are higher up (better swings).
            float best = float.MinValue; point = Vector3.zero;
            for (int ring = 1; ring <= 3; ring++)
            {
                float angle = assistAngle * ring / 3f;
                for (int k = 0; k < 8; k++)
                {
                    var d = Quaternion.AngleAxis(k * 45f, dir) * (Quaternion.AngleAxis(angle, hand.right) * dir);
                    if (!Physics.Raycast(origin, d, out hit, maxDistance, hitLayers, QueryTriggerInteraction.Ignore)) continue;
                    float score = hit.point.y - angle * 0.1f;
                    if (score > best) { best = score; point = hit.point; }
                }
                if (best > float.MinValue) return true;
            }
            return false;
        }

        void Handle(Web web, bool held, Transform hand)
        {
            bool active = Session.WebSwing && hand != null;
            if (!active || !held)
            {
                if (web.attached && active) Release(web);
                web.attached = web.shooting = false;
                web.line.enabled = false;
                // Aim ring: where the web would go.
                Vector3 aim = Vector3.zero;
                bool show = active && FindTarget(hand, out aim);
                if (show) web.reticle.position = aim;
                if (web.reticle.gameObject.activeSelf != show) web.reticle.gameObject.SetActive(show);
                return;
            }
            web.reticle.gameObject.SetActive(false);

            if (!web.attached && !web.shooting)
            {
                if (!FindTarget(hand, out var target)) return;
                web.shooting = true;
                web.travel = 0f;
                web.anchor = target;
                Sfx.PlayAt(Sfx.Click, hand.position, 0.5f);
                Haptic(web.isRight, 0.4f, 0.05f);
            }

            if (web.shooting)
            {
                float dist = Mathf.Max(0.1f, Vector3.Distance(hand.position, web.anchor));
                web.travel = Mathf.Min(1f, web.travel + webTravelSpeed * Time.deltaTime / dist);
                if (web.travel >= 1f)
                {
                    web.shooting = false;
                    web.attached = true;
                    web.length = Mathf.Max(minLength, Vector3.Distance(body.position, web.anchor));
                    Haptic(web.isRight, 0.7f, 0.08f);
                }
            }

            // Draw: while flying the web sags a little and reaches out; once stuck it is straight.
            web.line.enabled = true;
            Vector3 start = hand.position;
            Vector3 tip = Vector3.Lerp(start, web.anchor, web.travel);
            float sag = web.attached ? 0f : 0.25f * (1f - web.travel) * Vector3.Distance(start, tip) * 0.2f;
            for (int i = 0; i < Points; i++)
            {
                float t = i / (float)(Points - 1);
                pts[i] = Vector3.Lerp(start, tip, t) + Vector3.down * sag * Mathf.Sin(Mathf.PI * t);
            }
            web.line.SetPositions(pts);
        }

        void Release(Web web)
        {
            // Let go: keep the speed with a bonus, plus a little lift (a fling).
            Vector3 v = body.linearVelocity;
            body.linearVelocity = v * (1f + releaseBoost) + Vector3.up * releaseLift * transform.lossyScale.y;
            Haptic(web.isRight, 0.3f, 0.04f);
        }

        static void Haptic(bool isRight, float amplitude, float seconds)
        {
            var device = UnityEngine.XR.InputDevices.GetDeviceAtXRNode(isRight ? UnityEngine.XR.XRNode.RightHand : UnityEngine.XR.XRNode.LeftHand);
            if (device.isValid) device.SendHapticImpulse(0u, amplitude, seconds);
        }

        void FixedUpdate()
        {
            if (body == null) return;
            Constrain(right);
            Constrain(left);
        }

        void Constrain(Web web)
        {
            if (!web.attached) return;
            web.length = Mathf.Max(minLength, web.length - reelSpeed * Time.fixedDeltaTime);
            Vector3 fromAnchor = body.position - web.anchor;
            float distance = fromAnchor.magnitude;
            if (distance < 0.001f) return;
            Vector3 dir = fromAnchor / distance;
            Vector3 v = body.linearVelocity;

            // Swing pump: push a little along the direction you are already swinging.
            Vector3 tangent = Vector3.ProjectOnPlane(v, dir);
            if (tangent.sqrMagnitude > 0.25f) v += tangent.normalized * swingBoost * Time.fixedDeltaTime;

            if (distance > web.length)
            {
                // Taut rope: cancel the speed that would stretch it and put the body back on the rope.
                float outward = Vector3.Dot(v, dir);
                if (outward > 0f) v -= dir * outward;
                body.position = web.anchor + dir * web.length;
            }
            body.linearVelocity = v;
        }
    }
}
