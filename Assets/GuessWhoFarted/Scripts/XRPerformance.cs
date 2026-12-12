using System.Collections.Generic;
using UnityEngine;
using UnityEngine.XR;

namespace GuessWhoFarted
{
    /// <summary>
    /// Turns on fixed foveated rendering through Unity's XR display API (supported on Quest with OpenXR),
    /// which lowers GPU cost at the edges of the lenses.
    /// </summary>
    public class XRPerformance : MonoBehaviour
    {
        [Range(0f, 1f)] public float foveationLevel = 1f;

        void Start()
        {
            var displays = new List<XRDisplaySubsystem>();
            SubsystemManager.GetSubsystems(displays);
            foreach (var display in displays)
            {
                display.foveatedRenderingFlags = XRDisplaySubsystem.FoveatedRenderingFlags.None;
                display.foveatedRenderingLevel = foveationLevel;
            }
        }
    }
}
