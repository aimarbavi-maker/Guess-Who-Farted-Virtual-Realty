using TMPro;
using UnityEngine;

namespace GuessWhoFarted
{
    /// <summary>
    /// Lobby: a 30 second wait, then the class starts on its own.
    /// The button on the pedestal starts it straight away.
    /// </summary>
    [RequireComponent(typeof(HandButton))]
    public class LobbyStart : MonoBehaviour
    {
        public float lobbySeconds = 30f;
        public TextMeshPro countdownText;
        public TextMeshPro lastResultText;

        float startTime;
        bool loading;

        void Awake()
        {
            GetComponent<HandButton>().onPressed.AddListener(StartClass);
            startTime = Time.time + lobbySeconds;
            if (lastResultText != null)
                lastResultText.text = string.IsNullOrEmpty(Session.LastResult) ? "" : "Last match:\n" + Session.LastResult;
        }

        public float SecondsLeft => Mathf.Max(0f, startTime - Time.time);

        void Update()
        {
            if (loading) return;
            if (countdownText != null)
                countdownText.text = "Class starts in <color=#FFD84A>" + Mathf.CeilToInt(SecondsLeft) + "</color> s";
            if (SecondsLeft <= 0f) StartClass();
        }

        void StartClass()
        {
            if (loading) return;
            loading = true;
            Session.LoadScene(Session.ClassroomScene);
        }
    }
}
