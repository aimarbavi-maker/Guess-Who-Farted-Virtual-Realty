using System.Collections.Generic;
using UnityEngine;

namespace GuessWhoFarted
{
    /// <summary>A short-lived, invisible gas cloud: the teacher can smell it and the spray clears it.</summary>
    [RequireComponent(typeof(ParticleSystem))]
    public class GasCloud : MonoBehaviour
    {
        public static readonly List<GasCloud> Active = new List<GasCloud>();

        [Tooltip("Seconds the cloud keeps hanging in the air (open windows clear it faster).")]
        public float lifetime = 40f;

        ParticleSystem particles;
        float age;
        bool cleared;

        void Awake()
        {
            particles = GetComponent<ParticleSystem>();
            // Invisible (esti): the gas still counts for the teacher's nose and the spray.
            GetComponent<ParticleSystemRenderer>().enabled = false;

        }

        void OnEnable() => Active.Add(this);
        void OnDisable() => Active.Remove(this);

        void Update()
        {
            // Open windows let the gas out faster.
            var gm = GameManager.Instance;
            age += Time.deltaTime * (1f + 0.5f * (gm != null ? gm.OpenWindowCount : 0));
            if (!cleared && age > lifetime - 4f && particles.isEmitting)
                particles.Stop(true, ParticleSystemStopBehavior.StopEmitting);
            if (age > lifetime) Destroy(gameObject);
        }

        public bool IsCleared => cleared;

        public void Clear()
        {
            if (cleared) return;
            cleared = true;
            Active.Remove(this);
            particles.Stop(true, ParticleSystemStopBehavior.StopEmitting);
            Destroy(gameObject, 2f);
        }

        public static GasCloud Nearest(Vector3 position, float maxDistance)
        {
            GasCloud best = null;
            float bestDist = maxDistance;
            foreach (var cloud in Active)
            {
                if (cloud == null || cloud.cleared) continue;
                float d = Vector3.Distance(position, cloud.transform.position);
                if (d < bestDist) { bestDist = d; best = cloud; }
            }
            return best;
        }
    }
}
