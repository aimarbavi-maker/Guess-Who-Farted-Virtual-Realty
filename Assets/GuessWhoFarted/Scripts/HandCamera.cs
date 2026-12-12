using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit.Interactables;

namespace GuessWhoFarted
{
    /// <summary>
    /// A camera you can hold: it renders into a small screen on its back, like the spectator camera in
    /// Unity's "Spectating VR" sample (a second Camera with a RenderTexture target). Grab it with the grip;
    /// let go and it floats where you left it. In third person it flies behind and above your head.
    /// Turned on, its mode and its field of view are chosen in the test menu.
    /// </summary>
    [RequireComponent(typeof(XRGrabInteractable))]
    public class HandCamera : MonoBehaviour
    {
        public Camera lens;
        public Renderer screen;
        public GameObject visual;
        [Tooltip("The player's head (main camera).")]
        public Transform head;
        public int textureWidth = 512, textureHeight = 384;
        [Tooltip("Third person: how far behind and above the head the camera flies.")]
        public float behind = 1.6f, above = 0.5f;
        public float followSpeed = 4f;
        [Tooltip("Renders every Nth frame (cheaper on Quest).")]
        public int renderEvery = 2;

        XRGrabInteractable grab;
        RenderTexture texture;
        bool wasOn;
        Collider[] colliders;

        void Awake()
        {
            transform.SetParent(null, true); // floats in the world, not carried along by the player
            grab = GetComponent<XRGrabInteractable>();
            colliders = GetComponentsInChildren<Collider>(true);
            var body = GetComponent<Rigidbody>();
            if (body != null) { body.isKinematic = true; body.useGravity = false; }
            grab.selectEntered.AddListener(_ => Session.CameraThirdPerson = false); // grabbing it takes it back in your hand
            texture = new RenderTexture(textureWidth, textureHeight, 24) { name = "HandCameraTexture" };
            lens.targetTexture = texture;
            lens.stereoTargetEye = StereoTargetEyeMask.None;
            lens.enabled = false;
            screen.material.SetTexture("_BaseMap", texture);
            Show(false);
        }

        void OnDestroy()
        {
            if (lens != null) lens.targetTexture = null;
            if (texture != null) { texture.Release(); Destroy(texture); }
        }

        void Show(bool on)
        {
            visual.SetActive(on);
            foreach (var c in colliders) c.enabled = on;
            if (!on && grab.isSelected && grab.interactionManager != null) grab.interactionManager.CancelInteractableSelection((IXRSelectInteractable)grab);
        }

        void LateUpdate()
        {
            bool on = Session.CameraOn;
            if (on != wasOn)
            {
                wasOn = on;
                Show(on);
                if (on && head != null) // appears in front of you, filming forward with its screen towards you
                {
                    Vector3 flat = Vector3.ProjectOnPlane(head.forward, Vector3.up).normalized;
                    transform.position = head.position + flat * 0.45f + Vector3.down * 0.15f;
                    transform.rotation = Quaternion.LookRotation(flat, Vector3.up);
                }
            }
            if (!on) { lens.enabled = false; return; }

            if (Session.CameraThirdPerson && !grab.isSelected && head != null)
            {
                Vector3 flat = Vector3.ProjectOnPlane(head.forward, Vector3.up).normalized;
                Vector3 wanted = head.position - flat * behind + Vector3.up * above;
                float t = 1f - Mathf.Exp(-followSpeed * Time.deltaTime);
                transform.position = Vector3.Lerp(transform.position, wanted, t);
                transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(head.position - transform.position, Vector3.up), t);
            }

            lens.fieldOfView = Session.CameraFov;
            // Render only every few frames: the camera draws the scene again, which costs a lot on Quest.
            lens.enabled = Time.frameCount % Mathf.Max(1, renderEvery) == 0;
        }
    }
}
