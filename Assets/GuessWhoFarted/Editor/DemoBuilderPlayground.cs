using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace GuessWhoFarted.EditorTools
{
    /// <summary>
    /// Lobby playground: a ball pit and a little parkour of soft-play foam blocks, platforms and a beam.
    /// Everything has plain box colliders on the Default layer, so the gorilla hands can climb it.
    /// </summary>
    public static partial class DemoBuilder
    {
        static readonly Color[] FoamColors =
        {
            new Color(0.95f, 0.25f, 0.25f), new Color(1f, 0.8f, 0.15f), new Color(0.2f, 0.55f, 0.95f),
            new Color(0.3f, 0.8f, 0.35f), new Color(1f, 0.55f, 0.15f), new Color(0.7f, 0.35f, 0.9f),
        };

        static Material Foam(int i) => Mat("Foam" + i % FoamColors.Length, FoamColors[i % FoamColors.Length], smoothness: 0.35f);

        /// <summary>A foam block standing on the floor: <paramref name="size"/> is width, height, depth.</summary>
        static GameObject FoamBlock(Transform parent, string name, Vector3 floorPos, Vector3 size, int color, float yaw = 0f)
        {
            var go = Prim(PrimitiveType.Cube, name, parent, floorPos + Vector3.up * size.y / 2f, size, Foam(color));
            go.transform.localRotation = Quaternion.Euler(0f, yaw, 0f);
            return go;
        }

        static void Playground(Transform env, float W, float D)
        {
            var root = new GameObject("Playground").transform;
            root.SetParent(env, false);

            // Ball pit in the back-left corner: foam rim, lots of balls, and a "floor" of balls to stand on.
            Vector3 pit = new Vector3(-W / 2f + 3.2f, 0f, -D / 2f + 3.2f);
            float pw = 5f, pd = 5f, rimH = 0.7f, rimT = 0.35f;
            FoamBlock(root, "Pit Rim Front", pit + new Vector3(0f, 0f, pd / 2f), new Vector3(pw + rimT, rimH, rimT), 2);
            FoamBlock(root, "Pit Rim Back", pit + new Vector3(0f, 0f, -pd / 2f), new Vector3(pw + rimT, rimH, rimT), 2);
            FoamBlock(root, "Pit Rim Left", pit + new Vector3(-pw / 2f, 0f, 0f), new Vector3(rimT, rimH, pd + rimT), 0);
            FoamBlock(root, "Pit Rim Right", pit + new Vector3(pw / 2f, 0f, 0f), new Vector3(rimT, rimH, pd + rimT), 0);
            var ballFloor = new GameObject("Pit Balls Surface");
            ballFloor.transform.SetParent(root, false);
            ballFloor.transform.localPosition = pit + Vector3.up * 0.2f;
            var surface = ballFloor.AddComponent<BoxCollider>();
            surface.size = new Vector3(pw - rimT, 0.4f, pd - rimT); // top at 0.4 m: you sink into the balls a bit
            Balls(root, pit, pw - rimT, pd - rimT, 0.17f, 3);

            // Parkour: steps getting higher, a tall platform, a beam along the back wall, a platform by the pit.
            float backZ = -D / 2f;
            FoamBlock(root, "Step 1", new Vector3(1.5f, 0f, -2.0f), new Vector3(0.9f, 0.5f, 0.9f), 1);
            FoamBlock(root, "Step 2", new Vector3(2.8f, 0f, -2.9f), new Vector3(0.9f, 0.9f, 0.9f), 2, 15f);
            FoamBlock(root, "Step 3", new Vector3(4.2f, 0f, -3.8f), new Vector3(0.9f, 1.3f, 0.9f), 4, -10f);
            FoamBlock(root, "Step 4", new Vector3(5.6f, 0f, -4.6f), new Vector3(0.9f, 1.6f, 0.9f), 5, 20f);
            FoamBlock(root, "Platform High", new Vector3(W / 2f - 1.2f, 0f, backZ + 1.2f), new Vector3(2f, 1.9f, 2f), 3);
            float beamStart = W / 2f - 2.2f, beamEnd = pit.x + pw / 2f + 1.2f;
            FoamBlock(root, "Beam", new Vector3((beamStart + beamEnd) / 2f, 1.5f, backZ + 0.6f), new Vector3(beamStart - beamEnd, 0.4f, 0.5f), 1);
            for (float x = beamEnd + 1f; x < beamStart - 0.5f; x += 2.2f) // posts under the beam
                FoamBlock(root, "Beam Post", new Vector3(x, 0f, backZ + 0.6f), new Vector3(0.25f, 1.5f, 0.25f), 2);
            FoamBlock(root, "Platform Pit", new Vector3(beamEnd - 0.4f, 0f, backZ + 1.0f), new Vector3(1.2f, 1.9f, 1.6f), 4);
            // Low obstacles on the way: a tunnel arch and two hurdles.
            FoamBlock(root, "Arch Left", new Vector3(-1.4f, 0f, -3.2f), new Vector3(0.3f, 1.2f, 0.6f), 5);
            FoamBlock(root, "Arch Right", new Vector3(0.0f, 0f, -3.2f), new Vector3(0.3f, 1.2f, 0.6f), 5);
            FoamBlock(root, "Arch Top", new Vector3(-0.7f, 1.2f, -3.2f), new Vector3(1.7f, 0.3f, 0.6f), 0);
            FoamBlock(root, "Hurdle 1", new Vector3(-2.6f, 0f, -0.6f), new Vector3(1.2f, 0.4f, 0.3f), 1);
            FoamBlock(root, "Hurdle 2", new Vector3(-4.6f, 0f, 0.4f), new Vector3(1.2f, 0.6f, 0.3f), 3);

            var sign = Sign(env, "Parkour Sign", new Vector3(W / 2f - 0.06f, 3.0f, backZ + 3.4f), -90f);
            Panel(sign, "Backing", new Vector3(0f, 0f, 0.02f), new Vector2(2.6f, 0.6f), PanelSprite, PanelColor, 0.2f);
            var t = PanelText("Label", sign, Vector3.zero, "PARKOUR + BALL PIT", 3f, new Vector2(2.5f, 0.5f));
            t.color = new Color(1f, 0.85f, 0.25f);
        }

        /// <summary>Ball pit balls: one combined mesh per colour (few draw calls on Quest), no colliders.</summary>
        static void Balls(Transform parent, Vector3 center, float w, float d, float radius, int layers)
        {
            var ball = LowPolySphere();
            var perColor = new List<CombineInstance>[FoamColors.Length];
            for (int i = 0; i < perColor.Length; i++) perColor[i] = new List<CombineInstance>();
            var rng = new System.Random(42);
            float step = radius * 1.9f;
            int n = 0;
            for (int layer = 0; layer < layers; layer++)
                for (float x = -w / 2f + radius; x <= w / 2f - radius; x += step)
                    for (float z = -d / 2f + radius; z <= d / 2f - radius; z += step)
                    {
                        float jx = (float)(rng.NextDouble() - 0.5) * radius * 0.6f, jz = (float)(rng.NextDouble() - 0.5) * radius * 0.6f;
                        var pos = new Vector3(x + jx + (layer % 2) * radius * 0.5f, radius + layer * radius * 1.4f, z + jz);
                        perColor[rng.Next(perColor.Length)].Add(new CombineInstance
                        {
                            mesh = ball,
                            transform = Matrix4x4.TRS(pos, Quaternion.Euler(rng.Next(360), rng.Next(360), 0f), Vector3.one * radius * 2f),
                        });
                        n++;
                    }
            for (int c = 0; c < perColor.Length; c++)
            {
                var mesh = new Mesh { name = "PitBalls" + c, indexFormat = IndexFormat.UInt32 };
                mesh.CombineMeshes(perColor[c].ToArray(), true, true);
                mesh.RecalculateBounds();
                string path = $"{Gen}/PitBalls{c}.asset";
                AssetDatabase.DeleteAsset(path);
                AssetDatabase.CreateAsset(mesh, path);
                var go = new GameObject("Balls " + c);
                go.transform.SetParent(parent, false);
                go.transform.localPosition = center;
                go.AddComponent<MeshFilter>().sharedMesh = mesh;
                var r = go.AddComponent<MeshRenderer>();
                r.sharedMaterial = Mat("Ball" + c, FoamColors[c], smoothness: 0.75f);
                r.shadowCastingMode = ShadowCastingMode.Off;
            }
            Debug.Log("Ball pit: " + n + " balls");
        }

        static Mesh lowPolySphere;
        /// <summary>An icosphere (80 triangles), radius 0.5, so hundreds of balls stay cheap.</summary>
        static Mesh LowPolySphere()
        {
            if (lowPolySphere != null) return lowPolySphere;
            float t = (1f + Mathf.Sqrt(5f)) / 2f;
            var v = new List<Vector3>
            {
                new Vector3(-1, t, 0), new Vector3(1, t, 0), new Vector3(-1, -t, 0), new Vector3(1, -t, 0),
                new Vector3(0, -1, t), new Vector3(0, 1, t), new Vector3(0, -1, -t), new Vector3(0, 1, -t),
                new Vector3(t, 0, -1), new Vector3(t, 0, 1), new Vector3(-t, 0, -1), new Vector3(-t, 0, 1),
            };
            int[] f =
            {
                0,11,5, 0,5,1, 0,1,7, 0,7,10, 0,10,11, 1,5,9, 5,11,4, 11,10,2, 10,7,6, 7,1,8,
                3,9,4, 3,4,2, 3,2,6, 3,6,8, 3,8,9, 4,9,5, 2,4,11, 6,2,10, 8,6,7, 9,8,1,
            };
            var tris = new List<int>();
            var cache = new Dictionary<long, int>();
            int Mid(int a, int b)
            {
                long key = a < b ? ((long)a << 32) + b : ((long)b << 32) + a;
                if (cache.TryGetValue(key, out int m)) return m;
                v.Add((v[a] + v[b]) / 2f);
                cache[key] = v.Count - 1;
                return v.Count - 1;
            }
            for (int i = 0; i < f.Length; i += 3)
            {
                int a = Mid(f[i], f[i + 1]), b = Mid(f[i + 1], f[i + 2]), c = Mid(f[i + 2], f[i]);
                tris.AddRange(new[] { f[i], a, c, f[i + 1], b, a, f[i + 2], c, b, a, b, c });
            }
            for (int i = 0; i < v.Count; i++) v[i] = v[i].normalized * 0.5f;
            lowPolySphere = new Mesh { name = "BallIco" };
            lowPolySphere.SetVertices(v);
            lowPolySphere.SetTriangles(tris, 0);
            lowPolySphere.RecalculateNormals();
            return lowPolySphere;
        }
    }
}
