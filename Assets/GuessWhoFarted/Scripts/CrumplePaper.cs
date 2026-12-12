using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Interactables;

namespace GuessWhoFarted
{
    /// <summary>
    /// A sheet of paper on a desk. Grab it (grip), squeeze it into a ball with the trigger of the same
    /// hand (XRI "activate"), then let go to throw it. A while after it lands it turns back into a flat
    /// sheet on its desk, so there is always paper to throw.
    /// </summary>
    [RequireComponent(typeof(Grabbable))]
    public class CrumplePaper : MonoBehaviour
    {
        public GameObject sheetVisual;
        public GameObject ballVisual;
        public BoxCollider sheetCollider;
        public SphereCollider ballCollider;
        [Tooltip("Seconds after it is thrown before a fresh sheet is back on the desk.")]
        public float respawnSeconds = 15f;

        public bool IsBall { get; private set; }

        Grabbable grabbable;
        XRGrabInteractable grab;
        float respawnAt = -1f;

        void Awake()
        {
            grabbable = GetComponent<Grabbable>();
            grab = GetComponent<XRGrabInteractable>();
            grab.activated.AddListener(_ => Crumple());
            grabbable.Grabbed += _ => respawnAt = -1f;
            grabbable.Released += _ => respawnAt = Time.time + respawnSeconds;
            SetBall(false);
        }

        public void Crumple()
        {
            if (IsBall) return;
            SetBall(true);
            Sfx.PlayAt(Sfx.Click, transform.position, 0.7f, 0.3f);
        }

        void SetBall(bool ball)
        {
            IsBall = ball;
            if (sheetVisual != null) sheetVisual.SetActive(!ball);
            if (ballVisual != null) ballVisual.SetActive(ball);
            if (sheetCollider != null) sheetCollider.enabled = !ball;
            if (ballCollider != null) ballCollider.enabled = ball;
        }

        void Update()
        {
            if (respawnAt > 0f && Time.time >= respawnAt && grabbable.Holder == null)
            {
                respawnAt = -1f;
                grabbable.ResetTo();
                SetBall(false);
            }
        }
    }
}
