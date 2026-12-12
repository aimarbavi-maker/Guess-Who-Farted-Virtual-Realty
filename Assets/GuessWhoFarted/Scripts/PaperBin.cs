using UnityEngine;

namespace GuessWhoFarted
{
    /// <summary>A bin: a paper ball dropped in it scores a "Nice shot!".</summary>
    public class PaperBin : MonoBehaviour
    {
        void OnTriggerEnter(Collider other)
        {
            var paper = other.GetComponentInParent<CrumplePaper>();
            if (paper == null || !paper.IsBall) return;
            Sfx.PlayAt(Sfx.Correct, transform.position, 0.6f);
            Popup.Show("Nice shot!", transform.position + Vector3.up * 0.8f, new Color(1f, 0.9f, 0.3f));
        }
    }
}
