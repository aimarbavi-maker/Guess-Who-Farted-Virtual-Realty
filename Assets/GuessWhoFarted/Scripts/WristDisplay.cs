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

        readonly StringBuilder sb = new StringBuilder(256);
        float nextRefresh;
        LobbyStart lobby;

        void Update()
        {
            if (Time.time < nextRefresh) return;
            nextRefresh = Time.time + 0.2f;

            if (!text.gameObject.activeInHierarchy) return;
            var gm = GameManager.Instance;
            if (gm == null)
            {
                if (lobby == null) lobby = FindAnyObjectByType<LobbyStart>();
                int s = lobby != null ? Mathf.Max(0, Mathf.CeilToInt(lobby.SecondsLeft)) : 0;
                text.text = "LOBBY\n<size=175%>" + s + "s</size>\n<color=#5CEDCB>Y  MENU</color>";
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
            if (Session.Role == PlayerRole.Student)
            {
                if (fartController != null && !fartController.Ready)
                    sb.Append("<color=#FFD274>FART ").Append(Mathf.CeilToInt(fartController.CooldownLeft)).Append("s</color>\n");
                else sb.Append("<color=#5CEDCB>READY</color>\n");
                var teacher = TeacherAI.Instance;
                if (teacher != null && identity != null)
                {
                    if (teacher.IsChasing(identity)) sb.Append("<color=#FF705A>CHASE!</color>");
                    else sb.Append("SUS ").Append(Mathf.FloorToInt(teacher.SuspicionOf(identity) * 2f)).Append('%');
                }
            }
            else
            {
                sb.Append("<color=#5CEDCB>TASK ").Append(gm.TasksDone).Append('/').Append(gm.totalTeacherTasks).Append("</color>\n");
                sb.Append("ERROR ").Append(gm.InnocentsHit).Append('/').Append(gm.innocentsToGetFired);
            }
            text.SetText(sb);
        }
    }
}
