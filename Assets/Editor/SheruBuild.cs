using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;
using System.IO;

public class SheruBuild
{
    public static void BuildAndroid()
    {
        // Configure player settings
        PlayerSettings.applicationIdentifier = "com.Skorax.SheruBhaiGame";
        PlayerSettings.productName = "Sheru Bhai Game";
        PlayerSettings.bundleVersion = "1.0";
        PlayerSettings.Android.bundleVersionCode = 1;
        PlayerSettings.Android.minSdkVersion = AndroidSdkVersions.AndroidApiLevel24;
        PlayerSettings.Android.targetSdkVersion = AndroidSdkVersions.AndroidApiLevel34;
        PlayerSettings.SetScriptingBackend(BuildTargetGroup.Android, ScriptingImplementation.Mono2x);
        PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARM64;

        // Set SDK/NDK paths
        string editorRoot = Path.GetDirectoryName(EditorApplication.applicationPath);
        string sdkPath = Path.Combine(editorRoot, "Data/PlaybackEngines/AndroidPlayer/SDK");
        string ndkPath = Path.Combine(editorRoot, "Data/PlaybackEngines/AndroidPlayer/NDK");
        EditorPrefs.SetString("AndroidSdkRoot", sdkPath);
        EditorPrefs.SetString("AndroidNdkRootR23b", ndkPath);

        // Add scenes
        string[] scenes = new string[] {
            "Assets/Scenes/GameWorld.unity"
        };

        // Check if GameWorld exists, fallback to any scene
        if (!File.Exists("Assets/Scenes/GameWorld.unity"))
        {
            var allScenes = System.Array.ConvertAll(
                AssetDatabase.FindAssets("t:Scene"),
                guid => AssetDatabase.GUIDToAssetPath(guid)
            );
            if (allScenes.Length > 0) scenes = new string[] { allScenes[0] };
        }

        BuildPlayerOptions opts = new BuildPlayerOptions
        {
            scenes = scenes,
            locationPathName = "/home/ubuntu/SheruBhai.apk",
            target = BuildTarget.Android,
            options = BuildOptions.None
        };

        BuildReport report = BuildPipeline.BuildPlayer(opts);
        BuildSummary summary = report.summary;

        if (summary.result == BuildResult.Succeeded)
            Debug.Log("BUILD SUCCESS: " + summary.outputPath + " size=" + summary.totalSize);
        else
            Debug.LogError("BUILD FAILED: " + summary.result);
    }
}
