using UnityEngine;
using Player = GorillaLocomotion.Player;

namespace GuessWhoFarted
{
    /// <summary>
    /// One of 5 golden toilet paper rolls hidden around the lobby (secrets to find, like in other gorilla games).
    /// Touch it to collect it (saved); all 5 unlock the golden crown on your sloth (<see cref="GoldenCrown"/>).
    /// Written with ChatGPT's help.
    /// </summary>
    public class SecretCollectible : MonoBehaviour
    {
        public const int Total = 5;
        [Range(1, Total)] public int id;
        public Transform visual;

        static string Key(int id) => "Secret_" + id;
        public static event System.Action AllCollected;
        public static bool Unlocked => CollectedCount == Total;

        public static int CollectedCount
        {
            get
            {
                int count = 0;
                for (int i = 1; i <= Total; i++)
                    if (PlayerPrefs.GetInt(Key(i)) == 1) count++;
                return count;
            }
        }

        void Awake()
        {
            if (PlayerPrefs.GetInt(Key(id)) == 1) gameObject.SetActive(false);
        }

        void LateUpdate()
        {
            float phase = Time.time + id;
            visual.localPosition = Vector3.up * (0.045f * Mathf.Sin(phase * 2f));
            visual.localRotation = Quaternion.Euler(0f, phase * 45f, 0f);

            // Hand followers can touch the roll without a physics collider.
            var player = Player.Instance;
            if (player == null) return;
            bool left = Touching(player.leftHandFollower);
            bool right = Touching(player.rightHandFollower);
            if (left || right) Collect(left, right);
        }

        bool Touching(Transform hand) =>
            hand != null && (hand.position - visual.position).sqrMagnitude <= 0.21f * 0.21f;

        void OnTriggerEnter(Collider other)
        {
            var player = Player.Instance;
            if (player != null && other == player.bodyCollider) Collect(true, true);
        }

        void Collect(bool left, bool right)
        {
            if (!isActiveAndEnabled) return;
            gameObject.SetActive(false);
            PlayerPrefs.SetInt(Key(id), 1);
            PlayerPrefs.Save();
            int count = CollectedCount;
            var gold = new Color(1f, 0.78f, 0.12f);
            var pos = transform.position;
            Sfx.PlayAt(Sfx.Correct, pos);
            if (left) Haptics.Pulse(false, 0.5f, 0.12f);
            if (right) Haptics.Pulse(true, 0.5f, 0.12f);
            Popup.Show($"SECRET {count}/{Total}", pos, gold, size: 1f);
            if (count == Total)
            {
                AllCollected?.Invoke();
                Popup.Show("GOLDEN CROWN UNLOCKED!", pos + Vector3.up * 0.25f, gold, size: 0.8f);
            }
        }
    }
}
