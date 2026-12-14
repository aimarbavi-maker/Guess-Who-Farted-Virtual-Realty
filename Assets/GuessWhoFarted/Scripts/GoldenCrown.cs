using UnityEngine;

namespace GuessWhoFarted
{
    /// <summary>The golden crown on the player's sloth head: shown once all the secrets are found.</summary>
    public class GoldenCrown : MonoBehaviour
    {
        public GameObject crown;

        void OnEnable()
        {
            SecretCollectible.AllCollected += Apply;
            Apply();
        }

        void OnDisable() => SecretCollectible.AllCollected -= Apply;

        void Apply() { if (crown != null) crown.SetActive(SecretCollectible.Unlocked); }
    }
}
