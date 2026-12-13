using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.XR.Interaction.Toolkit.Interactables;

namespace GuessWhoFarted.EditorTools
{
    /// <summary>
    /// Version 9: detailed models from the internet (Poly Haven CC0, Poly Pizza CC0 / CC-BY, see
    /// ThirdParty/PolyPizza/CREDITS.txt and ThirdParty/PolyHaven/CREDITS.txt), a much bigger
    /// playground and the lobby camera.
    /// </summary>
    public static partial class DemoBuilder
    {
        const string V9 = "Assets/ThirdParty/PolyPizza/V9/";
        const string PHModels = "Assets/ThirdParty/PolyHaven/Models/";

        /// <summary>A Poly Pizza model added in version 9.</summary>
        static GameObject V9Prop(string file, Transform parent, Vector3 position, float yaw, float size, FitAxis fit = FitAxis.Height, bool collider = true) =>
            PlaceModel(V9 + file + ".fbx", parent, position, yaw, size, fit, collider);

        /// <summary>A Poly Haven model with its own photo textures (colour and normal map).</summary>
        static GameObject PHProp(string file, Transform parent, Vector3 position, float yaw, float size, FitAxis fit = FitAxis.Height, bool collider = true)
        {
            var go = PlaceModel(PHModels + file + ".fbx", parent, position, yaw, size, fit, collider);
            if (go == null) return null;
            var mat = PHMaterial(file);
            foreach (var r in go.GetComponentsInChildren<Renderer>())
            {
                var mats = r.sharedMaterials;
                for (int i = 0; i < mats.Length; i++) mats[i] = mat;
                r.sharedMaterials = mats;
            }
            return go;
        }

        static Material PHMaterial(string name)
        {
            if (Mats.TryGetValue("PH_" + name, out var cached)) return cached;
            string tex = PHModels + "Textures/" + name;
            var nor = tex + "_nor_gl_1k.jpg";
            if (AssetImporter.GetAtPath(nor) is TextureImporter ti && ti.textureType != TextureImporterType.NormalMap)
            {
                ti.textureType = TextureImporterType.NormalMap;
                ti.SaveAndReimport();
            }
            string path = $"{Gen}/M_PH_{name}.mat";
            var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (mat == null) { mat = new Material(Shader.Find("Universal Render Pipeline/Lit")); AssetDatabase.CreateAsset(mat, path); }
            mat.shader = Shader.Find("Universal Render Pipeline/Lit");
            mat.SetTexture("_BaseMap", AssetDatabase.LoadAssetAtPath<Texture2D>(tex + "_diff_1k.jpg"));
            mat.SetColor("_BaseColor", Color.white);
            var n = AssetDatabase.LoadAssetAtPath<Texture2D>(nor);
            if (n != null) { mat.SetTexture("_BumpMap", n); mat.EnableKeyword("_NORMALMAP"); }
            mat.SetFloat("_Smoothness", 0.3f);
            EditorUtility.SetDirty(mat);
            Mats["PH_" + name] = mat;
            return mat;
        }

        /// <summary>Gives every part of a model the same plain colour (for white/untextured models).</summary>
        static void Paint(GameObject go, Material mat)
        {
            if (go == null) return;
            foreach (var r in go.GetComponentsInChildren<Renderer>())
            {
                var mats = r.sharedMaterials;
                for (int i = 0; i < mats.Length; i++) mats[i] = mat;
                r.sharedMaterials = mats;
            }
        }

        /// <summary>Exact collision on the model's own shape, so the gorilla hands can climb its bars and platforms.</summary>
        static void Climbable(GameObject go)
        {
            if (go == null) return;
            Object.DestroyImmediate(go.GetComponent<BoxCollider>());
            foreach (var mf in go.GetComponentsInChildren<MeshFilter>())
                if (mf.GetComponent<MeshCollider>() == null) mf.gameObject.AddComponent<MeshCollider>().sharedMesh = mf.sharedMesh;
        }

        /// <summary>Makes a model shorter (or taller) without changing its width and depth.</summary>
        static void SetHeight(GameObject go, float height)
        {
            if (go == null) return;
            var b = WorldBounds(go);
            float k = height / Mathf.Max(0.001f, b.size.y);
            var s = go.transform.localScale;
            go.transform.localScale = new Vector3(s.x, s.y * k, s.z);
            float bottom = b.min.y;
            b = WorldBounds(go);
            go.transform.position += Vector3.up * (bottom - b.min.y);
        }

        static Bounds WorldBounds(GameObject go)
        {
            var rs = go.GetComponentsInChildren<Renderer>();
            var b = rs.Length > 0 ? rs[0].bounds : new Bounds(go.transform.position, Vector3.zero);
            foreach (var r in rs) b.Encapsulate(r.bounds);
            return b;
        }

        /// <summary>Trampoline or bouncy castle: a trigger on top that throws the player up.</summary>
        static void BounceZone(Transform parent, string name, Vector3 center, Vector3 size, float speed)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.position = center;
            var box = go.AddComponent<BoxCollider>();
            box.isTrigger = true;
            // Reaches well above the surface: the body sits high above it while the hands touch it.
            box.size = size + new Vector3(0f, 1.2f, 0f);
            box.center = new Vector3(0f, 0.6f, 0f);
            go.AddComponent<Bouncer>().bounceSpeed = speed;
        }

        // ---------- playground (v9) ----------

        static void PlaygroundV9(Transform env, float W, float D)
        {
            var root = new GameObject("Playground").transform;
            root.SetParent(env, false);
            float backZ = -D / 2f, rightX = W / 2f, leftX = -W / 2f;

            // Ball pit in the back-left corner (6 x 6 m).
            Vector3 pit = new Vector3(leftX + 3.4f, 0f, backZ + 3.4f);
            float pw = 6f, pd = 6f, rimH = 0.7f, rimT = 0.35f;
            FoamBlock(root, "Pit Rim Front", pit + new Vector3(0f, 0f, pd / 2f), new Vector3(pw + rimT, rimH, rimT), 2);
            FoamBlock(root, "Pit Rim Back", pit + new Vector3(0f, 0f, -pd / 2f), new Vector3(pw + rimT, rimH, rimT), 2);
            FoamBlock(root, "Pit Rim Left", pit + new Vector3(-pw / 2f, 0f, 0f), new Vector3(rimT, rimH, pd + rimT), 0);
            FoamBlock(root, "Pit Rim Right", pit + new Vector3(pw / 2f, 0f, 0f), new Vector3(rimT, rimH, pd + rimT), 0);
            var ballFloor = new GameObject("Pit Balls Surface");
            ballFloor.transform.SetParent(root, false);
            ballFloor.transform.localPosition = pit + Vector3.up * 0.2f;
            ballFloor.AddComponent<BoxCollider>().size = new Vector3(pw - rimT, 0.4f, pd - rimT);
            Balls(root, pit, pw - rimT, pd - rimT, 0.17f, 3);
            // A few bean bags around the pit to land on.
            V9Prop("beanbag", root, pit + new Vector3(pw / 2f + 0.9f, 0f, pd / 2f + 0.3f), 200f, 1f, FitAxis.Width);

            // Big play structure with platforms, bridges and its own slide (back middle).
            var play = V9Prop("playstructure", root, new Vector3(2.8f, 0f, backZ + 3.9f), 0f, 7.5f, FitAxis.Width, false);
            Climbable(play);
            // Monkey bars and a jungle gym to climb.
            var bars = V9Prop("monkeybars", root, new Vector3(-3.8f, 0f, backZ + 4.6f), 90f, 2.2f, FitAxis.Height, false);
            Climbable(bars);
            var gym = V9Prop("junglegym", root, new Vector3(-3.6f, 0f, -1.2f), 15f, 2.6f, FitAxis.Height, false);
            Paint(gym, Mat("GymMetal", new Color(0.9f, 0.3f, 0.2f), smoothness: 0.6f));
            Climbable(gym);
            // A tall metal slide with its ladder.
            var slide = V9Prop("slide_google", root, new Vector3(leftX + 1.6f, 0f, -0.6f), 180f, 2.4f, FitAxis.Height, false);
            Paint(slide, Mat("SlideMetal", new Color(0.75f, 0.78f, 0.82f), smoothness: 0.8f));
            Climbable(slide);
            // A crawl tunnel on the floor.
            var tunnel = V9Prop("tunnel_cat", root, new Vector3(-0.6f, 0f, -1.3f), 30f, 2.8f, FitAxis.Longest, false);
            Climbable(tunnel);
            // Trampolines and a bouncy castle: they throw you up.
            foreach (var t in new[] { new Vector3(2.2f, 0f, -1.4f), new Vector3(5.2f, 0f, -2.0f) })
            {
                var tramp = V9Prop("trampoline", root, t, 0f, 2.2f, FitAxis.Width, false);
                Paint(tramp, Mat("TrampolineMat", new Color(0.12f, 0.14f, 0.2f)));
                Climbable(tramp);
                BounceZone(root, "Trampoline Bounce", t + Vector3.up * 0.9f, new Vector3(1.8f, 0.5f, 1.8f), 9f);
            }
            var castle = V9Prop("bouncy", root, new Vector3(rightX - 2.3f, 0f, backZ + 3.0f), 90f, 2.6f, FitAxis.Height, false);
            Climbable(castle);
            BounceZone(root, "Castle Bounce", new Vector3(rightX - 2.3f, 0.9f, backZ + 3.0f), new Vector3(3.2f, 0.6f, 1.9f), 10f);
            var swings = V9Prop("swingset", root, new Vector3(rightX - 2.2f, 0f, -2.6f), 90f, 2.4f, FitAxis.Height, false);
            Paint(swings, Mat("SwingWood", new Color(0.55f, 0.35f, 0.2f)));
            Climbable(swings);

            // Foam parkour: steps up the right side to a high walkway along the back wall (with gaps to jump),
            // ending on a platform above the ball pit: jump in!
            float stepX = rightX - 4.7f;
            for (int i = 0; i < 5; i++)
                FoamBlock(root, "Step " + (i + 1), new Vector3(stepX, 0f, -3.8f - i * 1.25f), new Vector3(0.9f, 0.55f + i * 0.5f, 0.9f), i, i * 8f - 16f);
            float walkTop = 2.9f, walkZ = backZ + 0.45f, walkFrom = stepX + 0.4f, walkTo = pit.x + pw / 2f - 0.2f;
            // Three pieces with two 1 m gaps to jump over (x of each gap: 3.6 and -1.4).
            var pieces = new[] { (walkFrom, 4.1f), (3.1f, -0.9f), (-1.9f, walkTo) };
            for (int k = 0; k < pieces.Length; k++)
            {
                var (from, to) = pieces[k];
                FoamBlock(root, "Walkway " + k, new Vector3((from + to) / 2f, walkTop - 0.3f, walkZ), new Vector3(from - to, 0.3f, 0.8f), 1 + k);
                for (float x = to + 0.4f; x < from - 0.2f; x += 2.4f)
                    FoamBlock(root, "Walkway Post", new Vector3(x, 0f, walkZ), new Vector3(0.25f, walkTop - 0.3f, 0.25f), 2);
            }
            // Diving board over the ball pit at the end of the walkway.
            FoamBlock(root, "Diving Board", new Vector3(walkTo - 0.7f, walkTop - 0.3f, walkZ + 0.5f), new Vector3(1.6f, 0.3f, 0.9f), 4);
            // Stepping stones between the jungle gym and the walkway, getting higher.
            FoamBlock(root, "Stone 1", new Vector3(-1.4f, 0f, -4.4f), new Vector3(0.7f, 0.8f, 0.7f), 3);
            FoamBlock(root, "Stone 2", new Vector3(-1.0f, 0f, -5.8f), new Vector3(0.7f, 1.4f, 0.7f), 5);
            FoamBlock(root, "Stone 3", new Vector3(-0.4f, 0f, -7.3f), new Vector3(0.7f, 2.0f, 0.7f), 0);
            FoamBlock(root, "Stone 4", new Vector3(-1.0f, 0f, -8.7f), new Vector3(0.7f, 2.5f, 0.7f), 2);
            // A ladder up to the walkway from the floor.
            var ladder = V9Prop("ladder_jarlan", root, new Vector3(walkTo + 2.2f, 0f, walkZ + 0.48f), 0f, walkTop + 0.2f, FitAxis.Height, false);
            Climbable(ladder);

            var sign = Sign(env, "Parkour Sign", new Vector3(rightX - 0.06f, 3.6f, -4.5f), -90f);
            Panel(sign, "Backing", new Vector3(0f, 0f, 0.02f), new Vector2(3.4f, 0.7f), PanelSprite, PanelColor, 0.2f);
            var label = PanelText("Label", sign, Vector3.zero, "PLAYGROUND + PARKOUR", 3.4f, new Vector2(3.3f, 0.6f));
            label.color = new Color(1f, 0.85f, 0.25f);
        }

        // ---------- lobby camera (v9) ----------

        /// <summary>
        /// A big video camera on a tripod in the lobby ("Video Camera" model by Jason Toff, CC-BY 3.0,
        /// tripod by Quaternius, CC0). Flip-out screen on the left, a panel of buttons on the right, and
        /// the same picture on a big TV on the wall. See <see cref="HandCamera"/>.
        /// </summary>
        static void BuildLobbyCamera(Transform env, Vector3 floorPos, float yaw, Vector3 tvPos, float tvYaw)
        {
            var tripod = V9Prop("tripod_q", env, floorPos, yaw, 1.25f, FitAxis.Height, false);
            float top = tripod != null ? WorldTop(tripod) : 1.25f;
            var mount = new GameObject("Camera Mount").transform;
            mount.SetParent(env, false);
            mount.SetPositionAndRotation(new Vector3(floorPos.x, top + 0.12f, floorPos.z), Quaternion.Euler(0f, yaw, 0f));

            var root = new GameObject("Lobby Camera");
            root.transform.SetParent(env, false);
            root.transform.SetPositionAndRotation(mount.position, mount.rotation);
            var visual = new GameObject("Visual");
            visual.transform.SetParent(root.transform, false);
            // The lens must point along +Z, like the root and the Lens Camera.
            var model = PlaceModel(V9 + "vcam_jason.fbx", visual.transform, root.transform.position + Vector3.down * 0.12f, yaw + 180f, 0.34f, FitAxis.Longest, false); // the model's lens is on its -Z side
            if (model != null) GameObjectUtility.SetStaticEditorFlags(model, 0);

            // Flip-out screen on the left side, facing back towards whoever operates the camera.
            var screenMat = new Material(Shader.Find("Universal Render Pipeline/Unlit"));
            string screenPath = $"{Gen}/M_CameraScreen.mat";
            AssetDatabase.DeleteAsset(screenPath);
            AssetDatabase.CreateAsset(screenMat, screenPath);
            screenMat.SetTextureScale("_BaseMap", new Vector2(-1f, 1f)); // seen from behind: flip it back
            screenMat.SetTextureOffset("_BaseMap", new Vector2(1f, 0f));
            var screenRoot = new GameObject("Flip Screen").transform;
            screenRoot.SetParent(root.transform, false);
            screenRoot.localPosition = new Vector3(-0.3f, 0.06f, -0.08f);
            screenRoot.localRotation = Quaternion.Euler(0f, -15f, 0f);
            Panel(screenRoot, "Bezel", new Vector3(0f, 0f, 0.006f), new Vector2(0.39f, 0.25f), PanelSprite, new Color(0.08f, 0.08f, 0.1f), 0.02f);
            var screen = GameObject.CreatePrimitive(PrimitiveType.Quad);
            screen.name = "Screen";
            Object.DestroyImmediate(screen.GetComponent<Collider>());
            screen.transform.SetParent(screenRoot, false);
            screen.transform.localScale = new Vector3(0.36f, 0.22f, 1f);
            screen.GetComponent<Renderer>().sharedMaterial = screenMat;
            screen.GetComponent<Renderer>().shadowCastingMode = ShadowCastingMode.Off;

            // Button panel on the right side.
            var panel = new GameObject("Button Panel").transform;
            panel.SetParent(root.transform, false);
            panel.localPosition = new Vector3(0.3f, 0.06f, -0.08f);
            panel.localRotation = Quaternion.Euler(0f, 15f, 0f);
            Panel(panel, "Backing", new Vector3(0f, 0f, 0.008f), new Vector2(0.34f, 0.42f), PanelSprite, PanelColor, 0.03f);
            var fovText = PanelText("FOV", panel, new Vector3(0f, 0.17f, 0f), "FOV 70", 0.2f, new Vector2(0.3f, 0.05f));
            var hc = root.AddComponent<HandCamera>();
            float y = 0.11f, step = 0.062f;
            HandButton B(string label, string color) { var b = MenuButton(panel, y, label, color, out _, out _); b.rightHandOnly = false; y -= step; return b; }
            hc.fovUpButton = B("FOV +", "blue");
            hc.fovDownButton = B("FOV -", "blue");
            hc.followButton = B("Follow me", "green");
            hc.selfieButton = B("Selfie", "yellow");
            hc.tripodButton = B("Back to tripod", "red");
            hc.fovLabel = fovText;
            var status = PanelText("Mode", panel, new Vector3(0f, y + 0.012f, 0f), "", 0.15f, new Vector2(0.3f, 0.04f));
            hc.modeLabel = status;

            var lensGo = new GameObject("Lens Camera");
            lensGo.transform.SetParent(root.transform, false);
            lensGo.transform.localPosition = new Vector3(0f, 0f, 0.2f);
            var cam = lensGo.AddComponent<Camera>();
            cam.nearClipPlane = 0.05f;
            cam.farClipPlane = 80f;
            cam.depth = -20f;
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0.55f, 0.75f, 0.95f);
            cam.cullingMask = ~0; // includes your own head, like the mirror

            // Big TV on the wall with the same picture.
            var tv = new GameObject("Camera TV").transform;
            tv.SetParent(env, false);
            tv.SetPositionAndRotation(tvPos, Quaternion.Euler(0f, tvYaw, 0f));
            Panel(tv, "Frame", new Vector3(0f, 0f, 0.02f), new Vector2(3.3f, 1.95f), PanelSprite, new Color(0.06f, 0.06f, 0.07f), 0.08f);
            var tvMat = new Material(Shader.Find("Universal Render Pipeline/Unlit"));
            string tvPath = $"{Gen}/M_CameraTV.mat";
            AssetDatabase.DeleteAsset(tvPath);
            AssetDatabase.CreateAsset(tvMat, tvPath);
            var tvScreen = GameObject.CreatePrimitive(PrimitiveType.Quad);
            tvScreen.name = "TV Screen";
            Object.DestroyImmediate(tvScreen.GetComponent<Collider>());
            tvScreen.transform.SetParent(tv, false);
            tvScreen.transform.localScale = new Vector3(3.12f, 1.76f, 1f);
            tvScreen.GetComponent<Renderer>().sharedMaterial = tvMat;
            PanelText("TV Label", tv, new Vector3(0f, -1.1f, 0f), "LIVE: lobby camera", 1.2f, new Vector2(3f, 0.25f));

            root.layer = GrabLayer;
            var rb = root.GetComponent<Rigidbody>() ?? root.AddComponent<Rigidbody>(); // HandCamera already brought one with its XRGrabInteractable
            rb.isKinematic = true;
            rb.useGravity = false;
            var box = root.AddComponent<BoxCollider>();
            box.isTrigger = true;
            box.size = new Vector3(0.16f, 0.3f, 0.4f);
            var grab = root.GetComponent<XRGrabInteractable>();
            grab.colliders.Add(box);
            grab.movementType = XRBaseInteractable.MovementType.Instantaneous;
            grab.throwOnDetach = false;
            grab.useDynamicAttach = true;
            grab.retainTransformParent = false;
            hc.lens = cam;
            hc.screen = screen.GetComponent<Renderer>();
            hc.tvScreen = tvScreen.GetComponent<Renderer>();
            hc.mount = mount;
            NotStatic(root);
        }
        /// <summary>
        /// Lit bulb under a hanging lamp: always glowing (emissive), and with a real point light that is
        /// switched on by the realistic graphics option.
        /// </summary>
        static void GlowingLamp(GameObject lamp, float range)
        {
            if (lamp == null) return;
            var b = WorldBounds(lamp);
            var bulb = Prim(PrimitiveType.Sphere, "Bulb", lamp.transform.parent, Vector3.zero, Vector3.one * 0.12f, Mat("LampBulb", new Color(1f, 0.92f, 0.75f), false, 0.5f, true));
            bulb.transform.position = new Vector3(b.center.x, b.min.y + 0.05f, b.center.z);
            Object.DestroyImmediate(bulb.GetComponent<Collider>());
            var light = new GameObject("Lamp Light").AddComponent<Light>();
            light.transform.SetParent(bulb.transform, false);
            light.type = LightType.Point;
            light.range = range;
            light.intensity = 2.5f;
            light.color = new Color(1f, 0.88f, 0.7f);
            light.shadows = LightShadows.None;
            light.enabled = false; // RealisticGraphics turns these on
        }

        /// <summary>
        /// Metal storage shelf ("Shelves" by J-Toastie, CC-BY) holding the items you can use: for now the
        /// stink bomb (flask by CreativeTechLab, CC-BY), which you grab and throw to confuse the teacher.
        /// </summary>
        static void BuildItemShelf(Transform env, Vector3 position, float yaw, float height)
        {
            var shelf = PlaceModel("Assets/ThirdParty/PolyPizza/V11/shelves_toastie.fbx", env, position, yaw, height, FitAxis.Height, true);
            if (shelf == null) return;
            shelf.name = "Item Shelf";
            var sb = WorldBounds(shelf);
            // Second shelf from the bottom, at about a third of the height: easy to reach.
            Vector3 spot = new Vector3(sb.center.x, ShelfTop(shelf, sb.min.y + height * 0.3f), sb.center.z);
            // The bomb, standing on the shelf.
            var cloud = AssetDatabase.LoadAssetAtPath<GameObject>($"{Gen}/GasCloud.prefab");
            var bomb = PlaceModel("Assets/ThirdParty/PolyPizza/V11/stink_bomb.fbx", env, spot, 0f, 0.22f, FitAxis.Height, true);
            if (bomb == null) return;
            bomb.name = "Stink Bomb";
            // Green liquid in a see-through glass (the imported glass came out solid white).
            foreach (var r in bomb.GetComponentsInChildren<Renderer>())
            {
                var mats = r.sharedMaterials;
                for (int i = 0; i < mats.Length; i++)
                    mats[i] = mats[i] != null && mats[i].name.Contains("glass")
                        ? Mat("StinkGlass", new Color(0.75f, 0.95f, 0.7f, 0.35f), true, 0.9f)
                        : Mat("StinkLiquid", new Color(0.35f, 0.8f, 0.1f), false, 0.6f, true);
                r.sharedMaterials = mats;
            }
            NotStatic(bomb);
            var rb = bomb.AddComponent<Rigidbody>();
            rb.mass = 0.2f;
            rb.isKinematic = true; // waits on the shelf until grabbed
            rb.interpolation = RigidbodyInterpolation.Interpolate;
            rb.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;
            MakeGrabbable(bomb, false);
            var stink = bomb.AddComponent<StinkBomb>();
            stink.gasCloudPrefab = cloud != null ? cloud.GetComponent<GasCloud>() : null;
            SetLayerRecursive(bomb, GrabLayer);
        }

        /// <summary>Height of the shelf board just below the given height (looks for it with a ray).</summary>
        static float ShelfTop(GameObject shelf, float below)
        {
            Physics.SyncTransforms();
            var b = WorldBounds(shelf);
            var ray = new Ray(new Vector3(b.center.x, below, b.center.z), Vector3.down);
            float best = b.min.y;
            foreach (var c in shelf.GetComponentsInChildren<Collider>())
                if (c.Raycast(ray, out var hit, 3f)) best = Mathf.Max(best, hit.point.y);
            return best;
        }
    }
}
