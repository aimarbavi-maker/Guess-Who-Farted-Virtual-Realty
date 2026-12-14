using TMPro;
using UnityEngine;

namespace GuessWhoFarted
{
    public class TargetRange : MonoBehaviour
    {
        public Transform[] targets;
        public Rigidbody[] balls;
        public TMP_Text scoreText;
        public HandButton startButton;

        const string BestKey = "Targets_Best";
        const float Travel = 0.2f, Stay = 2.5f;
        static readonly Quaternion Down = Quaternion.Euler(-90f, 0f, 0f);
        static readonly Color Gold = new Color(1f, 0.85f, 0.25f);
        float[] lowerAt;
        float expires, nextRaise;
        int score, best, seconds;

        void Awake()
        {
            best = PlayerPrefs.GetInt(BestKey);
            Refresh();
            lowerAt = new float[targets.Length];
            for (int i = 0; i < targets.Length; i++)
            {
                targets[i].localRotation = Down;
                foreach (var col in targets[i].GetComponentsInChildren<Collider>(true))
                {
                    if (col.isTrigger) continue;
                    var hit = col.gameObject.AddComponent<RangeTarget>();
                    hit.range = this;
                    hit.index = i;
                }
            }
            if (startButton != null) startButton.onPressed.AddListener(StartRound);
            if (balls == null) return;
            foreach (var ball in balls)
            {
                if (ball != null && !ball.TryGetComponent<RangeBall>(out _))
                    ball.gameObject.AddComponent<RangeBall>();
            }
        }

        void OnDestroy()
        {
            if (startButton != null) startButton.onPressed.RemoveListener(StartRound);
        }

        void StartRound()
        {
            if (expires > 0f) return;
            score = 0;
            expires = Time.time + 45f;
            nextRaise = Time.time;
            Refresh();
        }

        void Update()
        {
            if (expires == 0f) return;
            float now = Time.time;
            if (now >= expires)
            {
                expires = 0f;
                for (int i = 0; i < targets.Length; i++) Drop(i);
                if (score > best)
                {
                    best = score;
                    PlayerPrefs.SetInt(BestKey, best);
                    PlayerPrefs.Save();
                }
                Refresh();
                Popup.Show($"SCORE {score}", startButton.transform.position + Vector3.up * 0.5f, Gold);
                return;
            }
            if (seconds != Mathf.CeilToInt(expires - now)) Refresh();
            if (now >= nextRaise)
            {
                int chosen = -1, count = 0;
                for (int i = 0; i < targets.Length; i++)
                    if (lowerAt[i] == 0f && Random.Range(0, ++count) == 0) chosen = i;
                if (chosen >= 0)
                {
                    lowerAt[chosen] = now + Travel + Stay;
                    nextRaise = now + Random.Range(1.2f, 2f);
                }
            }
            for (int i = 0; i < targets.Length; i++)
            {
                if (lowerAt[i] == 0f) continue;
                float remaining = lowerAt[i] - now;
                if (remaining <= -Travel) Drop(i);
                else if (remaining > Stay)
                    targets[i].localRotation = Quaternion.Slerp(Quaternion.identity, Down, (remaining - Stay) / Travel);
                else if (remaining <= 0f)
                    targets[i].localRotation = Quaternion.Slerp(Quaternion.identity, Down, -remaining / Travel);
                else targets[i].localRotation = Quaternion.identity;
            }
        }

        void Drop(int i)
        {
            lowerAt[i] = 0f;
            targets[i].localRotation = Down;
        }

        public void Hit(int i, Collision hit)
        {
            float remaining = lowerAt[i] - Time.time;
            if (Time.time >= expires || remaining <= 0f || remaining > Stay ||
                hit.relativeVelocity.sqrMagnitude <= 4f || hit.rigidbody == null ||
                !hit.rigidbody.TryGetComponent<Grabbable>(out var grab) || grab.Holder != null) return;

            var pos = hit.GetContact(0).point;
            Drop(i);
            score++;
            Refresh();
            Popup.Show("+1", pos + Vector3.up * 0.45f, Gold);
            Sfx.PlayAt(Sfx.Correct, pos);
        }

        void Refresh()
        {
            seconds = Mathf.CeilToInt(expires - Time.time);
            if (scoreText == null) return;
            if (expires == 0f) scoreText.SetText("Press START\nBEST {0}", best);
            else scoreText.SetText("SCORE {0}  TIME {1}\nBEST {2}", score, seconds, best);
        }
    }

    public class RangeTarget : MonoBehaviour
    {
        public TargetRange range;
        public int index;

        void OnCollisionEnter(Collision hit)
        {
            if (range != null) range.Hit(index, hit);
        }
    }

    public class RangeBall : MonoBehaviour
    {
        Rigidbody body;
        Grabbable grab;
        Vector3 home;
        float idleSince;

        void Awake()
        {
            body = GetComponent<Rigidbody>();
            grab = GetComponent<Grabbable>();
            home = body.position;
            idleSince = Time.time;
        }

        void Update()
        {
            if (grab == null) return;
            Vector3 offset = body.position - home;
            if (grab.Holder != null || offset.sqrMagnitude <= 0.25f || body.linearVelocity.sqrMagnitude > 0.01f)
                idleSince = Time.time;
            if (grab.Holder != null || (offset.y > -3f && Time.time - idleSince < 15f)) return;
            grab.ResetTo();
            idleSince = Time.time;
        }
    }
}
