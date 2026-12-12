using System.Collections.Generic;
using TMPro;
using UnityEngine;

namespace GuessWhoFarted
{
    /// <summary>
    /// Teacher's computer: put a grade folder on the tray, then type each student's mark on the
    /// keyboard (number keys, then OK). When every mark of the folder is in, the task is done.
    /// When the bot teacher works here the screen shows its progress.
    /// </summary>
    public class GradeComputer : MonoBehaviour
    {
        public TextMeshPro screen;
        public Transform tray;
        public float trayRadius = 0.4f;
        public HandButton[] digitKeys = new HandButton[10];
        public HandButton deleteKey;
        public HandButton okKey;
        public GameObject keyboardKeys;

        GradeFolder loaded;
        int studentIndex;
        string typed = "";
        string message = "";
        float messageUntil;
        float botProgress = -1f;
        float unloadAt = -1f;
        float nextRefresh;

        void Start()
        {
            for (int i = 0; i < digitKeys.Length; i++)
            {
                int digit = i;
                if (digitKeys[i] != null) digitKeys[i].onPressed.AddListener(() => Type(digit));
            }
            if (deleteKey != null) deleteKey.onPressed.AddListener(() => { typed = ""; Refresh(); });
            if (okKey != null) okKey.onPressed.AddListener(Confirm);
            if (keyboardKeys != null) keyboardKeys.SetActive(Session.Role == PlayerRole.Teacher);
            Refresh();
        }

        public void ShowBotProgress(float progress01)
        {
            botProgress = progress01;
            if (Time.time >= nextRefresh) Refresh();
        }

        void Update()
        {
            if (Session.Role != PlayerRole.Teacher) return;

            if (loaded == null) TryLoadFolder();
            else if (unloadAt > 0f && Time.time >= unloadAt) FinishFolder();
            else if (loaded.Grabbable.Holder != null) Unload("Folder removed");

            if (message.Length > 0 && Time.time >= messageUntil) { message = ""; Refresh(); }
        }

        void TryLoadFolder()
        {
            foreach (var g in Grabbable.All)
            {
                if (g.Holder != null) continue;
                var folder = g.GetComponent<GradeFolder>();
                if (folder == null || folder.Done) continue;
                if (Vector3.Distance(g.transform.position, tray.position) > trayRadius) continue;

                g.ResetTo(tray.position, tray.rotation);
                loaded = folder;
                studentIndex = 0;
                typed = "";
                Say("Folder loaded");
                return;
            }
        }

        void Unload(string why)
        {
            loaded = null;
            typed = "";
            unloadAt = -1f;
            Say(why);
        }

        void Type(int digit)
        {
            if (loaded == null || unloadAt > 0f) return;
            if (typed.Length >= 2) typed = "";
            typed += digit.ToString();
            Refresh();
        }

        void Confirm()
        {
            if (loaded == null || unloadAt > 0f || typed.Length == 0) return;
            if (int.TryParse(typed, out int mark) && mark == loaded.marks[studentIndex])
            {
                studentIndex++;
                typed = "";
                if (studentIndex >= loaded.marks.Length)
                {
                    unloadAt = Time.time + 1.5f;
                    Say("Marks saved!");
                    Sfx.PlayAt(Sfx.Correct, transform.position, 1f);
                    GameManager.Instance?.CompleteTask();
                }
                else { Say("Correct!"); Sfx.PlayAt(Sfx.Correct, transform.position, 0.6f); }
            }
            else
            {
                typed = "";
                Say("<color=#FF6B5A>Wrong mark: check the folder</color>");
                Sfx.PlayAt(Sfx.Wrong, transform.position, 0.8f);
            }
        }

        void FinishFolder()
        {
            loaded.Done = true;
            loaded.gameObject.SetActive(false); // filed away
            Unload("Bring another folder");
        }

        void Say(string text)
        {
            message = text;
            messageUntil = Time.time + 2f;
            Refresh();
        }

        void Refresh()
        {
            nextRefresh = Time.time + 0.25f;
            if (screen == null) return;

            string body;
            if (Session.Role != PlayerRole.Teacher)
            {
                body = botProgress >= 0f
                    ? "ENTERING MARKS...\n<size=150%>" + Mathf.RoundToInt(Mathf.Clamp01(botProgress) * 100f) + "%</size>"
                    : "GRADE SYSTEM\n<size=70%>High School</size>";
            }
            else if (loaded == null)
            {
                body = "GRADE SYSTEM\n<size=70%>Put a folder\non the tray</size>";
            }
            else if (unloadAt > 0f)
            {
                body = loaded.title + "\n<color=#7CFF7C>DONE</color>";
            }
            else
            {
                body = loaded.title + " (" + (studentIndex + 1) + "/" + loaded.marks.Length + ")\n" +
                       "Mark for <b>" + loaded.studentNames[studentIndex].ToUpperInvariant() + "</b>:\n" +
                       "<size=160%>" + (typed.Length > 0 ? typed : "_") + "</size>\n<size=60%>Type the mark and press OK</size>";
            }
            if (message.Length > 0) body += "\n<size=70%>" + message + "</size>";
            screen.text = body;
        }
    }
}
