using UnityEditor;
using UnityEngine;
using UnityEngine.Animations.Rigging;

namespace GuessWhoFarted.EditorTools
{
    public static partial class DemoBuilder
    {
        static GameObject SlothBodyFor(Transform rig, Transform head, string name, Transform leftHand, Transform rightHand, bool teacher)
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
            const float scale = 0.82f;
            body.eyeHeight = 0.53f * scale;
            body.backOffset = 0.39f * scale;

            var builder = model.AddComponent<RigBuilder>();
            var ik = new GameObject("IK").AddComponent<Rig>();
            ik.transform.SetParent(model.transform, false);
            builder.layers.Add(new RigLayer(ik, true));
            var hands = root.AddComponent<GorillaHands>();
            hands.handScale = 0.92f;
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

            var skull = FindDeep(model.transform, "Head");
            var torso = FindDeep(model.transform, "Torso");
            var locker = root.AddComponent<PlayerCosmetics>();
            locker.furRenderers = model.GetComponentsInChildren<SkinnedMeshRenderer>();
            locker.furMaterialIndex = 0;
            const float width = .51f;
            locker.hats = Cosmetics(Hats, skull, PlayerHeadLayer, s =>
                root.transform.TransformPoint(0f, .775f - s.sink * .46f, .19f), width);
            locker.glasses = Cosmetics(GlassesList, skull, PlayerHeadLayer, s =>
                root.transform.TransformPoint(0f, .53f, .406f), width, frontAtAnchor: true);
            locker.backpacks = Cosmetics(Backpacks, torso, PlayerLayer, s =>
                root.transform.TransformPoint(0f, .09f, -.39f), width);
            if (teacher)
            {
                var tie = PlaceModel(CosmeticsDir + "bowtie.fbx", torso, Vector3.zero, 0f, 1f, FitAxis.Width, false);
                FitWidth(tie, width * .54f);
                NotStatic(tie);
                tie.transform.position = root.transform.TransformPoint(0f, .25f, .22f);
                SetLayerRecursive(tie, PlayerLayer);
            }
            model.transform.localScale = Vector3.one * scale;
            return root;
        }
    }
}
