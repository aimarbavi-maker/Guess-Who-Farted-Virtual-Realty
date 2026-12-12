using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.XR;

namespace GuessWhoFarted
{
    /// <summary>
    /// Third person view of yourself (test menu). A second headset camera sits behind and above your
    /// head and turns with your head (rotation only), while your real head, hands and body keep doing
    /// the climbing exactly as before. Only what you see changes: the main camera stops drawing and this
    /// one draws instead, including your own head. It follows your body's facing slowly (not every
    /// head turn) and moves closer when a wall is in the way.
    /// </summary>
    public class ThirdPersonView : MonoBehaviour
    {
        public Camera mainCamera;
        public float height = 0.45f;
        public float followSpeed = 3f;
        public LayerMask wallLayers = 1;

        Transform anchor;
        Camera viewCamera;
        float yaw;
        bool wasOn;

        void Start()
        {
            anchor = new GameObject("Third Person View").transform;
            var eye = new GameObject("Eye");
            eye.transform.SetParent(anchor, false);
            viewCamera = eye.AddComponent<Camera>();
            viewCamera.CopyFrom(mainCamera);
            eye.transform.SetLocalPositionAndRotation(Vector3.zero, Quaternion.identity); // CopyFrom also copies the transform
            viewCamera.cullingMask = ~0; // also your own head
            viewCamera.stereoTargetEye = StereoTargetEyeMask.Both;
            var pose = eye.AddComponent<TrackedPoseDriver>();
            pose.trackingType = TrackedPoseDriver.TrackingType.RotationOnly;
            pose.rotationAction = new InputAction("Third Person Head Rotation", InputActionType.Value, "<XRHMD>/centerEyeRotation");
            pose.rotationAction.Enable();
            viewCamera.enabled = false;
            yaw = mainCamera.transform.eulerAngles.y;
        }

        void OnDestroy()
        {
            if (anchor != null) Destroy(anchor.gameObject);
        }

        void LateUpdate()
        {
            if (viewCamera == null) return;
            bool on = Session.ThirdPerson;
            if (on != wasOn)
            {
                wasOn = on;
                mainCamera.enabled = !on;
                viewCamera.enabled = on;
                yaw = mainCamera.transform.eulerAngles.y;
            }
            if (!on) return;

            yaw = Mathf.LerpAngle(yaw, mainCamera.transform.eulerAngles.y, 1f - Mathf.Exp(-followSpeed * Time.deltaTime));
            float scale = transform.lossyScale.y;
            Vector3 head = mainCamera.transform.position;
            Vector3 wanted = Quaternion.Euler(0f, yaw, 0f) * new Vector3(0f, height, -Session.ThirdPersonDistance) * scale;
            float dist = wanted.magnitude;
            if (Physics.SphereCast(head, 0.12f * scale, wanted / dist, out var hit, dist, wallLayers, QueryTriggerInteraction.Ignore))
                dist = Mathf.Max(0.3f * scale, hit.distance - 0.05f);
            anchor.position = head + wanted.normalized * dist;
            anchor.rotation = transform.rotation; // the tracked head rotation is relative to the rig
        }
    }
}
