using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.SceneManagement;
using UnityEngine;

/// <summary>
/// One-click project setup: creates the MainMenu and GameWorld scenes (each with its code
/// bootstrapper), registers them in Build Settings and applies Android/IL2CPP/ASTC and
/// Input System player settings. Runs automatically once if the scenes are missing.
/// Batch mode: -executeMethod SheruProjectSetup.SetupAll
/// </summary>
[InitializeOnLoad]
public static class SheruProjectSetup
{
    const string ScenesDir = "Assets/Scenes";
    const string MainMenuPath = ScenesDir + "/MainMenu.unity";
    const string GameWorldPath = ScenesDir + "/GameWorld.unity";

    static SheruProjectSetup()
    {
        if (Application.isBatchMode) return;
        EditorApplication.delayCall += () =>
        {
            if (!File.Exists(MainMenuPath) || !File.Exists(GameWorldPath)) SetupAll();
        };
    }

    [MenuItem("Sheru Bhai/Setup Project (Scenes + Settings)")]
    public static void SetupAll()
    {
        CreateScenes();
        ConfigurePlayerSettings();
        AssetDatabase.SaveAssets();
        Debug.Log("[SheruProjectSetup] Scenes created and settings applied. Restart the editor if the input backend changed.");
    }

    [MenuItem("Sheru Bhai/Create Scenes")]
    public static void CreateScenes()
    {
        if (!AssetDatabase.IsValidFolder(ScenesDir)) AssetDatabase.CreateFolder("Assets", "Scenes");

        if (!File.Exists(MainMenuPath))
        {
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            var cam = new GameObject("Main Camera") { tag = "MainCamera" };
            var c = cam.AddComponent<Camera>();
            c.clearFlags = CameraClearFlags.SolidColor;
            c.backgroundColor = new Color(0.05f, 0.05f, 0.08f);
            cam.AddComponent<AudioListener>();
            new GameObject("MainMenu").AddComponent<MainMenuUI>();
            EditorSceneManager.SaveScene(scene, MainMenuPath);
        }

        if (!File.Exists(GameWorldPath))
        {
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            var cam = new GameObject("Main Camera") { tag = "MainCamera" };
            var c = cam.AddComponent<Camera>();
            c.farClipPlane = 1000f;
            cam.AddComponent<AudioListener>();
            var sun = new GameObject("Sun").AddComponent<Light>();
            sun.type = LightType.Directional;
            sun.shadows = LightShadows.Soft;
            sun.transform.rotation = Quaternion.Euler(50f, -30f, 0f);
            new GameObject("WorldSetup").AddComponent<WorldSetup>();
            EditorSceneManager.SaveScene(scene, GameWorldPath);
        }

        var scenes = new List<EditorBuildSettingsScene>
        {
            new EditorBuildSettingsScene(MainMenuPath, true),
            new EditorBuildSettingsScene(GameWorldPath, true)
        };
        foreach (var s in EditorBuildSettings.scenes)
            if (s.path != MainMenuPath && s.path != GameWorldPath) scenes.Add(s);
        EditorBuildSettings.scenes = scenes.ToArray();

        EditorSceneManager.OpenScene(MainMenuPath);
    }

    [MenuItem("Sheru Bhai/Apply Android Player Settings")]
    public static void ConfigurePlayerSettings()
    {
        var android = NamedBuildTarget.Android;
        PlayerSettings.SetScriptingBackend(android, ScriptingImplementation.IL2CPP);
        PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARM64;
        EditorUserBuildSettings.androidBuildSubtarget = MobileTextureSubtarget.ASTC;

        PlayerSettings.defaultInterfaceOrientation = UIOrientation.AutoRotation;
        PlayerSettings.allowedAutorotateToLandscapeLeft = true;
        PlayerSettings.allowedAutorotateToLandscapeRight = true;
        PlayerSettings.allowedAutorotateToPortrait = false;
        PlayerSettings.allowedAutorotateToPortraitUpsideDown = false;

        SetActiveInputHandler(2); // 0 = old, 1 = Input System, 2 = both
    }

    static void SetActiveInputHandler(int value)
    {
        var assets = AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/ProjectSettings.asset");
        if (assets == null || assets.Length == 0) return;
        var so = new SerializedObject(assets[0]);
        var prop = so.FindProperty("activeInputHandler");
        if (prop == null || prop.intValue == value) return;
        prop.intValue = value;
        so.ApplyModifiedPropertiesWithoutUndo();
        Debug.Log("[SheruProjectSetup] Active input handling set to 'Both'. Restart the editor to apply.");
    }
}
