using TMPro;
using UnityEngine;

namespace GuessWhoFarted
{
    /// <summary>A lobby wardrobe button: each press puts on the next hat, glasses or fur colour (see <see cref="Locker"/>).</summary>
    [RequireComponent(typeof(HandButton))]
    public class WardrobeButton : MonoBehaviour
    {
        public Locker.Slot slot;
        public TMP_Text label;

        void Awake() => GetComponent<HandButton>().onPressed.AddListener(Press);
        void OnEnable() { Locker.Changed += Refresh; Refresh(); }
        void OnDisable() => Locker.Changed -= Refresh;

        // Only the player's active sloth has cosmetics; found on press, not every frame.
        static PlayerCosmetics Cosmetics => FindFirstObjectByType<PlayerCosmetics>();

        void Press()
        {
            var c = Cosmetics;
            if (c != null) c.Next(slot);
        }

        void Refresh()
        {
            var c = Cosmetics;
            if (label != null) label.text = slot + ": " + (c != null ? c.NameFor(slot) : "-");
        }
    }
}
