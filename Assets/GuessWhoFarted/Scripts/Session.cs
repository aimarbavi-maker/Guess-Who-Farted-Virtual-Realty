using UnityEngine;
using UnityEngine.SceneManagement;

namespace GuessWhoFarted
{
    public enum PlayerRole { Student, Teacher }

    /// <summary>Settings that survive scene changes (role, test-menu cheats and the last result).</summary>
    public static class Session
    {
        public const string LobbyScene = "Lobby";
        public const string ClassroomScene = "Classroom";

        public static PlayerRole Role = PlayerRole.Student;
        public static bool Fly;
        public static bool SuperJump;
        public static float SpeedMultiplier = 1f;
        /// <summary>Test menu: arms 1.5 times longer (reach further when climbing).</summary>
        public static bool LongArms;
        /// <summary>Test menu: player size (0.5, 1 or 1.5).</summary>
        public static float Size = 1f;
        /// <summary>Test menu: see yourself from behind (third person).</summary>
        public static bool ThirdPerson;
        /// <summary>Test menu: how far behind you the third person view is, in metres.</summary>
        public static float ThirdPersonDistance = 1.8f;
        /// <summary>Test menu: the triggers shoot webs to swing on.</summary>
        public static bool WebSwing;
        /// <summary>Test menu: HDR, sun and shadows (see RealisticGraphics).</summary>
        public static bool RealisticGraphics;
        // Look for the PC game on the home Wi-Fi and join it (test menu).
        public static bool Online = true;

        /// <summary>Text of the last match result, shown in the lobby.</summary>
        public static string LastResult = "";

        /// <summary>
        /// Loads a scene. The GorillaLocomotion Player is a singleton that destroys any second copy,
        /// so the current rig is removed first and the next scene's rig becomes the instance.
        /// </summary>
        public static void LoadScene(string sceneName)
        {
            var player = GorillaLocomotion.Player.Instance;
            if (player != null) Object.Destroy(player.gameObject);
            SceneManager.LoadScene(sceneName);
        }
    }
}
