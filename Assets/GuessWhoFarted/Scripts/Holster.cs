using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit.Interactables;

namespace GuessWhoFarted
{
    /// <summary>
    /// Keeps a tool (the teacher's ruler) in its holster on the belt while nobody holds it.
    /// Grab it with the grip (XR Interaction Toolkit); let go and it goes back to the holster.
    /// </summary>
    [RequireComponent(typeof(XRGrabInteractable))]
    public class Holster : MonoBehaviour
    {
        [Tooltip("Where the tool rests when nobody holds it (moves with the body).")]
        public Transform holster;
        [Tooltip("How fast it slides back into the holster after letting go.")]
        public float returnSpeed = 12f;

        XRGrabInteractable grab;
        Rigidbody body;

        public bool Held => grab != null && grab.isSelected;

        void Awake()
        {
            grab = GetComponent<XRGrabInteractable>();
            body = GetComponent<Rigidbody>();
            if (body != null) { body.isKinematic = true; body.useGravity = false; }
        }

        void OnEnable()
        {
            if (holster != null) transform.SetPositionAndRotation(holster.position, holster.rotation);
        }

        void LateUpdate()
        {
            if (Held || holster == null) return;
            float t = 1f - Mathf.Exp(-returnSpeed * Time.deltaTime);
            transform.SetPositionAndRotation(Vector3.Lerp(transform.position, holster.position, t), Quaternion.Slerp(transform.rotation, holster.rotation, t));
        }
    }
}
