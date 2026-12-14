using System.Collections.Generic;
using TMPro;
using UnityEngine;

namespace GuessWhoFarted
{
    public enum MatchResult { None, StudentsWinGas, StudentsWinFired, TeacherWinsTime, TeacherWinsTasks }

    /// <summary>
    /// Match rules: a 4-minute class, a global gas meter (0-100) and the teacher's tasks.
    /// The teacher hits students with a ruler: a student who farted recently is sent out of class
    /// for a minute; hitting 5 innocent students gets the teacher fired.
    /// </summary>
    public class GameManager : MonoBehaviour
    {
        public static GameManager Instance { get; private set; }

        [Header("Match")]
        public float matchDuration = 240f;
        public int totalTeacherTasks = 6;
        public float returnToLobbyDelay = 10f;

        [Header("Gas (percent)")]
        public float passiveDecayPerSecond = 0.1f;
        public float extraDecayPerOpenWindow = 0.15f;

        [Header("Ruler")]
        [Tooltip("A student who farted this recently is guilty when hit.")]
        public float guiltySeconds = 15f;
        public float outOfClassSeconds = 60f;
        public int innocentsToGetFired = 5;

        [Header("Out of class")]
        public Transform hallwaySpot;
        public Transform studentReturnSpot;

        [Header("Gas fog")]
        public Color fogColor = new Color(0.55f, 0.75f, 0.25f);
        public float maxFogDensity = 0.09f;

        [Header("Feedback")]
        public TMP_FontAsset popupFont;

        public float Methane { get; private set; }
        public int PlayerFarts { get; private set; }
        public int PerfectCovers { get; private set; }
        public void CountPlayerFart(bool hidden)
        {
            if (Result != MatchResult.None) return;
            PlayerFarts++;
            if (hidden) PerfectCovers++;
        }

        public string ScoreLine => Session.Role == PlayerRole.Student ?
            "Farts " + PlayerFarts + "    Cough bonuses " + PerfectCovers :
            "Caught " + GuiltyCaught + "    Mistakes " + InnocentsHit + "    Tasks " + TasksDone;

        public int TasksDone { get; private set; }
        public int InnocentsHit { get; private set; }
        public int GuiltyCaught { get; private set; }
        public float TimeLeft { get; private set; }
        public MatchResult Result { get; private set; }

        readonly List<ClassroomWindow> windows = new List<ClassroomWindow>();
        float endTime;

        public int OpenWindowCount
        {
            get
            {
                int n = 0;
                foreach (var w in windows) if (w != null && w.IsOpen) n++;
                return n;
            }
        }

        void Awake()
        {
            Instance = this;
            TimeLeft = matchDuration;
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.Exponential;
            RenderSettings.fogColor = fogColor;
            RenderSettings.fogDensity = 0f;
        }

        public ClassroomReactions Class { get; private set; }

        void Start()
        {
            Class = new ClassroomReactions(FindObjectsByType<BotStudent>());
            Sfx.Play2D(Sfx.Bell, 0.7f);
        }

        void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }

        public void RegisterWindow(ClassroomWindow window)
        {
            if (!windows.Contains(window)) windows.Add(window);
        }

        void Update()
        {
            if (Result != MatchResult.None)
            {
                if (Time.time >= endTime) Session.LoadScene(Session.LobbyScene);
                return;
            }

            Class.Tick();
            float dt = Time.deltaTime;
            TimeLeft = Mathf.Max(0f, TimeLeft - dt);

            float decay = passiveDecayPerSecond + extraDecayPerOpenWindow * OpenWindowCount;
            Methane = Mathf.Clamp(Methane - decay * dt, 0f, 100f);
            RenderSettings.fogDensity = Mathf.Lerp(0f, maxFogDensity, Methane / 100f);

            if (Methane >= 100f) End(MatchResult.StudentsWinGas);
            else if (TimeLeft <= 0f) End(MatchResult.TeacherWinsTime);
        }

        public void AddMethane(float percent)
        {
            if (Result != MatchResult.None) return;
            Methane = Mathf.Clamp(Methane + percent, 0f, 100f);
            if (Methane >= 100f) End(MatchResult.StudentsWinGas);
        }

        public void RemoveMethane(float percent)
        {
            if (Result != MatchResult.None) return;
            Methane = Mathf.Clamp(Methane - percent, 0f, 100f);
        }

        public void CompleteTask()
        {
            if (Result != MatchResult.None) return;
            TasksDone = Mathf.Min(TasksDone + 1, totalTeacherTasks);
            if (TasksDone >= totalTeacherTasks) End(MatchResult.TeacherWinsTasks);
        }

        /// <summary>The teacher hit a student with the ruler. Returns true if the student was guilty.</summary>
        public bool TeacherHit(StudentIdentity student)
        {
            if (Result != MatchResult.None || student == null || student.IsOut) return false;
            Vector3 above = student.HeadPosition + Vector3.up * 0.35f;
            Sfx.PlayAt(Sfx.Ruler, student.HeadPosition, 1f);

            if (student.FartedWithin(guiltySeconds))
            {
                GuiltyCaught++;
                student.SendOut(outOfClassSeconds);
                Popup.Show("CAUGHT!\nOut of class for 1 min", above, new Color(1f, 0.45f, 0.3f), popupFont);
                return true;
            }

            InnocentsHit++;
            Popup.Show("INNOCENT!\n" + InnocentsHit + "/" + innocentsToGetFired, above, new Color(0.5f, 0.85f, 1f), popupFont);
            if (InnocentsHit >= innocentsToGetFired) End(MatchResult.StudentsWinFired);
            return false;
        }

        void End(MatchResult result)
        {
            if (Result != MatchResult.None) return;
            Result = result;
            PlayerStats.ClassEnded(result);
            endTime = Time.time + returnToLobbyDelay;
            Session.LastResult = Summary;
            Sfx.Play2D(Sfx.Bell, 1f);
        }

        public string Summary => ResultText.Split('\n')[0] + "\n" + ScoreLine;

        public string ResultText
        {
            get
            {
                switch (Result)
                {
                    case MatchResult.StudentsWinGas: return "STUDENTS WIN!\nThe classroom is full of gas";
                    case MatchResult.StudentsWinFired: return "STUDENTS WIN!\nTeacher fired for 5 mistakes";
                    case MatchResult.TeacherWinsTime: return "TEACHER WINS!\nThe class lasted until the bell";
                    case MatchResult.TeacherWinsTasks: return "TEACHER WINS!\nAll the teacher's tasks are done";
                    default: return string.Empty;
                }
            }
        }
    }
}
