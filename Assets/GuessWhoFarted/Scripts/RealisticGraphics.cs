using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace GuessWhoFarted
{
    /// <summary>
    /// Test option "Realistic graphics" (test menu): HDR with filmic tone mapping and a little bloom,
    /// a stronger warm sun and real-time shadows from furniture, props and characters.
    /// Off by default because it costs frame rate on Quest; turning it off restores everything.
    /// Big room surfaces (walls, floors, ceilings) never cast shadows, so the sun still lights the
    /// rooms from above as if through the windows.
    /// </summary>
    public class RealisticGraphics : MonoBehaviour
    {
        [Tooltip("URP settings with HDR and longer, softer shadows.")]
        public RenderPipelineAsset realisticPipeline;
        public VolumeProfile profile;
        [Tooltip("Objects bigger than this (metres) are room surfaces and don't cast shadows.")]
        public float maxCasterSize = 5f;

        bool applied;
        Volume volume;
        Light sun;
        float sunIntensity;
        Color sunColor;
        LightShadows sunShadows;
        Quaternion sunRotation;
        readonly List<Renderer> casters = new List<Renderer>();

        void Update()
        {
            if (Session.RealisticGraphics != applied) Apply(Session.RealisticGraphics);
        }

        void OnDestroy()
        {
            if (applied) Apply(false);
        }

        void Apply(bool on)
        {
            applied = on;
            QualitySettings.renderPipeline = on ? realisticPipeline : null; // null = the normal settings

            foreach (var cam in Camera.allCameras)
                if (cam.TryGetComponent<UniversalAdditionalCameraData>(out var data))
                {
                    data.renderPostProcessing = on;
                    data.renderShadows = on || data.renderShadows;
                }

            if (on && volume == null && profile != null)
            {
                volume = new GameObject("Realistic Graphics Volume").AddComponent<Volume>();
                volume.isGlobal = true;
                volume.sharedProfile = profile;
            }
            if (volume != null) volume.gameObject.SetActive(on);

            if (sun == null)
            {
                foreach (var l in FindObjectsByType<Light>(FindObjectsSortMode.None))
                    if (l.type == LightType.Directional) { sun = l; break; }
                if (sun != null) { sunIntensity = sun.intensity; sunColor = sun.color; sunShadows = sun.shadows; sunRotation = sun.transform.rotation; }
            }
            if (sun != null)
            {
                sun.intensity = on ? 1.5f : sunIntensity;
                sun.color = on ? new Color(1f, 0.93f, 0.82f) : sunColor;
                sun.shadows = on ? LightShadows.Soft : sunShadows;
                sun.shadowStrength = 0.75f;
                sun.transform.rotation = on ? Quaternion.Euler(58f, -35f, 0f) : sunRotation;
            }

            // The lamps really light the room (their bulbs always glow).
            foreach (var l in FindObjectsByType<Light>(FindObjectsInactive.Include, FindObjectsSortMode.None))
                if (l.type == LightType.Point && l.name == "Lamp Light") l.enabled = on;

            if (on)
            {
                casters.Clear();
                foreach (var r in FindObjectsByType<Renderer>(FindObjectsSortMode.None))
                {
                    if (r.shadowCastingMode != ShadowCastingMode.Off) continue;
                    if (r is ParticleSystemRenderer || r is LineRenderer || r is SpriteRenderer) continue;
                    if (r.gameObject.layer == 5) continue; // UI
                    var s = r.bounds.size;
                    if (Mathf.Max(s.x, Mathf.Max(s.y, s.z)) > maxCasterSize) continue; // walls, floors, ceilings
                    r.shadowCastingMode = ShadowCastingMode.On;
                    casters.Add(r);
                }
            }
            else
            {
                foreach (var r in casters) if (r != null) r.shadowCastingMode = ShadowCastingMode.Off;
                casters.Clear();
            }
        }
    }
}
