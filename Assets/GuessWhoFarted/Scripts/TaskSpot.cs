using UnityEngine;

namespace GuessWhoFarted
{
    /// <summary>
    /// A class task for the teacher player (chalkboard, papers): keep a hand on it for a few seconds.
    /// The marker shows only when the player is the teacher.
    /// </summary>
    public class TaskSpot : MonoBehaviour
    {
        public float holdSeconds = 2.5f;
        public float reach = 0.4f;
        public float cooldownSeconds = 15f;
        public Renderer marker;
        public Color readyColor = new Color(1f, 0.85f, 0.2f);
        public Color busyColor = new Color(0.3f, 0.9f, 0.3f);
        public Color doneColor = new Color(0.4f, 0.4f, 0.4f);

        float progress;
        float availableAt;
        MaterialPropertyBlock block;

        void Start()
        {
            block = new MaterialPropertyBlock();
            if (marker != null) marker.gameObject.SetActive(Session.Role == PlayerRole.Teacher);
        }

        void Update()
        {
            if (Session.Role != PlayerRole.Teacher) return;
            var gm = GameManager.Instance;
            var player = GorillaLocomotion.Player.Instance;
            if (gm == null || player == null || gm.Result != MatchResult.None) return;

            Color color;
            if (Time.time < availableAt)
            {
                color = doneColor;
            }
            else if (Near(player.leftHandTransform) || Near(player.rightHandTransform))
            {
                progress += Time.deltaTime;
                color = Color.Lerp(readyColor, busyColor, progress / holdSeconds);
                if (progress >= holdSeconds)
                {
                    progress = 0f;
                    availableAt = Time.time + cooldownSeconds;
                    gm.CompleteTask();
                    Sfx.PlayAt(Sfx.Click, transform.position);
                }
            }
            else
            {
                progress = Mathf.Max(0f, progress - Time.deltaTime);
                color = readyColor;
            }

            if (marker is SpriteRenderer sprite) sprite.color = color;
            else if (marker != null)
            {
                block.SetColor("_BaseColor", color);
                marker.SetPropertyBlock(block);
            }
        }

        bool Near(Transform hand) => hand != null && Vector3.Distance(hand.position, transform.position) < reach;
    }
}
