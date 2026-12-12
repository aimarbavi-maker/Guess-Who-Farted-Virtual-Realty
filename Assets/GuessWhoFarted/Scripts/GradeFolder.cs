using TMPro;
using UnityEngine;

namespace GuessWhoFarted
{
    /// <summary>A physical folder with students' marks written on it. The teacher copies them into the computer.</summary>
    [RequireComponent(typeof(Grabbable))]
    public class GradeFolder : MonoBehaviour
    {
        public string title = "Folder";
        public string[] studentNames = { "Lucy", "Mark", "Sarah", "Hugo" };
        public int[] marks = { 7, 5, 9, 4 };
        public TextMeshPro coverText;

        public bool Done { get; set; }
        public Grabbable Grabbable { get; private set; }

        void Awake()
        {
            Grabbable = GetComponent<Grabbable>();
            RefreshCover();
        }

        void Start()
        {
            // Only the teacher player uses the folders.
            if (Session.Role != PlayerRole.Teacher) gameObject.SetActive(false);
        }

        public void RefreshCover()
        {
            if (coverText == null) return;
            var sb = new System.Text.StringBuilder();
            sb.Append("<size=130%>").Append(title).Append("</size>\n");
            for (int i = 0; i < studentNames.Length && i < marks.Length; i++)
                sb.Append(studentNames[i]).Append(": <b>").Append(marks[i]).Append("</b>\n");
            coverText.text = sb.ToString();
        }
    }
}
