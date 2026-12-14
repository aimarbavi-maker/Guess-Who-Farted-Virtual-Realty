using UnityEditor;
using UnityEngine;
using UnityEngine.Animations.Rigging;

namespace GuessWhoFarted.EditorTools
{
    public static partial class DemoBuilder
    {
        /// <summary>The player's sloth: eyes to bottom of the body = 0.5 m (v20, was 0.82). The body collider is 0.1 m shorter since v33.</summary>
        const float PlayerSlothScale = 0.62f;

        static GameObject SlothBodyFor(Transform rig, Transform head, string name, Transform leftHand, Transform rightHand)
        {
            var root = new GameObject(name);
            root.transform.SetParent(rig, false);
            var model = (GameObject)PrefabUtility.InstantiatePrefab(
                AssetDatabase.LoadAssetAtPath<GameObject>("Assets/GuessWhoFarted/Models/Sloth/Sloth.prefab"), root.transform);
            var animator = model.AddComponent<Animator>();
            animator.runtimeAnimatorController = EmptyController();
            animator.cullingMode = AnimatorCullingMode.AlwaysAnimate;
            var body = root.AddComponent<AvatarBody>();
            body.head = head;
            body.headBone = FindDeep(model.transform, "Head"); // the neck turns the head; the body follows only past a limit
            const float scale = PlayerSlothScale;
            body.eyeHeight = 0.53f * scale;
            body.backOffset = 0.39f * scale;

            var builder = model.AddComponent<RigBuilder>();
            var ik = new GameObject("IK").AddComponent<Rig>();
            ik.transform.SetParent(model.transform, false);
            builder.layers.Add(new RigLayer(ik, true));
            var hands = root.AddComponent<GorillaHands>();
            hands.handScale = 0.8f; // claws a little smaller (esti)
            hands.slothGrip = true;
            hands.wristOffset = new Vector3(0f, -0.01f, -0.055f);
            hands.fingerCurl = 39f;
            hands.restCurl = 0f;
            hands.left = WristArmIK(model.transform, ik.transform, "L", true, leftHand);
            hands.right = WristArmIK(model.transform, ik.transform, "R", false, rightHand);
            SetLayerRecursive(root, PlayerLayer);
            model.transform.Find("SlothHead").gameObject.layer = PlayerHeadLayer;
            foreach (var hand in new[] { hands.left, hands.right })
            {
                FingertipPoke(hand.index3, hand.index2, hand.isLeft);
                // The distal claw hooks back up instead of following the second knuckle.
                hand.index3.GetChild(0).localPosition = new Vector3(hand.isLeft ? .060f : -.060f, .049f, .0083f);
            }

            model.transform.localScale = Vector3.one * scale;

            // Golden crown ("Crown" from Poly Pizza, see its CREDITS), unlocked by the 5 lobby secrets.
            var headR = model.transform.Find("SlothHead").GetComponent<Renderer>();
            var headTop = headR.bounds;
            var crown = PlaceModel("Assets/ThirdParty/PolyPizza/Cosmetics/crown.fbx", root.transform,
                new Vector3(headTop.center.x, headTop.max.y - 0.07f, headTop.center.z), 0f, 0.16f, FitAxis.Width, false);
            if (crown != null)
            {
                crown.name = "Golden Crown";
                foreach (var r in crown.GetComponentsInChildren<Renderer>()) r.sharedMaterial = Mat("Gold", new Color(1f, 0.72f, 0.15f), smoothness: 0.8f, emissive: false);
                crown.transform.SetParent(body.headBone, true);
                SetLayerRecursive(crown, PlayerHeadLayer);
                crown.SetActive(false);
                root.AddComponent<GoldenCrown>().crown = crown;
            }

            // Wardrobe cosmetics (lobby buttons by the mirror). The crown is the secrets reward, not a free hat.
            var cosmetics = root.AddComponent<PlayerCosmetics>();
            var bodyR = model.transform.Find("SlothBody").GetComponent<Renderer>();
            cosmetics.furRenderers = new[] { bodyR, headR };
            cosmetics.furMaterialIndex = Mathf.Max(0, System.Array.FindIndex(bodyR.sharedMaterials, m => m != null && m.name.Contains("Fur")));
            float headWidth = headTop.size.x, headHeight = headTop.size.y;
            cosmetics.hats = Cosmetics(System.Array.FindAll(Hats, s => s.file != "crown"), body.headBone, PlayerHeadLayer, s =>
                new Vector3(headTop.center.x, headTop.max.y - 0.03f - s.sink * headHeight * 0.3f, headTop.center.z + headTop.size.z * 0.12f), headWidth);
            cosmetics.glasses = Cosmetics(GlassesList, body.headBone, PlayerHeadLayer, s =>
                new Vector3(headTop.center.x, headTop.center.y + headHeight * 0.04f, headTop.max.z + 0.01f), headWidth * 0.8f, frontAtAnchor: true);
            return root;
        }

        /// <summary>
        /// A bot sloth (student or teacher), the same model as the player. Arms move with IK through a
        /// <see cref="SlothPuppet"/>. The root is at the bottom of the body (on the seat or the floor).
        /// </summary>
        static GameObject SlothBot(string name, float scale, Color tint, bool teacher)
        {
            var root = new GameObject(name);
            var pivot = new GameObject("Model").transform; // kept on the floor by the teacher's AI
            pivot.SetParent(root.transform, false);
            var model = (GameObject)PrefabUtility.InstantiatePrefab(
                AssetDatabase.LoadAssetAtPath<GameObject>("Assets/GuessWhoFarted/Models/Sloth/Sloth.prefab"), pivot);
            var animator = model.AddComponent<Animator>();
            animator.runtimeAnimatorController = EmptyController();
            animator.cullingMode = AnimatorCullingMode.CullUpdateTransforms;

            // Each bot gets its own fur colour.
            string matPath = "Assets/GuessWhoFarted/Generated/SlothFur " + name + ".mat";
            var renderers = model.GetComponentsInChildren<SkinnedMeshRenderer>();
            var fur = new Material(renderers[0].sharedMaterials[0]) { name = "SlothFur " + name };
            fur.SetColor("_BaseColor", tint);
            AssetDatabase.DeleteAsset(matPath);
            AssetDatabase.CreateAsset(fur, matPath);
            foreach (var smr in renderers)
            {
                var mats = smr.sharedMaterials;
                mats[0] = fur;
                smr.sharedMaterials = mats;
                smr.updateWhenOffscreen = true;
            }

            // Arms: two-bone IK to targets the puppet moves; elbows out, down and back.
            var builder = model.AddComponent<RigBuilder>();
            var ik = new GameObject("IK").AddComponent<Rig>();
            ik.transform.SetParent(model.transform, false);
            builder.layers.Add(new RigLayer(ik, true));
            Transform Arm(string side, float x)
            {
                var go = new GameObject("Arm IK " + side);
                go.transform.SetParent(ik.transform, false);
                var target = new GameObject("Target " + side).transform;
                target.SetParent(root.transform, false);
                var wrist = FindDeep(model.transform, "Wrist." + side);
                target.position = wrist.position;
                var hint = new GameObject("ElbowHint." + side).transform;
                hint.SetParent(model.transform, false);
                hint.localPosition = new Vector3(x * 0.75f, -0.4f, 0.05f); // elbows out and down, like resting on a desk
                var c = go.AddComponent<TwoBoneIKConstraint>();
                c.data.root = FindDeep(model.transform, "UpperArm." + side);
                c.data.mid = FindDeep(model.transform, "LowerArm." + side);
                c.data.tip = wrist;
                c.data.target = target;
                c.data.hint = hint;
                c.data.targetPositionWeight = 1f;
                c.data.targetRotationWeight = 0f;
                c.data.hintWeight = 1f;
                c.weight = 1f;
                return target;
            }
            var puppet = root.AddComponent<SlothPuppet>();
            puppet.model = model.transform;
            puppet.leftTarget = Arm("L", -1f);
            puppet.rightTarget = Arm("R", 1f);
            if (teacher)
            {
                puppet.leftRest = new Vector3(-0.36f, -0.3f, 0.18f);
                puppet.rightRest = new Vector3(0.3f, -0.2f, 0.32f); // holds the ruler a little forward
            }
            else
            {
                // On the desk in front.
                puppet.leftRest = new Vector3(-0.2f, -0.06f, 0.46f);
                puppet.rightRest = new Vector3(0.2f, -0.06f, 0.46f);
            }

            if (teacher)
            {
                // Ruler held in the right claw, pointing forward and a little down.
                var hand = FindDeep(model.transform, "Wrist." + "R");
                var ruler = AlongZ(RulerModel, root.transform, "Ruler", 0.6f, Vector3.zero, Quaternion.identity, Quaternion.Euler(0f, -90f, 0f));
                ruler.transform.position = hand.position + model.transform.forward * 0.05f;
                ruler.transform.rotation = Quaternion.LookRotation(root.transform.forward + Vector3.down * 0.3f, Vector3.up);
                ruler.transform.SetParent(hand, true);
            }

            // Sitting/standing on the root: the bottom of the body is 0.28 under the model's origin (measured on the mesh).
            model.transform.localScale = Vector3.one * scale;
            model.transform.localPosition = new Vector3(0f, 0.28f * scale, 0f);

            float height = 1.3f * scale;
            var col = root.AddComponent<CapsuleCollider>(); // the teacher's ruler hits this
            col.radius = 0.3f;
            col.height = height;
            col.center = new Vector3(0f, height / 2f, 0f);
            SetLayerRecursive(root, NpcLayer);
            return root;
        }

        /// <summary>
        /// Resources/NetPlayer.prefab: the other online player, a sloth like yours whose head and hands
        /// follow what their game sends (see <see cref="NetPlayer"/>).
        /// </summary>
        static void BuildNetPlayerPrefab(GasCloud cloud)
        {
            const float scale = PlayerSlothScale; // same as the player's sloth
            var root = SlothBot("NetPlayer", scale, new Color(0.85f, 0.95f, 1f), true);
            Object.DestroyImmediate(root.GetComponent<SlothPuppet>());
            Object.DestroyImmediate(root.GetComponent<CapsuleCollider>());
            var pivot = root.transform.Find("Model");
            var model = pivot.GetChild(0);
            model.localPosition = Vector3.zero; // laid out like the player's body, so AvatarBody's numbers fit

            var head = new GameObject("Head Proxy").transform;
            head.SetParent(root.transform, false);
            var body = pivot.gameObject.AddComponent<AvatarBody>();
            body.head = head;
            body.headBone = FindDeep(model, "Head");
            body.eyeHeight = 0.53f * scale;
            body.backOffset = 0.39f * scale;
            var col = pivot.gameObject.AddComponent<CapsuleCollider>(); // the teacher's ruler hits this
            col.radius = 0.3f;
            col.height = 1.05f;

            var tag = Text("Name Tag", pivot, new Vector3(0f, 0.85f, 0f), "", 1.2f, new Vector2(1.5f, 0.3f));
            tag.color = new Color(0.6f, 0.9f, 1f);

            root.AddComponent<Unity.Netcode.NetworkObject>();
            var net = root.AddComponent<NetPlayer>();
            net.visual = pivot.gameObject;
            net.headProxy = head;
            net.leftTarget = root.transform.Find("Target L");
            net.rightTarget = root.transform.Find("Target R");
            net.nameTag = tag;
            net.gasCloudPrefab = cloud;
            var bits = new System.Collections.Generic.List<GameObject>();
            foreach (var t in model.GetComponentsInChildren<Transform>(true))
                if (t.name == "Ruler") bits.Add(t.gameObject);
            net.teacherBits = bits.ToArray();
            SetLayerRecursive(root, NpcLayer);

            System.IO.Directory.CreateDirectory("Assets/GuessWhoFarted/Resources");
            PrefabUtility.SaveAsPrefabAsset(root, "Assets/GuessWhoFarted/Resources/NetPlayer.prefab");
            Object.DestroyImmediate(root);
        }
    }
}
