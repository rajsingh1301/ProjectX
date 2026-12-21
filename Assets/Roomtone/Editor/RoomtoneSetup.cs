using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Roomtone.EditorTools
{
    /// <summary>
    /// One-click project setup for a PICO Android build. The PICO loader itself is
    /// ticked by hand in Project Settings > XR Plug-in Management (see README).
    /// </summary>
    public static class RoomtoneSetup
    {
        const string ScenePath = "Assets/Scenes/Roomtone.unity";

        [MenuItem("Roomtone/1. Configure Android player settings for PICO")]
        public static void ConfigurePlayer()
        {
            EditorUserBuildSettings.SwitchActiveBuildTarget(BuildTargetGroup.Android, BuildTarget.Android);
            PlayerSettings.companyName = "Roomtone";
            PlayerSettings.productName = "Roomtone";
            PlayerSettings.SetApplicationIdentifier(BuildTargetGroup.Android, "com.roomtone.app");
            PlayerSettings.SetScriptingBackend(BuildTargetGroup.Android, ScriptingImplementation.IL2CPP);
            PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARM64;
            PlayerSettings.Android.minSdkVersion = AndroidSdkVersions.AndroidApiLevel29;
            PlayerSettings.defaultInterfaceOrientation = UIOrientation.LandscapeLeft;
            PlayerSettings.colorSpace = ColorSpace.Linear;
            Debug.Log("Roomtone: Android player settings applied. Next: tick PICO under XR Plug-in Management > Android.");
        }

        [MenuItem("Roomtone/2. Create the Roomtone scene")]
        public static void CreateScene()
        {
            if (!AssetDatabase.IsValidFolder("Assets/Scenes")) AssetDatabase.CreateFolder("Assets", "Scenes");
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            var light = new GameObject("Light").AddComponent<Light>();
            light.type = LightType.Directional;
            light.transform.rotation = Quaternion.Euler(50f, -30f, 0f);
            new GameObject("Roomtone").AddComponent<RoomtoneApp>();
            EditorSceneManager.SaveScene(scene, ScenePath);
            EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(ScenePath, true) };
            Debug.Log("Roomtone: scene saved to " + ScenePath + " and added to Build Settings.");
        }
    }
}
