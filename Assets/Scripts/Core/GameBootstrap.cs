using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// Makes the MainMenu and GameWorld scenes self-starting: if a scene with one of those names
/// is loaded without its setup object (e.g. an empty scene), the right bootstrapper is added.
/// </summary>
public static class GameBootstrap
{
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void OnFirstSceneLoaded()
    {
        SceneManager.sceneLoaded -= OnSceneLoaded;
        SceneManager.sceneLoaded += OnSceneLoaded;
        Ensure(SceneManager.GetActiveScene());
    }

    static void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        if (mode == LoadSceneMode.Single) Ensure(scene);
    }

    static void Ensure(Scene scene)
    {
        if (scene.name == SceneLoader.GameWorldScene && Object.FindFirstObjectByType<WorldSetup>() == null)
            new GameObject("WorldSetup").AddComponent<WorldSetup>();
        else if (scene.name == SceneLoader.MainMenuScene && Object.FindFirstObjectByType<MainMenuUI>() == null)
            new GameObject("MainMenu").AddComponent<MainMenuUI>();
    }
}
