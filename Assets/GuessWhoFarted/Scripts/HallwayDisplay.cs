using System.Text;
using TMPro;
using UnityEngine;

namespace GuessWhoFarted
{
    /// <summary>Big countdown in the hallway: how long until you (and anyone else sent out) can go back to class.</summary>
    public class HallwayDisplay : MonoBehaviour
    {
        public TextMeshPro text;
        readonly StringBuilder sb = new StringBuilder();
        float nextRefresh;

        void Update()
        {
            if (Time.time < nextRefresh) return;
            nextRefresh = Time.time + 0.2f;
            sb.Clear();
            StudentIdentity player = null;
            foreach (var s in StudentIdentity.All)
                if (s != null && s.isPlayer) player = s;

            if (player != null && player.IsOut)
            {
                int secs = Mathf.CeilToInt(player.OutSecondsLeft);
                sb.Append("<size=55%>BACK TO CLASS IN</size>\n<color=#FFD84A>")
                  .Append(secs / 60).Append(':').Append((secs % 60).ToString("00")).Append("</color>");
            }
            else
            {
                sb.Append("<size=55%>OUT OF CLASS</size>");
                foreach (var s in StudentIdentity.All)
                    if (s != null && !s.isPlayer && s.IsOut)
                        sb.Append("\n<size=45%>").Append(s.displayName).Append(": ").Append(Mathf.CeilToInt(s.OutSecondsLeft)).Append(" s</size>");
            }
            text.SetText(sb);
        }
    }
}
