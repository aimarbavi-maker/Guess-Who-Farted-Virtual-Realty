using UnityEngine;

namespace GuessWhoFarted
{
    /// <summary>Places the player and switches the bot teacher on or off depending on the chosen role.</summary>
    public class ClassroomSetup : MonoBehaviour
    {
        public Transform studentSpawn;
        public Transform teacherSpawn;
        public GameObject teacherBot;

        void Start()
        {
            bool teacher = Session.Role == PlayerRole.Teacher;
            if (teacherBot != null) teacherBot.SetActive(!teacher);

            var player = GorillaLocomotion.Player.Instance;
            if (player == null) return;

            Transform spawn = teacher ? teacherSpawn : studentSpawn;
            if (spawn != null)
            {
                player.transform.SetPositionAndRotation(spawn.position, spawn.rotation);
                player.InitializeValues();
            }

            var rig = player.GetComponent<PlayerRig>();
            if (rig != null) rig.ApplyRole(Session.Role);
        }
    }
}
