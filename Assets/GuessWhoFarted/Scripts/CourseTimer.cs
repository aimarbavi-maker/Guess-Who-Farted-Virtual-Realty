using TMPro;
using UnityEngine;

namespace GuessWhoFarted
{
    /// <summary>
    /// Lobby obstacle course timer: walking through the start gate starts the clock, the finish gate
    /// stops it. The start gate's sign shows the running time, the last run and the best one (saved).
    /// </summary>
    public class CourseTimer : MonoBehaviour
    {
        public string laneName = "EASY";
        public TextMeshPro[] signs; // both sides of the start gate

        float startTime;
        bool running;
        float last = -1f;
        float nextRefresh;

        string BestKey => "CourseBest_" + laneName;
        float Best => PlayerPrefs.GetFloat(BestKey, -1f);

        void Start() => Refresh();

        /// <summary>Called by a <see cref="CourseGate"/> when the local player walks through it.</summary>
        public void Gate(bool finish)
        {
            if (!finish)
            {
                running = true;
                startTime = Time.time;
                Sfx.Play2D(Sfx.Click, 0.6f);
            }
            else if (running)
            {
                running = false;
                last = Time.time - startTime;
                bool record = Best < 0f || last < Best;
                if (record) { PlayerPrefs.SetFloat(BestKey, last); PlayerPrefs.Save(); }
                Sfx.Play2D(Sfx.Correct, 0.8f);
                if (Camera.main != null)
                    Popup.Show(record ? "NEW RECORD! " + last.ToString("F1") + " s" : last.ToString("F1") + " s",
                        Camera.main.transform.position + Camera.main.transform.forward * 0.8f, new Color(1f, 0.85f, 0.25f), null, 1.2f);
            }
            Refresh();
        }

        void Update()
        {
            if (running && Time.time >= nextRefresh) Refresh();
        }

        void Refresh()
        {
            nextRefresh = Time.time + 0.1f;
            string sub = running ? "<color=#FFD84A>" + (Time.time - startTime).ToString("F1") + " s</color>"
                : "Best " + (Best < 0f ? "--" : Best.ToString("F1") + " s") + (last >= 0f ? "   Last " + last.ToString("F1") + " s" : "");
            string text = laneName + "\n<size=55%>" + sub + "</size>";
            foreach (var s in signs) if (s != null) s.text = text;
        }
    }
}
