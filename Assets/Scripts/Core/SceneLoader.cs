using System;
using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>
/// Asynchronous scene loading with an optional progress bar and loading panel.
/// Use SceneLoader.Load("GameWorld") from anywhere.
/// </summary>
public class SceneLoader : MonoBehaviour
{
    public const string MainMenuScene = "MainMenu";
    public const string GameWorldScene = "GameWorld";

    static SceneLoader instance;

    [SerializeField] GameObject loadingPanel;
    [SerializeField] Slider progressBar;
    [SerializeField] float minimumLoadTime = 0.5f;

    public static event Action<float> OnProgress;
    public static event Action<string> OnSceneReady;
    public static bool IsLoading { get; private set; }

    static SceneLoader GetInstance()
    {
        if (instance != null) return instance;
        var go = new GameObject("SceneLoader");
        instance = go.AddComponent<SceneLoader>();
        DontDestroyOnLoad(go);
        return instance;
    }

    void Awake()
    {
        if (instance != null && instance != this) { Destroy(gameObject); return; }
        instance = this;
        if (transform.parent != null) transform.SetParent(null);
        DontDestroyOnLoad(gameObject);
        if (loadingPanel != null) loadingPanel.SetActive(false);
    }

    public static void Load(string sceneName)
    {
        if (IsLoading) return;
        var loader = GetInstance();
        loader.StartCoroutine(loader.LoadRoutine(sceneName));
    }

    public static void ReloadCurrent() => Load(SceneManager.GetActiveScene().name);

    IEnumerator LoadRoutine(string sceneName)
    {
        if (!Application.CanStreamedLevelBeLoaded(sceneName))
        {
            Debug.LogError($"[SceneLoader] Scene '{sceneName}' is not in Build Settings.");
            yield break;
        }

        IsLoading = true;
        Time.timeScale = 1f;
        if (loadingPanel != null) loadingPanel.SetActive(true);

        float start = Time.unscaledTime;
        AsyncOperation op = SceneManager.LoadSceneAsync(sceneName);
        op.allowSceneActivation = false;

        while (op.progress < 0.9f || Time.unscaledTime - start < minimumLoadTime)
        {
            float p = Mathf.Clamp01(op.progress / 0.9f);
            if (progressBar != null) progressBar.value = p;
            OnProgress?.Invoke(p);
            yield return null;
        }

        OnProgress?.Invoke(1f);
        op.allowSceneActivation = true;
        while (!op.isDone) yield return null;

        if (loadingPanel != null) loadingPanel.SetActive(false);
        IsLoading = false;
        OnSceneReady?.Invoke(sceneName);
    }
}
