using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEditor.XR.Management;
using UnityEditor.XR.Management.Metadata;
using UnityEngine;

namespace GuessWhoFarted.EditorTools
{
    /// <summary>
    /// "Guess Who Farted/Build PC": the Windows game played with keyboard and mouse (it hosts the online game).
    /// VR does not start in it; the editor keeps starting VR over Link as before.
    /// </summary>
    public static class BuildPC
    {
        const string OpenXRLoader = "UnityEngine.XR.OpenXR.OpenXRLoader";
        public const string Output = "Builds/PC/GuessWhoFarted.exe";

        [MenuItem("Guess Who Farted/Build PC")]
        public static void Build()
        {
            var xr = XRGeneralSettingsPerBuildTarget.XRGeneralSettingsForBuildTarget(BuildTargetGroup.Standalone);
            bool xrHad = xr != null && xr.Manager.activeLoaders.Count > 0;
            var backendWas = PlayerSettings.GetScriptingBackend(NamedBuildTarget.Standalone);
            try
            {
                // Take OpenXR out of the PC build (put back below), so it never starts VR over Link.
                if (xr != null) XRPackageMetadataStore.RemoveLoader(xr.Manager, OpenXRLoader, BuildTargetGroup.Standalone);
                PlayerSettings.SetScriptingBackend(NamedBuildTarget.Standalone, ScriptingImplementation.Mono2x);
                PlayerSettings.fullScreenMode = FullScreenMode.Windowed;
                PlayerSettings.defaultScreenWidth = 1600;
                PlayerSettings.defaultScreenHeight = 900;
                PlayerSettings.resizableWindow = true;
                var report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
                {
                    scenes = new[] { "Assets/GuessWhoFarted/Scenes/Lobby.unity", "Assets/GuessWhoFarted/Scenes/Classroom.unity" },
                    locationPathName = Output,
                    target = BuildTarget.StandaloneWindows64,
                    targetGroup = BuildTargetGroup.Standalone,
                });
                Debug.Log("PC build: " + report.summary.result + ", errors " + report.summary.totalErrors);
            }
            finally
            {
                if (xr != null && xrHad) XRPackageMetadataStore.AssignLoader(xr.Manager, OpenXRLoader, BuildTargetGroup.Standalone);
                PlayerSettings.SetScriptingBackend(NamedBuildTarget.Standalone, backendWas);
                AssetDatabase.SaveAssets();
            }
        }
    }
}
