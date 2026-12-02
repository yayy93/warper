using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.SceneManagement;
using UnityEditor.XR.Management;
using UnityEditor.XR.Management.Metadata;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.XR.Management;
using UnityEngine.XR.OpenXR;

namespace Warper.EditorTools
{
    /// <summary>
    /// One-click project configuration (also run headless: -executeMethod Warper.EditorTools.ProjectSetup.RunBatch).
    /// URP tuned for Quest 3, OpenXR with the Meta Quest feature and Touch Plus controller profiles,
    /// Android player settings, always-included shaders and the bootstrap scene.
    /// </summary>
    public static class ProjectSetup
    {
        const string SettingsDir = "Assets/Warper/Settings";
        const string ScenePath = "Assets/Warper/Scenes/Main.unity";

        [MenuItem("Warper/Setup Project")]
        public static void Setup()
        {
            Directory.CreateDirectory(SettingsDir);
            Directory.CreateDirectory("Assets/Warper/Scenes");
            Try("render pipeline", SetupURP);
            Try("shaders", SetupShaders);
            Try("player settings", SetupPlayer);
            Try("XR", SetupXR);
            Try("scene", SetupScene);
            AssetDatabase.SaveAssets();
            Debug.Log("Warper: project setup complete.");
        }

        public static void RunBatch()
        {
            Setup();
            EditorApplication.Exit(0);
        }

        static void Try(string what, Action a)
        {
            try { a(); Debug.Log($"Warper setup: {what} OK"); }
            catch (Exception e) { Debug.LogWarning($"Warper setup: {what} failed: {e}"); }
        }

        static void SetupURP()
        {
            string rendererPath = SettingsDir + "/Warper_Renderer.asset", assetPath = SettingsDir + "/Warper_URP.asset";
            var urp = AssetDatabase.LoadAssetAtPath<UniversalRenderPipelineAsset>(assetPath);
            if (urp == null)
            {
                var rendererData = ScriptableObject.CreateInstance<UniversalRendererData>();
                AssetDatabase.CreateAsset(rendererData, rendererPath);
                urp = UniversalRenderPipelineAsset.Create(rendererData);
                AssetDatabase.CreateAsset(urp, assetPath);
            }
            urp.msaaSampleCount = 4;
            urp.supportsHDR = false;
            urp.shadowDistance = 45f;
            urp.shadowCascadeCount = 1;
            urp.renderScale = 1f;
            var so = new SerializedObject(urp);
            SetInt(so, "m_MainLightShadowmapResolution", 2048);
            SetBool(so, "m_MainLightShadowsSupported", true);
            SetBool(so, "m_SoftShadowsSupported", true);
            SetInt(so, "m_AdditionalLightsRenderingMode", 0);
            SetBool(so, "m_SupportsCameraDepthTexture", false);
            SetBool(so, "m_SupportsCameraOpaqueTexture", false);
            so.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(urp);
            GraphicsSettings.defaultRenderPipeline = urp;
            for (int i = 0; i < QualitySettings.names.Length; i++)
            {
                QualitySettings.SetQualityLevel(i, false);
                QualitySettings.renderPipeline = urp;
            }
        }

        static void SetInt(SerializedObject so, string prop, int v) { var p = so.FindProperty(prop); if (p != null) p.intValue = v; }
        static void SetBool(SerializedObject so, string prop, bool v) { var p = so.FindProperty(prop); if (p != null) p.boolValue = v; }

        static void SetupShaders()
        {
            var gs = AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/GraphicsSettings.asset")[0];
            var so = new SerializedObject(gs);
            var list = so.FindProperty("m_AlwaysIncludedShaders");
            foreach (var name in new[] { "Warper/Lit", "Warper/Holo", "Warper/Water", "Warper/Fade", "Warper/Sky" })
            {
                var shader = Shader.Find(name);
                if (shader == null) { Debug.LogWarning("Warper: shader missing " + name); continue; }
                bool present = false;
                for (int i = 0; i < list.arraySize; i++) if (list.GetArrayElementAtIndex(i).objectReferenceValue == shader) present = true;
                if (present) continue;
                list.InsertArrayElementAtIndex(list.arraySize);
                list.GetArrayElementAtIndex(list.arraySize - 1).objectReferenceValue = shader;
            }
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        static void SetupPlayer()
        {
            PlayerSettings.companyName = "Warper";
            PlayerSettings.productName = "Warper: Deep Time";
            PlayerSettings.colorSpace = ColorSpace.Linear;
            PlayerSettings.SetApplicationIdentifier(NamedBuildTarget.Android, "com.warper.deeptime");
            PlayerSettings.Android.minSdkVersion = AndroidSdkVersions.AndroidApiLevel32;
            PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARM64;
            PlayerSettings.SetScriptingBackend(NamedBuildTarget.Android, ScriptingImplementation.IL2CPP);
            PlayerSettings.SetUseDefaultGraphicsAPIs(BuildTarget.Android, false);
            PlayerSettings.SetGraphicsAPIs(BuildTarget.Android, new[] { GraphicsDeviceType.Vulkan });
            PlayerSettings.insecureHttpOption = InsecureHttpOption.AlwaysAllowed; // LAN backend over http
            PlayerSettings.runInBackground = true;
            // Input System only
            var ps = AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/ProjectSettings.asset")[0];
            var so = new SerializedObject(ps);
            SetInt(so, "activeInputHandler", 1);
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        static void SetupXR()
        {
            Directory.CreateDirectory("Assets/XR");
            EditorBuildSettings.TryGetConfigObject(XRGeneralSettings.k_SettingsKey, out XRGeneralSettingsPerBuildTarget perTarget);
            if (perTarget == null)
            {
                perTarget = ScriptableObject.CreateInstance<XRGeneralSettingsPerBuildTarget>();
                AssetDatabase.CreateAsset(perTarget, "Assets/XR/XRGeneralSettingsPerBuildTarget.asset");
                EditorBuildSettings.AddConfigObject(XRGeneralSettings.k_SettingsKey, perTarget, true);
            }
            foreach (var group in new[] { BuildTargetGroup.Standalone, BuildTargetGroup.Android })
            {
                if (!perTarget.HasSettingsForBuildTarget(group)) perTarget.CreateDefaultSettingsForBuildTarget(group);
                if (!perTarget.HasManagerSettingsForBuildTarget(group)) perTarget.CreateDefaultManagerSettingsForBuildTarget(group);
                var settings = perTarget.SettingsForBuildTarget(group);
                settings.InitManagerOnStart = true;
                bool ok = XRPackageMetadataStore.AssignLoader(settings.Manager, "UnityEngine.XR.OpenXR.OpenXRLoader", group);
                Debug.Log($"Warper: OpenXR loader for {group}: {ok}");
                EditorUtility.SetDirty(settings);
            }
            AssetDatabase.SaveAssets();

            foreach (var group in new[] { BuildTargetGroup.Standalone, BuildTargetGroup.Android })
            {
                UnityEditor.XR.OpenXR.Features.FeatureHelpers.RefreshFeatures(group);
                var ox = OpenXRSettings.GetSettingsForBuildTargetGroup(group);
                if (ox == null) { Debug.LogWarning($"Warper: no OpenXR settings for {group} yet (open Project Settings > XR Plug-in Management once)."); continue; }
                foreach (var f in ox.GetFeatures())
                {
                    string n = f.GetType().Name;
                    Debug.Log($"Warper: OpenXR feature available for {group}: {n} (enabled={f.enabled})");
                    if (n == "OculusTouchControllerProfile" || n == "MetaQuestTouchPlusControllerProfile" || n == "MetaQuestTouchProControllerProfile" ||
                        (group == BuildTargetGroup.Android && n == "MetaQuestFeature"))
                    {
                        f.enabled = true;
                        Debug.Log($"Warper: enabled OpenXR feature {n} for {group}");
                    }
                }
                ox.renderMode = OpenXRSettings.RenderMode.SinglePassInstanced;
                EditorUtility.SetDirty(ox);
            }
        }

        static void SetupScene()
        {
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            new GameObject("Warper Bootstrap").AddComponent<Warper.Core.Bootstrap>();
            EditorSceneManager.SaveScene(scene, ScenePath);
            EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(ScenePath, true) };
        }

        // ------------------------------------------------------------------ builds

        [MenuItem("Warper/Build Quest APK")]
        public static void BuildQuest()
        {
            Directory.CreateDirectory("Builds");
            var report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
            {
                scenes = new[] { ScenePath }, locationPathName = "Builds/WarperDeepTime.apk", target = BuildTarget.Android, targetGroup = BuildTargetGroup.Android
            });
            Debug.Log("Warper Quest build: " + report.summary.result);
        }

        [MenuItem("Warper/Build Desktop (macOS)")]
        public static void BuildMac()
        {
            Directory.CreateDirectory("Builds");
            var report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
            {
                scenes = new[] { ScenePath }, locationPathName = "Builds/WarperDeepTime.app", target = BuildTarget.StandaloneOSX, targetGroup = BuildTargetGroup.Standalone
            });
            Debug.Log("Warper desktop build: " + report.summary.result);
            if (Application.isBatchMode) EditorApplication.Exit(report.summary.result == UnityEditor.Build.Reporting.BuildResult.Succeeded ? 0 : 1);
        }
    }
}
