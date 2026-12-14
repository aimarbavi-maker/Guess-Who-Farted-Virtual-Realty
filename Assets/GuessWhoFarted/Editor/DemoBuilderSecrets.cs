using UnityEngine;

namespace GuessWhoFarted.EditorTools
{
    public static partial class DemoBuilder
    {
        static void LobbySecrets(Transform env)
        {
            var gold = Mat("SecretGold", new Color(1f, 0.55f, 0.035f), smoothness: 0.85f, emissive: true);
            var core = Mat("SecretCore", new Color(0.13f, 0.055f, 0.01f));

            Roll(1, new Vector3(-15.6f, 0.35f, 14.65f)); // Behind the chill corner beanbag.
            Roll(2, new Vector3(-3.5f, 2.55f, -12.4f));  // Above the monkey bars.
            Roll(3, new Vector3(3.4f, 1.5f, -13f));     // Left end of the easy arch.
            Roll(4, new Vector3(14.9f, 2.15f, -11.8f));  // Far ledge of the hard beam.
            Roll(5, new Vector3(17.35f, 0.4f, -16.35f)); // Corner behind the hard finish gate.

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
