using TMPro;
using UnityEngine;

namespace GuessWhoFarted
{
    public class RedLightGreenLight : MonoBehaviour
    {
        public Transform doll;
        public Transform startSpot;
        public Bounds playZone;
        public Bounds finishZone;
        public TMP_Text statusText;
        public Renderer lamp;

        const string BestKey = "RLGL_Best";
        const float TurnTime = 0.4f, Grace = 0.3f;
        MaterialPropertyBlock block;
        bool inside, playing, red, watching;
        float best, started, phaseStart, phaseEnd;
        Vector3 redHead, redLeft, redRight;

        void Awake()
        {
            block = new MaterialPropertyBlock();
            best = PlayerPrefs.GetFloat(BestKey, float.PositiveInfinity);
            Idle();
        }

        void Idle(string message = "Step in to play")
        {
            StopAllCoroutines();
            playing = false;
            if (doll != null) doll.localRotation = Quaternion.Euler(0f, 180f, 0f);
            SetLamp(Color.red);
            if (statusText != null)
                statusText.text = float.IsInfinity(best) ? message : $"{message}\nBest {best:F1} s";
        }

        void SetLamp(Color color)
        {
            if (lamp == null) return;
            lamp.GetPropertyBlock(block);
            block.SetColor("_BaseColor", color);
            lamp.SetPropertyBlock(block);
        }

        void LateUpdate()
        {
            var player = GorillaLocomotion.Player.Instance;
            if (player == null || player.headCollider == null ||
                player.leftHandFollower == null || player.rightHandFollower == null) return;

            var head = player.headCollider.transform;
            if (!playZone.Contains(head.position))
            {
                if (inside && playing) Idle(); // keep "CAUGHT!" / the result on the sign
                inside = false;
                return;
            }

            // A finished run stays idle until the head crosses the boundary again.
            if (!inside)
            {
                inside = playing = true;
                started = Time.time;
                BeginPhase(false, player);
            }
            if (!playing) return;

            float age = Time.time - phaseStart;
            // The doll starts watching once it has turned and the grace is over: moves before that don't count.
            if (red && !watching && age >= TurnTime + Grace)
            {
                watching = true;
                redHead = head.position;
                redLeft = player.leftHandFollower.position;
                redRight = player.rightHandFollower.position;
            }
            if (watching && Time.time < phaseEnd &&
                (Vector3.Distance(head.position, redHead) > 0.12f ||
                 Vector3.Distance(player.leftHandFollower.position, redLeft) > 0.25f ||
                 Vector3.Distance(player.rightHandFollower.position, redRight) > 0.25f))
            {
                Idle("CAUGHT!");
                Haptics.Pulse(false, 1f, 0.3f);
                Haptics.Pulse(true, 1f, 0.3f);
                var rig = player.GetComponent<PlayerRig>();
                if (rig != null && startSpot != null) rig.Teleport(startSpot);
                Popup.Show("CAUGHT!", head.position + head.forward * 1.5f, Color.red);
                Sfx.PlayAt(Sfx.Scream ?? Sfx.Wrong, head.position);
                return;
            }

            if (finishZone.Contains(head.position))
            {
                float elapsed = Time.time - started;
                if (elapsed < best)
                {
                    best = elapsed;
                    PlayerPrefs.SetFloat(BestKey, best);
                    PlayerPrefs.Save();
                }
                string result = $"YOU WIN! {elapsed:F1} s";
                Idle(result);
                Popup.Show(result, head.position + head.forward * 1.5f, new Color(1f, 0.85f, 0.25f));
                Sfx.PlayAt(Sfx.Correct, head.position);
                return;
            }

            if (Time.time >= phaseEnd) BeginPhase(!red, player);
            if (doll != null)
            {
                float t = Mathf.Clamp01((Time.time - phaseStart) / TurnTime);
                doll.localRotation = Quaternion.Euler(0f, 180f * (red ? t : 1f - t), 0f);
            }
        }

        void BeginPhase(bool isRed, GorillaLocomotion.Player player)
        {
            red = isRed;
            watching = false;
            phaseStart = Time.time;
            phaseEnd = phaseStart + Random.Range(2f, red ? 4f : 5f);
            SetLamp(red ? Color.red : Color.green);
            if (statusText != null) statusText.text = red ? "RED LIGHT" : "GREEN LIGHT";
            if (red) Sfx.PlayAt(Sfx.Bell ?? Sfx.Wrong, player.headCollider.transform.position);
        }
    }
}
