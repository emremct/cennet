using System.IO;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace Cennet.EditorTools
{
    /// <summary>Creates the scene and settings, and builds the game. Menu: Cennet.</summary>
    public static class Setup
    {
        const string Scene = "Assets/Cennet/Cennet.unity", Pipe = "Assets/Cennet/Settings/Cennet_URP.asset", Rend = "Assets/Cennet/Settings/Cennet_Renderer.asset";
        [MenuItem("Cennet/Prepare project")]
        public static void Prepare()
        {
            if (!File.Exists(Rend)) AssetDatabase.CopyAsset("Assets/SourceFiles/Settings/PC_Renderer.asset", Rend);
            if (!File.Exists(Pipe)) AssetDatabase.CopyAsset("Assets/SourceFiles/Settings/PC_RPAsset.asset", Pipe);
            var rd = AssetDatabase.LoadAssetAtPath<UniversalRendererData>(Rend); var so = new SerializedObject(rd); so.FindProperty("m_RendererFeatures").ClearArray(); so.FindProperty("m_RendererFeatureMap").ClearArray(); so.ApplyModifiedPropertiesWithoutUndo();
            foreach (var o in AssetDatabase.LoadAllAssetsAtPath(Rend)) if (o is ScriptableRendererFeature) Object.DestroyImmediate(o, true);
            var pa = AssetDatabase.LoadAssetAtPath<UniversalRenderPipelineAsset>(Pipe); var sp = new SerializedObject(pa);
            sp.FindProperty("m_RendererDataList").GetArrayElementAtIndex(0).objectReferenceValue = rd; sp.FindProperty("m_MSAA").intValue = 4; sp.FindProperty("m_RequireDepthTexture").boolValue = false; if (sp.FindProperty("m_SupportsHDR") != null) sp.FindProperty("m_SupportsHDR").boolValue = true; sp.FindProperty("m_RequireOpaqueTexture").boolValue = false; sp.FindProperty("m_MainLightShadowsSupported").boolValue = true; sp.FindProperty("m_MainLightRenderingMode").intValue = 1; sp.FindProperty("m_MainLightShadowmapResolution").intValue = 2048; sp.FindProperty("m_ShadowDistance").floatValue = 7; sp.FindProperty("m_ShadowCascadeCount").intValue = 1; sp.FindProperty("m_SoftShadowsSupported").boolValue = true; sp.FindProperty("m_AdditionalLightShadowsSupported").boolValue = false; sp.ApplyModifiedPropertiesWithoutUndo();
            GraphicsSettings.defaultRenderPipeline = pa; int q = QualitySettings.GetQualityLevel(); for (int i = 0; i < QualitySettings.names.Length; i++) { QualitySettings.SetQualityLevel(i, false); QualitySettings.renderPipeline = pa; } QualitySettings.SetQualityLevel(q, false);
            var st = GraphicsSettings.GetRenderPipelineSettings<URPShaderStrippingSetting>(); if (st != null) st.stripUnusedPostProcessingVariants = false;
            var s = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single); new GameObject("Cennet").AddComponent<Game>(); RenderSettings.skybox = null; RenderSettings.ambientMode = AmbientMode.Flat; EditorSceneManager.SaveScene(s, Scene);
            EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(Scene, true) };
            PlayerSettings.companyName = "emremct"; PlayerSettings.productName = "Cennet"; PlayerSettings.SetApplicationIdentifier(NamedBuildTarget.Standalone, "com.emremct.cennet"); PlayerSettings.defaultIsNativeResolution = true; PlayerSettings.fullScreenMode = FullScreenMode.FullScreenWindow; PlayerSettings.resizableWindow = true; PlayerSettings.runInBackground = true; PlayerSettings.colorSpace = ColorSpace.Linear;
            AssetDatabase.SaveAssets(); Debug.Log("CENNET prepared");
        }
        [MenuItem("Cennet/Build for Mac")]
        public static void Mac() { PlayerSettings.runInBackground = true; Build(BuildTarget.StandaloneOSX, "Builds/Mac/Cennet.app"); }
        [MenuItem("Cennet/Build for the web")]
        public static void Web() { EditorUserBuildSettings.webGLBuildSubtarget = WebGLTextureSubtarget.DXT; EditorUserBuildSettings.overrideMaxTextureSize = 0; Web("Builds/Web"); }
        static void Web(string path) { PlayerSettings.WebGL.compressionFormat = WebGLCompressionFormat.Gzip; PlayerSettings.WebGL.decompressionFallback = true; PlayerSettings.WebGL.template = "PROJECT:Cennet"; PlayerSettings.WebGL.dataCaching = true; PlayerSettings.WebGL.nameFilesAsHashes = false; PlayerSettings.WebGL.exceptionSupport = WebGLExceptionSupport.ExplicitlyThrownExceptionsOnly; PlayerSettings.WebGL.powerPreference = WebGLPowerPreference.HighPerformance; PlayerSettings.WebGL.initialMemorySize = 256; PlayerSettings.WebGL.maximumMemorySize = 2048; PlayerSettings.SplashScreen.show = false; PlayerSettings.runInBackground = false; Build(BuildTarget.WebGL, path); }
        /// <summary>The same game with smaller pictures in the format of phones. Only its data file is used, next to the web build.</summary>
        [MenuItem("Cennet/Build for phones (web)")]
        public static void Phone()
        {
            var o = EditorUserBuildSettings.webGLBuildSubtarget; int m = EditorUserBuildSettings.overrideMaxTextureSize; EditorUserBuildSettings.webGLBuildSubtarget = WebGLTextureSubtarget.ASTC; EditorUserBuildSettings.overrideMaxTextureSize = 1024;
            try { Web("Builds/Phone"); } finally { EditorUserBuildSettings.webGLBuildSubtarget = o; EditorUserBuildSettings.overrideMaxTextureSize = m; }
        }
        static void Build(BuildTarget t, string path)
        {
            AssetDatabase.Refresh(); Directory.CreateDirectory(Path.GetDirectoryName(path)); var r = BuildPipeline.BuildPlayer(new BuildPlayerOptions { scenes = new[] { Scene }, locationPathName = path, target = t, options = BuildOptions.None });
            Debug.Log("CENNET build " + r.summary.result + " " + r.summary.totalSize / 1000000 + " MB in " + r.summary.totalTime); if (Application.isBatchMode && r.summary.result != BuildResult.Succeeded) EditorApplication.Exit(2);
        }
        public static void All() { Prepare(); Mac(); }
    }
}
