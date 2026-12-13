using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace GuessWhoFarted.EditorTools
{
    public static partial class DemoBuilder
    {
        const string BaseUrp = "Assets/Settings/Project Configuration/Performance URP Config.asset";
        const string StandaloneRenderer = "Assets/Settings/Project Configuration/Standalone Preset.asset";

        /// <summary>
        /// A copy of the project's Quest URP settings with HDR on and longer, softer sun shadows, and a
        /// copy of its renderer that can do post-processing. Used only when "Realistic graphics" is on.
        /// </summary>
        static RenderPipelineAsset RealisticPipeline()
        {
            string rendererPath = $"{Gen}/Realistic Renderer.asset";
            string urpPath = $"{Gen}/Realistic URP.asset";
            var baseUrp = AssetDatabase.LoadAssetAtPath<UniversalRenderPipelineAsset>(BaseUrp);
            if (baseUrp == null) { Debug.LogError("Missing " + BaseUrp); return null; }

            // Renderer: same as the Quest one, plus the post-processing shaders (borrowed from the PC renderer).
            var baseRenderer = new SerializedObject(baseUrp).FindProperty("m_RendererDataList").GetArrayElementAtIndex(0).objectReferenceValue;
            AssetDatabase.DeleteAsset(rendererPath);
            AssetDatabase.CopyAsset(AssetDatabase.GetAssetPath(baseRenderer), rendererPath);
            var renderer = AssetDatabase.LoadAssetAtPath<ScriptableObject>(rendererPath);
            var pc = AssetDatabase.LoadAssetAtPath<ScriptableObject>(StandaloneRenderer);
            var so = new SerializedObject(renderer);
            var post = so.FindProperty("postProcessData");
            if (post != null && pc != null) post.objectReferenceValue = new SerializedObject(pc).FindProperty("postProcessData").objectReferenceValue;
            so.ApplyModifiedPropertiesWithoutUndo();

            AssetDatabase.DeleteAsset(urpPath);
            AssetDatabase.CopyAsset(BaseUrp, urpPath);
            var urp = AssetDatabase.LoadAssetAtPath<UniversalRenderPipelineAsset>(urpPath);
            var u = new SerializedObject(urp);
            u.FindProperty("m_RendererDataList").GetArrayElementAtIndex(0).objectReferenceValue = renderer;
            u.FindProperty("m_SupportsHDR").boolValue = true;
            u.FindProperty("m_MainLightShadowsSupported").boolValue = true;
            u.FindProperty("m_MainLightShadowmapResolution").intValue = 2048;
            u.FindProperty("m_ShadowDistance").floatValue = 18f;
            u.FindProperty("m_ShadowCascadeCount").intValue = 2;
            u.FindProperty("m_SoftShadowsSupported").boolValue = true;
            // The lamps' point lights (per pixel, up to 4 on each object).
            u.FindProperty("m_AdditionalLightsRenderingMode").intValue = 1;
            u.FindProperty("m_AdditionalLightsPerObjectLimit").intValue = 4;
            u.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(urp);
            return urp;
        }

        /// <summary>Filmic (ACES) tone mapping, soft bloom on bright spots, a touch more contrast and colour.</summary>
        static VolumeProfile RealisticProfile()
        {
            string path = $"{Gen}/Realistic Volume.asset";
            AssetDatabase.DeleteAsset(path);
            var profile = ScriptableObject.CreateInstance<VolumeProfile>();
            AssetDatabase.CreateAsset(profile, path);
            var tone = profile.Add<Tonemapping>(true);
            tone.mode.Override(TonemappingMode.ACES);
            var bloom = profile.Add<Bloom>(true);
            bloom.intensity.Override(0.35f);
            bloom.threshold.Override(1.1f);
            bloom.highQualityFiltering.Override(false);
            var color = profile.Add<ColorAdjustments>(true);
            color.postExposure.Override(0.05f);
            color.contrast.Override(15f);
            color.saturation.Override(8f);
            foreach (var c in profile.components) { c.name = c.GetType().Name; AssetDatabase.AddObjectToAsset(c, profile); }
            EditorUtility.SetDirty(profile);
            AssetDatabase.SaveAssets();
            return profile;
        }
    }
}
