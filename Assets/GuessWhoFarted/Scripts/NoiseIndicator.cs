using System.Collections.Generic;
using UnityEngine;

namespace GuessWhoFarted
{
    /// <summary>
    /// Teacher player only: when someone farts or coughs, a speaker icon pops up over the spot for a few
    /// seconds, and if the teacher is not looking that way an arrow at the edge of the view points to it.
    /// Called from <see cref="Sfx.PlayAt"/>, so bots, the stink bomb and online players all show up.
    /// </summary>
    public class NoiseIndicator : MonoBehaviour
    {
        const float ShowSeconds = 2.5f;
        const float LookAngle = 40f; // within this angle of the view centre the teacher "sees" it: no arrow

        static NoiseIndicator instance;
        static Material material;
        static Mesh arrowMesh, speakerMesh;

        class Marker { public Transform speaker; public Vector3 position; public float until; }
        readonly List<Marker> markers = new List<Marker>();
        Transform arrow;
        Camera cam;

        public static void Show(Vector3 position)
        {
            if (Session.Role != PlayerRole.Teacher) return;
            var cam = Camera.main;
            if (cam == null) return;
            if (instance == null || instance.cam != cam)
            {
                if (instance != null) Destroy(instance.gameObject);
                instance = new GameObject("Noise Indicator").AddComponent<NoiseIndicator>();
                instance.cam = cam;
                instance.arrow = Part("Arrow", ArrowMesh(), instance.transform, 0.09f);
                instance.arrow.gameObject.SetActive(false);
            }
            var speaker = Part("Speaker", SpeakerMesh(), instance.transform, 0.35f);
            speaker.position = position + Vector3.up * 0.6f;
            instance.markers.Add(new Marker { speaker = speaker, position = position, until = Time.time + ShowSeconds });
        }

        void LateUpdate()
        {
            if (cam == null) { Destroy(gameObject); return; }
            var head = cam.transform;
            Marker newest = null;
            for (int i = markers.Count - 1; i >= 0; i--)
            {
                var m = markers[i];
                if (Time.time > m.until) { Destroy(m.speaker.gameObject); markers.RemoveAt(i); continue; }
                // Billboard towards the teacher, with a little pop at the start.
                m.speaker.rotation = Quaternion.LookRotation(m.speaker.position - head.position);
                float age = ShowSeconds - (m.until - Time.time);
                m.speaker.localScale = Vector3.one * 0.35f * (1f + 0.4f * Mathf.Exp(-age * 8f));
                // The arrow points to the newest noise the teacher isn't looking at.
                bool seen = Vector3.Angle(head.forward, m.position - head.position) <= LookAngle;
                if (!seen && (newest == null || m.until > newest.until)) newest = m;
            }

            bool showArrow = false;
            if (newest != null)
            {
                Vector3 dir = newest.position - head.position;
                {
                    // Direction of the noise on the view plane: right/up as seen by the teacher.
                    Vector3 local = head.InverseTransformDirection(dir);
                    var flat = new Vector2(local.x, local.y);
                    if (local.z < 0f && flat.sqrMagnitude < 0.01f) flat = Vector2.right; // straight behind
                    flat.Normalize();
                    arrow.position = head.position + head.forward * 0.6f + (head.right * flat.x + head.up * flat.y) * 0.2f;
                    arrow.rotation = head.rotation * Quaternion.Euler(0f, 0f, Mathf.Atan2(flat.y, flat.x) * Mathf.Rad2Deg);
                    showArrow = Mathf.Repeat(Time.time * 3f, 1f) < 0.75f; // blinks
                }
            }
            if (arrow.gameObject.activeSelf != showArrow) arrow.gameObject.SetActive(showArrow);
        }

        static Transform Part(string name, Mesh mesh, Transform parent, float scale)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localScale = Vector3.one * scale;
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var r = go.AddComponent<MeshRenderer>();
            r.sharedMaterial = Mat();
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            return go.transform;
        }

        static Material Mat()
        {
            if (material != null) return material;
            material = new Material(Shader.Find("Universal Render Pipeline/Unlit")) { color = new Color(1f, 0.85f, 0.2f) };
            material.SetFloat("_Cull", 0f); // both sides
            material.renderQueue = 4000; // drawn after the room
            return material;
        }

        /// <summary>An arrow pointing along +X, about 1 unit long, centred on the origin.</summary>
        static Mesh ArrowMesh()
        {
            if (arrowMesh != null) return arrowMesh;
            arrowMesh = new Mesh { name = "NoiseArrow" };
            arrowMesh.vertices = new[]
            {
                new Vector3(-0.5f, -0.15f), new Vector3(0.05f, -0.15f), new Vector3(0.05f, 0.15f), new Vector3(-0.5f, 0.15f), // shaft
                new Vector3(0.05f, -0.4f), new Vector3(0.5f, 0f), new Vector3(0.05f, 0.4f), // head
            };
            arrowMesh.triangles = new[] { 0, 2, 1, 0, 3, 2, 4, 6, 5 };
            arrowMesh.RecalculateBounds();
            return arrowMesh;
        }

        /// <summary>A loudspeaker with two sound waves, about 1 unit wide, facing -Z (towards the viewer).</summary>
        static Mesh SpeakerMesh()
        {
            if (speakerMesh != null) return speakerMesh;
            var v = new List<Vector3>
            {
                new Vector3(-0.5f, -0.12f), new Vector3(-0.3f, -0.12f), new Vector3(-0.3f, 0.12f), new Vector3(-0.5f, 0.12f), // box
                new Vector3(-0.3f, -0.12f), new Vector3(-0.05f, -0.32f), new Vector3(-0.05f, 0.32f), new Vector3(-0.3f, 0.12f), // cone
            };
            var t = new List<int> { 0, 2, 1, 0, 3, 2, 4, 6, 5, 4, 7, 6 };
            foreach (float radius in new[] { 0.2f, 0.38f }) // waves: arcs around the cone's mouth
            {
                const int seg = 8;
                int start = v.Count;
                for (int i = 0; i <= seg; i++)
                {
                    float a = Mathf.Lerp(-50f, 50f, i / (float)seg) * Mathf.Deg2Rad;
                    var d = new Vector3(Mathf.Cos(a), Mathf.Sin(a));
                    v.Add(new Vector3(0f, 0f) + d * radius);
                    v.Add(new Vector3(0f, 0f) + d * (radius + 0.07f));
                }
                for (int i = 0; i < seg; i++)
                {
                    int a = start + i * 2;
                    t.AddRange(new[] { a, a + 1, a + 3, a, a + 3, a + 2 });
                }
            }
            speakerMesh = new Mesh { name = "NoiseSpeaker", vertices = v.ToArray(), triangles = t.ToArray() };
            speakerMesh.RecalculateBounds();
            return speakerMesh;
        }
    }
}
