using UnityEngine;

namespace GuessWhoFarted.EditorTools
{
    /// <summary>
    /// Lobby obstacle courses: three lanes of soft-play foam blocks (easy, medium, hard) for players
    /// who get bored waiting. Plain box colliders on the Default layer, so the gorilla hands can climb them.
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

        /// <summary>
        /// Three parallel lanes running from <paramref name="startZ"/> towards the back wall, each with a
        /// start gate and a finish gate. Heights are for the small sloth player (eyes about 0.65 m up,
        /// a strong jump about 1 m): easy = small hurdles and a slalom, hard = posts, a high beam and a wall.
        /// </summary>
        static void ObstacleCourses(Transform env, float[] laneX, float startZ, float endZ)
        {
            var root = new GameObject("Obstacle Courses").transform;
            root.SetParent(env, false);
            string[] names = { "EASY", "MEDIUM", "HARD" };
            int[] colors = { 3, 1, 0 };
            const float laneW = 3f;
            float length = startZ - endZ;

            for (int lane = 0; lane < 3; lane++)
            {
                float x = laneX[lane];
                int c = colors[lane];
                var l = new GameObject("Lane " + names[lane]).transform;
                l.SetParent(root, false);
                // Painted floor strip (no collider, so hands don't catch on it) and low curbs on both sides.
                var strip = Prim(PrimitiveType.Cube, "Floor Strip", l, new Vector3(x, 0.005f, (startZ + endZ) / 2f), new Vector3(laneW, 0.01f, length), Mat("Lane" + c, FoamColors[c] * 0.55f + new Color(0.2f, 0.2f, 0.2f), smoothness: 0.2f));
                Object.DestroyImmediate(strip.GetComponent<Collider>());
                foreach (float side in new[] { -1f, 1f })
                    FoamBlock(l, "Curb", new Vector3(x + side * (laneW / 2f + 0.08f), 0f, (startZ + endZ) / 2f), new Vector3(0.16f, 0.12f, length), 2);

                var timer = l.gameObject.AddComponent<CourseTimer>();
                timer.laneName = names[lane];
                timer.signs = Gate(l, x, startZ, laneW, names[lane], c);
                Gate(l, x, endZ, laneW, "FINISH", c);
                GateTrigger(l, timer, false, x, startZ, laneW);
                GateTrigger(l, timer, true, x, endZ, laneW);

                Vector3 P(float dx, float dz) => new Vector3(x + dx, 0f, startZ - dz);
                float w = laneW - 0.2f;
                switch (lane)
                {
                    case 0: // easy
                        FoamBlock(l, "Hurdle", P(0f, 2.5f), new Vector3(w, 0.3f, 0.25f), 4);
                        for (int i = 0; i < 4; i++) // slalom
                            FoamBlock(l, "Slalom Pillar", P(i % 2 == 0 ? -0.45f : 0.45f, 4.5f + i * 1.5f), new Vector3(1.1f, 1.4f, 0.4f), 5); // each one blocks the middle: weave left and right
                        FoamBlock(l, "Step Up", P(0f, 10.6f), new Vector3(w, 0.3f, 0.8f), 2);
                        FoamBlock(l, "Platform", P(0f, 12f), new Vector3(w, 0.6f, 2f), 4);
                        FoamBlock(l, "Step Down", P(0f, 13.4f), new Vector3(w, 0.3f, 0.8f), 2);
                        Arch(l, P(0f, 16f), w, 0.9f, 5);
                        FoamBlock(l, "Hurdle", P(0f, 18f), new Vector3(w, 0.3f, 0.25f), 4);
                        break;
                    case 1: // medium
                        FoamBlock(l, "Hurdle", P(0f, 2.5f), new Vector3(w, 0.5f, 0.25f), 4);
                        FoamBlock(l, "Hurdle", P(0f, 4.3f), new Vector3(w, 0.5f, 0.25f), 4);
                        for (int i = 0; i < 3; i++) // stepping blocks with gaps
                            FoamBlock(l, "Stepping Block", P(i % 2 == 0 ? -0.5f : 0.5f, 6.5f + i * 1.6f), new Vector3(0.9f, 0.6f, 0.9f), 2);
                        FoamBlock(l, "Beam Step", P(0f, 10.6f), new Vector3(0.9f, 0.6f, 0.8f), 2);
                        FoamBlock(l, "Balance Beam", P(0f, 12.5f) + Vector3.up * 0.3f, new Vector3(0.3f, 0.3f, 3f), 5);
                        FoamBlock(l, "Beam Post", P(0f, 12.5f), new Vector3(0.2f, 0.3f, 0.2f), 2);
                        FoamBlock(l, "Wall", P(0f, 16.5f), new Vector3(w, 1f, 0.4f), 4);
                        break;
                    default: // hard
                        FoamBlock(l, "Hurdle", P(0f, 2.5f), new Vector3(w, 0.7f, 0.25f), 4);
                        float[] heights = { 0.6f, 1.0f, 1.4f, 1.8f };
                        for (int i = 0; i < heights.Length; i++) // rising posts with 1 m gaps
                            FoamBlock(l, "Post", P(i % 2 == 0 ? -0.4f : 0.4f, 4.5f + i * 1.7f), new Vector3(0.7f, heights[i], 0.7f), 2);
                        FoamBlock(l, "High Beam", P(0.4f, 13.2f) + Vector3.up * 1.5f, new Vector3(0.25f, 0.3f, 4f), 5);
                        foreach (float dz in new[] { 11.6f, 14.8f })
                            FoamBlock(l, "Beam Post", P(0.4f, dz), new Vector3(0.2f, 1.5f, 0.2f), 2);
                        Arch(l, P(0f, 16.4f), w, 0.55f, 5);
                        FoamBlock(l, "Wall", P(0f, 18.2f), new Vector3(w, 1.6f, 0.4f), 4);
                        break;
                }
            }
        }

        /// <summary>Two posts and a bar on top (a crawl-under arch). Nothing floats.</summary>
        static void Arch(Transform parent, Vector3 floorPos, float width, float clearance, int color)
        {
            foreach (float side in new[] { -1f, 1f })
                FoamBlock(parent, "Arch Post", floorPos + new Vector3(side * (width / 2f - 0.12f), 0f, 0f), new Vector3(0.24f, clearance, 0.3f), 2);
            FoamBlock(parent, "Arch Bar", floorPos + Vector3.up * clearance, new Vector3(width, 0.25f, 0.3f), color);
        }

        /// <summary>A gate over a lane: two posts, a crossbar and a sign on it, read from the lobby side.</summary>
        /// <summary>An invisible trigger across the lane at a gate, for the course timer.</summary>
        static void GateTrigger(Transform parent, CourseTimer timer, bool finish, float x, float z, float laneW)
        {
            var go = new GameObject(finish ? "Finish Trigger" : "Start Trigger");
            go.transform.SetParent(parent, false);
            go.transform.position = new Vector3(x, 1f, z);
            go.layer = 2; // Ignore Raycast: the gorilla hands (Default layer only) must not grab an invisible wall
            var box = go.AddComponent<BoxCollider>();
            box.isTrigger = true;
            box.size = new Vector3(laneW, 2f, 0.3f);
            var gate = go.AddComponent<CourseGate>();
            gate.timer = timer;
            gate.finish = finish;
        }

        static TMPro.TextMeshPro[] Gate(Transform parent, float x, float z, float laneW, string label, int color)
        {
            var texts = new System.Collections.Generic.List<TMPro.TextMeshPro>();
            const float h = 2.2f;
            foreach (float side in new[] { -1f, 1f })
                FoamBlock(parent, "Gate Post", new Vector3(x + side * (laneW / 2f + 0.2f), 0f, z), new Vector3(0.2f, h, 0.2f), 2);
            FoamBlock(parent, "Gate Bar", new Vector3(x, h, z), new Vector3(laneW + 0.6f, 0.5f, 0.2f), color);
            foreach (float yaw in new[] { 180f, 0f })
            {
                var sign = Sign(parent, "Gate Sign", new Vector3(x, h + 0.25f, z + (yaw == 180f ? 0.11f : -0.11f)), yaw);
                var t = PanelText("Label", sign, Vector3.zero, label, 3f, new Vector2(laneW, 0.45f));
                t.color = Color.white;
                texts.Add(t);
            }
            return texts.ToArray();
        }
    }
}
