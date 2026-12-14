using TMPro;
using UnityEngine;

namespace GuessWhoFarted
{
    /// <summary>Lobby glass bridge minigame: in each row one glass holds, the other shatters. Written with ChatGPT's help.</summary>
    // shortcut: each player sees their own local bridge and safe sides; sync it if players should race on one bridge.
    public class GlassBridge : MonoBehaviour
    {
        public Renderer[] leftPanels, rightPanels;
        public Bounds goalZone;
        public TMP_Text statusText;

        const string BestKey = "GlassBridge_Best";
        Renderer[] fragile;
        Bounds[] zones;
        Bounds deck;
        float fallY, resetAt;
        bool attempting, inGoal;
        int streak, best;

        void Start()
        {
            if (leftPanels == null || rightPanels == null || leftPanels.Length == 0 ||
                leftPanels.Length != rightPanels.Length)
            {
                enabled = false;
                return;
            }
            fragile = new Renderer[leftPanels.Length];
            zones = new Bounds[fragile.Length];
            best = PlayerPrefs.GetInt(BestKey);
            ResetBridge();
        }

        void ResetBridge()
        {
            attempting = false;
            resetAt = 0f;
            for (int i = 0; i < fragile.Length; i++)
            {
                Bounds left = Restore(leftPanels[i]);
                Bounds right = Restore(rightPanels[i]);
                if (i == 0) deck = left;
                deck.Encapsulate(left);
                deck.Encapsulate(right);
                bool breakLeft = Random.value < 0.5f;
                fragile[i] = breakLeft ? leftPanels[i] : rightPanels[i];
                zones[i] = breakLeft ? left : right;
            }
            fallY = deck.min.y - 2.5f;
            Refresh();
        }

        static Bounds Restore(Renderer panel)
        {
            panel.enabled = true;
            var box = panel.GetComponent<BoxCollider>();
            box.enabled = true;
            var bounds = box.bounds;
            bounds.Expand(new Vector3(0.1f, 0.5f, 0.1f)); // small sideways: a hand on the safe glass next to it must not break it
            bounds.center += Vector3.up * 0.25f;
            return bounds;
        }

        void Update()
        {
            if (resetAt > 0f && Time.time >= resetAt) ResetBridge();
            var player = GorillaLocomotion.Player.Instance;
            if (player == null || player.bodyCollider == null) return;
            var body = player.bodyCollider.bounds;
            bool wasInGoal = inGoal;
            inGoal = goalZone.Intersects(body);
            if (resetAt > 0f) return;

            if (inGoal && !wasInGoal)
            {
                streak++;
                if (streak > best)
                {
                    best = streak;
                    PlayerPrefs.SetInt(BestKey, best);
                    PlayerPrefs.Save();
                }
                Refresh();
                var pos = goalZone.center + Vector3.up;
                Popup.Show("YOU CROSSED!", pos, new Color(1f, 0.85f, 0.25f));
                Sfx.PlayAt(Sfx.Correct, pos);
                resetAt = Time.time + 3f;
                return;
            }

            // Walking around below the bridge should not reshuffle it.
            if (attempting && body.center.y < fallY)
            {
                streak = 0;
                Refresh();
                resetAt = Time.time + 2f;
                return;
            }

            bool left = player.wasLeftHandTouching && player.leftHandFollower != null;
            bool right = player.wasRightHandTouching && player.rightHandFollower != null;
            Vector3 l = left ? player.leftHandFollower.position : default;
            Vector3 r = right ? player.rightHandFollower.position : default;
            if (!deck.Intersects(body) && !(left && deck.Contains(l)) && !(right && deck.Contains(r))) return;
            attempting = true;
            for (int i = 0; i < fragile.Length; i++)
            {
                if (fragile[i] == null) continue;
                var zone = zones[i];
                if (zone.Intersects(body) || (left && zone.Contains(l)) || (right && zone.Contains(r)))
                {
                    Shatter(fragile[i]);
                    fragile[i] = null;
                }
            }
        }

        void Refresh()
        {
            if (statusText != null) statusText.text = $"Crossed {streak}\nBest streak {best}";
        }

        static void Shatter(Renderer panel)
        {
            var bounds = panel.bounds;
            var material = panel.sharedMaterial;
            panel.enabled = false;
            panel.GetComponent<BoxCollider>().enabled = false;
            for (int i = 0; i < 10; i++)
            {
                var shard = GameObject.CreatePrimitive(PrimitiveType.Cube);
                shard.layer = 2;
                // Ignore Raycast alone does not prevent physical contact.
                shard.GetComponent<BoxCollider>().enabled = false;
                shard.GetComponent<Renderer>().sharedMaterial = material;
                shard.transform.position = bounds.center + Vector3.Scale(bounds.extents, Random.insideUnitSphere);
                shard.transform.localScale = new Vector3(Random.Range(0.06f, 0.17f), 0.02f, 0.09f);
                var rb = shard.AddComponent<Rigidbody>();
                rb.linearVelocity = Random.insideUnitSphere * 2f + Vector3.up;
                rb.angularVelocity = Random.insideUnitSphere * 7f;
                Destroy(shard, 3f);
            }
            Sfx.PlayAt(Sfx.GlassBreak, bounds.center, 1f);
            Haptics.Pulse(false, 0.65f, 0.15f);
            Haptics.Pulse(true, 0.65f, 0.15f);
        }
    }
}
