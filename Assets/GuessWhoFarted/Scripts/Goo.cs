using UnityEngine;

namespace GuessWhoFarted
{
    /// <summary>
    /// Cartoon green goo (not blood, esti asked for it so it is not realistic): a burst of green blobs,
    /// a short spurt from a stump and a few flat puddles on the floor. Everything is made at runtime.
    /// </summary>
    public static class Goo
    {
        public static readonly Color Green = new Color(0.35f, 1f, 0.2f);
        static Material material;
        static Mesh blob;

        static Material Mat()
        {
            if (material == null) material = new Material(Shader.Find("Universal Render Pipeline/Unlit")) { color = Green, name = "Goo" };
            return material;
        }

        static Mesh Blob()
        {
            if (blob == null)
            {
                var sphere = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                blob = sphere.GetComponent<MeshFilter>().sharedMesh;
                Object.Destroy(sphere);
            }
            return blob;
        }

        /// <summary>A splash of goo flying out of a point, mostly along a direction.</summary>
        public static void Burst(Vector3 position, Vector3 direction, int amount = 60)
        {
            var ps = Emitter("Goo Burst", null, position, direction, 0.25f);
            var main = ps.main;
            main.duration = 0.2f;
            main.startSpeed = new ParticleSystem.MinMaxCurve(1.5f, 4f);
            ps.emission.SetBursts(new[] { new ParticleSystem.Burst(0f, (short)amount) });
            ps.Play();
            Object.Destroy(ps.gameObject, 3f);
            Sfx.PlayAt(Sfx.Squish, position, 1f, 0.1f, 12f);
            Puddles(position, 3 + amount / 30);
        }

        /// <summary>Goo pumping out of a stump for a few seconds (follows the stump).</summary>
        public static void Spurt(Transform stump, Vector3 localDirection, float seconds = 2.5f)
        {
            var ps = Emitter("Goo Spurt", stump, stump.position, stump.TransformDirection(localDirection), 0.12f);
            var main = ps.main;
            main.duration = seconds;
            main.startSpeed = new ParticleSystem.MinMaxCurve(0.8f, 2f);
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            var emission = ps.emission;
            emission.rateOverTime = 40f;
            ps.Play();
            Object.Destroy(ps.gameObject, seconds + 2f);
        }

        static ParticleSystem Emitter(string name, Transform parent, Vector3 position, Vector3 direction, float spread)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, true);
            go.transform.position = position;
            go.transform.rotation = Quaternion.LookRotation(direction.sqrMagnitude > 0.001f ? direction : Vector3.up);
            var ps = go.AddComponent<ParticleSystem>();
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var main = ps.main;
            main.loop = false;
            main.startLifetime = new ParticleSystem.MinMaxCurve(0.8f, 1.4f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.025f, 0.07f);
            main.startColor = Green;
            main.gravityModifier = 1f;
            main.maxParticles = 200;
            var shape = ps.shape;
            shape.shapeType = ParticleSystemShapeType.Cone;
            shape.angle = spread * 90f;
            shape.radius = 0.03f;
            var collision = ps.collision; // blobs land on desks and the floor instead of falling through
            collision.enabled = true;
            collision.type = ParticleSystemCollisionType.World;
            collision.dampen = 0.8f;
            collision.bounce = 0.1f;
            collision.lifetimeLoss = 0.3f;
            collision.quality = ParticleSystemCollisionQuality.Low;
            var size = ps.sizeOverLifetime;
            size.enabled = true;
            size.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Linear(0f, 1f, 1f, 0.3f));
            var r = go.GetComponent<ParticleSystemRenderer>();
            r.renderMode = ParticleSystemRenderMode.Mesh;
            r.mesh = Blob();
            r.sharedMaterial = Mat();
            return ps;
        }

        /// <summary>Flat green puddles on whatever is under the point.</summary>
        public static void Puddles(Vector3 position, int count)
        {
            for (int i = 0; i < count; i++)
            {
                var from = position + new Vector3(Random.Range(-0.4f, 0.4f), 0.3f, Random.Range(-0.4f, 0.4f));
                if (!Physics.Raycast(from, Vector3.down, out var hit, 4f, 1, QueryTriggerInteraction.Ignore)) continue;
                var p = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                p.name = "Goo Puddle";
                Object.Destroy(p.GetComponent<Collider>());
                p.GetComponent<Renderer>().sharedMaterial = Mat();
                float s = Random.Range(0.12f, 0.3f);
                p.transform.position = hit.point + hit.normal * 0.004f;
                p.transform.up = hit.normal;
                p.transform.localScale = new Vector3(s, 0.002f, s * Random.Range(0.7f, 1.3f));
                Object.Destroy(p, 40f);
            }
        }
    }
}
