using UnityEngine;

namespace GuessWhoFarted.EditorTools
{
    public static partial class DemoBuilder
    {
        static void LobbySecrets(Transform env, Vector3[] spots)
        {
            var gold = Mat("SecretGold", new Color(1f, 0.55f, 0.035f), smoothness: 0.85f, emissive: true);
            var core = Mat("SecretCore", new Color(0.13f, 0.055f, 0.01f));

            for (int i = 0; i < spots.Length; i++) Roll(i + 1, spots[i]);

            void Roll(int id, Vector3 position)
            {
                var root = new GameObject("Secret Roll " + id);
                root.transform.SetParent(env, false);
                root.transform.localPosition = position;
                root.layer = 2; // Ignore Raycast so hands pass through.
                var trigger = root.AddComponent<SphereCollider>();
                trigger.isTrigger = true;
                trigger.radius = 0.18f;
                var secret = root.AddComponent<SecretCollectible>();
                secret.id = id;
                secret.visual = new GameObject("Roll").transform;
                secret.visual.SetParent(root.transform, false);

                Part(PrimitiveType.Cylinder, "Paper", Vector3.zero, new Vector3(0.24f, 0.1f, 0.24f), gold);
                Part(PrimitiveType.Cylinder, "Core", Vector3.zero, new Vector3(0.09f, 0.102f, 0.09f), core);
                Part(PrimitiveType.Cube, "Loose Sheet", new Vector3(0f, -0.07f, 0.115f), new Vector3(0.2f, 0.15f, 0.01f), gold);

                void Part(PrimitiveType type, string name, Vector3 offset, Vector3 scale, Material mat)
                {
                    var part = Prim(type, name, secret.visual, offset, scale, mat);
                    Object.DestroyImmediate(part.GetComponent<Collider>());
                    if (type == PrimitiveType.Cylinder)
                        part.transform.localRotation = Quaternion.Euler(0f, 0f, 90f);
                }
            }
        }
    }
}
