using System.Collections.Generic;
using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Interactables;

namespace GuessWhoFarted
{
    /// <summary>
    /// An object the player can pick up with the grip button. Grabbing, holding and throwing are done
    /// by Unity's XR Interaction Toolkit (XRGrabInteractable + the XRDirectInteractor on each hand);
    /// this component keeps the game's own bookkeeping (who holds it, put back, reset).
    /// </summary>
    [RequireComponent(typeof(Rigidbody))]
    [RequireComponent(typeof(XRGrabInteractable))]
    public class Grabbable : MonoBehaviour
    {
        public static readonly List<Grabbable> All = new List<Grabbable>();

        [Tooltip("Only the teacher player can pick it up.")]
        public bool teacherOnly;

        /// <summary>The hand (interactor) holding it, or null.</summary>
        public Transform Holder { get; private set; }
        public event System.Action<Grabbable> Released;
        public event System.Action<Grabbable> Grabbed;

        Rigidbody body;
        XRGrabInteractable grab;
        Vector3 homePosition;
        Quaternion homeRotation;

        void Awake()
        {
            body = GetComponent<Rigidbody>();
            grab = GetComponent<XRGrabInteractable>();
            homePosition = transform.position;
            homeRotation = transform.rotation;
            grab.selectEntered.AddListener(OnGrabbed);
            grab.selectExited.AddListener(OnReleased);
        }

        void OnEnable()
        {
            if (!All.Contains(this)) All.Add(this);
            if (teacherOnly && Session.Role != PlayerRole.Teacher) grab.enabled = false;
        }

        void OnDisable() => All.Remove(this);

        void OnGrabbed(SelectEnterEventArgs args)
        {
            Holder = args.interactorObject.transform;
            Sfx.PlayAt(Sfx.Click, transform.position, 0.4f);
            Grabbed?.Invoke(this);
        }

        void OnReleased(SelectExitEventArgs args)
        {
            Holder = null;
            // Fall and keep the throw (XRI restores the state from before the grab, which may be kinematic).
            body.isKinematic = false;
            Released?.Invoke(this);
        }

        /// <summary>Puts the object back where it started (or at a given place) and stops it.</summary>
        public void ResetTo(Vector3? position = null, Quaternion? rotation = null)
        {
            if (grab.isSelected && grab.interactionManager != null)
                grab.interactionManager.CancelInteractableSelection((IXRSelectInteractable)grab);
            Holder = null;
            body.isKinematic = true;
            transform.SetPositionAndRotation(position ?? homePosition, rotation ?? homeRotation);
        }

        void Update()
        {
            // Fell out of the room: put it back.
            if (Holder == null && transform.position.y < -2f) ResetTo();
        }
    }
}
