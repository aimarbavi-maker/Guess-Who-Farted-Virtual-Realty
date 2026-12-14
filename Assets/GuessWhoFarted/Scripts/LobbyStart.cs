using TMPro;
using UnityEngine;

namespace GuessWhoFarted
{
    /// <summary>
    /// Lobby: the class starts only when the player touches the START button (no countdown).
    /// Online, either player's START takes both to class.
    /// </summary>
    [RequireComponent(typeof(HandButton))]
    public class LobbyStart : MonoBehaviour
    {
        public TextMeshPro countdownText;
        public TextMeshPro lastResultText;

        bool loading;

        void Awake()
        {
            GetComponent<HandButton>().onPressed.AddListener(() => StartClass(true));
            if (countdownText != null) countdownText.text = "Touch <color=#FFD84A>START</color> to play";
            if (lastResultText != null)
                lastResultText.text = string.IsNullOrEmpty(Session.LastResult) ? "" : "Last match:\n" + Session.LastResult;
        }

        /// <param name="share">Online: also take the other player to class (false when they pressed it).</param>
        public void StartClass(bool share)
        {
            if (loading) return;
            loading = true;
            if (share) NetPlayer.ShareStartClass();
            Session.LoadScene(Session.ClassroomScene);
        }
    }
}
