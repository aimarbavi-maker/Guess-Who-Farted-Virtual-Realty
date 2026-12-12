using UnityEngine;

namespace GuessWhoFarted
{
    /// <summary>Keeps a hand-held panel turned toward the player's eyes so it is always readable.</summary>
    public class FaceHead : MonoBehaviour
    {
        void LateUpdate()
        {
            var cam = Camera.main;
            if (cam == null) return;
            Vector3 away = transform.position - cam.transform.position;
            if (away.sqrMagnitude > 0.0001f)
                transform.rotation = Quaternion.LookRotation(away, cam.transform.up);
        }
    }
}
