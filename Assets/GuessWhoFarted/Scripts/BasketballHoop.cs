using TMPro;
using UnityEngine;

namespace GuessWhoFarted
{
    public class BasketballHoop : MonoBehaviour
    {
        public Rigidbody[] balls;
        public TMP_Text scoreText;
        public Transform ringCenter;

        const string BestKey = "Basket_Best";
        int score, best;
        float expires;

        void Awake()
        {
            if (ringCenter == null) ringCenter = transform;
            best = PlayerPrefs.GetInt(BestKey);
            Refresh();
            if (balls == null) return;
            foreach (var ball in balls)
            {
                if (ball != null && !ball.TryGetComponent<BasketballBall>(out _))
                    ball.gameObject.AddComponent<BasketballBall>();
            }
        }

        void Update() => CheckTimeout();

        void CheckTimeout()
        {
            if (score == 0 || Time.time < expires) return;
            score = 0;
            Refresh();
        }

        void OnTriggerEnter(Collider other)
        {
            var body = other.attachedRigidbody;
            if (body == null || balls == null || System.Array.IndexOf(balls, body) < 0 ||
                !body.TryGetComponent<BasketballBall>(out var ball)) return;

            var center = ringCenter.position;
            int points = ball.TryScore(center);
            if (points == 0) return;
            CheckTimeout();
            score += points;
            expires = Time.time + 60f;
            if (score > best)
            {
                best = score;
                PlayerPrefs.SetInt(BestKey, best);
                PlayerPrefs.Save();
            }
            Refresh();
            Popup.Show(points == 3 ? "+3" : "+2", center + Vector3.up * 0.45f,
                new Color(1f, 0.85f, 0.25f));
            Sfx.PlayAt(Sfx.Correct, center);
        }

        void Refresh()
        {
            if (scoreText != null) scoreText.text = $"SCORE {score}\nBEST {best}";
        }
    }

    // One helper per ball, even if several hoops share it.
    public class BasketballBall : MonoBehaviour
    {
        Rigidbody body;
        Grabbable grab;
        Vector3 home, release;
        bool released;
        float previousY, idleSince, nextBounce, nextScore;

        void Awake()
        {
            body = GetComponent<Rigidbody>();
            home = body.position;
            previousY = home.y;
            idleSince = Time.time;
            grab = GetComponent<Grabbable>();
            if (grab != null) grab.Released += OnReleased;
        }

        void OnDestroy()
        {
            if (grab != null) grab.Released -= OnReleased;
        }

        void OnReleased(Grabbable ball)
        {
            release = ball.transform.position;
            released = true;
            idleSince = Time.time;
        }

        // Sample before simulation, since trigger callbacks run afterwards.
        void FixedUpdate() => previousY = body.worldCenterOfMass.y; // the sphere centre: the model pivot is at the bottom of the ball

        public int TryScore(Vector3 center)
        {
            if (Time.time < nextScore || (grab != null && grab.Holder != null) ||
                previousY <= center.y - 0.15f || body.linearVelocity.y >= -0.3f) return 0; // the score zone sits just under the ring, so the ball is often already a little below the ring when it enters

            nextScore = Time.time + 0.5f;
            Vector3 offset = release - center;
            offset.y = 0f;
            bool three = released && offset.sqrMagnitude > 16f;
            released = false;
            return three ? 3 : 2;
        }

        void OnCollisionEnter(Collision hit)
        {
            if (Time.time < nextBounce || hit.relativeVelocity.sqrMagnitude <= 2.25f) return;
            nextBounce = Time.time + 0.1f;
            Sfx.PlayAt(Sfx.Slap, body.position, 0.2f);
        }

        void Update()
        {
            if (grab == null) return;
            if (grab.Holder != null)
            {
                released = false;
                idleSince = Time.time;
                return;
            }

            Vector3 offset = body.position - home;
            if (offset.y >= -3f)
            {
                if (offset.sqrMagnitude <= 0.25f || body.linearVelocity.sqrMagnitude > 0.01f)
                {
                    idleSince = Time.time;
                    if (body.isKinematic) released = false;
                    return;
                }
                if (Time.time - idleSince < 20f) return;
            }
            grab.ResetTo();
            released = false;
            idleSince = Time.time;
        }
    }
}
