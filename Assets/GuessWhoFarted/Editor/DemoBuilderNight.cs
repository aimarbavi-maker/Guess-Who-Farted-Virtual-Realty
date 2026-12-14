using TMPro;
using UnityEditor;
using UnityEngine;

namespace GuessWhoFarted.EditorTools
{
    public static partial class DemoBuilder
    {
        /// <summary>
        /// Night class (esti, v25): a dark room with a faint blue moon through the windows, lit by the hanging lamps.
        /// The lamps are real-time point lights, so the normal URP settings get per-pixel additional lights.
        /// </summary>
        static void NightClass()
        {
            RenderSettings.ambientSkyColor = new Color(0.1f, 0.11f, 0.18f);
            RenderSettings.ambientEquatorColor = new Color(0.06f, 0.06f, 0.1f);
            RenderSettings.ambientGroundColor = new Color(0.04f, 0.04f, 0.06f);
            foreach (var l in Object.FindObjectsByType<Light>(FindObjectsSortMode.None))
                if (l.type == LightType.Directional)
                {
                    l.name = "Moon";
                    l.intensity = 0.3f;
                    l.color = new Color(0.55f, 0.65f, 1f);
                }

            var urp = new SerializedObject(AssetDatabase.LoadAssetAtPath<Object>(BaseUrp));
            urp.FindProperty("m_AdditionalLightsRenderingMode").intValue = 1; // per pixel
            urp.FindProperty("m_AdditionalLightsPerObjectLimit").intValue = 6; // the 6 classroom lamps reach the whole floor
            urp.ApplyModifiedPropertiesWithoutUndo();
        }

        /// <summary>A classroom lamp: always on (not only with realistic graphics), a warm cone of light down onto the desks.</summary>
        static void ClassLamp(Light light)
        {
            if (light == null) return;
            light.name = "Class Light"; // RealisticGraphics only switches "Lamp Light"s
            light.enabled = true;
            light.type = LightType.Spot; // down only, so the ceiling stays dark
            light.transform.rotation = Quaternion.Euler(90f, 0f, 0f);
            light.spotAngle = 120f;
            light.innerSpotAngle = 50f;
            light.intensity = 5f;
            light.range = 7f;
            light.color = new Color(1f, 0.82f, 0.55f);
        }

        /// <summary>
        /// A wooden balcony along the back wall, above the hallway window, reached by climbing two foam blocks.
        /// A purple force field closes it; <see cref="FuryMode"/> switches the field off during the teacher's fury.
        /// Returns the force field.
        /// </summary>
        static GameObject Balcony(Transform env, float W, float D, float H)
        {
            const float floorY = 2.35f, depth = 2.6f;
            float back = -D / 2f, front = -D / 2f + depth;
            var wood = Mat("BalconyWood", new Color(0.45f, 0.3f, 0.18f));
            var root = new GameObject("Balcony").transform;
            root.SetParent(env, false);

            Prim(PrimitiveType.Cube, "Balcony Floor", root, new Vector3(0f, floorY - 0.075f, back + depth / 2f), new Vector3(W, 0.15f, depth), wood);
            Prim(PrimitiveType.Cube, "Balcony Rail", root, new Vector3(0f, floorY + 0.5f, front - 0.05f), new Vector3(W, 0.06f, 0.06f), wood);
            for (float x = -W / 2f + 0.5f; x <= W / 2f - 0.4f; x += 1.5f)
                Prim(PrimitiveType.Cube, "Balcony Post", root, new Vector3(x, floorY + 0.25f, front - 0.05f), new Vector3(0.06f, 0.5f, 0.06f), wood);
            foreach (float x in new[] { -6f, -2f, 2f, 6f })
                Prim(PrimitiveType.Cube, "Balcony Pillar", root, new Vector3(x, floorY / 2f, front - 0.15f), new Vector3(0.16f, floorY, 0.16f), wood);

            // Two foam blocks by the left wall to climb up (gorilla style, with the hands).
            Prim(PrimitiveType.Cube, "Climb Block Low", root, new Vector3(-W / 2f + 0.7f, 0.4f, front + 1.6f), new Vector3(1.2f, 0.8f, 0.8f), Mat("FoamPurple", new Color(0.55f, 0.35f, 0.85f)));
            Prim(PrimitiveType.Cube, "Climb Block High", root, new Vector3(-W / 2f + 0.7f, 0.8f, front + 0.8f), new Vector3(1.2f, 1.6f, 0.8f), Mat("FoamPink", new Color(0.95f, 0.45f, 0.7f)));

            // Something to see up there: beanbag-like cushions and a plant.
            Prim(PrimitiveType.Sphere, "Cushion", root, new Vector3(-3f, floorY + 0.2f, back + 1f), new Vector3(0.9f, 0.4f, 0.9f), Mat("CushionRed", new Color(0.85f, 0.25f, 0.2f)));
            Prim(PrimitiveType.Sphere, "Cushion", root, new Vector3(3.5f, floorY + 0.2f, back + 1.1f), new Vector3(0.9f, 0.4f, 0.9f), Mat("CushionBlue", new Color(0.25f, 0.45f, 0.9f)));
            Model("pottedPlant", root, new Vector3(0f, floorY, back + 0.5f), 0f, 1f);

            // The force field: from the balcony floor to the ceiling, the whole width, just in front of the rail.
            var barrier = new GameObject("Balcony Barrier");
            barrier.transform.SetParent(root, false);
            Prim(PrimitiveType.Cube, "Force Field", barrier.transform, new Vector3(0f, (floorY - 0.15f + H) / 2f, front + 0.04f),
                new Vector3(W, H - floorY + 0.15f, 0.05f), Mat("ForceField", new Color(0.65f, 0.3f, 1f, 0.2f), transparent: true, emissive: true));
            var sign = Text("Balcony Sign", barrier.transform, new Vector3(0f, floorY + 0.75f, front + 0.1f), "OPENS IN TEACHER FURY", 2.2f, new Vector2(6f, 0.5f));
            sign.transform.rotation = Quaternion.Euler(0f, 180f, 0f); // read from the class (looking at the back wall)
            sign.color = new Color(0.85f, 0.65f, 1f);
            return barrier;
        }
    }
}
