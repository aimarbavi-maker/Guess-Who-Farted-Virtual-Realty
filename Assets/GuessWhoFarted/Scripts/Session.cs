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
        /// <summary>Test menu: the hand camera is out.</summary>
        public static bool CameraOn;
        /// <summary>Test menu: the hand camera flies behind you (third person) instead of staying where you leave it.</summary>
        public static bool CameraThirdPerson;
        /// <summary>Test menu: the hand camera's field of view, in degrees.</summary>
        public static float CameraFov = 70f;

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
