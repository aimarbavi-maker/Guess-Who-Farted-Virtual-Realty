using System.Collections.Generic;
using System.IO;
using TMPro;
using Unity.AI.Navigation;
using Unity.XR.CoreUtils;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.XR;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;
using UnityEngine.TextCore.LowLevel;

namespace GuessWhoFarted.EditorTools
{
    /// <summary>
    /// Builds the demo content: materials, font, the player rig and gas cloud prefabs, and the Lobby and Classroom scenes.
    /// Menu: Guess Who Farted > Rebuild Demo. Running it again regenerates everything under Assets/GuessWhoFarted/Generated.
    /// </summary>
    public static partial class DemoBuilder
    {
        const string Root = "Assets/GuessWhoFarted";
        const string Gen = Root + "/Generated";
        const string ScenesDir = Root + "/Scenes";
        const string Kenney = "Assets/ThirdParty/Kenney/FurnitureKit/Models/";
        const string BackpackModel = "Assets/ThirdParty/Quaternius/Backpack/BackpackA.fbx";
        const string RulerModel = "Assets/ThirdParty/PolyPizza/V9/ruler_g2.fbx"; // "Ruler" by Poly by Google, CC-BY 3.0 (v9)
        const string FolderModel = "Assets/ThirdParty/PolyPizza/Folder.fbx";
        const string FontFile = "Assets/ThirdParty/Fonts/LilitaOne/LilitaOne-Regular.ttf";
        const int PlayerLayer = 8;
        const int NpcLayer = 9;
        const int GrabLayer = 10;

        // Backpack model yaw so its straps face the character's back (checked with a render).
        public static float BackpackYaw = 90f;

        static readonly Dictionary<string, Material> Mats = new Dictionary<string, Material>();
        static readonly Dictionary<string, Mesh> StrippedMeshes = new Dictionary<string, Mesh>();
        static TMP_FontAsset font;

        [MenuItem("Guess Who Farted/Rebuild Demo")]
        public static void BuildAll()
        {
            EnsureLayers();
            Directory.CreateDirectory(Gen);
            Directory.CreateDirectory(Gen + "/Meshes");
            Directory.CreateDirectory(ScenesDir);
            Mats.Clear();
            StrippedMeshes.Clear();
            font = null;

            ConfigureCharacterImports();
            Sprites.Clear();
            spriteMaterial = null;
            BuildSoundBank();
            ConfigureGorillaImport();
            var cloud = BuildGasCloudPrefab();
            var rig = BuildPlayerRigPrefab(cloud);
            BuildNetPlayerPrefab(cloud);
            PlayerSettings.Android.forceInternetPermission = true; // online with the PC game
            BuildLobby(rig);
            BuildClassroom(rig, cloud);

            EditorBuildSettings.scenes = new[]
            {
                new EditorBuildSettingsScene(ScenesDir + "/Lobby.unity", true),
                new EditorBuildSettingsScene(ScenesDir + "/Classroom.unity", true),
            };
            EnableFoveation();
            AssetDatabase.SaveAssets();
            EditorSceneManager.OpenScene(ScenesDir + "/Lobby.unity");
            Debug.Log("Guess Who Farted demo rebuilt.");
        }

        // ---------- project setup ----------

        static void EnsureLayers()
        {
            var tagManager = new SerializedObject(AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/TagManager.asset")[0]);
            var layers = tagManager.FindProperty("layers");
            layers.GetArrayElementAtIndex(PlayerLayer).stringValue = "Player";
            layers.GetArrayElementAtIndex(NpcLayer).stringValue = "NPC";
            layers.GetArrayElementAtIndex(GrabLayer).stringValue = "Grabbable";
            layers.GetArrayElementAtIndex(PlayerHeadLayer).stringValue = "PlayerHead";
            tagManager.ApplyModifiedProperties();
            Physics.IgnoreLayerCollision(PlayerLayer, NpcLayer, true);
            Physics.IgnoreLayerCollision(GrabLayer, PlayerLayer, true);
            Physics.IgnoreLayerCollision(GrabLayer, NpcLayer, true);
        }

        static void EnableFoveation()
        {
            var settings = UnityEngine.XR.OpenXR.OpenXRSettings.GetSettingsForBuildTargetGroup(BuildTargetGroup.Android);
            var feature = settings != null ? settings.GetFeature<UnityEngine.XR.OpenXR.Features.FoveatedRenderingFeature>() : null;
            if (feature != null && !feature.enabled)
            {
                feature.enabled = true;
                EditorUtility.SetDirty(feature);
            }
        }

        // ---------- font ----------

        const string FontCharacters =
            " !\"#$%&'()*+,-./0123456789:;<=>?@ABCDEFGHIJKLMNOPQRSTUVWXYZ[\\]^_`abcdefghijklmnopqrstuvwxyz{|}~" +
            "¡¿áéíóúÁÉÍÓÚñÑüÜçÇºª·…—–«»€";

        /// <summary>Lilita One (SIL OFL) as a static TextMeshPro SDF font with the Spanish characters baked in.</summary>
        static TMP_FontAsset Font()
        {
            if (font != null) return font;
            string path = $"{Gen}/LilitaOne SDF.asset";
            font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(path);
            if (font != null)
            {
                // Mobile SDF shader: the lighter TextMesh Pro shader made for phones and standalone headsets.
                var mobile = Shader.Find("TextMeshPro/Mobile/Distance Field");
                if (mobile != null && font.material.shader != mobile) { font.material.shader = mobile; EditorUtility.SetDirty(font.material); AssetDatabase.SaveAssets(); }
                return font;
            }

            var source = AssetDatabase.LoadAssetAtPath<UnityEngine.Font>(FontFile);
            font = TMP_FontAsset.CreateFontAsset(source, 72, 7, GlyphRenderMode.SDFAA, 1024, 1024, AtlasPopulationMode.Dynamic, false);
            font.name = "LilitaOne SDF";
            font.TryAddCharacters(FontCharacters, out string missing);
            if (!string.IsNullOrEmpty(missing)) Debug.LogWarning("Font is missing: " + missing);
            AssetDatabase.CreateAsset(font, path);
            font.atlasTextures[0].name = "LilitaOne SDF Atlas";
            AssetDatabase.AddObjectToAsset(font.atlasTextures[0], font);
            font.material.name = "LilitaOne SDF Material";
            AssetDatabase.AddObjectToAsset(font.material, font);
            font.atlasPopulationMode = AtlasPopulationMode.Static;
            EditorUtility.SetDirty(font);
            AssetDatabase.SaveAssets();
            return font;
        }

        // ---------- materials ----------

        static Material Mat(string name, Color color, bool transparent = false, float smoothness = 0.2f, bool emissive = false)
        {
            if (Mats.TryGetValue(name, out var cached)) return cached;
            string path = $"{Gen}/M_{name}.mat";
            var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (mat == null)
            {
                mat = new Material(Shader.Find("Universal Render Pipeline/Simple Lit"));
                AssetDatabase.CreateAsset(mat, path);
            }
            mat.shader = Shader.Find("Universal Render Pipeline/Simple Lit");
            mat.SetColor("_BaseColor", color);
            mat.SetFloat("_Smoothness", smoothness);
            if (transparent) MakeTransparent(mat);
            if (emissive)
            {
                mat.EnableKeyword("_EMISSION");
                mat.SetColor("_EmissionColor", color);
                mat.globalIlluminationFlags = MaterialGlobalIlluminationFlags.None;
            }
            EditorUtility.SetDirty(mat);
            Mats[name] = mat;
            return mat;
        }

        static void MakeTransparent(Material mat)
        {
            mat.SetFloat("_Surface", 1f);
            mat.SetFloat("_Blend", 0f);
            mat.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha);
            mat.SetFloat("_DstBlend", (float)BlendMode.OneMinusSrcAlpha);
            mat.SetFloat("_ZWrite", 0f);
            mat.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            mat.SetOverrideTag("RenderType", "Transparent");
            mat.renderQueue = (int)RenderQueue.Transparent;
        }

        static Material GasMaterial()
        {
            string path = $"{Gen}/M_Gas.mat";
            var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (mat == null)
            {
                mat = new Material(Shader.Find("Universal Render Pipeline/Particles/Unlit"));
                AssetDatabase.CreateAsset(mat, path);
            }
            mat.shader = Shader.Find("Universal Render Pipeline/Particles/Unlit");
            // Soft noisy puff made for this game (Textures/smoke_puff.png).
            var tex = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/GuessWhoFarted/Textures/smoke_puff.png");
            if (tex == null) tex = AssetDatabase.GetBuiltinExtraResource<Texture2D>("Default-Particle.psd");
            mat.SetTexture("_BaseMap", tex);
            mat.SetColor("_BaseColor", new Color(0.62f, 0.8f, 0.22f, 0.8f));
            MakeTransparent(mat);
            EditorUtility.SetDirty(mat);
            return mat;
        }

        // ---------- prefabs ----------

        static GasCloud BuildGasCloudPrefab()
        {
            var go = new GameObject("GasCloud");
            var ps = go.AddComponent<ParticleSystem>();
            var main = ps.main;
            // A big puff at once, then a lingering cloud that slowly rises and spreads.
            main.duration = 30f;
            main.loop = true;
            main.startLifetime = new ParticleSystem.MinMaxCurve(6f, 9f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(0.03f, 0.15f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.7f, 1.4f);
            main.startRotation = new ParticleSystem.MinMaxCurve(0f, Mathf.PI * 2f);
            main.gravityModifier = -0.004f;
            main.maxParticles = 70;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            var emission = ps.emission;
            emission.rateOverTime = 5f;
            emission.SetBursts(new[] { new ParticleSystem.Burst(0f, 10) });
            var shape = ps.shape;
            shape.shapeType = ParticleSystemShapeType.Sphere;
            shape.radius = 0.5f;
            var rot = ps.rotationOverLifetime;
            rot.enabled = true;
            rot.z = new ParticleSystem.MinMaxCurve(-0.3f, 0.3f);
            var noise = ps.noise;
            noise.enabled = true;
            noise.strength = 0.15f;
            noise.frequency = 0.4f;
            var col = ps.colorOverLifetime;
            col.enabled = true;
            var gradient = new Gradient();
            gradient.SetKeys(
                new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                // Barely there (esti: the fart should hardly be seen).
                new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(0.1f, 0.1f), new GradientAlphaKey(0.07f, 0.7f), new GradientAlphaKey(0f, 1f) });
            col.color = gradient;
            var size = ps.sizeOverLifetime;
            size.enabled = true;
            size.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.EaseInOut(0f, 0.5f, 1f, 1.8f));
            var renderer = go.GetComponent<ParticleSystemRenderer>();
            renderer.sharedMaterial = GasMaterial();
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            renderer.receiveShadows = false;
            go.AddComponent<GasCloud>();

            var prefab = PrefabUtility.SaveAsPrefabAsset(go, $"{Gen}/GasCloud.prefab");
            Object.DestroyImmediate(go);
            return prefab.GetComponent<GasCloud>();
        }

        static InputActionProperty Action(string name, InputActionType type, string binding)
        {
            var action = new InputAction(name, type, binding);
            return new InputActionProperty(action);
        }

        static TrackedPoseDriver AddPoseDriver(GameObject go, string device)
        {
            var tpd = go.AddComponent<TrackedPoseDriver>();
            tpd.trackingType = TrackedPoseDriver.TrackingType.RotationAndPosition;
            tpd.updateType = TrackedPoseDriver.UpdateType.UpdateAndBeforeRender;
            bool hmd = device == "HMD";
            tpd.positionInput = Action(go.name + " Position", InputActionType.Value,
                hmd ? "<XRHMD>/centerEyePosition" : $"<XRController>{{{device}}}/devicePosition");
            tpd.rotationInput = Action(go.name + " Rotation", InputActionType.Value,
                hmd ? "<XRHMD>/centerEyeRotation" : $"<XRController>{{{device}}}/deviceRotation");
            tpd.trackingStateInput = Action(go.name + " Tracking State", InputActionType.Value,
                hmd ? "<XRHMD>/trackingState" : $"<XRController>{{{device}}}/trackingState");
            return tpd;
        }

        static GameObject BuildPlayerRigPrefab(GasCloud cloud)
        {
            // Hierarchy and tuned values follow the "Gorilla Rig" example prefab from Another-Axiom/GorillaLocomotion.
            var rig = new GameObject("PlayerRig");
            var cameraOffset = new GameObject("Camera Offset");
            cameraOffset.transform.SetParent(rig.transform, false);

            var camGo = new GameObject("Main Camera") { tag = "MainCamera", layer = PlayerLayer };
            camGo.transform.SetParent(cameraOffset.transform, false);
            var cam = camGo.AddComponent<Camera>();
            cam.nearClipPlane = 0.05f;
            cam.farClipPlane = 60f;
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0.55f, 0.75f, 0.95f);
            cam.cullingMask = ~(1 << PlayerHeadLayer); // your own head is only seen in mirrors
            camGo.AddComponent<AudioListener>();
            AddPoseDriver(camGo, "HMD");
            var head = camGo.AddComponent<SphereCollider>();
            head.radius = 0.15f;

            var bodyGo = new GameObject("Body") { layer = PlayerLayer };
            bodyGo.transform.SetParent(camGo.transform, false);
            // Reaches the bottom of the sloth's body (about 0.65 m under the eyes), so it can't sink into the floor.
            // Shorter body (v20, esti): the bottom was 0.5 m under the eyes, so the hands reach the floor easily.
            // v33 (esti: "the body hitbox is too tall, I feel stuck"): shorter body, 0.4 m under the eyes, and no friction,
            // so it slides over floors and steps instead of dragging when the hands push.
            bodyGo.transform.localPosition = new Vector3(0f, -0.2f, -0.06f);
            var body = bodyGo.AddComponent<CapsuleCollider>();
            body.radius = 0.13f;
            body.height = 0.4f;
            var slippery = new PhysicsMaterial("PlayerBody") { dynamicFriction = 0f, staticFriction = 0f, frictionCombine = PhysicsMaterialCombine.Minimum, bounciness = 0f };
            body.sharedMaterial = slippery;
            head.sharedMaterial = slippery;

            var left = new GameObject("LeftHand Controller");
            left.transform.SetParent(cameraOffset.transform, false);
            AddPoseDriver(left, "LeftHand");
            var right = new GameObject("RightHand Controller");
            right.transform.SetParent(cameraOffset.transform, false);
            AddPoseDriver(right, "RightHand");

            var leftFollower = HandModel("LeftHandFollower", rig.transform, "LeftHand", left.transform);
            var rightFollower = HandModel("RightHandFollower", rig.transform, "RightHand", right.transform);

            var origin = rig.AddComponent<XROrigin>();
            origin.Origin = rig;
            origin.CameraFloorOffsetObject = cameraOffset;
            origin.Camera = cam;
            origin.RequestedTrackingOriginMode = XROrigin.TrackingOriginMode.Floor;

            var rb = rig.AddComponent<Rigidbody>();
            rb.mass = 1f;
            rb.linearDamping = 0f;
            rb.useGravity = true;
            rb.interpolation = RigidbodyInterpolation.Interpolate;
            rb.constraints = RigidbodyConstraints.FreezeRotation;

            var player = rig.AddComponent<GorillaLocomotion.Player>();
            player.headCollider = head;
            player.bodyCollider = body;
            player.leftHandFollower = leftFollower;
            player.rightHandFollower = rightFollower;
            player.leftHandTransform = left.transform;
            player.rightHandTransform = right.transform;
            // A little faster than the original values (v12), but still smooth: 8 frames of history keep
            // running steady, and a lower velocity limit lets short arm swings along the floor count.
            player.velocityHistorySize = 8;
            player.maxArmLength = 1.5f;
            player.unStickDistance = 1f;
            // v18, tuned with LocomotionTester (simulated arm swings at 72 fps): a light touch no longer
            // throws you up, running bounces less, a strong push down still jumps about a metre.
            player.velocityLimit = 0.8f;
            player.maxJumpSpeed = 6.8f;
            player.jumpMultiplier = 1.15f;
            player.verticalLaunchScale = 0.5f;
            player.minimumRaycastDistance = 0.05f;
            player.defaultSlideFactor = 0.03f; // v33: back to the original value; 0.015 made the hands grip too much (esti: "I feel stuck")
            player.defaultPrecision = 0.995f;
            player.locomotionEnabledLayers = 1 << 0; // Default layer only

            var identity = rig.AddComponent<StudentIdentity>();
            identity.displayName = "You";
            identity.isPlayer = true;
            identity.head = camGo.transform;

            var fart = rig.AddComponent<StudentFartController>();
            fart.fartAction = Action("Fart", InputActionType.Button, "<XRController>{RightHand}/{TriggerButton}");
            fart.gasCloudPrefab = cloud;
            fart.head = camGo.transform;
            fart.leftHand = left.transform;
            fart.rightHand = right.transform;
            fart.identity = identity;
            fart.coverAction = Action("Cover Fart", InputActionType.Button, "<XRController>{RightHand}/{PrimaryButton}");
            fart.coughAction = Action("Fake Cough", InputActionType.Button, "<XRController>{RightHand}/{SecondaryButton}");
            BuildRoulette(fart, rightFollower);

            // Teacher tool: a ruler on the belt (set up as a grabbable after the collider cleanup below).
            var ruler = AlongZ(RulerModel, rig.transform, "Ruler", 0.45f, Vector3.zero, Quaternion.identity, Quaternion.Euler(0f, -90f, 0f));
            ruler.SetActive(false);
            var teacher = rig.AddComponent<TeacherPlayerController>();
            teacher.ruler = ruler.transform;
            teacher.rulerLength = 0.45f;
            teacher.npcLayers = 1 << NpcLayer;


            // Test menu: webs from the triggers to swing on (R2 right hand, L2 left hand).
            var web = rig.AddComponent<WebSwing>();
            web.rightAction = Action("Web Right", InputActionType.Value, "<XRController>{RightHand}/{Trigger}");
            web.leftAction = Action("Web Left", InputActionType.Value, "<XRController>{LeftHand}/{Trigger}");
            web.lineMaterial = Mat("Web", new Color(0.95f, 0.95f, 0.95f));

            // Test menu: realistic graphics (HDR, sun and shadows).
            // Keyboard and mouse when no headset is running (the PC game).
            rig.AddComponent<DesktopPlayer>();

            var realistic = rig.AddComponent<RealisticGraphics>();
            realistic.realisticPipeline = RealisticPipeline();
            realistic.profile = RealisticProfile();

            rig.AddComponent<HandSlapNoise>();
            rig.AddComponent<XRPerformance>();

            // Own legless body (Gorilla Tag style): student with backpack, or teacher.
            // Sloth with tracked wrists and articulated claws.
            var studentBody = SlothBodyFor(rig.transform, camGo.transform, "StudentBody", leftFollower, rightFollower);
            var teacherBody = SlothBodyFor(rig.transform, camGo.transform, "TeacherBody", leftFollower, rightFollower);
            // The character's own arms and hands replace the floating hand models.
            foreach (var follower in new[] { leftFollower, rightFollower })
                foreach (var r in follower.GetComponentsInChildren<Renderer>(true))
                    if (r.transform.IsChildOf(follower.Find("HandModel"))) r.enabled = false;

            var rigGlue = rig.AddComponent<PlayerRig>();
            rigGlue.studentController = fart;
            rigGlue.teacherController = teacher;
            rigGlue.identity = identity;
            rigGlue.studentBody = studentBody;
            rigGlue.teacherBody = teacherBody;
            rigGlue.rightHand = right.transform;
            rigGlue.flyAction = Action("Fly", InputActionType.Button, "<XRController>{RightHand}/{GripButton}");

            // Watch on the left wrist with the match stats. It turns with the arm and its screen only
            // lights up when you lift it to look at it.
            var wrist = BuildWatch(leftFollower, out var wristText);
            var display = wrist.AddComponent<WristDisplay>();
            display.text = wristText;
            display.fartController = fart;
            display.identity = identity;

            BuildModMenu(leftFollower);

            SetLayerRecursive(ruler, PlayerLayer);
            // Only the head and body may collide: the hands would otherwise climb on the wrist panel and menu.
            foreach (var c in rig.GetComponentsInChildren<Collider>(true))
                if (c != head && c != body && c.gameObject.layer != UiLayer) Object.DestroyImmediate(c); // button trigger boxes stay
            // Grip-to-grab with XR Interaction Toolkit (added after the cleanup above: it needs its trigger sphere).
            HandGrabInteractor(leftFollower, true);
            HandGrabInteractor(rightFollower, false);
            RulerOnBelt(ruler, teacherBody);
            rig.AddComponent<ThirdPersonView>().mainCamera = cam;
            var prefab = PrefabUtility.SaveAsPrefabAsset(rig, $"{Gen}/PlayerRig.prefab");
            Object.DestroyImmediate(rig);
            return prefab;
        }

        static GameObject AvatarBodyFor(Transform rig, Transform head, string name, string model, float height, bool backpack, Transform leftHand, Transform rightHand)
        {
            var go = Character(name, model, height, null, new CharacterStyle { armless = false, backpack = backpack, collider = false });
            go.transform.SetParent(rig, false);
            var instance = go.transform.Find("Model");
            float eyes = HeadCenterHeight(instance.gameObject, go.transform);
            var follow = go.AddComponent<AvatarBody>();
            follow.head = head;
            follow.eyeHeight = eyes;
            // Arms reach for the controllers, Gorilla Tag style.
            var arms = go.AddComponent<AvatarArms>();
            arms.leftArm = FindDeep(go.transform, "arm-left");
            arms.rightArm = FindDeep(go.transform, "arm-right");
            arms.leftTarget = leftHand;
            arms.rightTarget = rightHand;
            foreach (var smr in go.GetComponentsInChildren<SkinnedMeshRenderer>()) smr.updateWhenOffscreen = true; // stretched arms
            SetLayerRecursive(go, PlayerLayer);
            // Your own head is drawn only in mirrors (the main camera skips this layer).
            foreach (var smr in go.GetComponentsInChildren<SkinnedMeshRenderer>())
                if (smr.name.StartsWith("head")) smr.gameObject.layer = PlayerHeadLayer;
            return go;
        }

        static Transform HandModel(string name, Transform parent, string model, Transform controller)
        {
            // Hand mesh from Unity's XR Hands package sample (already in the project).
            var follower = new GameObject(name) { layer = PlayerLayer };
            follower.transform.SetParent(parent, false);
            var asset = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Samples/XR Hands/1.9.0/HandVisualizer/Models/" + model + ".fbx");
            var hand = (GameObject)PrefabUtility.InstantiatePrefab(asset, follower.transform);
            hand.name = "HandModel";
            foreach (var r in hand.GetComponentsInChildren<Renderer>())
            {
                r.sharedMaterial = Mat("Hand", new Color(0.95f, 0.78f, 0.62f));
                r.shadowCastingMode = ShadowCastingMode.Off;
            }
            SetLayerRecursive(follower, PlayerLayer);
            follower.AddComponent<HandVisualFollow>().controller = controller;
            return follower.transform;
        }

        static GameObject BuildWatch(Transform leftHand, out TextMeshPro text)
        {
            // Smartwatch by Grab3D (CC0), adapted to the sloth's wrist.
            // https://grab3d.com/models/electronics/smartwatch/
            var watch = new GameObject("Watch");
            watch.transform.SetParent(leftHand, false);
            var asset = AssetDatabase.LoadAssetAtPath<GameObject>(
                "Assets/GuessWhoFarted/Models/Smartwatch/Smartwatch.prefab");
            PrefabUtility.InstantiatePrefab(asset, watch.transform);
            var screen = new GameObject("Screen");
            screen.transform.SetParent(watch.transform, false);
            text = Text("WristText", screen.transform, new Vector3(0f, 0f, -0.0015f),
                "", 0.145f, new Vector2(0.106f, 0.113f));
            text.enableAutoSizing = true;
            text.fontSizeMin = 0.07f;
            text.fontSizeMax = 0.16f;
            text.textWrappingMode = TextWrappingModes.NoWrap;
            watch.AddComponent<WatchGlance>().screen = screen;
            return watch;
        }

        static void BuildModMenu(Transform leftHand)
        {
            var menuRoot = new GameObject("ModMenu");
            menuRoot.transform.SetParent(leftHand, false);
            var panel = new GameObject("Panel");
            panel.transform.SetParent(menuRoot.transform, false);
            // Straight above the gorilla hand (not the controller), facing your eyes, so the hand and arm don't cover it.
            panel.transform.localPosition = new Vector3(0f, 0.3f, 0.08f);
            var face = panel.AddComponent<FaceHead>();
            // On the gorilla hand and turning with it: straight and facing you with the controller held straight.
            face.anchor = leftHand;
            face.turnWithHand = true;
            face.handOffset = new Vector3(0f, 0.34f, 0.1f);

            // See-through rounded panel with a header (Kenney UI Pack)
            Panel(panel.transform, "Backing", new Vector3(0f, -0.035f, 0.01f), new Vector2(0.34f, 0.56f), PanelSprite, PanelColor, 0.03f);
            Panel(panel.transform, "Header", new Vector3(0f, 0.19f, 0.008f), new Vector2(0.32f, 0.055f), ButtonSprite("yellow"), Color.white, 0.02f, 1);
            Icon(panel.transform, "Y Icon", new Vector3(-0.13f, 0.193f, 0.002f), PromptSprite("quest_button_y"), 0.04f);
            var title = PanelText("Title", panel.transform, new Vector3(0.015f, 0.192f, 0f), "TEST MENU", 0.17f, new Vector2(0.24f, 0.045f));
            title.color = new Color(0.25f, 0.18f, 0.05f);
            var hint = PanelText("Hint", panel.transform, new Vector3(0f, -0.29f, 0f), "Touch the buttons with your right finger", 0.085f, new Vector2(0.31f, 0.03f));
            hint.color = new Color(0.8f, 0.85f, 0.95f);

            var menu = menuRoot.AddComponent<ModMenu>();
            menu.panel = panel;
            menu.titleText = title;
            menu.toggleAction = Action("Toggle Mod Menu", InputActionType.Button, "<XRController>{LeftHand}/{SecondaryButton}");
            menu.onSprite = ButtonSprite("green");
            menu.offSprite = ButtonSprite("red");
            menu.studentSprite = ButtonSprite("blue");
            menu.teacherSprite = ButtonSprite("yellow");

            // Main options, 5 per page; the arrows at the bottom change page.
            var main = new GameObject("Main Page").transform;
            main.SetParent(panel.transform, false);
            const float step = 0.06f;
            Transform Page(string n)
            {
                var t = new GameObject(n).transform;
                t.SetParent(main, false);
                return t;
            }
            // Sorted by topic: the page's name is in the header.
            var page1 = Page("Page Game");
            float y = 0.12f;
            menu.roleButton = MenuButton(page1, y, "Role", "blue", out menu.roleLabel, out menu.roleBackground); y -= step;
            menu.restartButton = MenuButton(page1, y, "Restart class", "blue", out _, out _); y -= step;
            menu.lobbyButton = MenuButton(page1, y, "Back to lobby", "blue", out _, out _); y -= step;
            menu.onlineButton = MenuButton(page1, y, "Online", "green", out menu.onlineLabel, out _);
            var page2 = Page("Page Movement");
            y = 0.12f;
            menu.speedButton = MenuButton(page2, y, "Speed", "blue", out menu.speedLabel, out _); y -= step;
            menu.jumpButton = MenuButton(page2, y, "Super jump", "red", out menu.jumpLabel, out menu.jumpBackground); y -= step;
            menu.flyButton = MenuButton(page2, y, "Fly", "red", out menu.flyLabel, out menu.flyBackground); y -= step;
            menu.longArmsButton = MenuButton(page2, y, "Long arms", "red", out menu.longArmsLabel, out menu.longArmsBackground); y -= step;
            menu.webButton = MenuButton(page2, y, "Web swing", "red", out menu.webLabel, out menu.webBackground);
            var page3 = Page("Page View");
            y = 0.12f;
            menu.sizeButton = MenuButton(page3, y, "Size", "blue", out menu.sizeLabel, out _); y -= step;
            menu.cameraButton = MenuButton(page3, y, "3rd person", "red", out menu.cameraLabel, out menu.cameraBackground); y -= step;
            menu.cameraModeButton = MenuButton(page3, y, "3rd person distance", "blue", out menu.cameraModeLabel, out _); y -= step;
            menu.realisticButton = MenuButton(page3, y, "Realistic graphics", "red", out menu.realisticLabel, out menu.realisticBackground);
            menu.mainPages = new[] { page1.gameObject, page2.gameObject, page3.gameObject };
            menu.pageTitles = new[] { "GAME", "MOVEMENT", "VIEW" };
            float arrowsY = 0.12f - step * 5.3f;
            menu.prevPageButton = MenuButton(main, arrowsY, "<", "yellow", out var prevLabel, out _, -0.11f, 0.07f);
            menu.nextPageButton = MenuButton(main, arrowsY, ">", "yellow", out var nextLabel, out _, 0.11f, 0.07f);
            prevLabel.color = nextLabel.color = new Color(0.25f, 0.18f, 0.05f);
            menu.pageLabel = PanelText("Page Label", main, new Vector3(0f, arrowsY, 0f), "1/3", 0.15f, new Vector2(0.12f, 0.045f));

        }

        /// <summary>The cough roulette on top of the right forearm: a dial (drawn at runtime) and a needle.</summary>
        static void BuildRoulette(StudentFartController fart, Transform rightController)
        {
            var root = new GameObject("Cough Roulette");
            root.transform.SetParent(rightController, false);
            // On the hand and turning with it, straight when the controller is held in a relaxed grip.
            var face = root.AddComponent<FaceHead>();
            face.anchor = rightController;
            face.turnWithHand = true;
            face.handOffset = new Vector3(0f, 0.15f, 0.04f);

            string matPath = $"{Gen}/M_Roulette.mat";
            var mat = AssetDatabase.LoadAssetAtPath<Material>(matPath);
            if (mat == null) { mat = new Material(Shader.Find("Universal Render Pipeline/Unlit")); AssetDatabase.CreateAsset(mat, matPath); }
            mat.SetFloat("_AlphaClip", 1f);
            mat.SetFloat("_Cutoff", 0.5f);
            mat.EnableKeyword("_ALPHATEST_ON");
            EditorUtility.SetDirty(mat);

            var disk = GameObject.CreatePrimitive(PrimitiveType.Quad);
            disk.name = "Dial";
            Object.DestroyImmediate(disk.GetComponent<Collider>());
            disk.transform.SetParent(root.transform, false);
            disk.transform.localScale = Vector3.one * 0.1f;
            var dr = disk.GetComponent<Renderer>();
            dr.sharedMaterial = mat;
            dr.shadowCastingMode = ShadowCastingMode.Off;

            var needle = new GameObject("Needle").transform;
            needle.SetParent(root.transform, false);
            needle.localPosition = new Vector3(0f, 0f, -0.004f);
            var stick = GameObject.CreatePrimitive(PrimitiveType.Cube);
            stick.name = "Stick";
            Object.DestroyImmediate(stick.GetComponent<Collider>());
            stick.transform.SetParent(needle, false);
            stick.transform.localPosition = new Vector3(0f, 0.025f, 0f);
            stick.transform.localScale = new Vector3(0.006f, 0.05f, 0.004f);
            stick.GetComponent<Renderer>().sharedMaterial = Mat("Needle", new Color(0.12f, 0.12f, 0.15f));
            var hub = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            hub.name = "Hub";
            Object.DestroyImmediate(hub.GetComponent<Collider>());
            hub.transform.SetParent(needle, false);
            hub.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
            hub.transform.localScale = new Vector3(0.014f, 0.003f, 0.014f);
            hub.GetComponent<Renderer>().sharedMaterial = Mat("Needle", new Color(0.12f, 0.12f, 0.15f));

            fart.roulette = root;
            fart.rouletteDisk = dr;
            fart.needle = needle;
            root.SetActive(false);
        }

        static HandButton MenuButton(Transform panel, float y, string label, string color, out TextMeshPro text, out SpriteRenderer background, float x = 0f, float width = 0.29f)
        {
            // The touch area is an invisible box; the looks are a Kenney UI Pack button with the label on top.
            var go = new GameObject("Button " + label);
            go.transform.SetParent(panel, false);
            go.transform.localPosition = new Vector3(x, y, 0f);
            go.transform.localScale = new Vector3(width, 0.052f, 0.025f);
            var button = PokeButton(go);
            button.touchMargin = 0.02f;
            button.rightHandOnly = true;

            var visual = new GameObject("Visual " + label).transform;
            visual.SetParent(panel, false);
            visual.localPosition = new Vector3(x, y, 0f);
            background = Panel(visual, "Background", new Vector3(0f, 0f, 0.004f), new Vector2(width, 0.052f), ButtonSprite(color), Color.white, 0.018f, 1);
            text = PanelText("Label", visual, new Vector3(0f, 0.003f, 0f), label, 0.15f, new Vector2(width - 0.02f, 0.045f));
            button.pressVisual = visual;
            return button;
        }

        // ---------- scenes ----------

        static Scene NewScene(string name)
        {
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            scene.name = name;
            RenderSettings.ambientMode = AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = new Color(0.95f, 0.95f, 1f);
            RenderSettings.ambientEquatorColor = new Color(0.78f, 0.76f, 0.72f);
            RenderSettings.ambientGroundColor = new Color(0.68f, 0.65f, 0.6f); // ceilings face down: keep them bright
            RenderSettings.skybox = null;
            RenderSettings.fog = false;
            Lightmapping.lightingSettings = new LightingSettings { bakedGI = false, realtimeGI = false };

            var light = new GameObject("Sun").AddComponent<Light>();
            light.type = LightType.Directional;
            light.intensity = 1.1f;
            light.shadows = LightShadows.None;
            light.transform.rotation = Quaternion.Euler(50f, -30f, 0f);
            return scene;
        }

        static GameObject AddRig(GameObject rigPrefab, Vector3 position, float yaw)
        {
            var rig = (GameObject)PrefabUtility.InstantiatePrefab(rigPrefab);
            rig.transform.SetPositionAndRotation(position, Quaternion.Euler(0f, yaw, 0f));
            return rig;
        }

        static Transform Sign(Transform parent, string name, Vector3 position, float yaw)
        {
            var t = new GameObject(name).transform;
            t.SetParent(parent, false);
            t.SetPositionAndRotation(position, Quaternion.Euler(0f, yaw, 0f));
            return t;
        }

        /// <summary>A rounded help card: coloured header and rows of [controller icon] text.</summary>
        static void HelpCard(Transform parent, string name, Vector3 position, float yaw, string header, string headerColor, (string icon, string text)[] rows)
        {
            const float w = 3.8f, rowH = 0.32f;
            float h = 0.55f + rows.Length * rowH + 0.15f;
            var card = Sign(parent, name, position, yaw);
            Panel(card, "Backing", new Vector3(0f, 0f, 0.02f), new Vector2(w, h), PanelSprite, PanelColor, 0.18f);
            float top = h / 2f;
            Panel(card, "Header", new Vector3(0f, top - 0.3f, 0.015f), new Vector2(w - 0.2f, 0.42f), ButtonSprite(headerColor), Color.white, 0.12f, 1);
            var title = PanelText("Title", card, new Vector3(0f, top - 0.29f, 0f), header, 3.4f, new Vector2(w - 0.4f, 0.4f));
            if (headerColor == "yellow") title.color = new Color(0.25f, 0.18f, 0.05f);
            float y = top - 0.55f - rowH / 2f - 0.05f;
            foreach (var row in rows)
            {
                float textX = -w / 2f + 0.25f;
                if (!string.IsNullOrEmpty(row.icon))
                {
                    Icon(card, "Icon", new Vector3(-w / 2f + 0.35f, y, 0.01f), PromptSprite(row.icon), 0.3f);
                    textX = -w / 2f + 0.6f;
                }
                float textW = w / 2f - 0.15f - textX;
                var t = PanelText("Row", card, new Vector3(textX + textW / 2f, y, 0f), row.text, 2.1f, new Vector2(textW, rowH));
                t.alignment = TextAlignmentOptions.Left;
                y -= rowH;
            }
        }

        static void BuildLobby(GameObject rigPrefab)
        {
            var scene = NewScene("Lobby");
            var env = new GameObject("Environment").transform;
            var look = new RoomLook { wall = "beige_wall_001", floor = "marble_tiles", ceiling = "ceiling_interior", floorRepeat = 2f, wallTint = new Color(0.95f, 0.92f, 1f) };
            // A big lobby (36 x 34 m, 6 m high): the front is for starting the game, the back left is a
            // playground and the back right has three obstacle courses.
            const float W = LobbyW, D = LobbyD, H = LobbyH; // a 4-level school building, see DemoBuilderLobby2
            const float F = D / 2f - 11f, L = W / 2f - 13f; // how much further the front and side walls are than in the old 26 x 22 lobby
            TexturedRoom(env, W, D, H, look, null);

            // Chill corner on the left: bean bags, cushions and a bookcase (Poly Pizza models).
            Model("rugRound", env, new Vector3(-9f - L, 0f, 6.5f + F), 0f, 3.2f, FitAxis.Width, false);
            V9Prop("beanbag", env, new Vector3(-10.6f - L, 0f, 7.6f + F), 140f, 1f, FitAxis.Width);
            V9Prop("beanbag", env, new Vector3(-8.2f - L, 0f, 8.2f + F), 200f, 1f, FitAxis.Width);
            V9Prop("beanbag", env, new Vector3(-10.2f - L, 0f, 5.0f + F), 80f, 1f, FitAxis.Width);
            V9Prop("cushions", env, new Vector3(-7.8f - L, 0f, 5.2f + F), 30f, 1.3f, FitAxis.Longest, false);
            V9Prop("bookcase_q", env, new Vector3(-W / 2f + 0.3f, 0f, 9.2f + F), 90f, 2.1f);
            V9Prop("bookcase_q", env, new Vector3(-W / 2f + 0.3f, 0f, 3.6f + F), 90f, 2.1f);
            Model("pottedPlant", env, new Vector3(-W / 2f + 0.6f, 0f, D / 2f - 0.6f), 0f, 1.3f);
            Model("pottedPlant", env, new Vector3(W / 2f - 0.6f, 0f, D / 2f - 0.6f), 0f, 1.3f);
            V9Prop("trash_q", env, new Vector3(W / 2f - 0.5f, 0f, 1.0f + F), 0f, 0.6f);
            // The school building with its floors, and what's on each floor (DemoBuilderLobby2).
            SchoolBuilding(env);
            EntranceHall(env);
            var playTop = WorldBounds(Recess(env));
            var bleacher = Gym(env).GetComponent<Renderer>().bounds;
            Rooftop(env);
            LobbySecrets(env, new[]
            {
                new Vector3(-W / 2f + 0.45f, 2.05f, 5.2f),                       // on top of the last locker
                new Vector3(playTop.center.x, playTop.max.y + 0.15f, playTop.center.z), // on the roof of the play structure
                new Vector3(bleacher.center.x, bleacher.max.y + 0.2f, bleacher.max.z - 0.4f), // end of the top bleacher
                new Vector3(4.2f, Floor2 + 4.4f, -D / 2f + 0.35f),               // top of the climbing wall
                new Vector3(19.5f, Roof + 0.9f, -15f),                           // in a rooftop planter, by the tree
            });
            // The lobby camera on its tripod, looking at the start area, with a big TV on the left wall.
            BuildLobbyCamera(env, new Vector3(-3.2f, 0f, 8.6f + F), 160f, new Vector3(-W / 2f + 0.06f, 2.4f, -0.5f + F), -90f);

            float wallZ = D / 2f - 0.06f;
            var title = Text("Title", env, new Vector3(0f, 3.6f, wallZ), "GUESS WHO FARTED", 6f, new Vector2(8f, 0.8f));
            title.color = new Color(1f, 0.85f, 0.25f);
            var countdownCard = Sign(env, "CountdownCard", new Vector3(0f, 2.95f, wallZ), 0f);
            Panel(countdownCard, "Backing", new Vector3(0f, 0f, 0.02f), new Vector2(4.2f, 0.75f), PanelSprite, PanelColor, 0.2f);
            var countdown = PanelText("Countdown", countdownCard, Vector3.zero, "Touch START to play", 3.2f, new Vector2(4f, 0.7f));

            HelpCard(env, "Help Student", new Vector3(-2.15f, 1.15f, wallZ), 0f, "STUDENT", "blue", new[]
            {
                ("quest_trigger_right", "Right trigger: fart"),
                ("", "Cover mouth: sounds like a cough"),
                ("", "Fart in a classmate's cough: +2%"),
                ("", "Ruler hit: 1 minute out of class"),
                ("", "Teacher fury: climb to the balcony!"),
            });
            HelpCard(env, "Help Teacher", new Vector3(2.15f, 1.15f, wallZ), 0f, "TEACHER", "yellow", new[]
            {
                ("", "Hit the farter with your ruler"),
                ("", "Look at a student up close to sniff"),
                ("", "Open the windows to let the gas out"),
                ("quest_grip_right", "Grip a student: rip arms, head"),
                ("", "Fury: punch with a closed fist"),
                ("", "Hit 5 innocents: you're fired"),
            });

            var lastCard = Sign(env, "LastResultCard", new Vector3(-W / 2f + 0.06f, 2.1f, 6.4f + F), -90f);
            Panel(lastCard, "Backing", new Vector3(0f, 0f, 0.02f), new Vector2(4.2f, 1.4f), PanelSprite, PanelColor, 0.2f);
            var last = PanelText("LastResult", lastCard, Vector3.zero, "", 2f, new Vector2(4f, 1.2f));

            // Mirror on the right wall to see your own character, with the menu help next to it.
            Mirror(env, new Vector3(W / 2f - 0.06f, 1.45f, 5.6f + F), -90f, 1.6f, 2.2f);
            // Wardrobe next to the mirror: hats, glasses and fur colour for your sloth.
            var wardrobe = Sign(env, "Wardrobe", new Vector3(W / 2f - 0.06f, 1.05f, 3.95f + F), 90f);
            Panel(wardrobe, "Backing", new Vector3(0f, 0.05f, 0.02f), new Vector2(0.9f, 0.85f), PanelSprite, PanelColor, 0.12f);
            PanelText("WardrobeTitle", wardrobe, new Vector3(0f, 0.36f, 0f), "WARDROBE", 1.1f, new Vector2(0.85f, 0.15f));
            var buttons = new GameObject("Buttons").transform;
            buttons.SetParent(wardrobe, false);
            buttons.localScale = Vector3.one * 2f;
            var slots = new[] { Locker.Slot.Hat, Locker.Slot.Glasses, Locker.Slot.Fur };
            for (int i = 0; i < slots.Length; i++)
            {
                var b = MenuButton(buttons, 0.1f - i * 0.09f, slots[i].ToString(), "blue", out var label, out _, 0f, 0.36f);
                var wb = b.gameObject.AddComponent<WardrobeButton>();
                wb.slot = slots[i];
                wb.label = label;
                label.fontSize *= 1.6f;
            }
            var menuCard = Sign(env, "MenuHelpCard", new Vector3(W / 2f - 0.06f, 1.6f, 7.8f + F), 90f);
            Panel(menuCard, "Backing", new Vector3(0f, 0f, 0.02f), new Vector2(1.9f, 1.1f), PanelSprite, PanelColor, 0.15f);
            Icon(menuCard, "Y", new Vector3(0f, 0.25f, 0.01f), PromptSprite("quest_button_y"), 0.4f);
            PanelText("MenuHelp", menuCard, new Vector3(0f, -0.2f, 0f), "Test menu\n<size=70%>fly, size, long arms, 3rd person...</size>", 2f, new Vector2(1.8f, 0.6f));

            // Start button: a big green Kenney button lying on a side table.
            const float startZ = 6.5f + F;
            var pedestal = Model("sideTable", env, new Vector3(0f, 0f, startZ), 0f, 0.6f); // small, at gorilla height
            float top = pedestal != null ? WorldTop(pedestal) : 0.85f;
            var start = new GameObject("StartButton");
            start.transform.SetParent(env, false);
            start.transform.position = new Vector3(0f, top + 0.03f, startZ);
            start.transform.localScale = new Vector3(0.36f, 0.06f, 0.2f);
            var hb = PokeButton(start);
            hb.touchMargin = 0.05f;
            var startVisual = Sign(env, "StartButtonVisual", new Vector3(0f, top + 0.006f, startZ), 0f);
            startVisual.localRotation = Quaternion.Euler(90f, 0f, 0f);
            Panel(startVisual, "Button", Vector3.zero, new Vector2(0.4f, 0.22f), ButtonSprite("green"), Color.white, 0.05f, 1);
            var startText = PanelText("Label", startVisual, new Vector3(0f, 0.008f, -0.004f), "START", 0.9f, new Vector2(0.38f, 0.2f));
            startText.textWrappingMode = TextWrappingModes.NoWrap;
            hb.pressVisual = startVisual;
            var lobbyStart = start.AddComponent<LobbyStart>();
            lobbyStart.countdownText = countdown;
            lobbyStart.lastResultText = last;
            var startLabel = Sign(env, "StartLabel", new Vector3(0f, top + 0.45f, startZ), 0f);
            Panel(startLabel, "Backing", new Vector3(0f, 0f, 0.02f), new Vector2(0.9f, 0.2f), PanelSprite, PanelColor, 0.07f);
            PanelText("Label", startLabel, Vector3.zero, "Touch to start", 0.9f, new Vector2(0.85f, 0.2f));

            AddRig(rigPrefab, new Vector3(0f, 0.05f, 3.8f + F), 0f);
            EditorSceneManager.SaveScene(scene, ScenesDir + "/Lobby.unity");
        }

        static void BuildClassroom(GameObject rigPrefab, GasCloud cloud)
        {
            var scene = NewScene("Classroom");
            NightClass();
            var env = new GameObject("Environment").transform;
            // Bigger classroom (18 x 15 m): 5 columns x 4 rows of desks, sized for gorillas.
            const float W = 18f, D = 15f, H = 3.8f;
            const float F = D / 2f - 5.5f, L = W / 2f - 7f; // how much further the front wall and the side walls are than before
            var windowZs = new[] { -4.5f, -1.5f, 1.5f, 4.5f };
            var classLook = new RoomLook { wall = "plastered_wall_04", floor = "laminate_floor_02", ceiling = "ceiling_interior", wallTint = new Color(1f, 0.97f, 0.88f), floorRepeat = 2.2f, ceilingTint = new Color(0.2f, 0.2f, 0.26f) }; // night class: dark ceiling
            // The back wall has a big window onto the hallway: students sent out can watch the class.
            var hallWindow = new WallOpening { halfWidth = 1.6f, bottom = 0.9f, top = 2.2f };
            TexturedRoom(env, W, D, H, classLook, windowZs, backOpening: hallWindow);

            // Outside ground and windows
            Prim(PrimitiveType.Cube, "Outside", env, new Vector3(W / 2f + 7f, -0.05f, 0f), new Vector3(14f, 0.1f, 36f), Mat("Grass", new Color(0.35f, 0.6f, 0.3f)));
            var windows = new List<ClassroomWindow>();
            foreach (float z in windowZs) windows.Add(WindowAt(env, W / 2f, z));
            TreesOutside(env, W / 2f);

            // Chalkboard (front = +Z): time left, gas percentage and the teacher's score.
            // "Blackboard" by jeremy (poly.pizza, CC-BY 3.0), stretched to 4.6 m wide and pushed against the wall.
            var chalkboard = Prop("Chalkboard", env, new Vector3(0f, 0.75f, D / 2f - 0.3f), BoardYaw, 1.95f, FitAxis.Height, false);
            var cbScale = chalkboard.transform.localScale;
            var cbBounds = LocalBounds(chalkboard.transform);
            chalkboard.transform.localScale = new Vector3(cbScale.x * 4.6f / Mathf.Max(0.01f, cbBounds.size.x * cbScale.x), cbScale.y, cbScale.z);
            float cbMaxZ = float.MinValue;
            foreach (var r in chalkboard.GetComponentsInChildren<Renderer>()) cbMaxZ = Mathf.Max(cbMaxZ, r.bounds.max.z);
            chalkboard.transform.position += Vector3.forward * (D / 2f - cbMaxZ);
            float boardZ = SurfaceZ(chalkboard, new Vector3(0.3f, 1.95f, 0f), D / 2f - 0.03f) + 0.01f;
            var board = new GameObject("BoardDisplay").AddComponent<BoardDisplay>();
            board.transform.SetParent(env, false);
            board.timeText = Text("BoardTime", env, new Vector3(-1.1f, 1.95f, boardZ - 0.04f), "4:00", 9f, new Vector2(2.2f, 0.9f));
            board.gasText = Text("BoardGas", env, new Vector3(1.1f, 2.05f, boardZ - 0.04f), "FARTS 0%", 4f, new Vector2(2.4f, 0.5f));
            board.gasText.textWrappingMode = TextWrappingModes.NoWrap;
            board.infoText = Text("BoardInfo", env, new Vector3(0f, 1.2f, boardZ - 0.04f), "", 1.9f, new Vector2(4.4f, 0.5f));
            // Coloured fart bar under the percentage: rounded track and fill (Kenney UI Pack)
            Panel(env, "GasBarTrack", new Vector3(1.1f, 1.62f, boardZ - 0.01f), new Vector2(2.1f, 0.24f), PanelSprite, new Color(0.05f, 0.08f, 0.06f, 0.85f), 0.1f);
            board.gasBarFill = Panel(env, "GasBarFill", new Vector3(1.1f, 1.62f, boardZ - 0.015f), new Vector2(2f, 0.16f), PanelSprite, new Color(0.45f, 0.85f, 0.25f), 0.07f, 1);
            board.gasBarWidth = 2f;
            // The teacher's fury starts at 70% gas: a purple mark on the bar shows where.
            Panel(env, "FuryMark", new Vector3(1.1f - 1f + 2f * 0.7f, 1.62f, boardZ - 0.02f), new Vector2(0.05f, 0.32f), PanelSprite, new Color(0.75f, 0.3f, 1f), 0.02f, 2);
            var furyLabel = Text("FuryMarkLabel", env, new Vector3(1.5f, 1.4f, boardZ - 0.04f), "FURY", 1.1f, new Vector2(0.6f, 0.2f));
            furyLabel.color = new Color(0.8f, 0.5f, 1f);
            // Wall clock: "Clock" by jeremy (poly.pizza, CC-BY 3.0)
            Prop("WallClock", env, new Vector3(3.35f, 2.35f, D / 2f - 0.05f), BoardYaw, 0.5f, FitAxis.Height, false);
            Prop("Corkboard", env, new Vector3(-W / 2f + 0.06f, 1.2f, -0.8f), BoardYaw + 90f, 1.1f, FitAxis.Height, false);

            // Teacher's desk with the computer (front-left). Kenney furniture faces -Z, so 180 turns it to the board side.
            var deskPos = new Vector3(-4.4f - L, 0f, 3.9f + F);
            var desk = V9Prop("desk_q", env, deskPos, 0f, 0.72f); // "Desk" by Quaternius (CC0), drawers on the teacher's side
            float deskTop = desk != null ? WorldTop(desk) : 0.78f;
            Model("chairDesk", env, new Vector3(-5.3f - L, 0f, 4.85f + F), 0f, 0.9f);
            PaperBinAt(env, new Vector3(-6.5f - L, 0f, 5.0f + F));
            PaperBinAt(env, new Vector3(W / 2f - 0.5f, 0f, -D / 2f + 0.5f));
            SchoolProp("calculator_google", env, new Vector3(deskPos.x + 0.45f, deskTop, deskPos.z - 0.2f), 190f, 0.12f);
            var computer = BuildComputer(env, new Vector3(deskPos.x, deskTop, deskPos.z), 180f);
            Prop("Globe", env, new Vector3(deskPos.x + 0.75f, deskTop, deskPos.z + 0.05f), 30f, 0.38f, FitAxis.Height, false);
            Prop("Apple", env, new Vector3(deskPos.x - 0.7f, deskTop, deskPos.z - 0.15f), 0f, 0.09f, FitAxis.Height, false);
            Prop("BookStack", env, new Vector3(deskPos.x - 0.75f, deskTop, deskPos.z + 0.15f), 10f, 0.25f, FitAxis.Width, false);

            // Grade folders on a side table next to the desk (only used by the teacher player)
            var folderTable = Model("table", env, new Vector3(-6.3f - L, 0f, 3.6f + F), 90f, 1.2f, FitAxis.Width);
            float folderTop = folderTable != null ? WorldTop(folderTable) : 0.6f;
            string[][] names =
            {
                new[] { "Lucy", "Mark", "Sarah", "Hugo" },
                new[] { "Nora", "Ike", "Paula", "Danny" },
                new[] { "Amy", "Mario", "Irene", "Leo" },
            };
            int[][] marks = { new[] { 7, 5, 9, 4 }, new[] { 6, 8, 3, 10 }, new[] { 9, 2, 7, 6 } };
            for (int i = 0; i < 3; i++)
                BuildFolder(env, "Class " + (i + 1) + "B", names[i], marks[i], new Vector3(-6.3f - L, folderTop + 0.01f, 3.6f + F + (i - 1) * 0.36f), -90f, i);

            // Student desks: 5 columns x 4 rows facing the board; the chairs face the board too.
            var seats = new List<Vector3>();
            float[] xs = { -6f, -3f, 0f, 3f, 6f };
            float[] zs = { 3.0f, 0.7f, -1.6f, -3.9f };
            foreach (float z in zs)
                foreach (float x in xs)
                {
                    // Poly Haven "School Desk 01" and "School Chair 01" (CC0), smaller than for people: gorilla size.
                    var table = PHProp("SchoolDesk_01", env, new Vector3(x, 0f, z), 0f, 0.9f, FitAxis.Width);
                    SetHeight(table, 0.62f);
                    PHProp("SchoolChair_01", env, new Vector3(x, 0f, z - 0.6f), 0f, 0.72f);
                    // Pencil, eraser, notebook and a sheet of paper to crumple and throw
                    DeskSupplies(env, new Vector3(x, 0f, z), table != null ? WorldTop(table) : 0.72f, seats.Count);
                    seats.Add(new Vector3(x, 0f, z - 0.65f));
                }

            V9Prop("bookcase_q", env, new Vector3(-5.6f - L, 0f, -D / 2f + 0.3f), 0f, 1.8f);
            Model("lampWall", env, new Vector3(-W / 2f + 0.03f, 2.3f, 2.5f), 90f, 0.35f, FitAxis.Height, false);
            Model("lampWall", env, new Vector3(-W / 2f + 0.03f, 2.3f, -3.5f), 90f, 0.35f, FitAxis.Height, false);
            V9Prop("bookcase_q", env, new Vector3(5.6f + L, 0f, -D / 2f + 0.3f), 0f, 1.8f);
            Model("pottedPlant", env, new Vector3(W / 2f - 0.6f, 0f, -D / 2f + 0.6f), 0f, 1.1f);
            Model("pottedPlant", env, new Vector3(-W / 2f + 0.6f, 0f, -D / 2f + 0.6f), 0f, 1.1f);
            Model("coatRackStanding", env, new Vector3(W / 2f - 0.7f, 0f, D / 2f - 0.6f), 0f, 1.8f);
            // A shelf for the things you can use (the stink bomb for now); esti asked for it instead of wardrobes.
            BuildItemShelf(env, new Vector3(W / 2f - 0.3f, 0f, 5.6f), 0f, 1.5f);
            foreach (float lx in new[] { -4.5f, 0f, 4.5f })
                foreach (float lz in new[] { -3f, 2.5f })
                    ClassLamp(GlowingLamp(PHProp("modern_ceiling_lamp_01", env, new Vector3(lx, H - 0.8f, lz), 0f, 0.8f, FitAxis.Height, false), 6f));
            var balconyBarrier = Balcony(env, W, D, H);

            // Hallway behind the back wall: where caught students wait a minute.
            var hallway = new GameObject("Hallway").transform;
            hallway.SetParent(env, false);
            hallway.localPosition = new Vector3(0f, 0f, -D / 2f - 1.6f);
            var hallLook = new RoomLook { wall = "beige_wall_001", floor = "floor_tiles_06", ceiling = "ceiling_interior", floorRepeat = 1.5f, wallTint = new Color(0.85f, 0.92f, 1f) };
            TexturedRoom(hallway, 12f, 3f, 3f, hallLook, null, frontWall: false); // the classroom's back wall (with the window) closes it
            Model("bench", env, new Vector3(-1.6f, 0f, -D / 2f - 2.6f), 180f, 0.5f);
            Model("bench", env, new Vector3(1.6f, 0f, -D / 2f - 2.6f), 180f, 0.5f);
            Model("pottedPlant", env, new Vector3(4.4f, 0f, -D / 2f - 2.5f), 0f, 1.1f);
            Model("pottedPlant", env, new Vector3(-4.4f, 0f, -D / 2f - 2.5f), 0f, 1.1f);
            // Window between hallway and classroom: glass plus a rounded wooden frame on both sides.
            float wallMid = -D / 2f - 0.05f;
            var glass = GameObject.CreatePrimitive(PrimitiveType.Quad);
            glass.name = "HallWindowGlass";
            Object.DestroyImmediate(glass.GetComponent<Collider>());
            glass.transform.SetParent(env, false);
            glass.transform.position = new Vector3(0f, (hallWindow.bottom + hallWindow.top) / 2f, wallMid);
            glass.transform.localScale = new Vector3(hallWindow.halfWidth * 2f, hallWindow.top - hallWindow.bottom, 1f);
            glass.GetComponent<Renderer>().sharedMaterial = Mat("HallGlass", new Color(0.75f, 0.9f, 1f, 0.12f), transparent: true, smoothness: 0.95f);
            var glassBlock = glass.AddComponent<BoxCollider>(); // you can't climb back in through the window
            glassBlock.size = new Vector3(1f, 1f, 0.1f);
            var frameColor = new Color(0.55f, 0.38f, 0.22f);
            float midY = (hallWindow.bottom + hallWindow.top) / 2f, openW = hallWindow.halfWidth * 2f, openH = hallWindow.top - hallWindow.bottom;
            foreach (float side in new[] { -1f, 1f })
            {
                float fz = wallMid + side * 0.06f;
                Panel(env, "HallWindowFrame Top", new Vector3(0f, hallWindow.top, fz), new Vector2(openW + 0.24f, 0.12f), PanelSprite, frameColor, 0.05f);
                Panel(env, "HallWindowFrame Bottom", new Vector3(0f, hallWindow.bottom, fz), new Vector2(openW + 0.24f, 0.12f), PanelSprite, frameColor, 0.05f);
                Panel(env, "HallWindowFrame Left", new Vector3(-hallWindow.halfWidth, midY, fz), new Vector2(0.12f, openH + 0.24f), PanelSprite, frameColor, 0.05f);
                Panel(env, "HallWindowFrame Right", new Vector3(hallWindow.halfWidth, midY, fz), new Vector2(0.12f, openH + 0.24f), PanelSprite, frameColor, 0.05f);
            }
            // Big countdown above the window, on the hallway side (facing the bench).
            var hallCard = Sign(env, "HallCountdown", new Vector3(0f, 2.6f, wallMid - 0.07f), 0f);
            Panel(hallCard, "Backing", new Vector3(0f, 0f, 0.02f), new Vector2(3.4f, 0.74f), PanelSprite, PanelColor, 0.2f);
            var hallText = PanelText("Countdown", hallCard, Vector3.zero, "OUT OF CLASS", 4f, new Vector2(3.2f, 0.7f));
            hallText.textWrappingMode = TextWrappingModes.NoWrap;
            hallText.enableAutoSizing = true;
            hallText.fontSizeMin = 1.5f;
            hallText.fontSizeMax = 4f;
            hallCard.gameObject.AddComponent<HallwayDisplay>().text = hallText;

            // Game systems
            var systems = new GameObject("GameSystems");
            var gm = systems.AddComponent<GameManager>();
            gm.popupFont = Font();
            Transform Spot(string n, Vector3 p, float yaw = 0f)
            {
                var t = new GameObject(n).transform;
                t.SetParent(systems.transform, false);
                t.SetPositionAndRotation(p, Quaternion.Euler(0f, yaw, 0f));
                return t;
            }
            gm.hallwaySpot = Spot("Hallway Spot", new Vector3(0f, 0.4f, -D / 2f - 2.3f), 0f);
            // Once per class the teacher goes into a 30 s fury; the balcony opens only then.
            var fury = systems.AddComponent<FuryMode>();
            fury.balconyBarriers = new[] { balconyBarrier };
            fury.auraMaterial = Mat("FuryAura", new Color(0.75f, 0.2f, 1f, 0.3f), transparent: true, emissive: true);

            var botNames = new[] { "Lucy", "Mark", "Sarah", "Hugo", "Nora", "Ike", "Paula", "Danny", "Amy" };
            // Sloths like the player, each with its own fur tint (multiplies the fur texture).
            var slothTints = new[] { new Color(1f, 0.85f, 0.7f), new Color(0.55f, 0.5f, 0.48f), new Color(1f, 0.7f, 0.5f), new Color(0.8f, 0.82f, 0.85f), new Color(1f, 0.95f, 0.85f),
                                     new Color(0.7f, 0.55f, 0.42f), new Color(1f, 0.8f, 0.62f), new Color(0.62f, 0.62f, 0.65f), new Color(0.9f, 0.72f, 0.55f) };
            int[] botSeats = { 1, 3, 5, 6, 8, 11, 12, 14, 18 }; // the rest are free (the player's seat among them)
            for (int i = 0; i < botSeats.Length; i++)
            {
                var student = SlothBot("Student " + botNames[i], 0.82f, slothTints[i], false);
                student.transform.position = seats[botSeats[i]] + new Vector3(0f, 0.44f, 0.05f); // on the seat of the chair
                var identity = student.AddComponent<StudentIdentity>();
                identity.displayName = botNames[i];
                var bot = student.AddComponent<BotStudent>();
                bot.headBone = FindDeep(student.transform, "Head");
                bot.gasCloudPrefab = cloud;
            }

            // Bot teacher (legless, holding a ruler)
            var teacher = SlothBot("Teacher", 1.15f, new Color(0.5f, 0.47f, 0.45f), true);
            teacher.transform.position = new Vector3(0f, 0f, 4.4f + F);
            teacher.transform.rotation = Quaternion.Euler(0f, 180f, 0f);
            var agent = teacher.AddComponent<NavMeshAgent>();
            agent.radius = 0.3f;
            agent.height = 1.8f;
            agent.speed = 1.4f;
            agent.angularSpeed = 300f;
            agent.acceleration = 8f;
            agent.stoppingDistance = 0.15f;
            agent.baseOffset = 0f;
            agent.enabled = false; // enabled by TeacherAI once the NavMesh is built at runtime

            var surfaceGo = new GameObject("NavMesh");
            var surface = surfaceGo.AddComponent<NavMeshSurface>();
            surface.collectObjects = CollectObjects.All;
            surface.useGeometry = NavMeshCollectGeometry.PhysicsColliders;
            surface.layerMask = 1 << 0;
            surface.buildHeightMesh = true; // keeps the teacher's feet on the floor

            var ai = teacher.AddComponent<TeacherAI>();
            // What the bot teacher is doing, above its head (task and progress, "*sniff sniff*", ...).
            var status = Text("Teacher Status", teacher.transform, new Vector3(0f, 2.05f, 0f), "", 1.4f, new Vector2(2.2f, 0.4f));
            status.color = new Color(1f, 0.92f, 0.3f);
            ai.statusText = status;
            ai.navMeshSurface = surface;
            ai.model = teacher.transform.Find("Model");
            ai.puppet = teacher.GetComponent<SlothPuppet>();
            ai.puppet.agent = agent;
            var boardLook = Spot("Look Board", new Vector3(0f, 1.6f, D / 2f));
            var screenLook = computer.screen.transform;
            var boardSpot = Spot("Spot Board", new Vector3(1.0f, 0f, 4.7f + F));
            var computerSpot = Spot("Spot Computer", new Vector3(deskPos.x, 0f, deskPos.z + 0.85f));
            TeacherTaskPoint Task(string label, Transform spot, Transform look, TeacherTaskKind kind, float secs, ClassroomWindow w = null, GradeComputer pc = null) =>
                new TeacherTaskPoint { label = label, spot = spot, lookAt = look, kind = kind, workSeconds = secs, window = w, computer = pc };
            Transform WindowSpot(int i) => Spot("Spot Window " + i, new Vector3(W / 2f - 0.8f, 0f, windowZs[i]));
            ai.route = new List<TeacherTaskPoint>
            {
                Task("Writing on the board", boardSpot, boardLook, TeacherTaskKind.ClassTask, 14f),
                Task("Opening window 1", WindowSpot(0), windows[0].pane, TeacherTaskKind.OpenWindow, 3f, windows[0]),
                Task("Walking around", Spot("Spot Back", new Vector3(1.5f, 0f, -D / 2f + 1.1f)), boardLook, TeacherTaskKind.Patrol, 4f),
                Task("Typing marks", computerSpot, screenLook, TeacherTaskKind.ClassTask, 25f, null, computer),
                Task("Opening window 2", WindowSpot(1), windows[1].pane, TeacherTaskKind.OpenWindow, 3f, windows[1]),
                Task("Walking around", Spot("Spot Aisle", new Vector3(-4.5f, 0f, -0.45f)), boardLook, TeacherTaskKind.Patrol, 4f),
                Task("Writing on the board", boardSpot, boardLook, TeacherTaskKind.ClassTask, 14f),
                Task("Opening window 3", WindowSpot(2), windows[2].pane, TeacherTaskKind.OpenWindow, 3f, windows[2]),
                Task("Typing marks", computerSpot, screenLook, TeacherTaskKind.ClassTask, 25f, null, computer),
                Task("Opening window 4", WindowSpot(3), windows[3].pane, TeacherTaskKind.OpenWindow, 3f, windows[3]),
                Task("Walking around", Spot("Spot Aisle 2", new Vector3(4.5f, 0f, -2.75f)), boardLook, TeacherTaskKind.Patrol, 4f),
            };

            // Task spot on the chalkboard for the teacher player (the folders are the other tasks)
            TaskSpotAt(env, "Task Board", new Vector3(2.6f, 1.3f, D / 2f - 0.1f));

            var setup = systems.AddComponent<ClassroomSetup>();
            setup.studentSpawn = Spot("Student Spawn", new Vector3(1.5f, 0.05f, -D / 2f + 1.1f));
            setup.teacherSpawn = Spot("Teacher Spawn", new Vector3(0f, 0.05f, 4.4f + F), 180f);
            setup.teacherBot = teacher;
            gm.studentReturnSpot = setup.studentSpawn;

            AddRig(rigPrefab, setup.studentSpawn.position, 0f);
            EditorSceneManager.SaveScene(scene, ScenesDir + "/Classroom.unity");
        }

        /// <summary>
        /// Computer on the teacher's desk: a screen, a keyboard with real keys (0-9, delete, OK) and a tray for the folder.
        /// Built in a local frame where the user stands at -Z looking +Z, then turned by <paramref name="yaw"/>.
        /// </summary>
        static GradeComputer BuildComputer(Transform parent, Vector3 deskTopCenter, float yaw)
        {
            var root = new GameObject("Computer").transform;
            root.SetParent(parent, false);
            root.SetPositionAndRotation(deskTopCenter, Quaternion.Euler(0f, yaw, 0f));

            var screenModel = Model("computerScreen", root, Vector3.zero, 0f, 0.45f, FitAxis.Height, false);
            screenModel.transform.localPosition = Vector3.zero;
            screenModel.transform.localRotation = Quaternion.identity;
            var sb = LocalBounds(screenModel.transform);
            float s = screenModel.transform.localScale.x;
            screenModel.transform.localPosition = new Vector3(-sb.center.x * s, -sb.min.y * s, 0.12f - sb.center.z * s);
            // Screen text just in front of the panel
            float frontZ = 0.12f - sb.size.z * s * 0.5f - 0.006f;
            var screenText = Text("ScreenText", root, new Vector3(0f, sb.size.y * s * 0.58f, frontZ), "GRADE SYSTEM", 0.55f, new Vector2(sb.size.x * s * 0.85f, sb.size.y * s * 0.62f));
            screenText.color = new Color(0.85f, 1f, 0.9f);
            Panel(root, "ScreenGlow", new Vector3(0f, sb.size.y * s * 0.58f, frontZ + 0.003f), new Vector2(sb.size.x * s * 0.88f, sb.size.y * s * 0.66f), PanelSprite, new Color(0.06f, 0.16f, 0.28f), 0.015f);

            var keyboard = Model("computerKeyboard", root, Vector3.zero, 0f, 0.62f, FitAxis.Width, false);
            keyboard.transform.localRotation = Quaternion.identity;
            var kb = LocalBounds(keyboard.transform);
            float ks = keyboard.transform.localScale.x;
            keyboard.transform.localPosition = new Vector3(-kb.center.x * ks, -kb.min.y * ks, -0.2f - kb.center.z * ks);
            float keyTop = kb.size.y * ks + 0.004f;

            var pc = root.gameObject.AddComponent<GradeComputer>();
            pc.screen = screenText;
            var keys = new GameObject("Keys").transform;
            keys.SetParent(root, false);
            pc.keyboardKeys = keys.gameObject;
            string[] labels = { "1", "2", "3", "4", "5", "6", "7", "8", "9", "0", "←", "OK" };
            const float pitch = 0.05f;
            for (int i = 0; i < labels.Length; i++)
            {
                float x = (i - (labels.Length - 1) / 2f) * pitch;
                bool ok = labels[i] == "OK";
                // Touch box (invisible) + key cap image from Kenney Input Prompts lying on the keyboard
                var key = new GameObject("Key " + labels[i]);
                key.transform.SetParent(keys, false);
                key.transform.localPosition = new Vector3(x, keyTop + 0.008f, -0.2f);
                key.transform.localScale = new Vector3(0.044f, 0.016f, 0.05f);
                var hb = PokeButton(key);
                hb.touchMargin = 0.012f;
                hb.cooldown = 0.15f;
                string cap = i < 10 ? "keyboard_" + labels[i] : (i == 10 ? "keyboard_backspace_icon" : "keyboard_enter");
                var capSprite = Icon(keys, "Cap " + labels[i], new Vector3(x, keyTop + 0.002f, -0.2f), PromptSprite(cap), 0.05f, 1);
                capSprite.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
                if (ok) capSprite.color = new Color(0.6f, 1f, 0.6f);
                hb.pressVisual = capSprite.transform;
                if (i < 9) pc.digitKeys[i + 1] = hb;
                else if (i == 9) pc.digitKeys[0] = hb;
                else if (i == 10) pc.deleteKey = hb;
                else pc.okKey = hb;
            }

            var tray = new GameObject("FolderTray").transform;
            tray.SetParent(root, false);
            tray.localPosition = new Vector3(0.48f, 0.03f, -0.12f);
            pc.tray = tray;
            var trayLabel = Text("TrayLabel", root, new Vector3(0.48f, 0.005f, -0.32f), "Put the folder here", 0.4f, new Vector2(0.34f, 0.06f));
            trayLabel.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
            trayLabel.color = new Color(0.25f, 0.15f, 0.08f);
            return pc;
        }

        static void BuildFolder(Transform parent, string title, string[] names, int[] marks, Vector3 position, float yaw, int index)
        {
            var root = new GameObject(title) { layer = GrabLayer };
            root.transform.SetParent(parent, false);
            root.transform.SetPositionAndRotation(position, Quaternion.Euler(0f, yaw, 0f));

            // The model stands upright; lay it flat with the cover facing up.
            var asset = AssetDatabase.LoadAssetAtPath<GameObject>(FolderModel);
            var model = (GameObject)PrefabUtility.InstantiatePrefab(asset, root.transform);
            model.name = "Model";
            model.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
            model.transform.localScale = Vector3.one;
            var lb = LocalBounds(root.transform);
            float s = 0.3f / Mathf.Max(lb.size.x, 0.0001f);
            model.transform.localScale = Vector3.one * s;
            lb = LocalBounds(root.transform);
            model.transform.localPosition = new Vector3(-lb.center.x, -lb.min.y, -lb.center.z);
            lb = LocalBounds(root.transform);
            var colors = new[] { new Color(0.95f, 0.55f, 0.2f), new Color(0.3f, 0.55f, 0.95f), new Color(0.85f, 0.3f, 0.45f) };
            var mat = Mat("Folder" + index, colors[index % colors.Length]);
            foreach (var r in model.GetComponentsInChildren<Renderer>()) { r.sharedMaterial = mat; r.shadowCastingMode = ShadowCastingMode.Off; }

            var box = root.AddComponent<BoxCollider>();
            box.center = lb.center;
            box.size = lb.size;
            var rb = root.AddComponent<Rigidbody>();
            rb.mass = 0.3f;
            rb.isKinematic = true;
            rb.interpolation = RigidbodyInterpolation.Interpolate;
            MakeGrabbable(root, true);

            var cover = Text("Cover", root.transform, new Vector3(0f, lb.max.y + 0.002f, 0f), "", 0.32f, new Vector2(lb.size.x * 0.9f, lb.size.z * 0.9f));
            cover.color = new Color(0.1f, 0.1f, 0.12f);
            cover.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
            var folder = root.AddComponent<GradeFolder>();
            folder.title = title;
            folder.studentNames = names;
            folder.marks = marks;
            folder.coverText = cover;
            folder.RefreshCover();
            SetLayerRecursive(root, GrabLayer);
        }

        static void TaskSpotAt(Transform parent, string name, Vector3 position)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.position = position;
            var marker = Panel(go.transform, "Marker", Vector3.zero, new Vector2(0.28f, 0.28f), PanelSprite, new Color(1f, 0.85f, 0.2f), 0.06f, 1);
            go.AddComponent<TaskSpot>().marker = marker;
            Text("Label", go.transform, new Vector3(0f, 0.22f, -0.03f), "Hold your hand here", 0.9f, new Vector2(0.8f, 0.15f));
        }

        // ---------- building blocks ----------

        static void Room(Transform parent, float w, float d, float h, Material wall, Material floor, float[] windowZsOnRightWall)
        {
            Prim(PrimitiveType.Cube, "Floor", parent, new Vector3(0f, -0.05f, 0f), new Vector3(w, 0.1f, d), floor);
            Prim(PrimitiveType.Cube, "Ceiling", parent, new Vector3(0f, h + 0.05f, 0f), new Vector3(w, 0.1f, d), Mat("Ceiling", new Color(0.75f, 0.75f, 0.72f), emissive: true));
            Prim(PrimitiveType.Cube, "Wall Front", parent, new Vector3(0f, h / 2f, d / 2f + 0.05f), new Vector3(w, h, 0.1f), wall);
            Prim(PrimitiveType.Cube, "Wall Back", parent, new Vector3(0f, h / 2f, -d / 2f - 0.05f), new Vector3(w, h, 0.1f), wall);
            Prim(PrimitiveType.Cube, "Wall Left", parent, new Vector3(-w / 2f - 0.05f, h / 2f, 0f), new Vector3(0.1f, h, d), wall);

            float x = w / 2f + 0.05f;
            if (windowZsOnRightWall == null)
            {
                Prim(PrimitiveType.Cube, "Wall Right", parent, new Vector3(x, h / 2f, 0f), new Vector3(0.1f, h, d), wall);
                return;
            }

            // Right wall with 1.2 m x 1.2 m openings between 1.0 m and 2.2 m height
            const float sill = 1.0f, top = 2.2f, half = 0.6f;
            Prim(PrimitiveType.Cube, "Wall Right Low", parent, new Vector3(x, sill / 2f, 0f), new Vector3(0.1f, sill, d), wall);
            Prim(PrimitiveType.Cube, "Wall Right High", parent, new Vector3(x, (top + h) / 2f, 0f), new Vector3(0.1f, h - top, d), wall);
            float z0 = -d / 2f;
            foreach (float wz in windowZsOnRightWall)
            {
                float z1 = wz - half;
                if (z1 > z0) Prim(PrimitiveType.Cube, "Wall Right Pillar", parent, new Vector3(x, (sill + top) / 2f, (z0 + z1) / 2f), new Vector3(0.1f, top - sill, z1 - z0), wall);
                z0 = wz + half;
            }
            if (d / 2f > z0) Prim(PrimitiveType.Cube, "Wall Right Pillar", parent, new Vector3(x, (sill + top) / 2f, (z0 + d / 2f) / 2f), new Vector3(0.1f, top - sill, d / 2f - z0), wall);
        }

        // ---------- characters (Kenney Mini Characters, CC0) ----------

        const string MiniChars = "Assets/ThirdParty/Kenney/MiniCharacters/Models/";
        const string ClipSource = MiniChars + "character-male-a.fbx";
        static readonly string[] LoopingClips = { "idle", "walk", "sit", "interact-right" };

        class CharacterStyle
        {
            public bool armless;     // the player's own body: the floating hands are the arms
            public bool backpack;
            public bool ruler;
            public bool collider = true;
        }

        static void ConfigureCharacterImports()
        {
            foreach (var guid in AssetDatabase.FindAssets("t:Model", new[] { MiniChars.TrimEnd('/') }))
            {
                var path = AssetDatabase.GUIDToAssetPath(guid);
                var importer = (ModelImporter)AssetImporter.GetAtPath(path);
                var clips = importer.clipAnimations.Length > 0 ? importer.clipAnimations : importer.defaultClipAnimations;
                bool changed = false;
                foreach (var clip in clips)
                    if (System.Array.IndexOf(LoopingClips, clip.name) >= 0 && !clip.loopTime) { clip.loopTime = true; changed = true; }
                if (changed || importer.clipAnimations.Length == 0)
                {
                    importer.clipAnimations = clips;
                    importer.SaveAndReimport();
                }
            }
        }

        static AnimationClip Clip(string name)
        {
            foreach (var o in AssetDatabase.LoadAllAssetsAtPath(ClipSource))
                if (o is AnimationClip c && c.name == name) return c;
            Debug.LogError("Missing clip " + name);
            return null;
        }

        static UnityEditor.Animations.AnimatorController StudentController()
        {
            return UnityEditor.Animations.AnimatorController.CreateAnimatorControllerAtPathWithClip($"{Gen}/Student.controller", Clip("sit"));
        }

        static UnityEditor.Animations.AnimatorController TeacherController()
        {
            var ctrl = UnityEditor.Animations.AnimatorController.CreateAnimatorControllerAtPath($"{Gen}/Teacher.controller");
            ctrl.AddParameter("Speed", AnimatorControllerParameterType.Float);
            ctrl.AddParameter("Working", AnimatorControllerParameterType.Bool);
            ctrl.AddParameter("Hit", AnimatorControllerParameterType.Trigger);
            var sm = ctrl.layers[0].stateMachine;
            var idle = sm.AddState("Idle"); idle.motion = Clip("idle");
            var walk = sm.AddState("Walk"); walk.motion = Clip("walk");
            var work = sm.AddState("Work"); work.motion = Clip("interact-right");
            var hit = sm.AddState("Hit"); hit.motion = Clip("attack-melee-right");
            sm.defaultState = idle;
            void T(UnityEditor.Animations.AnimatorState a, UnityEditor.Animations.AnimatorState b, UnityEditor.Animations.AnimatorConditionMode mode, float threshold, string param)
            {
                var t = a.AddTransition(b);
                t.hasExitTime = false;
                t.duration = 0.15f;
                t.AddCondition(mode, threshold, param);
            }
            T(idle, walk, UnityEditor.Animations.AnimatorConditionMode.Greater, 0.1f, "Speed");
            T(walk, idle, UnityEditor.Animations.AnimatorConditionMode.Less, 0.1f, "Speed");
            T(idle, work, UnityEditor.Animations.AnimatorConditionMode.If, 0f, "Working");
            T(work, idle, UnityEditor.Animations.AnimatorConditionMode.IfNot, 0f, "Working");
            var toHit = sm.AddAnyStateTransition(hit);
            toHit.hasExitTime = false;
            toHit.duration = 0.05f;
            toHit.canTransitionToSelf = false;
            toHit.AddCondition(UnityEditor.Animations.AnimatorConditionMode.If, 0f, "Hit");
            var back = hit.AddTransition(idle);
            back.hasExitTime = true;
            back.exitTime = 0.9f;
            back.duration = 0.1f;
            return ctrl;
        }

        static GameObject Character(string name, string model, float height, RuntimeAnimatorController controller, CharacterStyle style)
        {
            // Kenney Mini Characters (CC0), scaled to the wanted height and animated with the pack's own clips.
            // Legs are cut off at build time for the Gorilla Tag look; the rig and animations stay the same.
            var root = new GameObject(name);
            var asset = AssetDatabase.LoadAssetAtPath<GameObject>(MiniChars + "character-" + model + ".fbx");
            var instance = (GameObject)PrefabUtility.InstantiatePrefab(asset, root.transform);
            instance.name = "Model";
            float modelHeight = MeasureHeight(instance);
            instance.transform.localScale = Vector3.one * (height / Mathf.Max(modelHeight, 0.01f));
            var animator = instance.GetComponent<Animator>();
            if (animator == null) animator = instance.AddComponent<Animator>();
            animator.runtimeAnimatorController = controller;
            animator.cullingMode = AnimatorCullingMode.CullUpdateTransforms;

            var remove = new List<string> { "leg-left", "leg-right" };
            if (style.armless) { remove.Add("arm-left"); remove.Add("arm-right"); }
            foreach (var smr in instance.GetComponentsInChildren<SkinnedMeshRenderer>())
            {
                smr.shadowCastingMode = ShadowCastingMode.Off;
                if (smr.name.StartsWith("body")) smr.sharedMesh = StrippedMesh(smr, remove.ToArray(), model + (style.armless ? "_torso" : "_legless"));
            }

            if (style.backpack) AttachBackpack(instance.transform, root.transform);
            if (style.ruler) AttachRuler(instance.transform, root.transform);

            if (style.collider)
            {
                var col = root.AddComponent<CapsuleCollider>(); // the teacher's ruler hits this
                col.radius = 0.3f;
                col.height = height;
                col.center = new Vector3(0f, height / 2f, 0f);
                SetLayerRecursive(root, NpcLayer);
            }
            return root;
        }

        /// <summary>Copy of a skinned mesh without the triangles that mostly follow the given bones.</summary>
        static Mesh StrippedMesh(SkinnedMeshRenderer smr, string[] removeBones, string assetName, bool? keepMajority = null)
        {
            if (StrippedMeshes.TryGetValue(assetName, out var cached)) return cached;
            var src = smr.sharedMesh;
            var removeIndex = new HashSet<int>();
            for (int i = 0; i < smr.bones.Length; i++)
                if (smr.bones[i] != null && System.Array.IndexOf(removeBones, smr.bones[i].name) >= 0) removeIndex.Add(i);

            var weights = src.boneWeights;
            var drop = new bool[src.vertexCount];
            for (int v = 0; v < weights.Length; v++)
            {
                var bw = weights[v];
                float w = 0f;
                if (removeIndex.Contains(bw.boneIndex0)) w += bw.weight0;
                if (removeIndex.Contains(bw.boneIndex1)) w += bw.weight1;
                if (removeIndex.Contains(bw.boneIndex2)) w += bw.weight2;
                if (removeIndex.Contains(bw.boneIndex3)) w += bw.weight3;
                drop[v] = w > 0.5f;
            }

            var mesh = Object.Instantiate(src);
            mesh.name = assetName;
            for (int sub = 0; sub < src.subMeshCount; sub++)
            {
                var tris = src.GetTriangles(sub);
                var kept = new List<int>(tris.Length);
                for (int t = 0; t < tris.Length; t += 3)
                {
                    int marked = (drop[tris[t]] ? 1 : 0) + (drop[tris[t + 1]] ? 1 : 0) + (drop[tris[t + 2]] ? 1 : 0);
                    // Complementary partitions keep each face exactly once across both renderers.
                    bool keep = keepMajority.HasValue ? (marked >= 2) == keepMajority.Value : marked == 0;
                    if (keep)
                    {
                        kept.Add(tris[t]);
                        kept.Add(tris[t + 1]);
                        kept.Add(tris[t + 2]);
                    }
                }
                mesh.SetTriangles(kept, sub);
            }
            string path = $"{Gen}/Meshes/{assetName}.asset";
            var existing = AssetDatabase.LoadAssetAtPath<Mesh>(path);
            if (existing == null)
                AssetDatabase.CreateAsset(mesh, path);
            else
            {
                EditorUtility.CopySerialized(mesh, existing);
                Object.DestroyImmediate(mesh);
                mesh = existing;
            }
            StrippedMeshes[assetName] = mesh;
            return mesh;
        }

        static Transform FindDeep(Transform t, string name)
        {
            if (t.name == name) return t;
            foreach (Transform c in t)
            {
                var r = FindDeep(c, name);
                if (r != null) return r;
            }
            return null;
        }

        /// <summary>World-space points of the posed body mesh that follow a bone.</summary>
        static List<Vector3> BonePoints(Transform instance, string bone)
        {
            var points = new List<Vector3>();
            foreach (var smr in instance.GetComponentsInChildren<SkinnedMeshRenderer>())
            {
                int index = System.Array.FindIndex(smr.bones, b => b != null && b.name == bone);
                if (index < 0) continue;
                var baked = new Mesh();
                smr.BakeMesh(baked, true);
                var verts = baked.vertices;
                var weights = smr.sharedMesh.boneWeights;
                for (int v = 0; v < verts.Length && v < weights.Length; v++)
                    if ((weights[v].boneIndex0 == index && weights[v].weight0 > 0.5f)) points.Add(smr.transform.TransformPoint(verts[v]));
                Object.DestroyImmediate(baked);
            }
            return points;
        }

        static void AttachBackpack(Transform instance, Transform root)
        {
            var torso = FindDeep(instance, "torso");
            var torsoPoints = BonePoints(instance, "torso");
            if (torso == null || torsoPoints.Count == 0) { Debug.LogWarning("No torso for backpack on " + root.name); return; }

            float minY = float.MaxValue, maxY = float.MinValue, back = float.MaxValue;
            foreach (var p in torsoPoints)
            {
                minY = Mathf.Min(minY, p.y);
                maxY = Mathf.Max(maxY, p.y);
                back = Mathf.Min(back, Vector3.Dot(p - root.position, root.forward));
            }
            float torsoHeight = maxY - minY;

            var holder = new GameObject("Backpack").transform;
            holder.SetParent(root, false);
            holder.localRotation = Quaternion.identity;
            var asset = AssetDatabase.LoadAssetAtPath<GameObject>(BackpackModel);
            var bp = (GameObject)PrefabUtility.InstantiatePrefab(asset, holder);
            bp.transform.localRotation = Quaternion.Euler(0f, BackpackYaw, 0f);
            bp.transform.localScale = Vector3.one;
            var lb = LocalBounds(holder);
            float s = torsoHeight * 1.25f / Mathf.Max(lb.size.y, 0.0001f);
            bp.transform.localScale = Vector3.one * s;
            lb = LocalBounds(holder);
            // Sit against the back, bottom a little above the bottom of the torso.
            bp.transform.localPosition = new Vector3(-lb.center.x, -lb.min.y, -lb.max.z + lb.size.z * 0.25f);
            holder.position = new Vector3(root.position.x, minY, root.position.z) + root.forward * (back + torsoHeight * 0.2f);
            foreach (var r in bp.GetComponentsInChildren<Renderer>()) r.shadowCastingMode = ShadowCastingMode.Off;
            holder.SetParent(torso, true); // moves with the body when it bobs or animates
        }

        static void AttachRuler(Transform instance, Transform root)
        {
            var arm = FindDeep(instance, "arm-right");
            var armPoints = BonePoints(instance, "arm-right");
            if (arm == null || armPoints.Count == 0) { Debug.LogWarning("No arm for ruler on " + root.name); return; }
            // The hand is the arm vertex farthest from the shoulder.
            Vector3 hand = arm.position;
            float best = 0f;
            foreach (var p in armPoints)
            {
                float d = (p - arm.position).sqrMagnitude;
                if (d > best) { best = d; hand = p; }
            }
            var ruler = AlongZ(RulerModel, root, "Ruler", 0.6f, Vector3.zero, Quaternion.identity, Quaternion.Euler(0f, -90f, 0f));
            ruler.transform.position = hand;
            ruler.transform.rotation = Quaternion.LookRotation(root.forward + Vector3.down * 0.3f, Vector3.up);
            ruler.transform.SetParent(arm, true);
        }

        /// <summary>A model placed under a holder whose +Z runs along the model's long side, from 0 to <paramref name="length"/>.</summary>
        static GameObject AlongZ(string modelPath, Transform parent, string name, float length, Vector3 localPosition, Quaternion localRotation, Quaternion modelRotation)
        {
            var holder = new GameObject(name);
            holder.transform.SetParent(parent, false);
            holder.transform.localPosition = localPosition;
            holder.transform.localRotation = localRotation;
            var asset = AssetDatabase.LoadAssetAtPath<GameObject>(modelPath);
            var model = (GameObject)PrefabUtility.InstantiatePrefab(asset, holder.transform);
            model.name = "Model";
            model.transform.localRotation = modelRotation;
            model.transform.localScale = Vector3.one;
            var lb = LocalBounds(holder.transform);
            float s = length / Mathf.Max(lb.size.z, 0.0001f);
            model.transform.localScale = Vector3.one * s;
            lb = LocalBounds(holder.transform);
            model.transform.localPosition = new Vector3(-lb.center.x, -lb.center.y, -lb.min.z);
            foreach (var r in model.GetComponentsInChildren<Renderer>()) r.shadowCastingMode = ShadowCastingMode.Off;
            if (modelPath == RulerModel)
            {
                // This ruler model is wide for its length: make it a slimmer, ruler-like 4 cm.
                model.transform.localScale = new Vector3(s, s, s * 0.45f);
                lb = LocalBounds(holder.transform);
                model.transform.localPosition += new Vector3(-lb.center.x, -lb.center.y, -lb.min.z);
            }
            return holder;
        }

        static float MeasureHeight(GameObject instance)
        {
            var idle = Clip("idle");
            if (idle != null) idle.SampleAnimation(instance, 0f);
            float min = float.MaxValue, max = float.MinValue;
            foreach (var smr in instance.GetComponentsInChildren<SkinnedMeshRenderer>())
            {
                var baked = new Mesh();
                smr.BakeMesh(baked, true);
                foreach (var v in baked.vertices)
                {
                    float y = smr.transform.TransformPoint(v).y;
                    min = Mathf.Min(min, y); max = Mathf.Max(max, y);
                }
                Object.DestroyImmediate(baked);
            }
            return max > min ? max - min : 1f;
        }

        static float HeadCenterHeight(GameObject instance, Transform root)
        {
            float min = float.MaxValue, max = float.MinValue;
            foreach (var smr in instance.GetComponentsInChildren<SkinnedMeshRenderer>())
            {
                if (!smr.name.StartsWith("head")) continue;
                var baked = new Mesh();
                smr.BakeMesh(baked, true);
                foreach (var v in baked.vertices)
                {
                    float y = smr.transform.TransformPoint(v).y - root.position.y;
                    min = Mathf.Min(min, y); max = Mathf.Max(max, y);
                }
                Object.DestroyImmediate(baked);
            }
            return max > min ? (min + max) * 0.5f : 1.3f;
        }

        // ---------- furniture (Kenney Furniture Kit, CC0) ----------

        enum FitAxis { Height, Width, Longest }

        static GameObject Model(string file, Transform parent, Vector3 position, float yaw, float size, FitAxis fit = FitAxis.Height, bool collider = true) =>
            PlaceModel(Kenney + file + ".fbx", parent, position, yaw, size, fit, collider);

        static GameObject PlaceModel(string path, Transform parent, Vector3 position, float yaw, float size, FitAxis fit, bool collider)
        {
            var asset = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            if (asset == null) { Debug.LogError("Missing model " + path); return null; }
            var go = (GameObject)PrefabUtility.InstantiatePrefab(asset, parent);
            go.transform.rotation = parent.rotation * Quaternion.Euler(0f, yaw, 0f);
            go.transform.localScale = Vector3.one;

            var lb = LocalBounds(go.transform);
            float along = fit == FitAxis.Height ? lb.size.y : fit == FitAxis.Width ? lb.size.x : Mathf.Max(lb.size.x, Mathf.Max(lb.size.y, lb.size.z));
            float s = size / Mathf.Max(along, 0.0001f);
            go.transform.localScale = Vector3.one * s;
            Vector3 c = go.transform.rotation * new Vector3(lb.center.x, 0f, lb.center.z) * s;
            go.transform.position = new Vector3(position.x - c.x, position.y - lb.min.y * s, position.z - c.z);

            if (collider)
            {
                if (size >= 0.5f)
                {
                    // Big furniture and playground pieces: collide with their real shape (a box around the
                    // whole model left invisible walls, e.g. above trampolines and under tables).
                    if (AssetImporter.GetAtPath(path) is ModelImporter mi && !mi.isReadable) { mi.isReadable = true; mi.SaveAndReimport(); }
                    foreach (var mf in go.GetComponentsInChildren<MeshFilter>())
                        if (mf.sharedMesh != null) mf.gameObject.AddComponent<MeshCollider>().sharedMesh = mf.sharedMesh;
                }
                else
                {
                    // Small props (some are picked up and thrown): a simple box.
                    var box = go.AddComponent<BoxCollider>();
                    box.center = lb.center;
                    box.size = lb.size;
                }
                // Furniture blocks the teacher but is never walked on (chairs are low enough to count as a step).
                var modifier = go.AddComponent<NavMeshModifier>();
                modifier.overrideArea = true;
                modifier.area = 1; // Not Walkable
            }
            foreach (var r in go.GetComponentsInChildren<Renderer>()) r.shadowCastingMode = ShadowCastingMode.Off;
            GameObjectUtility.SetStaticEditorFlags(go, StaticEditorFlags.BatchingStatic | StaticEditorFlags.OccluderStatic | StaticEditorFlags.OccludeeStatic);
            return go;
        }

        static float WorldTop(GameObject go)
        {
            float top = float.MinValue;
            foreach (var r in go.GetComponentsInChildren<Renderer>()) top = Mathf.Max(top, r.bounds.max.y);
            return top;
        }

        static Bounds LocalBounds(Transform root)
        {
            var bounds = new Bounds();
            bool first = true;
            foreach (var mf in root.GetComponentsInChildren<MeshFilter>())
            {
                var mb = mf.sharedMesh.bounds;
                for (int i = 0; i < 8; i++)
                {
                    var corner = new Vector3(
                        (i & 1) == 0 ? mb.min.x : mb.max.x,
                        (i & 2) == 0 ? mb.min.y : mb.max.y,
                        (i & 4) == 0 ? mb.min.z : mb.max.z);
                    var p = root.InverseTransformPoint(mf.transform.TransformPoint(corner));
                    if (first) { bounds = new Bounds(p, Vector3.zero); first = false; }
                    else bounds.Encapsulate(p);
                }
            }
            return bounds;
        }

        static GameObject Prim(PrimitiveType type, string name, Transform parent, Vector3 localPosition, Vector3 localScale, Material material)
        {
            var go = GameObject.CreatePrimitive(type);
            go.name = name;
            if (parent != null) go.transform.SetParent(parent, false);
            go.transform.localPosition = localPosition;
            go.transform.localScale = localScale;
            var r = go.GetComponent<Renderer>();
            r.sharedMaterial = material;
            r.shadowCastingMode = ShadowCastingMode.Off;
            return go;
        }

        static TextMeshPro Text(string name, Transform parent, Vector3 localPosition, string content, float fontSize, Vector2 area)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPosition;
            var tmp = go.AddComponent<TextMeshPro>();
            tmp.font = Font();
            tmp.text = content;
            tmp.fontSize = fontSize;
            tmp.alignment = TextAlignmentOptions.Center;
            tmp.textWrappingMode = TextWrappingModes.Normal;
            tmp.rectTransform.sizeDelta = area;
            tmp.color = Color.white;
            tmp.sortingOrder = 5; // after panels, sprites and gas clouds
            return tmp;
        }

        static void SetLayerRecursive(GameObject go, int layer)
        {
            go.layer = layer;
            foreach (Transform child in go.transform) SetLayerRecursive(child.gameObject, layer);
        }
    }
}
