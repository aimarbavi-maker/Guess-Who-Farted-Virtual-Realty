using UnityEngine;

namespace GuessWhoFarted
{
    /// <summary>
    /// A small trigger ball on an index fingertip. Buttons (HandButton) are pressed the moment this
    /// ball enters them, the usual way VR mod menus do it: touch, lift, touch again.
    /// </summary>
    [RequireComponent(typeof(SphereCollider), typeof(Rigidbody))]
    public class FingerTip : MonoBehaviour
    {
        public bool isLeft;
    }
}
