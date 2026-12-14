using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.XR;

namespace GuessWhoFarted
{
    /// <summary>
    /// When no headset is running (the PC game, or the editor without Link), the VR rig is driven with
    /// keyboard and mouse instead: WASD to walk, mouse to look, Space to jump, F to fart, Q for the
    /// roulette, C to cough, M for the menu, click to press menu buttons and to swing the ruler.
    /// </summary>
    [DefaultExecutionOrder(-50)]
    public class DesktopPlayer : MonoBehaviour
    {
        public static bool Active { get; private set; }
        /// <summary>Where the body collider sits under the head on the VR rig.</summary>
        public static Vector3 BodyOffset { get; private set; }

        public float walkSpeed = 3f;
        public float jumpSpeed = 4.5f;
        public float mouseSensitivity = 0.12f;

        GorillaLocomotion.Player locomotion;
        Rigidbody body;
        Transform cam, leftHand, rightHand;
        TeacherPlayerController teacher;
        float yaw, pitch, swingStart = -10f;

        /// <summary>After a teleport: look the way the spot faces (the mouse look keeps its own angle).</summary>
        public void FaceYaw(float newYaw) { yaw = newYaw; pitch = 0f; }

        void Start()
        {
            Active = !UnityEngine.XR.XRSettings.isDeviceActive && !Application.isMobilePlatform;
            if (!Active) { enabled = false; return; }

            locomotion = GetComponent<GorillaLocomotion.Player>();
            body = GetComponent<Rigidbody>();
            teacher = GetComponent<TeacherPlayerController>();
            cam = locomotion.headCollider.transform;
            leftHand = locomotion.leftHandTransform;
            rightHand = locomotion.rightHandTransform;
            foreach (var driver in GetComponentsInChildren<TrackedPoseDriver>(true)) driver.enabled = false;
            locomotion.enabled = false;
            body.isKinematic = false;
            yaw = transform.eulerAngles.y;
            cam.localPosition = new Vector3(0f, 1f, 0f);
            // The body collider hangs under the head; keep it upright when you look up and down.
            var bodyCollider = locomotion.bodyCollider.transform;
            BodyOffset = bodyCollider.localPosition;
            bodyCollider.SetParent(cam.parent, false);
            bodyCollider.SetLocalPositionAndRotation(cam.localPosition + BodyOffset, Quaternion.identity);

            // Keyboard keys on the same actions the controllers use.
            var fart = GetComponent<StudentFartController>();
            if (fart != null)
            {
                Bind(fart.fartAction.action, "<Keyboard>/f");
                Bind(fart.coverAction.action, "<Keyboard>/q");
                Bind(fart.coughAction.action, "<Keyboard>/c");
            }
            var menu = FindAnyObjectByType<ModMenu>(FindObjectsInactive.Include);
            if (menu != null) Bind(menu.toggleAction.action, "<Keyboard>/m");
        }

        static void Bind(InputAction action, string path)
        {
            if (action == null) return;
            bool was = action.enabled;
            action.Disable();
            action.AddBinding(path);
            if (was) action.Enable();
        }

        void Update()
        {
            var kb = Keyboard.current;
            var mouse = Mouse.current;
            if (kb == null || mouse == null) return;

            if (kb.escapeKey.wasPressedThisFrame) Cursor.lockState = CursorLockMode.None;
            bool locked = Cursor.lockState == CursorLockMode.Locked;
            if (mouse.leftButton.wasPressedThisFrame)
            {
                if (!locked) Cursor.lockState = CursorLockMode.Locked;
                else Click();
            }
            if (locked)
            {
                var d = mouse.delta.ReadValue() * mouseSensitivity;
                yaw += d.x;
                pitch = Mathf.Clamp(pitch - d.y, -80f, 80f);
            }
            cam.rotation = Quaternion.Euler(pitch, yaw, 0f);

            // Walk where you look (flat), keep the falling speed.
            var flat = Quaternion.Euler(0f, yaw, 0f);
            Vector3 move = new Vector3((kb.dKey.isPressed ? 1 : 0) - (kb.aKey.isPressed ? 1 : 0), 0f, (kb.wKey.isPressed ? 1 : 0) - (kb.sKey.isPressed ? 1 : 0));
            move = flat * Vector3.ClampMagnitude(move, 1f) * walkSpeed * Session.SpeedMultiplier * (kb.leftShiftKey.isPressed ? 1.8f : 1f);
            Vector3 v = body.linearVelocity;
            v.x = move.x; v.z = move.z;
            bool grounded = Physics.Raycast(locomotion.bodyCollider.bounds.center, Vector3.down, locomotion.bodyCollider.bounds.extents.y + 0.08f, locomotion.locomotionEnabledLayers, QueryTriggerInteraction.Ignore);
            if (kb.spaceKey.wasPressedThisFrame && (grounded || Session.Fly)) v.y = jumpSpeed * (Session.SuperJump ? 1.8f : 1f);
            body.linearVelocity = v;

            // Hands in front of you; a click swings the right one down (the ruler).
            float s = Time.time - swingStart;
            Vector3 right = new Vector3(0.22f, -0.28f, 0.38f);
            if (s < 0.35f) right = Vector3.Lerp(new Vector3(0.25f, 0.15f, 0.2f), new Vector3(0.15f, -0.35f, 0.6f), s / 0.35f);
            Place(leftHand, locomotion.leftHandFollower, new Vector3(-0.22f, -0.28f, 0.38f));
            Place(rightHand, locomotion.rightHandFollower, right);

            // The ruler stays in the right hand while you are the teacher.
            if (teacher != null && teacher.enabled && teacher.ruler != null)
                teacher.ruler.SetPositionAndRotation(locomotion.rightHandFollower.position, cam.rotation * Quaternion.Euler(-30f, 0f, 0f));
        }

        void Place(Transform controller, Transform follower, Vector3 local)
        {
            controller.SetPositionAndRotation(cam.TransformPoint(local), cam.rotation);
            follower.SetPositionAndRotation(controller.position, controller.rotation);
        }

        void Click()
        {
            // Menu buttons first; otherwise it's a ruler swing.
            var ray = new Ray(cam.position, cam.forward);
            foreach (var hit in Physics.RaycastAll(ray, 3f, ~0, QueryTriggerInteraction.Collide))
            {
                var button = hit.collider.GetComponentInParent<HandButton>();
                if (button != null) { button.Press(); return; }
            }
            swingStart = Time.time;
        }

        void OnGUI()
        {
            GUI.Label(new Rect(10, 10, 700, 120),
                "Online: " + NetSession.Status + "\n" +
                "WASD walk, Shift run, Space jump, mouse look (click to capture, Esc to free)\n" +
                "F fart, Q roulette, C cough, M menu, click: press a menu button or swing the ruler");
        }
    }
}
