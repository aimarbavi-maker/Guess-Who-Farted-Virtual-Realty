using UnityEngine;
using UnityEngine.InputSystem;

namespace GuessWhoFarted
{
    /// <summary>
    /// Test menu option "Web swing": pull a trigger to shoot a web from that hand to the wall or
    /// ceiling it points at, and swing on it while you hold the trigger. The web acts like a rope:
    /// it never gets longer, and it slowly reels you in.
    /// </summary>
    public class WebSwing : MonoBehaviour
    {
        public InputActionProperty rightAction;
        public InputActionProperty leftAction;
        public Material lineMaterial;
        public float maxDistance = 35f;
        [Tooltip("Metres per second the web shortens while held.")]
        public float reelSpeed = 1.2f;
        public float minLength = 1f;
        public LayerMask hitLayers = 1; // Default: walls, ceiling, furniture

        class Web
        {
            public bool attached;
            public Vector3 anchor;
            public float length;
            public LineRenderer line;
        }

        readonly Web right = new Web(), left = new Web();
        Rigidbody body;
        GorillaLocomotion.Player player;

        void Awake()
        {
            body = GetComponent<Rigidbody>();
            player = GetComponent<GorillaLocomotion.Player>();
            right.line = MakeLine("Web R");
            left.line = MakeLine("Web L");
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
            line.positionCount = 2;
            line.widthMultiplier = 0.015f;
            line.useWorldSpace = true;
            line.sharedMaterial = lineMaterial;
            line.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            line.enabled = false;
            return line;
        }

        static bool Held(InputActionProperty p)
        {
            var a = p.action;
            return a != null && a.enabled && a.ReadValue<float>() > 0.5f;
        }

        Transform Hand(bool isRight)
        {
            if (player == null) return null;
            return isRight ? player.rightHandFollower : player.leftHandFollower;
        }

        void Update()
        {
            Handle(right, Held(rightAction), Hand(true));
            Handle(left, Held(leftAction), Hand(false));
        }

        void Handle(Web web, bool held, Transform hand)
        {
            if (!Session.WebSwing || hand == null || !held)
            {
                web.attached = false;
                web.line.enabled = false;
                return;
            }
            if (!web.attached)
            {
                // Shoot along the hand (where the controller points).
                if (!Physics.Raycast(hand.position, hand.forward, out var hit, maxDistance, hitLayers, QueryTriggerInteraction.Ignore)) return;
                web.attached = true;
                web.anchor = hit.point;
                web.length = Mathf.Max(minLength, Vector3.Distance(body.position, hit.point));
                Sfx.PlayAt(Sfx.Click, hand.position, 0.5f);
            }
            web.line.enabled = true;
            web.line.SetPosition(0, hand.position);
            web.line.SetPosition(1, web.anchor);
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
            if (distance <= web.length || distance < 0.001f) return;
            // Taut rope: cancel the speed that would stretch it and put the body back on the rope.
            Vector3 dir = fromAnchor / distance;
            Vector3 v = body.linearVelocity;
            float outward = Vector3.Dot(v, dir);
            if (outward > 0f) body.linearVelocity = v - dir * outward;
            body.position = web.anchor + dir * web.length;
        }
    }
}
