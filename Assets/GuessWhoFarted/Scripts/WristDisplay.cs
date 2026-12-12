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

            var gm = GameManager.Instance;
            if (gm == null)
            {
                if (lobby == null) lobby = FindAnyObjectByType<LobbyStart>();
                int s = lobby != null ? Mathf.CeilToInt(lobby.SecondsLeft) : 0;
                text.text = "LOBBY\nClass in " + s + " s\n\nY: test menu";
                return;
            }
            if (gm.Result != MatchResult.None) { text.text = gm.ResultText; return; }

            sb.Clear();
            if (identity != null && identity.IsOut)
            {
                sb.Append("<color=#FF7A5A>OUT OF CLASS</color>\nBack in ").Append(Mathf.CeilToInt(identity.OutSecondsLeft)).Append(" s");
                text.SetText(sb);
                return;
            }

            sb.Append(Session.Role == PlayerRole.Student ? "STUDENT" : "TEACHER").Append('\n');
            sb.Append("FARTS <color=#").Append(ColorUtility.ToHtmlStringRGB(BoardDisplay.GasColor(gm.Methane)))
              .Append('>').Append(Mathf.FloorToInt(gm.Methane)).Append("%</color>\n");
            Bar(gm.Methane);
            if (Session.Role == PlayerRole.Student)
            {
                if (fartController != null)
                    sb.Append(fartController.Ready ? "FART: <color=#7CFF7C>READY</color>\n" : "FART: " + Mathf.CeilToInt(fartController.CooldownLeft) + "s\n");
                var teacher = TeacherAI.Instance;
                if (teacher != null && identity != null)
                {
                    if (teacher.IsChasing(identity)) sb.Append("<color=#FF5A3A>THE TEACHER IS COMING!</color>\n");
                    else sb.Append("<color=#FF7A5A>SUSPICION ").Append(Mathf.FloorToInt(teacher.SuspicionOf(identity) * 2f)).Append("%</color>\n");
                }
            }
            else
            {
                sb.Append("TASKS: ").Append(gm.TasksDone).Append('/').Append(gm.totalTeacherTasks).Append('\n');
                sb.Append("INNOCENTS: ").Append(gm.InnocentsHit).Append('/').Append(gm.innocentsToGetFired).Append('\n');
            }
            int seconds = Mathf.CeilToInt(gm.TimeLeft);
            sb.Append(seconds / 60).Append(':').Append((seconds % 60).ToString("00"));
            text.SetText(sb);
        }

        // Coloured bar: each filled segment takes the colour of its level (green, yellow, red).
        void Bar(float percent)
        {
            const int segments = 12;
            int filled = Mathf.Clamp(Mathf.RoundToInt(percent / 100f * segments), 0, segments);
            sb.Append("<b>");
            for (int i = 0; i < segments; i++)
            {
                if (i < filled)
                    sb.Append("<color=#").Append(ColorUtility.ToHtmlStringRGB(BoardDisplay.GasColor((i + 0.5f) * 100f / segments))).Append(">|</color>");
                else
                    sb.Append("<color=#444444>|</color>");
            }
            sb.Append("</b>\n");
        }
    }
}
