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
    /// The player's body made from esti's own gorilla model (Models/EstiGorilla). The textures that came
    /// with it were replaced by our own face, fur and chest; bones were renamed for Unity.
    /// Arms reach for the controllers with Two Bone IK (Animation Rigging); the wrist turns the hand.
    /// </summary>
    public static partial class DemoBuilder
    {
        const string EstiGorillaDir = "Assets/GuessWhoFarted/Models/EstiGorilla/";
        const string EstiGorillaFbx = EstiGorillaDir + "EstiGorilla.fbx";
        const float EstiGorillaScale = 0.95f;
        // The body sits this much further back than the eyes, so the chest and shoulders take up less of your view.
        const float EstiBodyBack = 0.07f;
        static readonly Color EstiFurStudent = new Color(0.45f, 0.3f, 0.2f);
        static readonly Color EstiFurTeacher = new Color(0.36f, 0.36f, 0.38f);

        static void ConfigureEstiGorillaImport()
        {
            var importer = (ModelImporter)AssetImporter.GetAtPath(EstiGorillaFbx);
            if (importer == null) { Debug.LogError("Missing " + EstiGorillaFbx); return; }
            if (importer.animationType == ModelImporterAnimationType.Generic && !importer.importAnimation &&
                importer.materialImportMode == ModelImporterMaterialImportMode.None) return;
            importer.animationType = ModelImporterAnimationType.Generic;
            importer.avatarSetup = ModelImporterAvatarSetup.CreateFromThisModel;
            importer.importAnimation = false;
            importer.materialImportMode = ModelImporterMaterialImportMode.None;
            importer.SaveAndReimport();
        }

        static Material EstiMaterial(string name, string texture, Color color)
        {
            string path = $"{Gen}/M_{name}.mat";
            var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            var shader = Shader.Find("Universal Render Pipeline/Simple Lit");
            if (mat == null) { mat = new Material(shader); AssetDatabase.CreateAsset(mat, path); }
            mat.shader = shader;
            mat.SetTexture("_BaseMap", AssetDatabase.LoadAssetAtPath<Texture2D>(EstiGorillaDir + texture));
            mat.SetColor("_BaseColor", color);
            mat.SetFloat("_Smoothness", 0.05f);
            EditorUtility.SetDirty(mat);
            return mat;
        }

        static RuntimeAnimatorController EmptyController()
        {
            // Animation Rigging needs an Animator; this body has no animation of its own.
            string path = $"{Gen}/EstiGorilla.controller";
            var existing = AssetDatabase.LoadAssetAtPath<AnimatorController>(path);
            if (existing != null) return existing;
            var ctrl = AnimatorController.CreateAnimatorControllerAtPath(path);
            ctrl.layers[0].stateMachine.AddState("Still");
            return ctrl;
        }

        /// <summary>The player's gorilla body (esti's model) for one role, hanging under the head.</summary>
        static GameObject EstiGorillaBodyFor(Transform rig, Transform head, string name, Transform leftHand, Transform rightHand, bool teacher)
        {
            ConfigureEstiGorillaImport();
            var root = new GameObject(name);
            root.transform.SetParent(rig, false);
            var inst = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(EstiGorillaFbx), root.transform);
            inst.name = "Model";
            inst.transform.localScale = Vector3.one * EstiGorillaScale;

            var smr = inst.GetComponentInChildren<SkinnedMeshRenderer>();
            var repairedSkin = RepairEstiSkin(smr);
            smr.sharedMesh = repairedSkin;
            smr.shadowCastingMode = ShadowCastingMode.Off;
            smr.updateWhenOffscreen = true;
            var slots = new Material[smr.sharedMesh.subMeshCount];
            // Find the parts by size: fur is most of the model, the face is 40 faces, the chest patch 14.
            var order = new List<int>();
            for (int i = 0; i < slots.Length; i++) order.Add(i);
            order.Sort((a, b) => smr.sharedMesh.GetTriangles(b).Length.CompareTo(smr.sharedMesh.GetTriangles(a).Length));
            int furSlot = order[0], faceSlot = order[1], chestSlot = order[2];
            slots[faceSlot] = EstiMaterial("EstiGorilla_Face", "monke_face.png", Color.white);
            slots[chestSlot] = EstiMaterial("EstiGorilla_Chest", "monke_chest.png", new Color(0.86f, 0.76f, 0.63f));
            slots[furSlot] = EstiMaterial(teacher ? "EstiGorilla_Fur_Teacher" : "EstiGorilla_Fur", "monke_fur.png", teacher ? EstiFurTeacher : EstiFurStudent);
            smr.sharedMaterials = slots;

            var animator = inst.GetComponent<Animator>();
            if (animator == null) animator = inst.AddComponent<Animator>();
            animator.runtimeAnimatorController = EmptyController();
            animator.cullingMode = AnimatorCullingMode.AlwaysAnimate;
            animator.applyRootMotion = false;

            // Turn the model so the face looks forward (+Z of the root).
            Physics.SyncTransforms();
            var baked = new Mesh();
            smr.BakeMesh(baked, true);
            var verts = baked.vertices;
            var faceVerts = new HashSet<int>(smr.sharedMesh.GetTriangles(faceSlot));
            Vector3 all = Vector3.zero, face = Vector3.zero;
            for (int v = 0; v < verts.Length; v++)
            {
                var w = smr.transform.TransformPoint(verts[v]);
                all += w;
                if (faceVerts.Contains(v)) face += w;
            }
            all /= verts.Length; face /= faceVerts.Count;
            Vector3 dir = Vector3.ProjectOnPlane(face - all, Vector3.up);
            inst.transform.rotation = Quaternion.FromToRotation(dir.normalized, root.transform.forward) * inst.transform.rotation;
            Physics.SyncTransforms();

            // Measure the face and head after turning.
            smr.BakeMesh(baked, true);
            verts = baked.vertices;
            var weights = smr.sharedMesh.boneWeights;
            int headIndex = System.Array.FindIndex(smr.bones, b => b != null && b.name == "Head");
            Vector3 headMin = Vector3.positiveInfinity, headMax = Vector3.negativeInfinity;
            Vector3 faceMin = Vector3.positiveInfinity, faceMax = Vector3.negativeInfinity;
            for (int v = 0; v < verts.Length; v++)
            {
                var w = smr.transform.TransformPoint(verts[v]);
                if (weights[v].boneIndex0 == headIndex && weights[v].weight0 > 0.5f) { headMin = Vector3.Min(headMin, w); headMax = Vector3.Max(headMax, w); }
                if (faceVerts.Contains(v)) { faceMin = Vector3.Min(faceMin, w); faceMax = Vector3.Max(faceMax, w); }
            }
            Object.DestroyImmediate(baked);
            // The eyes are drawn 2/3 of the way up the face texture.
            var eyes = new Vector3((faceMin.x + faceMax.x) / 2f, faceMin.y + (faceMax.y - faceMin.y) * 0.67f, faceMax.z - 0.02f);
            float headWidth = headMax.x - headMin.x, headHeight = headMax.y - headMin.y;
            Vector3 rootPos = root.transform.position;

            // The head becomes its own mesh, drawn only in mirrors (so it doesn't block your view).
            var headBones = new[] { "Head" };
            var headGo = new GameObject("GorillaHead") { layer = PlayerHeadLayer };
            headGo.transform.SetParent(smr.transform.parent, false);
            headGo.transform.localPosition = smr.transform.localPosition;
            headGo.transform.localRotation = smr.transform.localRotation;
            headGo.transform.localScale = smr.transform.localScale;
            var headSmr = headGo.AddComponent<SkinnedMeshRenderer>();
            string meshName = teacher ? "esti_gorilla_teacher" : "esti_gorilla";
            headSmr.sharedMesh = StrippedMesh(smr, headBones, meshName + "_head", keepMajority: true);
            headSmr.bones = smr.bones;
            headSmr.rootBone = smr.rootBone;
            headSmr.sharedMaterials = smr.sharedMaterials;
            headSmr.localBounds = smr.localBounds;
            headSmr.updateWhenOffscreen = true;
            headSmr.shadowCastingMode = ShadowCastingMode.Off;
            smr.sharedMesh = StrippedMesh(smr, headBones, meshName + "_body", keepMajority: false);
            Object.DestroyImmediate(repairedSkin);

            var follow = root.AddComponent<AvatarBody>();
            follow.head = head;
            follow.eyeHeight = eyes.y - rootPos.y;
            follow.backOffset = eyes.z - rootPos.z + EstiBodyBack;

            // Arms: Two Bone IK (Unity Animation Rigging) from the shoulder to the wrist.
            var rigBuilder = inst.AddComponent<RigBuilder>();
            var ikRoot = new GameObject("IK");
            ikRoot.transform.SetParent(inst.transform, false);
            var ikRig = ikRoot.AddComponent<Rig>();
            rigBuilder.layers.Add(new RigLayer(ikRig, true));
            var hands = root.AddComponent<GorillaHands>();
            hands.handScale = 1f;
            hands.wristOffset = new Vector3(0f, -0.01f, -0.04f);
            hands.left = WristArmIK(inst.transform, ikRoot.transform, "L", true, leftHand);
            hands.right = WristArmIK(inst.transform, ikRoot.transform, "R", false, rightHand);

            SetLayerRecursive(root, PlayerLayer);
            headGo.layer = PlayerHeadLayer;
            FingertipPoke(FindDeep(inst.transform, "Index3.L"), FindDeep(inst.transform, "Index2.L"), true);
            FingertipPoke(FindDeep(inst.transform, "Index3.R"), FindDeep(inst.transform, "Index2.R"), false);

            // Locker: hats and glasses on the head (mirror only), backpack on the back, fur colour.
            var headBone = FindDeep(inst.transform, "Head");
            var torso = FindDeep(inst.transform, "Torso");
            var cosmetics = root.AddComponent<PlayerCosmetics>();
            cosmetics.furRenderers = new Renderer[] { smr, headSmr };
            cosmetics.furMaterialIndex = furSlot;
            float centerX = (headMin.x + headMax.x) / 2f, centerZ = (headMin.z + headMax.z) / 2f;
            cosmetics.hats = Cosmetics(Hats, headBone, PlayerHeadLayer, s =>
                new Vector3(centerX, headMax.y - s.sink * headHeight, centerZ), headWidth);
            cosmetics.glasses = Cosmetics(GlassesList, headBone, PlayerHeadLayer, s =>
                new Vector3(centerX, eyes.y, faceMax.z + headHeight * 0.02f), headWidth, frontAtAnchor: true);
            float chestY = (faceMin.y + torso.position.y) / 2f;
            float backZ = BackOfBody(smr, chestY);
            cosmetics.backpacks = Cosmetics(Backpacks, torso, PlayerLayer, s =>
                new Vector3(centerX, chestY - headHeight * 0.4f, backZ + 0.02f), headWidth);
            if (teacher)
            {
                // Teachers always wear a bow tie ("Bowtie" by jeremy, CC-BY 3.0), under the chin.
                var tie = PlaceModel(CosmeticsDir + "bowtie.fbx", torso, Vector3.zero, 0f, 1f, FitAxis.Width, false);
                FitWidth(tie, headWidth * 0.5f);
                NotStatic(tie);
                tie.transform.position = new Vector3(centerX, faceMin.y - headHeight * 0.05f, faceMax.z - headHeight * 0.12f);
                SetLayerRecursive(tie, PlayerLayer);
            }
            return root;
        }

        // The FBX assigns some torso and head vertices to finger bones. Rebind the body and
        // arms in the mesh's rest coordinates (X is left/right, Z is height in this FBX).
        static Mesh RepairEstiSkin(SkinnedMeshRenderer renderer)
        {
            var mesh = Object.Instantiate(renderer.sharedMesh);
            var vertices = mesh.vertices;
            var original = mesh.boneWeights;
            var binds = mesh.bindposes;
            var bones = renderer.bones;
            int Bone(string name) => System.Array.FindIndex(bones, bone => bone.name == name);
            Vector3 Joint(int index) => binds[index].inverse.MultiplyPoint3x4(Vector3.zero);
            int torso = Bone("Torso"), head = Bone("Head");
            int rightUpper = Bone("UpperArm.R"), leftUpper = Bone("UpperArm.L");
            int rightLower = Bone("LowerArm.R"), leftLower = Bone("LowerArm.L");
            int rightWrist = Bone("Wrist.R"), leftWrist = Bone("Wrist.L");
            float center = Joint(torso).x;
            var weights = new BoneWeight[vertices.Length];

            for (int i = 0; i < vertices.Length; i++)
            {
                Vector3 vertex = vertices[i];
                bool right = vertex.x >= center;
                int upper = right ? rightUpper : leftUpper;
                int lower = right ? rightLower : leftLower;
                int wrist = right ? rightWrist : leftWrist;
                float lateral = Mathf.Abs(vertex.x - center);
                float shoulder = Mathf.Abs(Joint(upper).x - center);

                if (vertex.z >= Joint(head).z && (lateral < shoulder || vertex.z > Joint(head).z + 0.0007f))
                {
                    weights[i] = BlendBones(head, head, 0f);
                    continue;
                }

                float arm = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(shoulder * 0.8f, shoulder * 1.25f, lateral));
                if (arm < 1f)
                {
                    weights[i] = BlendBones(torso, upper, arm);
                    continue;
                }
                // Away from the torso, blend through the elbow and wrist. At the hand keep
                // the imported finger assignment only if it belongs to this hand and is nearby.
                float wristZ = Joint(wrist).z;
                float elbowZ = Joint(lower).z;
                if (vertex.z > elbowZ - 0.00055f)
                {
                    float blend = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(elbowZ + 0.00055f, elbowZ - 0.00055f, vertex.z));
                    weights[i] = BlendBones(upper, lower, blend);
                    continue;
                }

                float wristBlend = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(wristZ + 0.00045f, wristZ - 0.00045f, vertex.z));
                int handBone = wrist;
                if (vertex.z < wristZ - 0.00045f)
                {
                    int oldBone = original[i].boneIndex0;
                    if (bones[oldBone].IsChildOf(bones[wrist]) && (vertex - Joint(oldBone)).sqrMagnitude < 0.0000014f)
                        handBone = oldBone;
                    else
                    {
                        float best = (vertex - Joint(wrist)).sqrMagnitude;
                        for (int bone = 0; bone < bones.Length; bone++)
                        {
                            if (!bones[bone].IsChildOf(bones[wrist])) continue;
                            float distance = (vertex - Joint(bone)).sqrMagnitude;
                            if (distance >= best) continue;
                            best = distance;
                            handBone = bone;
                        }
                    }
                }
                weights[i] = BlendBones(lower, handBone, wristBlend);
            }
            mesh.boneWeights = weights;
            return mesh;
        }

        static BoneWeight BlendBones(int first, int second, float blend)
        {
            return blend <= 0.5f
                ? new BoneWeight { boneIndex0 = first, weight0 = 1f - blend, boneIndex1 = second, weight1 = blend }
                : new BoneWeight { boneIndex0 = second, weight0 = blend, boneIndex1 = first, weight1 = 1f - blend };
        }

        static GorillaHands.Hand WristArmIK(Transform model, Transform ikRoot, string side, bool isLeft, Transform follow)
        {
            var upper = FindDeep(model, "UpperArm." + side);
            var lower = FindDeep(model, "LowerArm." + side);
            var wrist = FindDeep(model, "Wrist." + side);
            var go = new GameObject("Arm IK " + side);
            go.transform.SetParent(ikRoot, false);
            var target = new GameObject("Target").transform;
            target.SetParent(go.transform, false);
            target.position = wrist.position;
            var hint = new GameObject("Hint").transform;
            hint.SetParent(go.transform, false);
            // Elbows point out, down and back.
            hint.position = lower.position + new Vector3(isLeft ? -0.15f : 0.15f, -0.1f, -0.35f);
            var ik = go.AddComponent<TwoBoneIKConstraint>();
            ik.data.root = upper;
            ik.data.mid = lower;
            ik.data.tip = wrist;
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
                ikHint = hint,
                upperArm = upper,
                wrist = wrist,
                index1 = FindDeep(model, "Index." + side),
                index2 = FindDeep(model, "Index2." + side),
                index3 = FindDeep(model, "Index3." + side),
                pinky1 = FindDeep(model, "Pinky." + side),
                pinky2 = FindDeep(model, "Pinky2." + side),
                pinky3 = FindDeep(model, "Pinky3." + side),
                thumb1 = FindDeep(model, "Thumb." + side),
                thumb2 = FindDeep(model, "Thumb2." + side),
                trigger = Action(hand + " Trigger Value", InputActionType.Value, $"<XRController>{{{hand}}}/trigger"),
                grip = Action(hand + " Grip Value", InputActionType.Value, $"<XRController>{{{hand}}}/grip"),
            };
        }
    }
}
