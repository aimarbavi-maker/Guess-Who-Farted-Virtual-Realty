using UnityEngine;

namespace GuessWhoFarted
{
    // One coordinator per round. A cough is a short, local opportunity for both humans and bots.
    public sealed class ClassroomReactions
    {
        const float Range = 5f;
        const float Preview = 2f;
        const float Duration = 3f;
        public const float Bonus = 2f;
        readonly BotStudent[] bots;
        readonly StudentFartController player;
        BotStudent coughing;
        float start, nextFit;
        bool first, second;

        public float LastFart { get; private set; } = float.NegativeInfinity;
        public bool Active => coughing != null && !coughing.Identity.IsOut && Time.time < start + Duration;
        public float Countdown => start - Time.time;
        public float Remaining => start + Duration - Time.time;
        public Vector3 Origin => coughing.Identity.HeadPosition;
        public bool Nearby(Vector3 point) => Active && (point - Origin).sqrMagnitude <= Range * Range;
        public bool CanHide(Vector3 point) => Countdown <= 0f && Nearby(point);
        public bool IsCoughing(BotStudent bot) => Active && bot == coughing;

        public ClassroomReactions(BotStudent[] students)
        {
            bots = students;
            player = Object.FindAnyObjectByType<StudentFartController>();
            nextFit = Time.time + 8f;
            // Each class gets a mix, even in a small group.
            for (int i = 0; i < bots.Length; i++)
            {
                int index = Random.Range(i, bots.Length);
                (bots[i], bots[index]) = (bots[index], bots[i]);
                bots[i].Personality = (BotStudent.Temperament)(i % 3);
            }
        }

        public void Tick()
        {
            if (Time.time >= nextFit)
            {
                nextFit = Time.time + Random.Range(18f, 27f);
                coughing = null;
                // Offer the student cover within reach. As teacher, follow noisy pairs of desks.
                bool student = player != null && player.isActiveAndEnabled && player.head != null;
                Vector3 focus = student ? player.head.position : Vector3.zero;
                float best = float.NegativeInfinity;
                foreach (var b in bots)
                {
                    if (b == null || b.Identity.IsOut || b.Pressure > 1.25f) continue;
                    var point = b.Identity.HeadPosition;
                    float score = Random.value;
                    if (student) score -= Mathf.Max(0, Vector3.Distance(point, focus) - Range + 0.5f);
                    else if (StudentIdentity.Nearest(point, Range, b.Identity) != null) score += 1f;
                    if (score > best) { coughing = b; best = score; }
                }
                if (coughing == null) return;
                start = Time.time + Preview;
                first = second = false;
                coughing.PrepareCough(Preview + Duration);
            }
            if (!Active || Countdown > 0) return;
            if (!first || (!second && Countdown <= -1.45f))
            {
                second = first;
                first = true;
                Sfx.PlayAt(Sfx.Cough, Origin, second ? 0.75f : 1f);
            }
        }

        public void ReactToExit(BotStudent leaving)
        {
            if (leaving == coughing) coughing = null;
            Vector3 seat = leaving.Identity.HeadPosition;
            foreach (var b in bots)
                if (b != null && !b.Identity.IsOut && !IsCoughing(b) && (b.Identity.HeadPosition - seat).sqrMagnitude < 20f)
                    b.WatchExit(seat);
        }

        public void React(Vector3 point, StudentIdentity source)
        {
            LastFart = Time.time;
            foreach (var bot in bots)
            {
                if (bot == null || bot.Identity == source || bot.Identity.IsOut || IsCoughing(bot)) continue;
                float distance = Vector3.Distance(point, bot.transform.position);
                if (distance < 5.5f) bot.ReactToSmell(point, distance);
            }
        }
    }
}
