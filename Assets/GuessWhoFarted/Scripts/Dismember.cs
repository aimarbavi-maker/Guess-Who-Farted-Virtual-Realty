using System.Collections.Generic;
using UnityEngine;

namespace GuessWhoFarted
{
    /// <summary>
    /// Rips an arm or the head off a sloth: the triangles skinned mostly to that bone (and its children) are cut out
    /// of the posed mesh into a loose piece, and the bone on the body is shrunk to nothing so it disappears there.
    /// Added at runtime the first time the teacher grabs a student.
    /// </summary>
    public class Dismember : MonoBehaviour
    {
        public enum Part { LeftArm, RightArm, Head }

        readonly List<Transform> hidden = new List<Transform>();
        readonly HashSet<Part> gone = new HashSet<Part>();

        public static Dismember For(Component c)
        {
            var d = c.GetComponent<Dismember>();
            return d != null ? d : c.gameObject.AddComponent<Dismember>();
        }

        public bool Has(Part part) => !gone.Contains(part);
        public bool Headless => gone.Contains(Part.Head);

        /// <summary>The bone where the part starts (upper arm or head).</summary>
        public Transform Bone(Part part) => FindDeep(transform, part == Part.Head ? "Head" : part == Part.LeftArm ? "UpperArm.L" : "UpperArm.R");

        /// <summary>Cuts the part off and returns it as a loose physics object (null if it is already gone).</summary>
        public GameObject Rip(Part part)
        {
            var bone = Bone(part);
            if (bone == null || gone.Contains(part)) return null;
            gone.Add(part);
            PlayerStats.LimbRipped();

            var partBones = new HashSet<Transform>(bone.GetComponentsInChildren<Transform>(true));
            var piece = new GameObject("Ripped " + part);
            piece.transform.SetPositionAndRotation(bone.position, transform.rotation);
            foreach (var smr in GetComponentsInChildren<SkinnedMeshRenderer>())
                CutOut(smr, partBones, piece.transform);

            hidden.Add(bone);
            LateUpdate();

            // A loose, throwable piece. Layer "Ignore Raycast" so the gorilla hands do not climb on it.
            piece.layer = 2;
            var bounds = new Bounds(piece.transform.position, Vector3.zero);
            foreach (var r in piece.GetComponentsInChildren<Renderer>()) bounds.Encapsulate(r.bounds);
            var box = piece.AddComponent<BoxCollider>();
            box.center = piece.transform.InverseTransformPoint(bounds.center);
            box.size = Vector3.Max(bounds.size, Vector3.one * 0.05f);
            var body = piece.AddComponent<Rigidbody>();
            body.mass = 0.5f;
            body.interpolation = RigidbodyInterpolation.Interpolate;
            Destroy(piece, 60f);

            Vector3 outward = part == Part.Head ? Vector3.up : (bone.position - transform.position).normalized;
            Goo.Burst(bone.position, outward, 50);
            Goo.Spurt(bone.parent, bone.parent.InverseTransformDirection(outward));
            return piece;
        }

        // The bone is shrunk every frame because the animation and the arm IK set it again.
        void LateUpdate()
        {
            foreach (var b in hidden) if (b != null) b.localScale = Vector3.one * 0.0001f;
        }

        static void CutOut(SkinnedMeshRenderer smr, HashSet<Transform> partBones, Transform piece)
        {
            var mesh = smr.sharedMesh;
            if (mesh == null || !mesh.isReadable) return;
            var bones = smr.bones;
            var weights = mesh.boneWeights; // sorted, so boneIndex0 is the strongest bone
            var inPart = new bool[mesh.vertexCount];
            bool any = false;
            for (int v = 0; v < inPart.Length && v < weights.Length; v++)
            {
                int i = weights[v].boneIndex0;
                inPart[v] = i < bones.Length && partBones.Contains(bones[i]);
                any |= inPart[v];
            }
            if (!any) return;

            var baked = new Mesh();
            smr.BakeMesh(baked, false); // the pose it has now, in the renderer's unscaled space
            var verts = baked.vertices;
            var normals = baked.normals;
            var uv = mesh.uv;
            var remap = new Dictionary<int, int>();
            var outVerts = new List<Vector3>();
            var outNormals = new List<Vector3>();
            var outUv = new List<Vector2>();
            var subs = new List<List<int>>();
            var mats = new List<Material>();
            var shared = smr.sharedMaterials;
            for (int s = 0; s < mesh.subMeshCount; s++)
            {
                var tris = mesh.GetTriangles(s);
                var keep = new List<int>();
                for (int t = 0; t < tris.Length; t += 3)
                {
                    if (!inPart[tris[t]] || !inPart[tris[t + 1]] || !inPart[tris[t + 2]]) continue;
                    for (int k = 0; k < 3; k++)
                    {
                        int v = tris[t + k];
                        if (!remap.TryGetValue(v, out int n))
                        {
                            n = outVerts.Count;
                            remap[v] = n;
                            outVerts.Add(piece.InverseTransformPoint(smr.transform.TransformPoint(verts[v])));
                            outNormals.Add(piece.InverseTransformDirection(smr.transform.TransformDirection(normals[v])));
                            outUv.Add(v < uv.Length ? uv[v] : Vector2.zero);
                        }
                        keep.Add(n);
                    }
                }
                if (keep.Count == 0) continue;
                subs.Add(keep);
                mats.Add(shared[Mathf.Min(s, shared.Length - 1)]);
            }
            Destroy(baked);
            if (subs.Count == 0) return;

            var cut = new Mesh { name = "Ripped " + smr.name };
            if (outVerts.Count > 65000) cut.indexFormat = UnityEngine.Rendering.IndexFormat.UInt32;
            cut.SetVertices(outVerts);
            cut.SetNormals(outNormals);
            cut.SetUVs(0, outUv);
            cut.subMeshCount = subs.Count;
            for (int s = 0; s < subs.Count; s++) cut.SetTriangles(subs[s], s);
            cut.RecalculateBounds();

            var go = new GameObject(smr.name);
            go.layer = 2;
            go.transform.SetParent(piece, false);
            go.AddComponent<MeshFilter>().sharedMesh = cut;
            go.AddComponent<MeshRenderer>().sharedMaterials = mats.ToArray();
        }

        static Transform FindDeep(Transform root, string name)
        {
            foreach (var t in root.GetComponentsInChildren<Transform>(true)) if (t.name == name) return t;
            return null;
        }
    }
}
