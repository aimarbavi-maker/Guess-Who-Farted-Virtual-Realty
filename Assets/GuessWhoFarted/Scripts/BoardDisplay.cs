using TMPro;
using UnityEngine;

namespace GuessWhoFarted
{
    /// <summary>
    /// Chalkboard: time left, a coloured fart bar with its percentage (green, then yellow, then red),
    /// the teacher's tasks and how many innocent students the teacher has punished.
    /// </summary>
    public class BoardDisplay : MonoBehaviour
    {
        public TextMeshPro timeText;
        public TextMeshPro gasText;
        public TextMeshPro infoText;
        [Tooltip("Bar fill: a sliced sprite whose pivot is at its centre; it grows from the left end.")]
        public SpriteRenderer gasBarFill;
        public float gasBarWidth = 2f;

        public static readonly Color Low = new Color(0.45f, 0.85f, 0.25f);
        public static readonly Color Mid = new Color(1f, 0.82f, 0.2f);
        public static readonly Color High = new Color(0.95f, 0.25f, 0.2f);

        StudentFartController player;
        float nextRefresh;
        float fillLeft;
        float fillHeight;

        void Start()
        {
            player = FindAnyObjectByType<StudentFartController>();
            if (gasBarFill == null) return;
            fillHeight = gasBarFill.size.y;
            fillLeft = gasBarFill.transform.localPosition.x - gasBarWidth * 0.5f;
        }

        /// <summary>Green below 40%, yellow up to 75%, red above, blended in between.</summary>
        public static Color GasColor(float percent)
        {
            float t = Mathf.Clamp01(percent / 100f);
            return t < 0.5f ? Color.Lerp(Low, Mid, t / 0.5f) : Color.Lerp(Mid, High, (t - 0.5f) / 0.5f);
        }

        void Update()
        {
            var gm = GameManager.Instance;
            if (gm == null) return;
            UpdateBar(gm.Methane);

            if (Time.time < nextRefresh) return;
            nextRefresh = Time.time + 0.25f;

            if (gm.Result != MatchResult.None)
            {
                timeText.text = "END";
                gasText.text = gm.Result switch
                {
                    MatchResult.StudentsWinGas => "100% GAS",
                    MatchResult.StudentsWinFired => "FIRED",
                    MatchResult.TeacherWinsTime => "TIME UP",
                    _ => "TASKS DONE"
                };
                infoText.text = gm.Summary;
                return;
            }

            int seconds = Mathf.CeilToInt(gm.TimeLeft);
            timeText.text = (seconds / 60) + ":" + (seconds % 60).ToString("00");
            int gas = Mathf.FloorToInt(gm.Methane);
            gasText.text = "FARTS <color=#" + ColorUtility.ToHtmlStringRGB(GasColor(gas)) + ">" + gas + "%</color>";
            bool teacher = Session.Role == PlayerRole.Teacher;
            string info = "Tasks " + gm.TasksDone + "/" + gm.totalTeacherTasks +
                          "    Caught " + gm.GuiltyCaught + "    Mistakes " + gm.InnocentsHit + "/" + gm.innocentsToGetFired;
            if (teacher)
            {
                if (gm.Class.Active) info = "Coughing fit! Watch nearby desks";
                else if (gm.TimeLeft > gm.matchDuration - 8f) info = "Look at a student up close to sniff";
            }
            else if (player != null && player.isActiveAndEnabled && player.head != null && (player.identity == null || !player.identity.IsOut))
            {
                if (player.BonusUntil > Time.time) info = "<color=#5CEDCB>Perfect cover! +2% bonus</color>";
                else if (player.Ready && gm.Class.Nearby(player.head.position))
                    info = gm.Class.Countdown > 0f ?
                        "Cough in " + Mathf.CeilToInt(gm.Class.Countdown) + "s - get ready!" :
                        "<color=#5CEDCB>Fart now! +2% bonus   " + Mathf.CeilToInt(gm.Class.Remaining) + "s</color>";
                else if (gm.TimeLeft > gm.matchDuration - 7f) info = "Fart during a cough for +2% gas";
            }
            infoText.text = info;
        }

        void UpdateBar(float percent)
        {
            if (gasBarFill == null) return;
            // A sliced sprite cannot be narrower than its two rounded ends, so below that it just shrinks in height too.
            float width = Mathf.Max(fillHeight, gasBarWidth * Mathf.Clamp01(percent / 100f));
            gasBarFill.enabled = percent > 0.5f;
            gasBarFill.size = new Vector2(width, fillHeight);
            var p = gasBarFill.transform.localPosition;
            gasBarFill.transform.localPosition = new Vector3(fillLeft + width * 0.5f, p.y, p.z);
            gasBarFill.color = GasColor(percent);
        }
    }
}
