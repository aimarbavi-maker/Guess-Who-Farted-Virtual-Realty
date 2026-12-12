using UnityEngine;

namespace GuessWhoFarted
{
    /// <summary>
    /// A sliding window pane. Open windows make the gas leave faster.
    /// The teacher opens them; the player can slap one to slam it open or shut.
    /// </summary>
    public class ClassroomWindow : MonoBehaviour
    {
        public Transform pane;
        public Vector3 openOffset = new Vector3(0f, 1.05f, 0f);
        public float slideSpeed = 2f;
        public float touchRadius = 0.45f;

        public bool IsOpen { get; private set; }

        Vector3 closedLocalPosition;
        bool wasTouching;
        float nextToggleTime;

        void Start()
        {
            closedLocalPosition = pane.localPosition;
            if (GameManager.Instance != null) GameManager.Instance.RegisterWindow(this);
        }

        void Update()
        {
            Vector3 target = closedLocalPosition + (IsOpen ? openOffset : Vector3.zero);
            pane.localPosition = Vector3.MoveTowards(pane.localPosition, target, slideSpeed * Time.deltaTime);

            var player = GorillaLocomotion.Player.Instance;
            if (player == null) return;
            bool touching = Near(player.leftHandFollower) || Near(player.rightHandFollower);
            if (touching && !wasTouching && Time.time >= nextToggleTime) SetOpen(!IsOpen);
            wasTouching = touching;
        }

        bool Near(Transform hand) =>
            hand != null && Vector3.Distance(hand.position, pane.position) < touchRadius;

        public void SetOpen(bool open)
        {
            if (open == IsOpen) return;
            IsOpen = open;
            nextToggleTime = Time.time + 1f;
            Sfx.PlayAt(Sfx.Window, pane.position, 0.8f);
        }
    }
}
