using UnityEditor;
using UnityEngine;

namespace GuessWhoFarted.EditorTools
{
    // Classroom details: school supplies on every desk (Poly Pizza models, see CREDITS.txt),
    // sheets of paper to crumple and throw, a bin to aim at, proper windows and trees outside.
    public static partial class DemoBuilder
    {
        const string SchoolModels = "Assets/ThirdParty/PolyPizza/School/";

        static GameObject SchoolProp(string file, Transform parent, Vector3 position, float yaw, float size, FitAxis fit = FitAxis.Longest, bool collider = false) =>
            PlaceModel(SchoolModels + file + ".fbx", parent, position, yaw, size, fit, collider);

        /// <summary>Notebook, pencil, eraser and a sheet of paper on a student desk (the student sits at -Z, facing +Z).</summary>
        static void DeskSupplies(Transform parent, Vector3 desk, float top, int index)
        {
            float jitter = (index * 37 % 11 - 5) * 2f; // a few degrees, different on each desk
            SchoolProp("notebook_jeremy", parent, new Vector3(desk.x - 0.2f, top, desk.z - 0.05f), 90f + jitter, 0.2f);
            var pencil = SchoolProp("pencil_jeremy", parent, new Vector3(desk.x + 0.02f, top, desk.z - 0.1f), 80f - jitter * 2f, 0.16f, FitAxis.Longest, true);
            Loose(pencil);
            var eraser = SchoolProp("eraser_jarlan", parent, new Vector3(desk.x + 0.25f, top, desk.z + 0.12f), jitter * 3f, 0.05f, FitAxis.Longest, true);
            Loose(eraser);
            if (index % 3 == 0) SchoolProp("sharpener_jeremy", parent, new Vector3(desk.x + 0.3f, top, desk.z - 0.12f), 20f + jitter, 0.04f);
            if (index % 4 == 1) SchoolProp("crayons_google", parent, new Vector3(desk.x - 0.33f, top, desk.z + 0.15f), 70f, 0.07f);
            PaperSheet(parent, new Vector3(desk.x + 0.12f, top + 0.001f, desk.z - 0.12f), jitter * 2f);
        }

        /// <summary>A small prop the player can pick up and throw (it already has a box collider).</summary>
        static void Loose(GameObject go)
        {
            if (go == null) return;
            Object.DestroyImmediate(go.GetComponent<Unity.AI.Navigation.NavMeshModifier>());
            NotStatic(go);
            var rb = go.AddComponent<Rigidbody>();
            rb.mass = 0.05f;
            rb.isKinematic = true; // sits still until someone grabs it
            rb.interpolation = RigidbodyInterpolation.Interpolate;
            MakeGrabbable(go, false);
            SetLayerRecursive(go, GrabLayer);
        }

        /// <summary>A sheet of paper: grab it, pull the trigger to crumple it into a ball, throw it.</summary>
        static void PaperSheet(Transform parent, Vector3 position, float yaw)
        {
            var root = new GameObject("Paper");
            root.transform.SetParent(parent, false);
            root.transform.SetPositionAndRotation(position, Quaternion.Euler(0f, yaw, 0f));

            var sheet = Prim(PrimitiveType.Cube, "Sheet", root.transform, new Vector3(0f, 0.001f, 0f), new Vector3(0.21f, 0.002f, 0.297f), Mat("Paper", new Color(0.97f, 0.97f, 0.94f)));
            Object.DestroyImmediate(sheet.GetComponent<Collider>());
            // Two blue lines so it reads as school paper
            for (int i = 0; i < 6; i++)
            {
                var line = Prim(PrimitiveType.Cube, "Line", sheet.transform, new Vector3(0f, 0.6f, -0.35f + i * 0.14f), new Vector3(0.85f, 0.2f, 0.01f), Mat("PaperLine", new Color(0.55f, 0.7f, 0.95f)));
                Object.DestroyImmediate(line.GetComponent<Collider>());
            }
            var ball = SchoolProp("paper_ball", root.transform, position, 0f, 0.08f, FitAxis.Height);

            var box = root.AddComponent<BoxCollider>();
            box.center = new Vector3(0f, 0.004f, 0f);
            box.size = new Vector3(0.21f, 0.008f, 0.297f);
            var sphere = root.AddComponent<SphereCollider>();
            sphere.center = new Vector3(0f, 0.04f, 0f);
            sphere.radius = 0.04f;
            var rb = root.AddComponent<Rigidbody>();
            rb.mass = 0.02f;
            rb.isKinematic = true;
            rb.interpolation = RigidbodyInterpolation.Interpolate;
            rb.linearDamping = 0.3f;
            MakeGrabbable(root, false);
            var paper = root.AddComponent<CrumplePaper>();
            paper.sheetVisual = sheet;
            paper.ballVisual = ball;
            paper.sheetCollider = box;
            paper.ballCollider = sphere;
            NotStatic(root);
            SetLayerRecursive(root, GrabLayer);
        }

        /// <summary>A bin to throw paper balls into.</summary>
        static void PaperBinAt(Transform parent, Vector3 position)
        {
            var bin = SchoolProp("trash_zoe", parent, position, 0f, 0.5f, FitAxis.Height, true);
            float top = bin != null ? WorldTop(bin) : position.y + 0.5f;
            var target = new GameObject("PaperBin");
            target.transform.SetParent(parent, false);
            target.transform.position = new Vector3(position.x, top - 0.05f, position.z);
            var trigger = target.AddComponent<BoxCollider>();
            trigger.isTrigger = true;
            trigger.size = new Vector3(0.32f, 0.2f, 0.32f);
            target.AddComponent<PaperBin>();
        }

        /// <summary>
        /// A window in the right wall's opening (1.2 x 1.2 m from 1.0 to 2.2 m high): painted wooden frame,
        /// a sill inside, and a sliding sash (glass with its own frame and cross bars) that ClassroomWindow moves up.
        /// </summary>
        static ClassroomWindow WindowAt(Transform parent, float wallX, float z)
        {
            var frameMat = Mat("WindowFrame", new Color(0.95f, 0.95f, 0.92f), smoothness: 0.4f);
            var w = new GameObject("Window").transform;
            w.SetParent(parent, false);
            w.localPosition = new Vector3(wallX, 0f, z);
            const float bottom = 1.0f, top = 2.2f, half = 0.6f, bar = 0.07f, depth = 0.16f;
            void Bar(string n, Vector3 p, Vector3 s, Transform t, Material m) => Object.DestroyImmediate(Prim(PrimitiveType.Cube, n, t, p, s, m).GetComponent<Collider>());
            // Outer frame lining the opening
            Bar("Frame Top", new Vector3(0f, top - bar / 2f, 0f), new Vector3(depth, bar, half * 2f), w, frameMat);
            Bar("Frame Bottom", new Vector3(0f, bottom + bar / 2f, 0f), new Vector3(depth, bar, half * 2f), w, frameMat);
            Bar("Frame Left", new Vector3(0f, (bottom + top) / 2f, -half + bar / 2f), new Vector3(depth, top - bottom, bar), w, frameMat);
            Bar("Frame Right", new Vector3(0f, (bottom + top) / 2f, half - bar / 2f), new Vector3(depth, top - bottom, bar), w, frameMat);
            // Sill inside the room
            Bar("Sill", new Vector3(-0.12f, bottom - 0.02f, 0f), new Vector3(0.26f, 0.04f, half * 2f + 0.16f), w, frameMat);

            // Sliding sash: an empty pivot so its parts keep their own sizes.
            var sash = new GameObject("Sash").transform;
            sash.SetParent(w, false);
            sash.localPosition = new Vector3(0.02f, (bottom + top) / 2f, 0f);
            float inner = half - bar;
            float h = (top - bottom) / 2f - bar;
            // The sash itself is a detailed window model (Quaternius "Window Large", CC0): white frame with
            // a grid of panes, its glass made see-through.
            var sashModel = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>("Assets/ThirdParty/PolyPizza/V11/window_q.fbx"), sash);
            sashModel.name = "Sash Model";
            sashModel.transform.localRotation = Quaternion.Euler(0f, 90f, 0f);
            sashModel.transform.localScale = Vector3.one;
            var mb = LocalBounds(sashModel.transform);
            sashModel.transform.localScale = new Vector3(inner * 2f / mb.size.x, h * 2f / mb.size.y, 0.05f / Mathf.Max(0.001f, mb.size.z));
            sashModel.transform.localPosition = new Vector3(0f, -h, 0f);
            var glassMat = Mat("Glass", new Color(0.6f, 0.8f, 1f, 0.3f), transparent: true, smoothness: 0.95f);
            foreach (var r in sashModel.GetComponentsInChildren<Renderer>())
            {
                var mats = r.sharedMaterials;
                for (int i = 0; i < mats.Length; i++) mats[i] = mats[i] != null && mats[i].name.Contains("Glass") ? glassMat : frameMat;
                r.sharedMaterials = mats;
                r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            }
            foreach (var c in sashModel.GetComponentsInChildren<Collider>()) Object.DestroyImmediate(c);
            Bar("Handle", new Vector3(-0.03f, -h + 0.08f, 0f), new Vector3(0.03f, 0.03f, 0.16f), sash, Mat("Metal", new Color(0.4f, 0.4f, 0.45f)));

            var cw = w.gameObject.AddComponent<ClassroomWindow>();
            cw.pane = sash;
            return cw;
        }

        /// <summary>Trees outside the windows (Quaternius, CC0).</summary>
        static void TreesOutside(Transform parent, float wallX)
        {
            var spots = new[] { new Vector3(3f, 0f, -4f), new Vector3(5.5f, 0f, -0.5f), new Vector3(3.5f, 0f, 2.5f), new Vector3(7f, 0f, 4.5f), new Vector3(8.5f, 0f, -3f) };
            for (int i = 0; i < spots.Length; i++)
                SchoolProp("tree_q", parent, new Vector3(wallX + spots[i].x, 0f, spots[i].z), i * 73f, 3.5f + (i % 3) * 0.6f, FitAxis.Height);
        }
    }
}
