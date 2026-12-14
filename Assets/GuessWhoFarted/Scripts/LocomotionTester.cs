using System.Collections;
using System.Text;
using UnityEngine;

namespace GuessWhoFarted
{
    /// <summary>
    /// Test tool (editor play mode, no headset): moves the controllers like a player would (standing still,
    /// a light tap on the floor, running by swinging the arms, a big jump) with the real Gorilla
    /// locomotion, on a big flat test floor, and reports speed and height. Start it with
    /// <see cref="Begin"/> and read <see cref="Report"/> when <see cref="Done"/>.
    /// </summary>
    public class LocomotionTester : MonoBehaviour
    {
        public static string Report = "";
        public static bool Done = true;

        public enum Mode { Idle, Tap, Flick, Walk, Run, Jump }

        const float HeadHeight = 1.5f; // a standing player's real head height
        GorillaLocomotion.Player player;
        Rigidbody body;
        Transform cam, left, right;

        /// <summary>Optional: run on the real level from here (feet on the floor), facing this way.</summary>
        public static Vector3? StartAt;
        public static float StartYaw;

        public static void Begin(Mode mode, float seconds = 4f, float frequency = 2f, float stroke = 0.35f)
        {
            var player = FindAnyObjectByType<GorillaLocomotion.Player>(FindObjectsInactive.Include);
            var tester = player.GetComponent<LocomotionTester>() ?? player.gameObject.AddComponent<LocomotionTester>();
            tester.StopAllCoroutines();
            Done = false;
            Time.captureFramerate = 72; // the headset's frame rate, and the same steps on every run
            Report = "";
            tester.StartCoroutine(tester.Test(mode, seconds, frequency, stroke));
        }

        IEnumerator Test(Mode mode, float seconds, float frequency, float stroke)
        {
            player = GetComponent<GorillaLocomotion.Player>();
            body = GetComponent<Rigidbody>();
            cam = player.headCollider.transform;
            left = player.leftHandTransform;
            right = player.rightHandTransform;
            var desktop = GetComponent<DesktopPlayer>();
            if (desktop != null) desktop.enabled = false;
            foreach (var d in GetComponentsInChildren<UnityEngine.InputSystem.XR.TrackedPoseDriver>(true)) d.enabled = false;

            // A big flat floor far from the classroom.
            var floor = GameObject.Find("Test Floor");
            if (floor == null)
            {
                floor = GameObject.CreatePrimitive(PrimitiveType.Cube);
                floor.name = "Test Floor";
                floor.transform.position = new Vector3(0f, -100.5f, 0f);
                floor.transform.localScale = new Vector3(400f, 1f, 400f);
            }
            float floorY = StartAt.HasValue ? StartAt.Value.y : -100f;

            player.enabled = false;
            body.linearVelocity = Vector3.zero;
            transform.SetPositionAndRotation(StartAt ?? new Vector3(0f, floorY, 0f), Quaternion.Euler(0f, StartAt.HasValue ? StartYaw : 0f, 0f));
            cam.localPosition = new Vector3(0f, HeadHeight, 0f);
            var bodyCollider = player.bodyCollider.transform;
            if (bodyCollider.parent != cam) { bodyCollider.SetParent(cam, false); bodyCollider.localPosition = DesktopPlayer.BodyOffset; }
            cam.localRotation = Quaternion.identity;
            Pose(0f, Mode.Idle, frequency, stroke);
            Physics.SyncTransforms();
            player.leftHandFollower.position = left.position;
            player.rightHandFollower.position = right.position;
            player.InitializeValues();
            player.enabled = true;

            // Settle: stand still for a second and a half.
            for (float t = 0f; t < 1.5f; t += Time.deltaTime) { Pose(t, Mode.Idle, frequency, stroke); yield return null; }

            var sb = new StringBuilder();
            float restEye = cam.position.y - floorY;
            var sloth = GetComponentInChildren<AvatarBody>();
            float visualBottom = float.MaxValue;
            if (sloth != null)
                foreach (var r in sloth.GetComponentsInChildren<SkinnedMeshRenderer>()) visualBottom = Mathf.Min(visualBottom, r.bounds.min.y);
            sb.AppendFormat("rest eye {0:F2} body collider bottom {1:F2} visual bottom {2:F2}; ",
                restEye, player.bodyCollider.bounds.min.y - floorY, visualBottom - floorY);

            Vector3 start = transform.position;
            float maxUp = 0f, maxSpeed = 0f;
            int touches = 0;
            bool wasTouching = false;
            for (float t = 0f; t < seconds; t += Time.deltaTime)
            {
                Pose(t, mode, frequency, stroke);
                yield return null;
                maxUp = Mathf.Max(maxUp, cam.position.y - floorY - restEye);
                var v = body.linearVelocity; v.y = 0f;
                maxSpeed = Mathf.Max(maxSpeed, v.magnitude);
                bool touching = player.wasLeftHandTouching || player.wasRightHandTouching;
                if (touching && !wasTouching) touches++;
                wasTouching = touching;
            }
            Vector3 moved = transform.position - start; moved.y = 0f;
            Vector3 coastStart = transform.position;
            for (float t = 0f; t < 1.5f; t += Time.deltaTime) { Pose(t, Mode.Idle, frequency, stroke); yield return null; }
            Vector3 coast = transform.position - coastStart; coast.y = 0f;
            sb.AppendFormat("slide after stopping {0:F2} m; ", coast.magnitude);
            sb.AppendFormat("ended at {0}; ", transform.position.ToString("F1"));
            sb.AppendFormat("{0}: avg speed {1:F2} m/s, top speed {2:F2}, highest {3:F2} m above rest, touches {4}",
                mode, moved.magnitude / seconds, maxSpeed, maxUp, touches);
            Report = sb.ToString();
            Time.captureFramerate = 0;
            Done = true;
        }

        /// <summary>Where the hands are (relative to the head) at time t for each kind of movement.</summary>
        void Pose(float t, Mode mode, float frequency, float stroke)
        {
            float eye = HeadHeight;
            Vector3 l = new Vector3(-0.25f, eye - 0.45f, 0.15f), r = new Vector3(0.25f, eye - 0.45f, 0.15f);
            switch (mode)
            {
                case Mode.Tap:
                    // Both hands go down slowly, touch the floor lightly and come back up.
                    float k = Mathf.Clamp01(Mathf.Sin(Mathf.Clamp01(t / 1.2f) * Mathf.PI));
                    l.y = r.y = eye - 0.45f - 0.35f * k;
                    break;
                case Mode.Flick:
                    // A quick small touch with one hand (like brushing the floor by accident).
                    float f = Mathf.Clamp01(Mathf.Sin(Mathf.Clamp01(t / 0.3f) * Mathf.PI));
                    r.y = eye - 0.45f - 0.3f * f;
                    break;
                case Mode.Walk:
                case Mode.Run:
                    // Gorilla running: each hand reaches forward, pushes back along the floor, lifts and comes forward again.
                    float depth = mode == Mode.Run ? 0.3f : 0.22f;
                    for (int i = 0; i < 2; i++)
                    {
                        float p = 2f * Mathf.PI * frequency * t + (i == 0 ? 0f : Mathf.PI);
                        var h = new Vector3(i == 0 ? -0.25f : 0.25f, eye - 0.55f - depth * Mathf.Sin(p), stroke * Mathf.Cos(p));
                        if (i == 0) l = h; else r = h;
                    }
                    break;
                case Mode.Jump:
                    // Hands down fast together, once.
                    float j = Mathf.Clamp01(t / 0.25f);
                    l.y = r.y = eye - 0.45f - 0.6f * Mathf.Sin(j * Mathf.PI);
                    break;
            }
            left.localPosition = l;
            right.localPosition = r;
            left.localRotation = right.localRotation = Quaternion.identity;
        }
    }
}
