using System.Collections.Generic;
using TMPro;
using Unity.Netcode;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace GuessWhoFarted
{
    /// <summary>Sounds the local player makes that the other player should hear (and see, for the gas cloud).</summary>
    public enum SharedSound { Fart, QuietFart, Cough, Correct, Wrong, Ruler }

    /// <summary>
    /// One per connected player. Its owner sends where their head and hands are, their role and scene,
    /// and the sounds they make; everybody else sees a sloth there (same model as the player).
    /// </summary>
    public class NetPlayer : NetworkBehaviour
    {
        public static readonly List<NetPlayer> All = new List<NetPlayer>();
        static NetPlayer local;

        [Header("Remote look")]
        public GameObject visual;
        public Transform headProxy, leftTarget, rightTarget;
        public GameObject[] teacherBits = new GameObject[0];
        public TextMeshPro nameTag;
        public GasCloud gasCloudPrefab;

        readonly NetworkVariable<Vector3> headPos = Owned<Vector3>(), leftPos = Owned<Vector3>(), rightPos = Owned<Vector3>();
        readonly NetworkVariable<Quaternion> headRot = Owned<Quaternion>();
        readonly NetworkVariable<int> scene = Owned<int>();
        readonly NetworkVariable<bool> teacher = Owned<bool>(), vr = Owned<bool>();

        static NetworkVariable<T> Owned<T>() => new NetworkVariable<T>(default, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Owner);

        GorillaLocomotion.Player rig;

        /// <summary>Plays the sound for the other player too (call right after playing it here).</summary>
        public static void Share(SharedSound sound, Vector3 position, bool cloud = false)
        {
            if (local != null && local.IsSpawned) local.SoundRpc((int)sound, position, cloud);
        }

        /// <summary>Online: pressing START in the lobby takes the other player to class too.</summary>
        public static void ShareStartClass()
        {
            if (local != null && local.IsSpawned) local.StartClassRpc();
        }

        [Rpc(SendTo.NotMe)]
        void StartClassRpc()
        {
            var lobby = FindAnyObjectByType<LobbyStart>();
            if (lobby != null) lobby.StartClass(false);
        }

        public override void OnNetworkSpawn()
        {
            DontDestroyOnLoad(gameObject); // each player changes scene on their own
            All.Add(this);
            if (IsOwner) local = this;
            if (visual != null) visual.SetActive(false);
        }

        public override void OnNetworkDespawn()
        {
            All.Remove(this);
            if (local == this) local = null;
        }

        void Update()
        {
            if (!IsSpawned) return;
            if (IsOwner) { SendPose(); return; }

            bool show = scene.Value == SceneManager.GetActiveScene().buildIndex;
            if (visual.activeSelf != show) visual.SetActive(show);
            if (!show) return;
            float k = 1f - Mathf.Exp(-18f * Time.deltaTime);
            headProxy.SetPositionAndRotation(Vector3.Lerp(headProxy.position, headPos.Value, k), Quaternion.Slerp(headProxy.rotation, headRot.Value, k));
            leftTarget.position = Vector3.Lerp(leftTarget.position, leftPos.Value, k);
            rightTarget.position = Vector3.Lerp(rightTarget.position, rightPos.Value, k);
            foreach (var b in teacherBits) if (b != null && b.activeSelf != teacher.Value) b.SetActive(teacher.Value);
            if (nameTag != null)
            {
                nameTag.text = vr.Value ? "VR player" : "PC player";
                var cam = Camera.main;
                if (cam != null) nameTag.transform.rotation = Quaternion.LookRotation(nameTag.transform.position - cam.transform.position);
            }
        }

        void SendPose()
        {
            if (rig == null) rig = FindAnyObjectByType<GorillaLocomotion.Player>();
            var cam = Camera.main;
            if (rig == null || cam == null) return;
            headPos.Value = cam.transform.position;
            headRot.Value = cam.transform.rotation;
            leftPos.Value = rig.leftHandFollower.position;
            rightPos.Value = rig.rightHandFollower.position;
            scene.Value = SceneManager.GetActiveScene().buildIndex;
            teacher.Value = Session.Role == PlayerRole.Teacher;
            vr.Value = UnityEngine.XR.XRSettings.isDeviceActive;
        }

        [Rpc(SendTo.NotMe)]
        void SoundRpc(int sound, Vector3 position, bool cloud)
        {
            if (scene.Value != SceneManager.GetActiveScene().buildIndex) return;
            switch ((SharedSound)sound)
            {
                case SharedSound.Fart: Sfx.PlayAt(Sfx.Fart, position, 1f, 0.03f, 20f); break;
                case SharedSound.QuietFart: Sfx.PlayAt(Sfx.Fart, position, 0.45f, 0.03f, 8f); break;
                case SharedSound.Cough: Sfx.PlayAt(Sfx.Cough, position, 1f); break;
                case SharedSound.Correct: Sfx.PlayAt(Sfx.Correct, position, 0.6f, 0f, 3f); break;
                case SharedSound.Wrong: Sfx.PlayAt(Sfx.Wrong, position, 0.6f, 0f, 3f); break;
                case SharedSound.Ruler: Sfx.PlayAt(Sfx.Ruler, position, 1f); break;
            }
            if (cloud) BotStudent.NoteFart(position);
            if (cloud && gasCloudPrefab != null) Instantiate(gasCloudPrefab, position, Quaternion.identity);
        }

        /// <summary>The other player's furious teacher punched this player's sloth.</summary>
        [Rpc(SendTo.Owner)]
        public void KnockOutRpc()
        {
            var me = rig != null ? rig.GetComponent<StudentIdentity>() : null;
            if (me != null && me.enabled) me.KnockOut(me.HeadPosition);
        }

        /// <summary>The other player's teacher ruler hit this player's sloth.</summary>
        [Rpc(SendTo.Owner)]
        public void HitRpc()
        {
            var gm = GameManager.Instance;
            var me = rig != null ? rig.GetComponent<StudentIdentity>() : null;
            if (gm != null && me != null && me.enabled) gm.TeacherHit(me);
        }
    }
}
