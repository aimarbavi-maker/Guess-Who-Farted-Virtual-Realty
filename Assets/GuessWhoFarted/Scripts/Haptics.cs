using UnityEngine.XR;

namespace GuessWhoFarted
{
    /// <summary>Controller vibration (does nothing on PC or without a headset).</summary>
    public static class Haptics
    {
        public static void Pulse(bool isRight, float amplitude, float seconds)
        {
            var device = InputDevices.GetDeviceAtXRNode(isRight ? XRNode.RightHand : XRNode.LeftHand);
            if (device.isValid) device.SendHapticImpulse(0u, amplitude, seconds);
        }
    }
}
