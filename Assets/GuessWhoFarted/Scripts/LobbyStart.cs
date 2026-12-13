using TMPro;
using UnityEngine;

namespace GuessWhoFarted
{
    /// <summary>
    /// Lobby: the class starts only when the player touches the START button (no countdown).
    /// </summary>
    [RequireComponent(typeof(HandButton))]
    public class LobbyStart : MonoBehaviour
    {
        public TextMeshPro countdownText;
        public TextMeshPro lastResultText;

        bool loading;

        void Awake()
        {
            GetComponent<HandButton>().onPressed.AddListener(StartClass);
            if (countdownText != null) countdownText.text = "Touch <color=#FFD84A>START</color> to play";
            if (lastResultText != null)
                lastResultText.text = string.IsNullOrEmpty(Session.LastResult) ? "" : "Last match:\n" + Session.LastResult;
        }

        void StartClass()
        {
            if (loading) return;
            loading = true;
            Session.LoadScene(Session.ClassroomScene);
        }
    }
}
