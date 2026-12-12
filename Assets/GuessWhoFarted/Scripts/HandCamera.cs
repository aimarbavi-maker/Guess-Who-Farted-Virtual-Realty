using TMPro;
using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit.Interactables;

namespace GuessWhoFarted
{
    /// <summary>
    /// The lobby video camera. It renders into its own flip-out screen and a big TV on the wall, like the
    /// spectator camera in Unity's "Spectating VR" sample (a second Camera with a RenderTexture target).
    /// Grab it with the grip and film; let go and it floats where you left it (near the tripod it clicks
    /// back on). Buttons: FOV + / -, Follow me (flies behind you), Selfie (flies in front of you, looking
    /// at you) and Back to tripod.
    /// </summary>
    [RequireComponent(typeof(XRGrabInteractable))]
    public class HandCamera : MonoBehaviour
    {
        public enum Mode { Tripod, Free, Follow, Selfie }

        public Camera lens;
        public Renderer screen;
        public Renderer tvScreen;
        public Transform mount;
        public HandButton fovUpButton, fovDownButton, followButton, selfieButton, tripodButton;
        public TextMeshPro fovLabel, modeLabel;
        public int textureWidth = 640, textureHeight = 360;
        public float fov = 70f;
        public float followDistance = 1.8f, followHeight = 0.5f, selfieDistance = 1.2f;
        public float followSpeed = 4f;
        [Tooltip("Renders every Nth frame (cheaper on Quest).")]
        public int renderEvery = 2;

        Mode mode = Mode.Tripod;
        XRGrabInteractable grab;
        RenderTexture texture;

        void Awake()
        {
            grab = GetComponent<XRGrabInteractable>();
            grab.selectEntered.AddListener(_ => SetMode(Mode.Free));
            grab.selectExited.AddListener(_ =>
            {
                if (mount != null && Vector3.Distance(transform.position, mount.position) < 0.4f) SetMode(Mode.Tripod);
            });
            texture = new RenderTexture(textureWidth, textureHeight, 24) { name = "LobbyCameraTexture" };
            lens.targetTexture = texture;
            lens.stereoTargetEye = StereoTargetEyeMask.None;
            lens.enabled = false;
            screen.material.SetTexture("_BaseMap", texture);
            if (tvScreen != null) tvScreen.material.SetTexture("_BaseMap", texture);
            if (fovUpButton != null) fovUpButton.onPressed.AddListener(() => SetFov(fov + 10f));
            if (fovDownButton != null) fovDownButton.onPressed.AddListener(() => SetFov(fov - 10f));
            if (followButton != null) followButton.onPressed.AddListener(() => SetMode(mode == Mode.Follow ? Mode.Free : Mode.Follow));
            if (selfieButton != null) selfieButton.onPressed.AddListener(() => SetMode(mode == Mode.Selfie ? Mode.Free : Mode.Selfie));
            if (tripodButton != null) tripodButton.onPressed.AddListener(() => SetMode(Mode.Tripod));
            SetFov(fov);
            SetMode(Mode.Tripod);
        }

        void OnDestroy()
        {
            if (lens != null) lens.targetTexture = null;
            if (texture != null) { texture.Release(); Destroy(texture); }
        }

        void SetFov(float value)
        {
            fov = Mathf.Clamp(value, 30f, 120f);
            lens.fieldOfView = fov;
            if (fovLabel != null) fovLabel.text = "FOV " + fov.ToString("0");
        }

        void SetMode(Mode m)
        {
            mode = m;
            if (m != Mode.Free && grab.isSelected && grab.interactionManager != null)
                grab.interactionManager.CancelInteractableSelection((IXRSelectInteractable)grab);
            if (m == Mode.Tripod && mount != null) transform.SetPositionAndRotation(mount.position, mount.rotation);
            if (modeLabel != null) modeLabel.text = m switch { Mode.Follow => "Following you", Mode.Selfie => "Selfie", Mode.Tripod => "On tripod", _ => "Free" };
        }

        static Transform Head()
        {
            var p = GorillaLocomotion.Player.Instance;
            return p != null && p.headCollider != null ? p.headCollider.transform : null;
        }

        void LateUpdate()
        {
            var head = Head();
            if (head != null && (mode == Mode.Follow || mode == Mode.Selfie))
            {
                Vector3 flat = Vector3.ProjectOnPlane(head.forward, Vector3.up);
                if (flat.sqrMagnitude < 0.001f) flat = Vector3.forward;
                flat.Normalize();
                float scale = head.lossyScale.y;
                Vector3 wanted = mode == Mode.Follow
                    ? head.position - flat * followDistance * scale + Vector3.up * followHeight * scale
                    : head.position + flat * selfieDistance * scale + Vector3.up * 0.15f * scale;
                float t = 1f - Mathf.Exp(-followSpeed * Time.deltaTime);
                transform.position = Vector3.Lerp(transform.position, wanted, t);
                transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(head.position - transform.position, Vector3.up), t);
            }
            // Render only every few frames: the camera draws the scene again, which costs a lot on Quest.
            lens.enabled = Time.frameCount % Mathf.Max(1, renderEvery) == 0;
        }
    }
}
