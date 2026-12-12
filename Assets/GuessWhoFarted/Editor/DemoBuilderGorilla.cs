using System.Collections.Generic;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;
using UnityEngine.Animations.Rigging;
using UnityEngine.InputSystem;
using UnityEngine.Rendering;

namespace GuessWhoFarted.EditorTools
{
    /// <summary>
    /// The player's own body: a humanised gorilla ("Yeti" by Quaternius, CC0, recoloured), with
    /// arms that reach for the controllers (Unity Animation Rigging, Two Bone IK), fingers that follow
    /// trigger and grip, and locker cosmetics from Poly Pizza.
    /// </summary>
    public static partial class DemoBuilder
    {
        const string GorillaFbx = "Assets/ThirdParty/PolyPizza/Characters/Gorilla.fbx";
        // Same model with longer arms (made by gorilla.py), for the teacher.
        const string GorillaTeacherFbx = "Assets/ThirdParty/PolyPizza/Characters/GorillaTeacher.fbx";
        const string CosmeticsDir = "Assets/ThirdParty/PolyPizza/Cosmetics/";
        const float GorillaHeight = 1.45f;

        struct CosmeticSpec
        {
            public string label, file;
            public float width;  // compared with the head's width
            public float yaw;    // turn so the front faces forward
            public float sink;   // how far it goes down onto the head, compared with the head's height
            public CosmeticSpec(string label, string file, float width, float yaw, float sink = 0f)
            { this.label = label; this.file = file; this.width = width; this.yaw = yaw; this.sink = sink; }
        }

        static readonly CosmeticSpec[] Hats =
        {
            new CosmeticSpec("Top hat", "tophat_jeremy", 0.75f, 0f, 0.12f),
            new CosmeticSpec("Cowboy hat", "cowboy_google", 1.25f, 0f, 0.18f),
            new CosmeticSpec("Crown", "crown", 0.7f, 0f, 0.12f),
            new CosmeticSpec("Cap", "cap_google", 0.95f, 0f, 0.28f),
            new CosmeticSpec("Propeller hat", "propeller", 0.95f, 0f, 0.28f),
            new CosmeticSpec("Santa hat", "santa", 1.0f, 0f, 0.3f),
            new CosmeticSpec("Viking helmet", "viking", 1.35f, 0f, 0.32f),
            new CosmeticSpec("Wizard hat", "wizard", 1.2f, 0f, 0.15f),
            new CosmeticSpec("Beanie", "beanie", 0.95f, 0f, 0.35f),
            new CosmeticSpec("Headphones", "headphones_toastie", 1.15f, 90f, 0.75f),
        };

        static readonly CosmeticSpec[] GlassesList =
        {
            new CosmeticSpec("Sunglasses", "sunglasses_jeremy", 0.85f, 0f),
            new CosmeticSpec("Heart glasses", "heartglasses", 0.85f, 90f),
            new CosmeticSpec("Party glasses", "partyglasses", 0.85f, 0f),
        };

        static readonly CosmeticSpec[] Backpacks =
        {
            new CosmeticSpec("Green", "backpack_jeremy", 0.75f, 180f),
            new CosmeticSpec("Hiking", "backpack_alex", 0.75f, 180f),
            new CosmeticSpec("Leather", "backpack_q1", 0.8f, 180f),
            new CosmeticSpec("Brown", "backpack_toastie", 0.75f, 180f),
        };

        static void ConfigureGorillaImport()
        {
            ConfigureGorillaImport(GorillaFbx);
            ConfigureGorillaImport(GorillaTeacherFbx);
        }

        static void ConfigureGorillaImport(string fbx)
        {
            var importer = (ModelImporter)AssetImporter.GetAtPath(fbx);
            if (importer == null) { Debug.LogError("Missing " + fbx); return; }
            bool dirty = false;
            // No constant scale curves, so the "long arms" option can scale the upper arm bones.
            if (!importer.removeConstantScaleCurves) { importer.removeConstantScaleCurves = true; dirty = true; }
            if (importer.animationType != ModelImporterAnimationType.Generic)
            {
                importer.animationType = ModelImporterAnimationType.Generic;
                importer.avatarSetup = ModelImporterAvatarSetup.CreateFromThisModel;
                dirty = true;
            }
            // Use every take in the file (Idle, Walk, Punch, Wave...). Idle and Walk loop.
            var clips = importer.defaultClipAnimations;
            if (importer.clipAnimations.Length != clips.Length) dirty = true;
            foreach (var c in clips)
                c.loopTime = c.name.Contains("Idle") || c.name.Contains("Walk") || c.name.Contains("Run");
            if (dirty)
            {
                importer.clipAnimations = clips;
                importer.SaveAndReimport();
            }
        }

        static AnimationClip GorillaClip(string part, string fbx = GorillaFbx)
        {
            foreach (var a in AssetDatabase.LoadAllAssetsAtPath(fbx))
                if (a is AnimationClip clip && !clip.name.StartsWith("__preview") && clip.name.Contains(part)) return clip;
            Debug.LogError("Missing gorilla clip " + part);
            return null;
        }

        static RuntimeAnimatorController GorillaController(bool teacher = false)
        {
            string path = teacher ? $"{Gen}/GorillaTeacherIdle.controller" : $"{Gen}/Gorilla.controller";
            AssetDatabase.DeleteAsset(path);
            return AnimatorController.CreateAnimatorControllerAtPathWithClip(path, GorillaClip("|Idle_", teacher ? GorillaTeacherFbx : GorillaFbx));
        }

        /// <summary>Bot teacher: same parameters as the old teacher controller (Speed, Working, Hit).</summary>
        static RuntimeAnimatorController GorillaTeacherController()
        {
            string path = $"{Gen}/GorillaTeacher.controller";
            AssetDatabase.DeleteAsset(path);
            var ctrl = AnimatorController.CreateAnimatorControllerAtPath(path);
            ctrl.AddParameter("Speed", AnimatorControllerParameterType.Float);
            ctrl.AddParameter("Working", AnimatorControllerParameterType.Bool);
            ctrl.AddParameter("Hit", AnimatorControllerParameterType.Trigger);
            var sm = ctrl.layers[0].stateMachine;
            var idle = sm.AddState("Idle"); idle.motion = GorillaClip("|Idle_", GorillaTeacherFbx);
            var walk = sm.AddState("Walk"); walk.motion = GorillaClip("|Walk_", GorillaTeacherFbx);
            var work = sm.AddState("Work"); work.motion = GorillaClip("|Yes_", GorillaTeacherFbx);
            var hit = sm.AddState("Hit"); hit.motion = GorillaClip("|Punch_", GorillaTeacherFbx);
            sm.defaultState = idle;
            void T(AnimatorState a, AnimatorState b, AnimatorConditionMode mode, float threshold, string param)
            {
                var t = a.AddTransition(b);
                t.hasExitTime = false;
                t.duration = 0.15f;
                t.AddCondition(mode, threshold, param);
            }
            T(idle, walk, AnimatorConditionMode.Greater, 0.1f, "Speed");
            T(walk, idle, AnimatorConditionMode.Less, 0.1f, "Speed");
            T(idle, work, AnimatorConditionMode.If, 0f, "Working");
            T(work, idle, AnimatorConditionMode.IfNot, 0f, "Working");
            var toHit = sm.AddAnyStateTransition(hit);
            toHit.hasExitTime = false;
            toHit.duration = 0.05f;
            toHit.canTransitionToSelf = false;
            toHit.AddCondition(AnimatorConditionMode.If, 0f, "Hit");
            var back = hit.AddTransition(idle);
            back.hasExitTime = true;
            back.exitTime = 0.9f;
            back.duration = 0.1f;
            return ctrl;
        }

        static Material TintedCopy(Material source, string name, Color color)
        {
            string path = $"{Gen}/M_{name}.mat";
            var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (mat == null) { mat = new Material(source); AssetDatabase.CreateAsset(mat, path); }
            else mat.CopyPropertiesFromMaterial(source);
            mat.SetColor("_BaseColor", color);
            EditorUtility.SetDirty(mat);
            return mat;
        }

        class GorillaParts
        {
            public GameObject root, inst;
            public SkinnedMeshRenderer smr;
            public Vector3 eyes, headMin, headMax;
            public float k;
            public float HeadWidth => headMax.x - headMin.x;
            public float HeadHeight => headMax.y - headMin.y;
            public float CenterX => (headMin.x + headMax.x) / 2f;
            public float CenterZ => (headMin.z + headMax.z) / 2f;
        }

        /// <summary>The gorilla model, scaled, animated, tinted, with its head measured (eyes, top, width).</summary>
        static GorillaParts GorillaModel(Transform parent, string name, float height, RuntimeAnimatorController controller, Color? fur, string furName, string fbx = GorillaFbx)
        {
            var root = new GameObject(name);
            root.transform.SetParent(parent, false);
            var asset = AssetDatabase.LoadAssetAtPath<GameObject>(fbx);
            var inst = (GameObject)PrefabUtility.InstantiatePrefab(asset, root.transform);
            inst.name = "Model";
            float k = height / Mathf.Max(MeasureHeight(inst), 0.01f);
            inst.transform.localScale = Vector3.one * k;

            var animator = inst.GetComponent<Animator>();
            if (animator == null) animator = inst.AddComponent<Animator>();
            animator.runtimeAnimatorController = controller;
            animator.cullingMode = AnimatorCullingMode.AlwaysAnimate;
            animator.applyRootMotion = false;

            var smr = inst.GetComponentInChildren<SkinnedMeshRenderer>();
            smr.shadowCastingMode = ShadowCastingMode.Off;
            smr.updateWhenOffscreen = true;
            if (fur.HasValue)
            {
                var mats = smr.sharedMaterials;
                for (int i = 0; i < mats.Length; i++)
                    if (mats[i] != null && mats[i].name.Contains("Fur")) mats[i] = TintedCopy(mats[i], "Gorilla_Fur_" + furName, fur.Value);
                smr.sharedMaterials = mats;
            }

            // Measure the head before any mesh is cut: eyes, top and width.
            Physics.SyncTransforms();
            var baked = new Mesh();
            smr.BakeMesh(baked, true);
            var verts = baked.vertices;
            var weights = smr.sharedMesh.boneWeights;
            int headIndex = System.Array.FindIndex(smr.bones, b => b != null && b.name == "Head");
            Vector3 headMin = Vector3.positiveInfinity, headMax = Vector3.negativeInfinity, eyeSum = Vector3.zero;
            int eyeCount = 0;
            var eyeVerts = new HashSet<int>();
            for (int sub = 0; sub < smr.sharedMesh.subMeshCount && sub < smr.sharedMaterials.Length; sub++)
                if (smr.sharedMaterials[sub] != null && smr.sharedMaterials[sub].name.Contains("Eye_White"))
                    foreach (int t in smr.sharedMesh.GetTriangles(sub)) eyeVerts.Add(t);
            for (int v = 0; v < verts.Length; v++)
            {
                var w = smr.transform.TransformPoint(verts[v]);
                if (weights[v].boneIndex0 == headIndex && weights[v].weight0 > 0.5f) { headMin = Vector3.Min(headMin, w); headMax = Vector3.Max(headMax, w); }
                if (eyeVerts.Contains(v)) { eyeSum += w; eyeCount++; }
            }
            Object.DestroyImmediate(baked);
            Vector3 eyes = eyeCount > 0 ? eyeSum / eyeCount : new Vector3(0f, headMin.y + (headMax.y - headMin.y) * 0.5f, headMax.z);
            return new GorillaParts { root = root, inst = inst, smr = smr, eyes = eyes, headMin = headMin, headMax = headMax, k = k };
        }

        static string[] LegBones(SkinnedMeshRenderer smr)
        {
            var legs = new List<string>();
            foreach (var b in smr.bones)
                if (b != null && (b.name.StartsWith("UpperLeg") || b.name.StartsWith("LowerLeg") || b.name.StartsWith("Foot"))) legs.Add(b.name);
            return legs.ToArray();
        }

        /// <summary>The player's gorilla body for one role (student or teacher), hanging under the head.</summary>
        static GameObject GorillaBodyFor(Transform rig, Transform head, string name, Transform leftHand, Transform rightHand, bool teacher)
        {
            var g = GorillaModel(rig, name, GorillaHeight, GorillaController(teacher), teacher ? new Color(0.16f, 0.16f, 0.17f) : (Color?)null, "Silverback", teacher ? GorillaTeacherFbx : GorillaFbx);
            var root = g.root; var inst = g.inst; var smr = g.smr; float k = g.k;
            Vector3 eyes = g.eyes, headMin = g.headMin, headMax = g.headMax;
            Vector3 rootPos = root.transform.position;
            float headWidth = g.HeadWidth, headHeight = g.HeadHeight;

            // Legs off (Gorilla Tag style). The head becomes its own mesh, drawn only in mirrors.
            var legBones = new List<string>(LegBones(smr));
            var notHead = new List<string>();
            foreach (var b in smr.bones) if (b != null && b.name != "Head") notHead.Add(b.name);
            var headGo = new GameObject("GorillaHead") { layer = PlayerHeadLayer };
            headGo.transform.SetParent(smr.transform.parent, false);
            headGo.transform.localPosition = smr.transform.localPosition;
            headGo.transform.localRotation = smr.transform.localRotation;
            headGo.transform.localScale = smr.transform.localScale;
            var headSmr = headGo.AddComponent<SkinnedMeshRenderer>();
            headSmr.sharedMesh = StrippedMesh(smr, notHead.ToArray(), teacher ? "gorilla_teacher_head" : "gorilla_head");
            headSmr.bones = smr.bones;
            headSmr.rootBone = smr.rootBone;
            headSmr.sharedMaterials = smr.sharedMaterials;
            headSmr.localBounds = smr.localBounds;
            headSmr.updateWhenOffscreen = true;
            headSmr.shadowCastingMode = ShadowCastingMode.Off;
            legBones.Add("Head");
            smr.sharedMesh = StrippedMesh(smr, legBones.ToArray(), teacher ? "gorilla_teacher_body" : "gorilla_body");

            var follow = root.AddComponent<AvatarBody>();
            follow.head = head;
            follow.eyeHeight = eyes.y - rootPos.y;
            follow.backOffset = eyes.z - rootPos.z;

            // Arms: Two Bone IK from Unity's Animation Rigging package.
            var rigBuilder = inst.AddComponent<RigBuilder>();
            var ikRoot = new GameObject("IK");
            ikRoot.transform.SetParent(inst.transform, false);
            var ikRig = ikRoot.AddComponent<Rig>();
            rigBuilder.layers.Add(new RigLayer(ikRig, true));
            var hands = root.AddComponent<GorillaHands>();
            hands.left = ArmIK(inst.transform, ikRoot.transform, "L", true, leftHand, k);
            hands.right = ArmIK(inst.transform, ikRoot.transform, "R", false, rightHand, k);

            SetLayerRecursive(root, PlayerLayer);
            headGo.layer = PlayerHeadLayer;
            // Index fingertips press buttons (XR Interaction Toolkit poke).
            FingertipPoke(FindDeep(inst.transform, "Index3.L"), FindDeep(inst.transform, "Index2.L"), true);
            FingertipPoke(FindDeep(inst.transform, "Index3.R"), FindDeep(inst.transform, "Index2.R"), false);

            // Locker cosmetics: hats and glasses on the head bone (mirror only), backpack on the back.
            var headBone = FindDeep(inst.transform, "Head");
            var torso = FindDeep(inst.transform, "Torso");
            var cosmetics = root.AddComponent<PlayerCosmetics>();
            cosmetics.furRenderers = new Renderer[] { smr, headSmr };
            cosmetics.furMaterialIndex = System.Array.FindIndex(smr.sharedMaterials, m => m != null && m.name.Contains("Fur"));
            float centerX = (headMin.x + headMax.x) / 2f, centerZ = (headMin.z + headMax.z) / 2f;
            cosmetics.hats = Cosmetics(Hats, headBone, PlayerHeadLayer, s =>
                new Vector3(centerX, headMax.y - s.sink * headHeight, centerZ), headWidth);
            cosmetics.glasses = Cosmetics(GlassesList, headBone, PlayerHeadLayer, s =>
                new Vector3(centerX, eyes.y - headHeight * 0.1f, headMax.z + headHeight * 0.02f), headWidth, frontAtAnchor: true);
            float backZ = BackOfBody(smr, torso.position.y);
            cosmetics.backpacks = Cosmetics(Backpacks, torso, PlayerLayer, s =>
                new Vector3(centerX, torso.position.y - headHeight * 0.35f, backZ + 0.02f), headWidth);
            if (teacher)
            {
                // Teachers always wear a bow tie ("Bowtie" by jeremy, CC-BY 3.0).
                var neck = FindDeep(inst.transform, "Neck");
                var tie = PlaceModel(CosmeticsDir + "bowtie.fbx", neck, Vector3.zero, 0f, 1f, FitAxis.Width, false);
                FitWidth(tie, headWidth * 0.55f);
                NotStatic(tie);
                tie.transform.position = new Vector3(centerX, headMin.y - headHeight * 0.08f, headMax.z - headHeight * 0.3f);
                SetLayerRecursive(tie, PlayerLayer);
            }
            return root;
        }

        static GorillaHands.Hand ArmIK(Transform model, Transform ikRoot, string side, bool isLeft, Transform follow, float k)
        {
            var upper = FindDeep(model, "UpperArm." + side);
            var lower = FindDeep(model, "LowerArm." + side);
            var go = new GameObject("Arm IK " + side);
            go.transform.SetParent(ikRoot, false);
            var target = new GameObject("Target").transform;
            target.SetParent(go.transform, false);
            target.position = FindDeep(model, "Middle1." + side).position;
            var hint = new GameObject("Hint").transform;
            hint.SetParent(go.transform, false);
            // Elbows point out, down and back.
            hint.position = lower.position + new Vector3(isLeft ? -0.15f : 0.15f, -0.1f, -0.35f);
            var ik = go.AddComponent<TwoBoneIKConstraint>();
            ik.data.root = upper;
            ik.data.mid = lower;
            ik.data.tip = FindDeep(model, "Middle1." + side);
            ik.data.target = target;
            ik.data.hint = hint;
            ik.data.targetPositionWeight = 1f;
            ik.data.targetRotationWeight = 0f;
            ik.data.hintWeight = 1f;
            ik.weight = 1f;

            string hand = isLeft ? "LeftHand" : "RightHand";
            return new GorillaHands.Hand
            {
                isLeft = isLeft,
                follow = follow,
                ikTarget = target,
                upperArm = upper,
                index1 = FindDeep(model, "Index1." + side), index2 = FindDeep(model, "Index2." + side), index3 = FindDeep(model, "Index3." + side),
                middle1 = FindDeep(model, "Middle1." + side), middle2 = FindDeep(model, "Middle2." + side), middle3 = FindDeep(model, "Middle3." + side),
                pinky1 = FindDeep(model, "Pinky1." + side), pinky2 = FindDeep(model, "Pinky2." + side), pinky3 = FindDeep(model, "Pinky3." + side),
                thumb1 = FindDeep(model, "Thumb1." + side), thumb2 = FindDeep(model, "Thumb2." + side),
                trigger = Action(hand + " Trigger Value", InputActionType.Value, $"<XRController>{{{hand}}}/trigger"),
                grip = Action(hand + " Grip Value", InputActionType.Value, $"<XRController>{{{hand}}}/grip"),
            };
        }

        /// <summary>Things that move with the player must not be static (static batching would freeze them in place).</summary>
        static void NotStatic(GameObject go)
        {
            foreach (var t in go.GetComponentsInChildren<Transform>(true)) GameObjectUtility.SetStaticEditorFlags(t.gameObject, 0);
        }

        static float BackOfBody(SkinnedMeshRenderer smr, float atHeight)
        {
            var baked = new Mesh();
            smr.BakeMesh(baked, true);
            float back = float.MaxValue;
            foreach (var v in baked.vertices)
            {
                var w = smr.transform.TransformPoint(v);
                if (Mathf.Abs(w.y - atHeight) < 0.15f && Mathf.Abs(w.x - smr.transform.position.x) < 0.2f) back = Mathf.Min(back, w.z);
            }
            Object.DestroyImmediate(baked);
            return back == float.MaxValue ? smr.bounds.min.z : back;
        }

        static void FitWidth(GameObject go, float width)
        {
            var b = LocalBounds(go.transform);
            float w = Mathf.Max(b.size.x * go.transform.lossyScale.x, 0.0001f);
            go.transform.localScale *= width / w;
        }

        static PlayerCosmetics.Item[] Cosmetics(CosmeticSpec[] specs, Transform bone, int layer, System.Func<CosmeticSpec, Vector3> place, float headWidth, bool frontAtAnchor = false)
        {
            var items = new PlayerCosmetics.Item[specs.Length];
            for (int i = 0; i < specs.Length; i++)
            {
                var s = specs[i];
                var anchor = new GameObject(s.label);
                anchor.transform.SetParent(bone, false);
                anchor.transform.SetPositionAndRotation(place(s), Quaternion.Euler(0f, s.yaw, 0f));
                anchor.transform.localScale = Vector3.one;
                var model = PlaceModel(CosmeticsDir + s.file + ".fbx", anchor.transform, anchor.transform.position, 0f, 1f, FitAxis.Width, false);
                if (model != null)
                {
                    model.transform.SetParent(anchor.transform, true);
                    model.transform.localRotation = Quaternion.identity;
                    model.transform.localPosition = Vector3.zero;
                    // Scale so the item is as wide as asked, whatever the bone's scale.
                    var b = LocalBounds(model.transform);
                    float worldWidth = Mathf.Max(b.size.x, b.size.z) * model.transform.lossyScale.x;
                    model.transform.localScale *= headWidth * s.width / Mathf.Max(worldWidth, 0.0001f);
                    foreach (var r in model.GetComponentsInChildren<Renderer>()) r.shadowCastingMode = ShadowCastingMode.Off;
                    NotStatic(model);
                    if (frontAtAnchor)
                    {
                        // Glasses: the lenses (front) sit at the anchor, the arms go back over the head.
                        float front = float.MinValue;
                        foreach (var r in model.GetComponentsInChildren<Renderer>()) front = Mathf.Max(front, r.bounds.max.z);
                        model.transform.position -= Vector3.forward * (front - anchor.transform.position.z);
                    }
                }
                SetLayerRecursive(anchor, layer);
                anchor.SetActive(false);
                items[i] = new PlayerCosmetics.Item { name = s.label, model = anchor };
            }
            return items;
        }

        /// <summary>A bot gorilla (student or teacher): whole head, no legs, fixed outfit.</summary>
        static GameObject GorillaBot(string name, float height, RuntimeAnimatorController controller, Color fur, string hat, string glasses, string backpack, bool teacher)
        {
            var g = GorillaModel(null, name, height, controller, fur, name.Replace(" ", ""), teacher ? GorillaTeacherFbx : GorillaFbx);
            var root = g.root; var inst = g.inst; var smr = g.smr;
            inst.GetComponent<Animator>().cullingMode = AnimatorCullingMode.CullUpdateTransforms;
            smr.sharedMesh = StrippedMesh(smr, LegBones(smr), teacher ? "gorilla_teacher_legless" : "gorilla_legless");

            var headBone = FindDeep(inst.transform, "Head");
            var torso = FindDeep(inst.transform, "Torso");
            float headWidth = g.HeadWidth, headHeight = g.HeadHeight;
            GameObject Wear(string file, Transform bone, Vector3 at, float width, float yaw, bool front)
            {
                var spec = new CosmeticSpec(file, file, width, yaw);
                var item = Cosmetics(new[] { spec }, bone, 0, s => at, headWidth, front)[0];
                item.model.SetActive(true);
                return item.model;
            }
            if (hat != null)
            {
                var spec = System.Array.Find(Hats, h => h.file == hat);
                Wear(hat, headBone, new Vector3(g.CenterX, g.headMax.y - spec.sink * headHeight, g.CenterZ), spec.width, spec.yaw, false);
            }
            if (glasses != null)
            {
                var spec = System.Array.Find(GlassesList, h => h.file == glasses);
                Wear(glasses, headBone, new Vector3(g.CenterX, g.eyes.y - headHeight * 0.1f, g.headMax.z + headHeight * 0.02f), spec.width, spec.yaw, true);
            }
            if (backpack != null)
            {
                var spec = System.Array.Find(Backpacks, h => h.file == backpack);
                float backZ = BackOfBody(smr, torso.position.y);
                Wear(backpack, torso, new Vector3(g.CenterX, torso.position.y - headHeight * 0.35f, backZ + 0.02f), spec.width, spec.yaw, false);
            }
            if (teacher)
            {
                var neck = FindDeep(inst.transform, "Neck");
                var tie = PlaceModel(CosmeticsDir + "bowtie.fbx", neck, Vector3.zero, 0f, 1f, FitAxis.Width, false);
                FitWidth(tie, headWidth * 0.55f);
                NotStatic(tie);
                tie.transform.position = new Vector3(g.CenterX, g.headMin.y - headHeight * 0.08f, g.headMax.z - headHeight * 0.3f);

                // Ruler in the right hand (the hand is where the finger roots start).
                var hand = FindDeep(inst.transform, "Middle1.R");
                var ruler = AlongZ(RulerModel, root.transform, "Ruler", 0.6f, Vector3.zero, Quaternion.identity, Quaternion.Euler(0f, -90f, 0f));
                ruler.transform.position = hand.position;
                ruler.transform.rotation = Quaternion.LookRotation(root.transform.forward + Vector3.down * 0.3f, Vector3.up);
                ruler.transform.SetParent(hand, true);
            }

            var col = root.AddComponent<CapsuleCollider>(); // the teacher's ruler hits this
            col.radius = 0.3f;
            col.height = height;
            col.center = new Vector3(0f, height / 2f, 0f);
            SetLayerRecursive(root, NpcLayer);
            return root;
        }

        /// <summary>Lowers a legless gorilla so its hips rest at the root (for sitting on a chair).</summary>
        static void SitOnRoot(GameObject bot)
        {
            var hips = FindDeep(bot.transform, "Hips");
            var model = bot.transform.Find("Model");
            Physics.SyncTransforms();
            model.position += Vector3.down * (hips.position.y - bot.transform.position.y);
        }
    }
}
