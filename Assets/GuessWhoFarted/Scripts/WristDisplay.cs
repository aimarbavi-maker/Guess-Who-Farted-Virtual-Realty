using System.Text;
using TMPro;
using UnityEngine;

namespace GuessWhoFarted
{
    /// <summary>Diegetic left-wrist panel: gas, fart cooldown, teacher's suspicion, tasks and time.</summary>
    public class WristDisplay : MonoBehaviour
    {
        public TextMeshPro text;
        public StudentFartController fartController;
        public StudentIdentity identity;

        TeacherPlayerController inspector;
        void Start() => inspector = FindAnyObjectByType<TeacherPlayerController>();

        readonly StringBuilder sb = new StringBuilder(256);
        float nextRefresh;

        void Update()
        {
            if (Time.time < nextRefresh) return;
            nextRefresh = Time.time + 0.2f;

            if (!text.gameObject.activeInHierarchy) return;
            var gm = GameManager.Instance;
            if (gm == null)
            {
                text.text = "LOBBY\n<size=130%>START\nTO PLAY</size>\n<color=#5CEDCB>Y  MENU</color>";
                return;
            }
            if (gm.Result != MatchResult.None)
            {
                text.text = gm.Result switch
                {
                    MatchResult.StudentsWinGas => "STUDENTS WIN!\nGAS 100%",
                    MatchResult.StudentsWinFired => "STUDENTS WIN!\nTEACHER FIRED",
                    MatchResult.TeacherWinsTime => "TEACHER WINS!\nTIME UP",
                    _ => "TEACHER WINS!\nTASKS DONE"
                };
                return;
            }
            if (identity != null && identity.IsOut)
            {
                text.text = "<color=#FF8866>OUT</color>\n<size=160%>" + Mathf.CeilToInt(identity.OutSecondsLeft) + "s</size>\nTO CLASS";
                return;
            }

            int seconds = Mathf.Max(0, Mathf.CeilToInt(gm.TimeLeft));
            sb.Clear();
            sb.Append("<size=175%><b>").Append(seconds / 60).Append(':').Append((seconds % 60).ToString("00")).Append("</b></size>\n");
            sb.Append("GAS <color=#").Append(ColorUtility.ToHtmlStringRGB(BoardDisplay.GasColor(gm.Methane)))
              .Append('>').Append(Mathf.FloorToInt(gm.Methane)).Append("%</color>\n");
            if (FuryMode.Active && FuryMode.Instance != null)
            {
                sb.Append("<color=#C070FF><b>").Append(Session.Role == PlayerRole.Student ? "RUN UP!" : "FURY!").Append("</b>\n")
                  .Append(Mathf.CeilToInt(FuryMode.Instance.TimeLeft)).Append("s</color>");
                text.SetText(sb);
                return;
            }
            if (Session.Role == PlayerRole.Student)
            {
                if (fartController != null && fartController.BonusUntil > Time.time)
                    sb.Append("<color=#5CEDCB>+2% BONUS</color>\n");
                else if (fartController != null && !fartController.Ready)
                    sb.Append("<color=#FFD274>FART ").Append(Mathf.CeilToInt(fartController.CooldownLeft)).Append("s</color>\n");
                else if (fartController != null && fartController.head != null && gm.Class.Nearby(fartController.head.position))
                {
                    if (gm.Class.Countdown > 0) sb.Append("<color=#FFD274>WAIT ").Append(Mathf.CeilToInt(gm.Class.Countdown)).Append("s</color>\n");
                    else sb.Append("<color=#5CEDCB>FART NOW!</color>\n");
                }
                else sb.Append("<color=#5CEDCB>READY</color>\n");
                var teacher = TeacherAI.Instance;
                if (teacher != null && identity != null)
                {
                    if (teacher.IsChasing(identity)) sb.Append("<color=#FF705A>CHASE!</color>");
                    else sb.Append("SUS ").Append(Mathf.Min(100, Mathf.FloorToInt(teacher.SuspicionOf(identity) * 100f / Mathf.Max(1f, teacher.chaseAtSuspicion)))).Append('%');
                }
            }
            else
            {
                sb.Append("<color=#5CEDCB>TASK ").Append(gm.TasksDone).Append('/').Append(gm.totalTeacherTasks).Append("</color>\n");
                if (inspector != null && inspector.SniffProgress > 0)
                    sb.Append("SNIFF ").Append(Mathf.FloorToInt(inspector.SniffProgress * 100)).Append('%');
                else sb.Append("ERROR ").Append(gm.InnocentsHit).Append('/').Append(gm.innocentsToGetFired);
            }
            text.SetText(sb);
        }
    }
}
