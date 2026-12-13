using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;

namespace GuessWhoFarted
{
    /// <summary>
    /// Test menu on the left hand, opened with the Y button. Press its buttons with the right index finger:
    /// role (student/teacher), fly, speed, super jump, long arms, size, restart and back to lobby,
    /// five per page, with arrows to change page.
    /// </summary>
    public class ModMenu : MonoBehaviour
    {
        public InputActionProperty toggleAction;
        public GameObject panel;

        public HandButton roleButton;
        public HandButton flyButton;
        public HandButton speedButton;
        public HandButton jumpButton;
        public HandButton restartButton;
        public HandButton lobbyButton;

        public HandButton longArmsButton;
        public HandButton sizeButton;
        public TextMeshPro longArmsLabel;
        public TextMeshPro sizeLabel;
        public SpriteRenderer longArmsBackground;
        public HandButton cameraButton, cameraModeButton, fovButton;
        public TextMeshPro cameraLabel, cameraModeLabel, fovLabel;
        public SpriteRenderer cameraBackground;
        public HandButton webButton;
        public TextMeshPro webLabel;
        public HandButton onlineButton;
        public TextMeshPro onlineLabel;
        public SpriteRenderer webBackground;
        public HandButton realisticButton;
        public TextMeshPro realisticLabel;
        public SpriteRenderer realisticBackground;

        [Header("Pages")]
        public GameObject[] mainPages;
        [Tooltip("Shown in the header for each page (GAME, MOVEMENT, VIEW).")]
        public string[] pageTitles = new string[0];
        public HandButton prevPageButton;
        public HandButton nextPageButton;
        public TextMeshPro pageLabel;
        public TextMeshPro titleText;
        public TextMeshPro roleLabel;
        public TextMeshPro flyLabel;
        public TextMeshPro speedLabel;
        public TextMeshPro jumpLabel;

        [Header("Button looks (Kenney UI Pack)")]
        public SpriteRenderer roleBackground;
        public SpriteRenderer flyBackground;
        public SpriteRenderer jumpBackground;
        public Sprite onSprite;
        public Sprite offSprite;
        public Sprite studentSprite;
        public Sprite teacherSprite;

        static readonly float[] Speeds = { 1f, 1.25f, 1.5f, 2f };
        static readonly float[] Sizes = { 1f, 1.5f, 0.5f };
        static readonly float[] Distances = { 1.8f, 2.8f, 1.1f };
        int page;
        [Tooltip("The menu closes by itself after this many seconds without pressing anything.")]
        public float autoHideSeconds = 10f;
        float lastUsed;

        void Awake()
        {
            panel.SetActive(false);
            foreach (var b in panel.GetComponentsInChildren<HandButton>(true)) b.onPressed.AddListener(() => lastUsed = Time.time);
            roleButton.onPressed.AddListener(ToggleRole);
            flyButton.onPressed.AddListener(() => { Session.Fly = !Session.Fly; Refresh(); });
            speedButton.onPressed.AddListener(NextSpeed);
            jumpButton.onPressed.AddListener(() => { Session.SuperJump = !Session.SuperJump; Refresh(); });
            restartButton.onPressed.AddListener(() => Session.LoadScene(Session.ClassroomScene));
            lobbyButton.onPressed.AddListener(() => Session.LoadScene(Session.LobbyScene));
            if (longArmsButton != null) longArmsButton.onPressed.AddListener(() => { Session.LongArms = !Session.LongArms; Refresh(); });
            if (sizeButton != null) sizeButton.onPressed.AddListener(NextSize);
            // "camera" buttons: your own view in third person, and how far back it is.
            if (cameraButton != null) cameraButton.onPressed.AddListener(() => { Session.ThirdPerson = !Session.ThirdPerson; Refresh(); });
            if (onlineButton != null) onlineButton.onPressed.AddListener(() => Session.Online = !Session.Online);
            if (webButton != null) webButton.onPressed.AddListener(() => { Session.WebSwing = !Session.WebSwing; Refresh(); });
            if (realisticButton != null) realisticButton.onPressed.AddListener(() => { Session.RealisticGraphics = !Session.RealisticGraphics; Refresh(); });
            if (cameraModeButton != null) cameraModeButton.onPressed.AddListener(() =>
            {
                int i = System.Array.IndexOf(Distances, Session.ThirdPersonDistance);
                Session.ThirdPersonDistance = Distances[(i + 1) % Distances.Length];
                Session.ThirdPerson = true;
                Refresh();
            });
            if (prevPageButton != null) prevPageButton.onPressed.AddListener(() => ShowPage(page - 1));
            if (nextPageButton != null) nextPageButton.onPressed.AddListener(() => ShowPage(page + 1));
            ShowPage(0);
        }

        void ShowPage(int index)
        {
            if (mainPages == null || mainPages.Length == 0) return;
            page = (index % mainPages.Length + mainPages.Length) % mainPages.Length; // wraps around
            for (int i = 0; i < mainPages.Length; i++) mainPages[i].SetActive(i == page);
            if (pageLabel != null) pageLabel.text = (page + 1) + "/" + mainPages.Length;
            if (titleText != null) titleText.text = MainTitle();
            Refresh();
        }

        void NextSize()
        {
            int i = System.Array.IndexOf(Sizes, Session.Size);
            Session.Size = Sizes[(i + 1) % Sizes.Length];
            Refresh();
        }

        void OnEnable() => toggleAction.action?.Enable();
        void OnDisable() => toggleAction.action?.Disable();

        void Update()
        {
            if (onlineLabel != null && panel.activeSelf) onlineLabel.text = NetSession.Status;
            if (toggleAction.action != null && toggleAction.action.WasPressedThisFrame())
            {
                panel.SetActive(!panel.activeSelf);
                lastUsed = Time.time;
                Refresh();
            }
            else if (panel.activeSelf && Time.time - lastUsed > autoHideSeconds) panel.SetActive(false);
        }

        string MainTitle() => pageTitles != null && page < pageTitles.Length ? pageTitles[page] : "TEST MENU";

        void ToggleRole()
        {
            Session.Role = Session.Role == PlayerRole.Student ? PlayerRole.Teacher : PlayerRole.Student;
            Refresh();
            // In class, restart so the bot teacher and spawn point match the new role.
            if (GameManager.Instance != null) Session.LoadScene(Session.ClassroomScene);
        }

        void NextSpeed()
        {
            int i = System.Array.IndexOf(Speeds, Session.SpeedMultiplier);
            Session.SpeedMultiplier = Speeds[(i + 1) % Speeds.Length];
            Refresh();
        }

        void Refresh()
        {
            roleLabel.text = "Role: " + (Session.Role == PlayerRole.Student ? "STUDENT" : "TEACHER");
            flyLabel.text = "Fly: " + (Session.Fly ? "ON (right grip)" : "OFF");
            speedLabel.text = "Speed: x" + Session.SpeedMultiplier.ToString("0.#");
            jumpLabel.text = "Super jump: " + (Session.SuperJump ? "ON" : "OFF");
            if (longArmsLabel != null) longArmsLabel.text = "Long arms: " + (Session.LongArms ? "ON" : "OFF");
            if (longArmsBackground != null) longArmsBackground.sprite = Session.LongArms ? onSprite : offSprite;
            if (cameraLabel != null) cameraLabel.text = "3rd person: " + (Session.ThirdPerson ? "ON" : "OFF");
            if (cameraBackground != null) cameraBackground.sprite = Session.ThirdPerson ? onSprite : offSprite;
            if (webLabel != null) webLabel.text = "Web swing: " + (Session.WebSwing ? "ON" : "OFF");
            if (webBackground != null) webBackground.sprite = Session.WebSwing ? onSprite : offSprite;
            if (realisticLabel != null) realisticLabel.text = "Realistic graphics: " + (Session.RealisticGraphics ? "ON" : "OFF");
            if (realisticBackground != null) realisticBackground.sprite = Session.RealisticGraphics ? onSprite : offSprite;
            string[] far = { "near", "middle", "far" };
            int d = Session.ThirdPersonDistance < 1.5f ? 0 : Session.ThirdPersonDistance < 2.5f ? 1 : 2;
            if (cameraModeLabel != null) cameraModeLabel.text = "3rd person distance: " + far[d];
            if (sizeLabel != null) sizeLabel.text = "Size: x" + Session.Size.ToString("0.0", System.Globalization.CultureInfo.InvariantCulture);
            if (flyBackground != null) flyBackground.sprite = Session.Fly ? onSprite : offSprite;
            if (jumpBackground != null) jumpBackground.sprite = Session.SuperJump ? onSprite : offSprite;
            if (roleBackground != null) roleBackground.sprite = Session.Role == PlayerRole.Student ? studentSprite : teacherSprite;
        }
    }
}
