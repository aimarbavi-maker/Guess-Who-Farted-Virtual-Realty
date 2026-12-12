using UnityEngine;
using UnityEngine.Events;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Interactables;
using UnityEngine.XR.Interaction.Toolkit.Interactors;

namespace GuessWhoFarted
{
    /// <summary>
    /// A button pressed with a fingertip. It uses Unity's XR Interaction Toolkit: the button is an
    /// XRSimpleInteractable with a trigger box (its own scaled box), and each index fingertip carries
    /// an XRPokeInteractor. A poke (or a grab) selects the button, which presses it.
    /// The fingertips also carry a small trigger ball (FingerTip): touching the button with it presses
    /// it straight away, every time the finger goes in again.
    /// The trigger box is on the UI layer, which the GorillaLocomotion hands do not climb on.
    /// </summary>
    [RequireComponent(typeof(XRSimpleInteractable))]
    public class HandButton : MonoBehaviour
    {
        [Tooltip("Not used any more (the poke interactor decides when the finger touches). Kept for old scenes.")]
        public float touchMargin = 0.025f;
        [Tooltip("Only the right hand presses it (for the menu on the left hand).")]
        public bool rightHandOnly;
        public float cooldown = 0.2f;
        public UnityEvent onPressed = new UnityEvent();
        [Tooltip("Optional: shrinks a little for a moment when pressed.")]
        public Transform pressVisual;

        float nextPressTime;
        float pressedAt = -1f;
        Vector3 visualScale;
        XRSimpleInteractable interactable;

        void Awake()
        {
            if (pressVisual != null) visualScale = pressVisual.localScale;
            interactable = GetComponent<XRSimpleInteractable>();
            interactable.selectEntered.AddListener(OnSelected);
        }

        void OnDestroy()
        {
            if (interactable != null) interactable.selectEntered.RemoveListener(OnSelected);
        }

        void OnSelected(SelectEnterEventArgs args)
        {
            if (rightHandOnly && args.interactorObject is XRBaseInteractor interactor && interactor.handedness == InteractorHandedness.Left) return;
            Press();
        }

        void OnTriggerEnter(Collider other)
        {
            var tip = other.GetComponent<FingerTip>();
            if (tip == null || (rightHandOnly && tip.isLeft)) return;
            Press();
        }

        /// <summary>Presses the button (also usable from code).</summary>
        public void Press()
        {
            if (!isActiveAndEnabled || Time.time < nextPressTime) return;
            nextPressTime = Time.time + cooldown;
            Sfx.PlayAt(Sfx.Click, transform.position, 0.6f);
            pressedAt = Time.time;
            onPressed.Invoke();
        }

        void Update()
        {
            if (pressVisual == null) return;
            float t = Time.time - pressedAt;
            pressVisual.localScale = visualScale * (t < 0.15f ? 0.9f : 1f);
        }
    }
}
