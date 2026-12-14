using UnityEngine;

namespace GuessWhoFarted
{
    /// <summary>
    /// Glue on the player rig: turns the role controllers, tools and body on or off, applies the
    /// test-menu options (fly, speed, super jump) and moves the player out of class when caught.
    /// </summary>
    [RequireComponent(typeof(GorillaLocomotion.Player))]
    public class PlayerRig : MonoBehaviour
    {
        public StudentFartController studentController;
        public TeacherPlayerController teacherController;
        public StudentIdentity identity;
        public GameObject sprayBottle;
        public GameObject studentBody;
        public GameObject teacherBody;
        public Transform rightHand;
        public UnityEngine.InputSystem.InputActionProperty flyAction;
        public float flySpeed = 4f;
        [Tooltip("How fast flying speeds up while the grip is held.")]
        public float flyAcceleration = 2.5f;
        [Tooltip("How fast you slow down after letting go (lower = longer glide).")]
        public float flyGlide = 1.2f;
        [Tooltip("How fast you slow down while your body slides on the floor with no hand touching (higher = less slide).")]
        public float groundDrag = 4f;

        GorillaLocomotion.Player locomotion;
        Rigidbody body;
        float baseMaxJumpSpeed, baseJumpMultiplier, baseMaxArmLength;
        float appliedSize = 1f;

        void Awake()
        {
            locomotion = GetComponent<GorillaLocomotion.Player>();
            body = GetComponent<Rigidbody>();
            baseMaxJumpSpeed = locomotion.maxJumpSpeed;
            baseJumpMultiplier = locomotion.jumpMultiplier;
            baseMaxArmLength = locomotion.maxArmLength;
            if (identity != null) identity.OutChanged += OnOutChanged;
            ApplyRole(Session.Role);
        }

        void OnEnable() => flyAction.action?.Enable();
        void OnDisable() => flyAction.action?.Disable();

        public void ApplyRole(PlayerRole role)
        {
            bool inClass = GameManager.Instance != null;
            bool teacher = role == PlayerRole.Teacher;
            if (studentController != null) studentController.enabled = inClass && !teacher;
            if (teacherController != null) teacherController.enabled = inClass && teacher;
            if (sprayBottle != null) sprayBottle.SetActive(inClass && teacher);
            if (identity != null) identity.enabled = inClass && !teacher;
            if (studentBody != null) studentBody.SetActive(!teacher);
            if (teacherBody != null) teacherBody.SetActive(teacher);
        }

        void OnOutChanged(bool isOut)
        {
            var gm = GameManager.Instance;
            if (gm == null) return;
            Transform spot = isOut ? gm.hallwaySpot : gm.studentReturnSpot;
            if (spot != null) Teleport(spot);
        }

        bool Grounded()
        {
            var b = locomotion.bodyCollider.bounds;
            return Physics.Raycast(b.center, Vector3.down, b.extents.y + 0.05f, locomotion.locomotionEnabledLayers, QueryTriggerInteraction.Ignore);
        }

        public void Teleport(Transform spot)
        {
            body.linearVelocity = Vector3.zero;
            transform.SetPositionAndRotation(spot.position, spot.rotation);
            body.position = spot.position; // the Rigidbody would put the rig back where it was
            body.rotation = spot.rotation;
            Physics.SyncTransforms();
            // The hands start again where the controllers are, not dragged across the room from the old spot.
            locomotion.leftHandFollower.position = locomotion.leftHandTransform.position;
            locomotion.rightHandFollower.position = locomotion.rightHandTransform.position;
            locomotion.InitializeValues();
            var desktop = GetComponent<DesktopPlayer>();
            if (desktop != null) desktop.FaceYaw(spot.eulerAngles.y);
        }

        void Update()
        {
            float jumpBoost = Session.SuperJump ? 2f : 1f;
            locomotion.maxJumpSpeed = baseMaxJumpSpeed * Session.SpeedMultiplier * jumpBoost;
            locomotion.jumpMultiplier = baseJumpMultiplier * Mathf.Lerp(1f, Session.SpeedMultiplier, 0.5f) * (Session.SuperJump ? 1.4f : 1f);

            // Long arms and size from the test menu.
            float arms = Session.LongArms ? 1.5f : 1f;
            locomotion.armLengthMultiplier = arms;
            locomotion.maxArmLength = baseMaxArmLength * Session.Size * arms;
            if (!Mathf.Approximately(appliedSize, Session.Size))
            {
                // Grow or shrink around the feet. Lift a little first, so no hand starts inside the
                // floor (it would fall through), then start the hands again from where they are.
                appliedSize = Session.Size;
                body.linearVelocity = Vector3.zero;
                transform.position += Vector3.up * 0.3f;
                body.position = transform.position;
                transform.localScale = Vector3.one * appliedSize;
                Physics.SyncTransforms();
                locomotion.leftHandFollower.position = locomotion.leftHandTransform.position;
                locomotion.rightHandFollower.position = locomotion.rightHandTransform.position;
                locomotion.InitializeValues();
            }

            // Ground friction: slide a little after running, but don't skate like on ice.
            if (!Session.Fly && !locomotion.wasLeftHandTouching && !locomotion.wasRightHandTouching && Grounded())
            {
                float keep = Mathf.Exp(-groundDrag * Time.deltaTime);
                body.linearVelocity = new Vector3(body.linearVelocity.x * keep, body.linearVelocity.y, body.linearVelocity.z * keep);
            }

            body.useGravity = !Session.Fly;
            if (Session.Fly)
            {
                // Smooth flying (like creative mode): speed builds up while you hold the grip and
                // fades away slowly when you let go, so you glide instead of stopping dead.
                bool flying = flyAction.action != null && flyAction.action.IsPressed();
                Vector3 wanted = flying ? rightHand.forward * flySpeed * Session.SpeedMultiplier * Session.Size : Vector3.zero;
                float rate = flying ? flyAcceleration : flyGlide;
                body.linearVelocity = Vector3.Lerp(body.linearVelocity, wanted, 1f - Mathf.Exp(-rate * Time.deltaTime));
            }
        }
    }
}
