using System.Net;
using System.Net.Sockets;
using System.Text;
using Unity.Netcode;
using Unity.Netcode.Transports.UTP;
using UnityEngine;

namespace GuessWhoFarted
{
    /// <summary>
    /// Online for two at home (same Wi-Fi), with Unity's Netcode for GameObjects and no accounts:
    /// the PC game hosts, the headset (and the editor) look for it with a small UDP broadcast and join it.
    /// Each player keeps their own game; players, farts, coughs, the roulette and the ruler are shared.
    /// </summary>
    public class NetSession : MonoBehaviour
    {
        public const ushort GamePort = 7777, DiscoveryPort = 47777;
        static readonly byte[] Ask = Encoding.ASCII.GetBytes("GWF?"), Answer = Encoding.ASCII.GetBytes("GWF!");

        public static NetSession Instance { get; private set; }
        /// <summary>The PC game (a Windows build) hosts; the headset and the editor join.</summary>
        public static bool IsHostBuild => !Application.isMobilePlatform && !Application.isEditor;
        public static string Status { get; private set; } = "Offline";

        NetworkManager nm;
        UnityTransport transport;
        UdpClient udp;
        float nextAsk, retryAt;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Boot()
        {
            if (Instance != null) return;
            var go = new GameObject("NetSession");
            DontDestroyOnLoad(go);
            go.AddComponent<NetSession>();
        }

        void Awake()
        {
            Instance = this;
            transport = gameObject.AddComponent<UnityTransport>();
            nm = gameObject.AddComponent<NetworkManager>();
            nm.NetworkConfig = new NetworkConfig
            {
                NetworkTransport = transport,
                PlayerPrefab = Resources.Load<GameObject>("NetPlayer"),
                EnableSceneManagement = false, // each player loads lobby and classroom on their own
            };
            nm.OnClientDisconnectCallback += id =>
            {
                if (!nm.IsServer) { nm.Shutdown(); retryAt = Time.time + 3f; Status = "Lost the PC, searching..."; }
            };
        }

        void Start()
        {
            try
            {
                if (IsHostBuild)
                {
                    transport.SetConnectionData("0.0.0.0", GamePort, "0.0.0.0");
                    nm.StartHost();
                    udp = new UdpClient(DiscoveryPort);
                }
                else
                {
                    udp = new UdpClient(0) { EnableBroadcast = true };
                }
            }
            catch (System.Exception e)
            {
                Status = "Online error: " + e.Message;
                Debug.LogException(e);
            }
        }

        void OnDestroy()
        {
            udp?.Close();
        }

        void Update()
        {
            if (udp == null) return;
            if (IsHostBuild)
            {
                // Answer the headsets that are looking for a game.
                while (udp.Available > 0)
                {
                    var from = new IPEndPoint(IPAddress.Any, 0);
                    var data = udp.Receive(ref from);
                    if (data.Length == Ask.Length && Encoding.ASCII.GetString(data) == "GWF?") udp.Send(Answer, Answer.Length, from);
                }
                Status = "Hosting: " + NetPlayer.All.Count + " player(s)";
                return;
            }

            if (nm.IsClient)
            {
                Status = nm.IsConnectedClient ? "Connected: " + NetPlayer.All.Count + " player(s)" : "Joining the PC...";
                return;
            }
            if (!Session.Online) { Status = "Off"; return; }
            if (Time.time < retryAt) return;
            Status = "Searching for the PC game...";

            if (Time.time >= nextAsk)
            {
                nextAsk = Time.time + 1.5f;
                try { udp.Send(Ask, Ask.Length, new IPEndPoint(IPAddress.Broadcast, DiscoveryPort)); }
                catch (SocketException) { } // no network yet
            }
            while (udp.Available > 0)
            {
                var from = new IPEndPoint(IPAddress.Any, 0);
                var data = udp.Receive(ref from);
                if (data.Length != Answer.Length || Encoding.ASCII.GetString(data) != "GWF!") continue;
                transport.SetConnectionData(from.Address.ToString(), GamePort);
                nm.StartClient();
                break;
            }
        }
    }
}
